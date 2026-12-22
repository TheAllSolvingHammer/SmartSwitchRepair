using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartSwitchRepair.App.Services;
using SmartSwitchRepair.Core.Explanations;
using SmartSwitchRepair.Core.Placement;

namespace SmartSwitchRepair.App.ViewModels;

/// <summary>Explains the restore and checks the backup folder first.</summary>
public sealed partial class RestoreViewModel(IFileDialogs dialogs, CheckViewModel check, RepairViewModel repair)
    : StepViewModel(4, "Restore")
{
    [ObservableProperty]
    public partial string? Folder { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<Notice> Results { get; private set; } = [];

    [ObservableProperty]
    public partial string? Summary { get; private set; }

    public IReadOnlyList<string> PlaceSteps { get; } =
    [
        "1. Keep a full, untouched copy of the backup on another drive.",
        "2. Move the original SmartSwitchBackup.enc out of the backup folder. Renaming it is not enough.",
        "3. Copy the repaired SmartSwitchBackup.enc into the backup folder. Do not rename that folder.",
    ];

    public IReadOnlyList<string> PhoneSteps { get; } =
    [
        "5. On the phone, delete SmartSwitch/tmp and clear the data of the Smart Switch app.",
        "6. Eject the drive, then restore as usual. Use the drive the backup was made on: another one is untested.",
    ];

    public override void Reset()
    {
        base.Reset();
        Folder = null;
        Results = [];
        Summary = null;
    }

    [RelayCommand]
    private Task OpenFolderAsync() => RunAsync(_ => dialogs.OpenFolderAsync(repair.OutputFolder));

    [RelayCommand]
    private Task CheckFolderAsync() => RunCheckAsync(Folder ?? check.Folder!);

    [RelayCommand]
    private async Task ChooseFolderAsync()
    {
        if (await dialogs.PickFolderAsync("Choose the backup folder to check") is { } folder)
        {
            await RunCheckAsync(folder);
        }
    }

    private Task RunCheckAsync(string folder)
    {
        Reset();
        Folder = folder;

        return RunAsync(async cancellation =>
        {
            if (!Directory.Exists(folder))
            {
                Notice = new Notice(NoticeKind.Problem, "This folder cannot be found",
                    "Connect the drive and try again, or choose another folder.");
                return;
            }

            var target = repair.Target!;
            var result = await Task.Run(
                () => PlacementChecker.CheckAsync(folder, target, cancellation), cancellation);

            Results = [DescribeIndex(result.Index), DescribeExtraFiles(result), DescribeFolder(result)];
            Summary = Results.Count(notice => notice.IsProblem) switch
            {
                0 => "Everything that can be checked is in place. Continue with step 5.",
                1 => "1 problem found. Fix it, then check again.",
                var count => $"{count} problems found. Fix them, then check again.",
            };
            LatestNotice = Results.FirstOrDefault(notice => notice.IsProblem) ?? Results[^1];
            IsDone = result.IsReady;
        });
    }

    private static Notice DescribeIndex(IndexPlacement index) => new(
        index == IndexPlacement.Repaired ? NoticeKind.Good : NoticeKind.Problem,
        index switch
        {
            IndexPlacement.Repaired => "The repaired index is in place",
            IndexPlacement.Missing => "The index is missing",
            IndexPlacement.StillDamaged => "The damaged index is still there",
            _ => "This is not the repaired index",
        },
        Explanation.Describe(index));

    private static Notice DescribeExtraFiles(PlacementResult result) => new(
        result.ExtraFiles.Count == 0 ? NoticeKind.Good : NoticeKind.Problem,
        result.ExtraFiles.Count == 0 ? "No other index files" : "Another index file is in the way",
        Explanation.DescribeExtraFiles(result.ExtraFiles));

    private static Notice DescribeFolder(PlacementResult result)
    {
        var (kind, title) = result.Folder switch
        {
            FolderPlacement.Correct => (NoticeKind.Good, "The backup folder is in the right place"),
            FolderPlacement.Renamed => (NoticeKind.Problem, "The backup folder was renamed or moved"),
            FolderPlacement.TooDeep => (NoticeKind.Problem, "The backup folder is inside another folder"),
            _ => (NoticeKind.Info, "The folder name was not checked"),
        };

        return new Notice(kind, title, Explanation.Describe(result.Folder, result.ExpectedFolder));
    }
}

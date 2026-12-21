using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartSwitchRepair.App.Services;
using SmartSwitchRepair.Core.Explanations;
using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Logs;

namespace SmartSwitchRepair.App.ViewModels;

/// <summary>Checks the index in a backup folder.</summary>
public sealed partial class CheckViewModel(IFileDialogs dialogs) : StepViewModel(1, "Check the backup")
{
    private const string IndexName = "SmartSwitchBackup.enc";

    [ObservableProperty]
    public partial string? Folder { get; private set; }

    [ObservableProperty]
    public partial Notice? LogNotice { get; private set; }

    public string? IndexPath => Folder is null ? null : Path.Combine(Folder, IndexName);

    partial void OnLogNoticeChanged(Notice? value) => LatestNotice = value;

    [RelayCommand]
    private async Task ChooseFolderAsync()
    {
        if (await dialogs.PickFolderAsync("Choose the backup folder") is not { } folder)
        {
            return;
        }

        Restart();
        Folder = folder;
        await RunAsync(CheckAsync);
    }

    private async Task CheckAsync(CancellationToken cancellation)
    {
        var path = IndexPath!;

        if (!File.Exists(path))
        {
            Notice = new Notice(NoticeKind.Problem, "This is not a backup folder",
                $"There is no {IndexName} in it. Choose the folder that has this file directly inside.");
            return;
        }

        var result = await Task.Run(() => IndexInspector.InspectFile(path), cancellation).WaitAsync(cancellation);
        var text = Explanation.Describe(result.Condition);

        Notice = result.Condition switch
        {
            IndexCondition.Damaged => new Notice(NoticeKind.Good, "Damage found", text),
            IndexCondition.NoDamageFound => new Notice(NoticeKind.Info, "No damage found", text),
            _ => new Notice(NoticeKind.Problem, "This cannot be repaired", text),
        };
        IsDone = result.Condition == IndexCondition.Damaged;
    }

    [RelayCommand]
    private async Task ChooseLogAsync()
    {
        if (await dialogs.PickFileAsync("Choose the bug report", "Bug report", "*.zip", "*.txt") is not { } path)
        {
            return;
        }

        LogNotice = null;
        await RunAsync(async cancellation =>
        {
            var result = await Task.Run(() => BugReportScanner.ScanFileAsync(path, cancellation), cancellation);
            var (kind, title) = result.Verdict switch
            {
                LogVerdict.UnreadableIndex => (NoticeKind.Good, "This is the failure this tool looks for"),
                LogVerdict.AccountProblem => (NoticeKind.Info, "This is a different problem"),
                LogVerdict.NothingFound => (NoticeKind.Info, "Nothing found"),
                _ => (NoticeKind.Problem, "This file cannot be used"),
            };
            LogNotice = new Notice(kind, title, Explanation.Describe(result));
        });
    }
}

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartSwitchRepair.App.Services;
using SmartSwitchRepair.Core.Explanations;
using SmartSwitchRepair.Core.Inspection;

namespace SmartSwitchRepair.App.ViewModels;

/// <summary>Takes the .backup copied from the phone and checks that it belongs to the index.</summary>
public sealed partial class PhoneFileViewModel(IFileDialogs dialogs, CheckViewModel check)
    : StepViewModel(2, "Add the phone file")
{
    [ObservableProperty]
    public partial string? BackupPath { get; private set; }

    public override void Reset()
    {
        base.Reset();
        BackupPath = null;
    }

    [RelayCommand]
    private async Task ChooseFileAsync()
    {
        var path = await dialogs.PickFileAsync("Choose SmartSwitchBackup.backup", "Smart Switch file", "*.backup");

        if (path is null)
        {
            return;
        }

        Restart();
        BackupPath = path;
        await RunAsync(cancellation => MatchAsync(check.IndexPath!, path, cancellation));
    }

    private async Task MatchAsync(string indexPath, string backupPath, CancellationToken cancellation)
    {
        var pair = await Task.Run(() => PairMatcher.MatchFiles(indexPath, backupPath), cancellation)
            .WaitAsync(cancellation);

        IsDone = pair == PairCondition.Matches;
        Notice = IsDone
            ? new Notice(NoticeKind.Good, "The files match", Explanation.Describe(pair))
            : new Notice(NoticeKind.Problem, "This file cannot be used", Explanation.Describe(pair));
    }
}

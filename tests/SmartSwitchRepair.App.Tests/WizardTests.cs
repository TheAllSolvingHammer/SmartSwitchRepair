using SmartSwitchRepair.App.ViewModels;
using SmartSwitchRepair.TestData;
using Xunit;

namespace SmartSwitchRepair.App.Tests;

/// <summary>Tests the path from a backup folder to a repaired index.</summary>
public sealed class WizardTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("ssrepair-app-").FullName;
    private readonly FakeFileDialogs _dialogs = new();
    private readonly string _folder;
    private readonly string _output;
    private readonly MainWindowViewModel _wizard;
    private readonly CheckViewModel _check;
    private readonly PhoneFileViewModel _phoneFile;
    private readonly RepairViewModel _repair;

    public WizardTests()
    {
        _folder = Directory.CreateDirectory(Path.Combine(_root, "backup")).FullName;
        _output = Directory.CreateDirectory(Path.Combine(_root, "output")).FullName;
        _dialogs.Folder = _folder;
        _dialogs.File = Path.Combine(_root, "SmartSwitchBackup.backup");
        _wizard = Wizard.Create(_dialogs, TimeProvider.System, _output);
        _check = (CheckViewModel)_wizard.Steps[0];
        _phoneFile = (PhoneFileViewModel)_wizard.Steps[1];
        _repair = (RepairViewModel)_wizard.Steps[2];
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public async Task A_damaged_backup_is_repaired_only_after_the_user_confirms()
    {
        UseScenario(DamageScenario.InsideOneList);

        await GoToRepairAsync();
        Assert.Empty(Directory.GetFileSystemEntries(_output));

        await _repair.RepairCommand.ExecuteAsync(null);

        Assert.Equal(3, Directory.GetFiles(_repair.OutputFolder).Length);
        Assert.StartsWith("PHOTO:", Assert.Single(_repair.Incomplete));

        _wizard.NextCommand.Execute(null);
        await ((RestoreViewModel)_wizard.Current).OpenFolderCommand.ExecuteAsync(null);
        Assert.Equal(_repair.OutputFolder, _dialogs.Opened);
    }

    [Fact]
    public async Task The_restore_step_checks_the_backup_folder()
    {
        UseScenario(DamageScenario.InsideOneList);
        var restore = await GoToRestoreAsync();
        var index = Path.Combine(_folder, "SmartSwitchBackup.enc");

        await restore.CheckFolderCommand.ExecuteAsync(null);
        Assert.Equal(_folder, restore.Folder);
        Assert.Equal([true, false, true], restore.Results.Select(notice => notice.IsProblem));
        Assert.StartsWith("2 problems", restore.Summary);

        File.Move(index, index + ".original");
        File.Copy(Path.Combine(_repair.OutputFolder, "SmartSwitchBackup.enc"), index);
        await restore.CheckFolderCommand.ExecuteAsync(null);
        Assert.Equal([false, true, true], restore.Results.Select(notice => notice.IsProblem));
        Assert.Contains("1700000000000", restore.Results[2].Text);
        Assert.False(restore.IsDone);
    }

    [Fact]
    public async Task The_folder_check_still_works_after_the_repaired_file_was_moved_in()
    {
        UseScenario(DamageScenario.InsideOneList);
        var restore = await GoToRestoreAsync();
        var index = Path.Combine(_folder, "SmartSwitchBackup.enc");
        File.Delete(index);
        File.Move(Path.Combine(_repair.OutputFolder, "SmartSwitchBackup.enc"), index);

        await restore.CheckFolderCommand.ExecuteAsync(null);

        Assert.True(restore.Results[0].IsGood);
    }

    [Fact]
    public async Task A_missing_drive_is_reported_and_clears_old_results()
    {
        UseScenario(DamageScenario.InsideOneList);
        var restore = await GoToRestoreAsync();
        await restore.CheckFolderCommand.ExecuteAsync(null);
        _dialogs.Folder = Path.Combine(_root, "gone");

        await restore.ChooseFolderCommand.ExecuteAsync(null);

        Assert.Empty(restore.Results);
        Assert.Null(restore.Summary);
        Assert.Equal("This folder cannot be found", restore.Notice?.Title);
    }

    [Theory]
    [InlineData(DamageScenario.None, NoticeKind.Info)]
    [InlineData(DamageScenario.ReachesEnd, NoticeKind.Problem)]
    [InlineData(DamageScenario.CoversStartOfFile, NoticeKind.Problem)]
    public async Task A_backup_that_cannot_be_repaired_stops_at_the_check(DamageScenario scenario, NoticeKind kind)
    {
        UseScenario(scenario);

        await _check.ChooseFolderCommand.ExecuteAsync(null);

        Assert.Equal(kind, _check.Notice?.Kind);
        Assert.False(_wizard.NextCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_folder_without_an_index_is_explained()
    {
        await _check.ChooseFolderCommand.ExecuteAsync(null);

        Assert.Equal("This is not a backup folder", _check.Notice?.Title);
    }

    [Fact]
    public async Task A_phone_file_from_another_backup_is_not_accepted()
    {
        UseScenario(DamageScenario.InsideOneList);
        File.AppendAllText(_dialogs.File!, "a different length");

        await _check.ChooseFolderCommand.ExecuteAsync(null);
        _wizard.NextCommand.Execute(null);
        await _phoneFile.ChooseFileCommand.ExecuteAsync(null);

        Assert.Equal(NoticeKind.Problem, _phoneFile.Notice?.Kind);
        Assert.False(_wizard.NextCommand.CanExecute(null));
    }

    [Fact]
    public async Task An_unsafe_repair_names_the_categories_and_writes_nothing()
    {
        UseScenario(DamageScenario.CrossesIntoNextCategory);

        await GoToRepairAsync();
        await _repair.RepairCommand.ExecuteAsync(null);

        Assert.Contains("PHOTO into VIDEO", _repair.Notice?.Text);
        Assert.Empty(Directory.GetFileSystemEntries(_output));
        Assert.False(_wizard.NextCommand.CanExecute(null));
    }

    [Fact]
    public async Task Choosing_another_backup_clears_the_later_steps()
    {
        UseScenario(DamageScenario.InsideOneList);
        await GoToRepairAsync();
        await _repair.RepairCommand.ExecuteAsync(null);

        await _check.ChooseFolderCommand.ExecuteAsync(null);

        Assert.Null(_phoneFile.BackupPath);
        Assert.False(_repair.IsDone);
        Assert.Empty(_repair.Incomplete);
    }

    [Fact]
    public async Task Closing_a_dialog_without_a_choice_keeps_the_result()
    {
        UseScenario(DamageScenario.InsideOneList);
        await _check.ChooseFolderCommand.ExecuteAsync(null);
        _dialogs.Folder = null;

        await _check.ChooseFolderCommand.ExecuteAsync(null);

        Assert.True(_check.IsDone);
        Assert.Equal(_folder, _check.Folder);
    }

    [Fact]
    public async Task A_bug_report_gives_a_verdict_without_finishing_the_check()
    {
        File.WriteAllText(_dialogs.File!, SyntheticLog.UnreadableIndex);

        await _check.ChooseLogCommand.ExecuteAsync(null);

        Assert.Equal(NoticeKind.Good, _check.LogNotice?.Kind);
        Assert.False(_check.IsDone);
    }

    private async Task GoToRepairAsync()
    {
        await _check.ChooseFolderCommand.ExecuteAsync(null);
        _wizard.NextCommand.Execute(null);
        await _phoneFile.ChooseFileCommand.ExecuteAsync(null);
        _wizard.NextCommand.Execute(null);
        Assert.Same(_repair, _wizard.Current);
    }

    private async Task<RestoreViewModel> GoToRestoreAsync()
    {
        await GoToRepairAsync();
        await _repair.RepairCommand.ExecuteAsync(null);
        _wizard.NextCommand.Execute(null);
        return (RestoreViewModel)_wizard.Current;
    }

    private void UseScenario(DamageScenario scenario)
    {
        var index = DamageScenarios.Create(scenario);
        File.WriteAllBytes(Path.Combine(_folder, "SmartSwitchBackup.enc"), index.Encrypted);
        File.WriteAllBytes(_dialogs.File!, index.Backup);
    }
}

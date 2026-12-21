using SmartSwitchRepair.Core.Planning;
using SmartSwitchRepair.Core.Repair;
using SmartSwitchRepair.TestData;
using Xunit;

namespace SmartSwitchRepair.Core.Tests.Repair;

/// <summary>Tests that files are saved safely.</summary>
public sealed class FileRepairerTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("ssrepair-test-").FullName;
    private readonly SyntheticIndex _index = DamageScenarios.Create(DamageScenario.InsideOneList);
    private readonly string _encryptedPath;
    private readonly string _backupPath;
    private readonly string _outputFolder;
    private readonly string _outputPath;

    public FileRepairerTests()
    {
        var backupFolder = Directory.CreateDirectory(Path.Combine(_root, "original")).FullName;
        _encryptedPath = Path.Combine(backupFolder, "SmartSwitchBackup.enc");
        _backupPath = Path.Combine(_root, "SmartSwitchBackup.backup");
        _outputFolder = Path.Combine(_root, "repaired");
        _outputPath = Path.Combine(_outputFolder, "SmartSwitchBackup.enc");
        File.WriteAllBytes(_encryptedPath, _index.Encrypted);
        File.WriteAllBytes(_backupPath, _index.Backup);
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public async Task A_repair_writes_three_files_and_leaves_the_inputs_unchanged()
    {
        var result = await RepairAsync(_outputPath);

        Assert.Equal(FileRepairStatus.Written, result.Status);
        Assert.Equal(
            ["SmartSwitchBackup.enc", "SmartSwitchBackup.enc.expected.json", "SmartSwitchBackup.enc.report.txt"],
            Directory.GetFiles(_outputFolder).Select(Path.GetFileName).Order());
        RepairedIndexAssert.IsCorrect(_index, File.ReadAllBytes(_outputPath), 1);
        Assert.Equal(
            SyntheticIndex.Decrypt(File.ReadAllBytes(_outputPath)),
            File.ReadAllBytes(_outputPath + ".expected.json"));
        AssertInputsUnchanged();
    }

    [Fact]
    public async Task The_report_has_no_paths_names_or_index_values()
    {
        await RepairAsync(_outputPath);

        var report = File.ReadAllText(_outputPath + ".report.txt");

        Assert.Contains("category PHOTO:", report);
        Assert.All(
            [_root, "/", "\\", "DCIM", "file_", "Anna", "TEST-", ".jpg", Environment.UserName],
            text => Assert.DoesNotContain(text, report));
    }

    [Theory]
    [InlineData("")]
    [InlineData(".expected.json")]
    [InlineData(".report.txt")]
    public async Task An_existing_output_is_never_overwritten(string suffix)
    {
        Directory.CreateDirectory(_outputFolder);
        File.WriteAllText(_outputPath + suffix, "keep me");

        var result = await RepairAsync(_outputPath);

        Assert.Equal(FileRepairStatus.OutputExists, result.Status);
        Assert.Equal("keep me", File.ReadAllText(Assert.Single(Directory.GetFiles(_outputFolder))));
    }

    [Theory]
    [InlineData("SmartSwitchBackup.enc")]
    [InlineData("repaired.enc")]
    public async Task Writing_beside_the_original_is_refused(string name)
    {
        var folder = Path.GetDirectoryName(_encryptedPath)!;

        var result = await RepairAsync(Path.Combine(folder.ToUpperInvariant(), name));

        Assert.Equal(FileRepairStatus.OutputInBackupFolder, result.Status);
        Assert.Single(Directory.GetFiles(folder));
    }

    [Fact]
    public async Task Writing_into_another_backup_folder_is_refused()
    {
        Directory.CreateDirectory(_outputFolder);
        File.WriteAllText(Path.Combine(_outputFolder, "SmartSwitchBackupInf.bk"), "");

        var result = await RepairAsync(_outputPath);

        Assert.Equal(FileRepairStatus.OutputInBackupFolder, result.Status);
        Assert.Single(Directory.GetFiles(_outputFolder));
    }

    [Fact]
    public async Task Writing_below_a_backup_folder_is_refused()
    {
        var folder = Path.GetDirectoryName(_encryptedPath)!;
        File.WriteAllText(Path.Combine(folder, "SmartSwitchBackupInf.bk"), "");

        var result = await RepairAsync(Path.Combine(folder, "new", "deeper", "SmartSwitchBackup.enc"));

        Assert.Equal(FileRepairStatus.OutputInBackupFolder, result.Status);
        Assert.Empty(Directory.GetDirectories(folder));
    }

    [Theory]
    [InlineData(DamageScenario.None)]
    [InlineData(DamageScenario.CrossesIntoNextCategory)]
    [InlineData(DamageScenario.CoversStartOfList)]
    [InlineData(DamageScenario.ReachesEnd)]
    [InlineData(DamageScenario.CoversStartOfFile)]
    public async Task A_refused_repair_writes_nothing(DamageScenario scenario)
    {
        var index = DamageScenarios.Create(scenario);
        File.WriteAllBytes(_encryptedPath, index.Encrypted);
        File.WriteAllBytes(_backupPath, index.Backup);

        var result = await RepairAsync(_outputPath);

        Assert.Equal(FileRepairStatus.NotRepaired, result.Status);
        Assert.False(Directory.Exists(_outputFolder));
    }

    [Fact]
    public async Task A_wrong_plan_is_caught_and_writes_nothing()
    {
        var repairer = new IndexRepairer((_, _, _, _) => new CutPlan([new Cut(1600, 60_000, new byte[16])], null));

        var result = await RepairAsync(_outputPath, repairer);

        Assert.Equal(RepairStatus.CheckFailed, result.Repair?.Status);
        Assert.False(Directory.Exists(_outputFolder));
    }

    [Fact]
    public async Task An_input_that_changes_during_the_repair_writes_nothing()
    {
        var repairer = new IndexRepairer((encrypted, backup, structure, ranges) =>
        {
            File.AppendAllText(_backupPath, "changed");
            return CutPlanner.Plan(encrypted, backup, structure, ranges);
        });

        var result = await RepairAsync(_outputPath, repairer);

        Assert.Equal(FileRepairStatus.InputsChanged, result.Status);
        Assert.False(Directory.Exists(_outputFolder));
    }

    [Fact]
    public async Task Cancelling_during_the_repair_writes_nothing()
    {
        using var source = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        var repairer = new IndexRepairer((encrypted, backup, structure, ranges) =>
        {
            source.Cancel();
            return CutPlanner.Plan(encrypted, backup, structure, ranges);
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new FileRepairer(repairer).RepairAsync(_encryptedPath, _backupPath, _outputPath, source.Token));

        Assert.False(Directory.Exists(_outputFolder));
        AssertInputsUnchanged();
    }

    [Fact]
    public async Task A_failed_write_removes_everything_it_created()
    {
        var nameThatFailsAfterTheFirstFile = new string('a', 243);

        await Assert.ThrowsAnyAsync<IOException>(() =>
            RepairAsync(Path.Combine(_outputFolder, nameThatFailsAfterTheFirstFile)));

        Assert.False(Directory.Exists(_outputFolder));
        AssertInputsUnchanged();
    }

    private Task<FileRepairResult> RepairAsync(string outputPath, IndexRepairer? repairer = null) =>
        new FileRepairer(repairer ?? new IndexRepairer())
            .RepairAsync(_encryptedPath, _backupPath, outputPath, Cancellation);

    private void AssertInputsUnchanged()
    {
        Assert.Equal(_index.Encrypted, File.ReadAllBytes(_encryptedPath));
        Assert.Equal(_index.Backup, File.ReadAllBytes(_backupPath));
    }
}

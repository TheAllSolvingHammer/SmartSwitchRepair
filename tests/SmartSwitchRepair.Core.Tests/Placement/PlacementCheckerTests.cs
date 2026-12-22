using SmartSwitchRepair.Core.Placement;
using SmartSwitchRepair.Core.Repair;
using SmartSwitchRepair.TestData;
using Xunit;

namespace SmartSwitchRepair.Core.Tests.Placement;

/// <summary>Tests the check of the backup folder.</summary>
public sealed class PlacementCheckerTests : IDisposable
{
    private static readonly SyntheticIndex Damaged = DamageScenarios.Create(DamageScenario.InsideOneList);
    private static readonly RepairedIndex Repaired =
        new IndexRepairer().Repair(Damaged.Encrypted, Damaged.Backup, CancellationToken.None).Index!;

    private readonly string _root = Directory.CreateTempSubdirectory("ssrepair-place-").FullName;
    private readonly string _folder;
    private readonly string _index;

    public PlacementCheckerTests()
    {
        _folder = Directory.CreateDirectory(Path.Combine(_root, "SmartSwitchBackup2", "PHONE", "123")).FullName;
        _index = Path.Combine(_folder, "SmartSwitchBackup.enc");
        File.WriteAllBytes(_index, Repaired.Encrypted);
        File.WriteAllText(Path.Combine(_folder, "SmartSwitchBackupInf.bk"), "");
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void The_folder_on_the_drive_is_read_from_the_index() =>
        Assert.Equal(SyntheticJson.BackupLocation, PlacementTarget.From(Repaired).Location);

    [Fact]
    public void An_index_without_media_names_no_folder()
    {
        var plaintext = SyntheticJson.Create(new SyntheticCategory("PHOTO", 0));

        Assert.Null(PlacementTarget.From(new RepairedIndex([], plaintext)).Location);
    }

    [Fact]
    public async Task A_correct_folder_is_ready()
    {
        var result = await CheckAsync();

        Assert.True(result.IsReady);
        Assert.Equal(FolderPlacement.Correct, result.Folder);
    }

    [Fact]
    public async Task Upper_and_lower_case_do_not_matter() =>
        Assert.True((await CheckAsync(_folder.ToUpperInvariant() + Path.DirectorySeparatorChar)).IsReady);

    [Theory]
    [InlineData("SmartSwitchBackup2/PHONE/123", "SmartSwitchBackup/PHONE/123")]
    [InlineData("SmartSwitchBackup2/PHONE/123", "SmartSwitchBackup2/PHONE copy/123")]
    [InlineData("SmartSwitchBackup2/PHONE/123", "SmartSwitchBackup2/PHONE/123 (1)")]
    public async Task A_renamed_folder_is_found_and_the_expected_one_named(string expected, string actual)
    {
        var folder = Path.Combine(_root, "renamed", actual);
        Directory.CreateDirectory(folder);
        File.Copy(_index, Path.Combine(folder, "SmartSwitchBackup.enc"));

        var result = await CheckAsync(folder, LocationOf(Path.Combine(_root, "renamed", expected)));

        Assert.Equal(FolderPlacement.Renamed, result.Folder);
        Assert.Equal(Path.GetFullPath(Path.Combine(_root, "renamed", expected)), result.ExpectedFolder);
        Assert.False(result.IsReady);
    }

    [Fact]
    public async Task A_backup_inside_another_folder_is_found()
    {
        var result = await CheckAsync(_folder, "SmartSwitchBackup2/PHONE/123");

        Assert.Equal(FolderPlacement.TooDeep, result.Folder);
        Assert.False(result.IsReady);
    }

    [Theory]
    [InlineData("SmartSwitchBackup.enc.original")]
    [InlineData("smartswitchbackup.ENC_old")]
    public async Task A_second_index_file_is_found(string name)
    {
        File.WriteAllText(Path.Combine(_folder, name), "");

        var result = await CheckAsync();

        Assert.Equal([name], result.ExtraFiles);
        Assert.False(result.IsReady);
    }

    [Theory]
    [InlineData("unSmartSwitchBackup.enc.original")]
    [InlineData("SmartSwitchBackupInf.bk_backup")]
    public async Task Other_files_are_not_in_the_way(string name)
    {
        File.WriteAllText(Path.Combine(_folder, name), "");

        Assert.True((await CheckAsync()).IsReady);
    }

    [Fact]
    public async Task A_missing_index_is_found()
    {
        File.Delete(_index);

        Assert.Equal(IndexPlacement.Missing, (await CheckAsync()).Index);
    }

    [Fact]
    public async Task The_damaged_original_is_recognised()
    {
        File.WriteAllBytes(_index, Damaged.Encrypted);

        Assert.Equal(IndexPlacement.StillDamaged, (await CheckAsync()).Index);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1000)]
    [InlineData(1600)]
    public async Task An_incomplete_copy_is_recognised(int length)
    {
        File.WriteAllBytes(_index, Repaired.Encrypted[..length]);

        Assert.Equal(IndexPlacement.Different, (await CheckAsync()).Index);
    }

    [Fact]
    public async Task A_copy_with_one_wrong_byte_is_recognised()
    {
        var copy = Repaired.Encrypted.ToArray();
        copy[^1] ^= 1;
        File.WriteAllBytes(_index, copy);

        Assert.Equal(IndexPlacement.Different, (await CheckAsync()).Index);
    }

    [Fact]
    public async Task The_check_changes_nothing()
    {
        File.WriteAllText(_index + ".original", "old");
        var before = Describe();

        await CheckAsync();

        Assert.Equal(before, Describe());

        List<(string, long, DateTime)> Describe() =>
        [
            .. new DirectoryInfo(_root).EnumerateFiles("*", SearchOption.AllDirectories)
                .Select(file => (file.FullName, file.Length, file.LastWriteTimeUtc)),
        ];
    }

    private Task<PlacementResult> CheckAsync(string? folder = null, string? location = null)
    {
        var target = PlacementTarget.From(Repaired) with { Location = location ?? LocationOf(_folder) };
        return PlacementChecker.CheckAsync(folder ?? _folder, target, TestContext.Current.CancellationToken);
    }

    private static string LocationOf(string folder) =>
        Path.GetRelativePath(Path.GetPathRoot(folder)!, Path.GetFullPath(folder)).Replace('\\', '/');
}

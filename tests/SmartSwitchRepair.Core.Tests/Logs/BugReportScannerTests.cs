using System.IO.Compression;
using SmartSwitchRepair.Core.Logs;
using SmartSwitchRepair.TestData;
using Xunit;

namespace SmartSwitchRepair.Core.Tests.Logs;

/// <summary>Tests the bug report verdicts.</summary>
public sealed class BugReportScannerTests : IDisposable
{
    private readonly string _path = Path.GetTempFileName();

    public void Dispose() => File.Delete(_path);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task An_unreadable_index_is_recognised(bool zipped)
    {
        var result = await ScanAsync(SyntheticLog.UnreadableIndex, zipped);

        Assert.Equal(new LogScanResult(LogVerdict.UnreadableIndex, 1, 0), result);
    }

    [Fact]
    public async Task An_account_failure_is_recognised() =>
        Assert.Equal(new LogScanResult(LogVerdict.AccountProblem, 0, 1), await ScanAsync(SyntheticLog.AccountProblem));

    [Fact]
    public async Task An_unreadable_index_matters_more_than_an_account_failure()
    {
        var result = await ScanAsync(SyntheticLog.AccountProblem + SyntheticLog.UnreadableIndex);

        Assert.Equal(new LogScanResult(LogVerdict.UnreadableIndex, 1, 1), result);
    }

    [Fact]
    public async Task A_successful_restore_and_errors_from_other_apps_are_ignored() =>
        Assert.Equal(new LogScanResult(LogVerdict.NothingFound), await ScanAsync(SyntheticLog.Healthy));

    [Fact]
    public async Task An_archive_without_a_log_is_reported()
    {
        WriteArchive("other.txt", SyntheticLog.UnreadableIndex);

        Assert.Equal(LogVerdict.NoLogInside, (await ScanAsync()).Verdict);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(-30)]
    public async Task A_damaged_archive_is_reported(int length)
    {
        WriteArchive("dumpstate.txt", SyntheticLog.UnreadableIndex);
        var bytes = File.ReadAllBytes(_path);
        File.WriteAllBytes(_path, length > 0 ? bytes[..length] : bytes[..^-length]);

        Assert.Equal(LogVerdict.DamagedArchive, (await ScanAsync()).Verdict);
    }

    private Task<LogScanResult> ScanAsync(string log, bool zipped = false)
    {
        if (zipped)
        {
            WriteArchive("dumpstate.txt", log);
        }
        else
        {
            File.WriteAllText(_path, log);
        }

        return ScanAsync();
    }

    private Task<LogScanResult> ScanAsync() =>
        BugReportScanner.ScanFileAsync(_path, TestContext.Current.CancellationToken);

    private void WriteArchive(string name, string content)
    {
        using var file = File.Create(_path);
        using var archive = new ZipArchive(file, ZipArchiveMode.Create);
        using var writer = new StreamWriter(archive.CreateEntry(name).Open());
        writer.Write(content);
    }
}

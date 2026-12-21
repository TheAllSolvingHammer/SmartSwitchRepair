using SmartSwitchRepair.TestData;
using Xunit;

namespace SmartSwitchRepair.Cli.Tests;

/// <summary>Tests every command and exit code.</summary>
public sealed class CommandLineTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("ssrepair-cli-").FullName;
    private readonly StringWriter _output = new();
    private readonly StringWriter _errors = new();
    private readonly string _index;
    private readonly string _backup;
    private readonly string _log;
    private readonly string _newFolder;

    public CommandLineTests()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, "original")).FullName;
        _index = Path.Combine(folder, "SmartSwitchBackup.enc");
        _backup = Path.Combine(_root, "SmartSwitchBackup.backup");
        _log = Path.Combine(_root, "dumpstate.txt");
        _newFolder = Path.Combine(_root, "new");
        UseScenario(DamageScenario.InsideOneList);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Theory]
    [InlineData(DamageScenario.None, ExitCode.Ok)]
    [InlineData(DamageScenario.InsideOneList, ExitCode.ProblemFound)]
    [InlineData(DamageScenario.ReachesEnd, ExitCode.Refused)]
    [InlineData(DamageScenario.CoversStartOfFile, ExitCode.Refused)]
    public async Task Check_reports_the_condition(DamageScenario scenario, ExitCode expected)
    {
        UseScenario(scenario);

        Assert.Equal(expected, await RunAsync("", "check", _index));
    }

    [Theory]
    [InlineData("y")]
    [InlineData("YES")]
    public async Task Repair_writes_after_a_yes(string answer)
    {
        Assert.Equal(ExitCode.Ok, await RunAsync(answer, "repair", _index, _backup, _newFolder));
        Assert.Equal(3, Directory.GetFiles(_newFolder).Length);
        Assert.Contains("PHOTO:", _output.ToString());
    }

    [Theory]
    [InlineData("n")]
    [InlineData("")]
    [InlineData("maybe")]
    public async Task Repair_writes_nothing_without_a_yes(string answer)
    {
        Assert.Equal(ExitCode.Refused, await RunAsync(answer, "repair", _index, _backup, _newFolder));
        Assert.False(Directory.Exists(_newFolder));
        Assert.Contains(_newFolder, _output.ToString());
    }

    [Fact]
    public async Task Repair_can_skip_the_question()
    {
        Assert.Equal(ExitCode.Ok, await RunAsync("", "repair", _index, _backup, _newFolder, "--yes"));
        Assert.DoesNotContain("Continue?", _output.ToString());
    }

    [Fact]
    public async Task An_unsafe_repair_is_refused_with_the_categories()
    {
        UseScenario(DamageScenario.CrossesIntoNextCategory);

        Assert.Equal(ExitCode.Refused, await RunAsync("", "repair", _index, _backup, _newFolder, "--yes"));
        Assert.Contains("PHOTO into VIDEO", _output.ToString());
        Assert.False(Directory.Exists(_newFolder));
    }

    [Theory]
    [InlineData(SyntheticLog.Healthy, ExitCode.Ok)]
    [InlineData(SyntheticLog.UnreadableIndex, ExitCode.ProblemFound)]
    [InlineData(SyntheticLog.AccountProblem, ExitCode.ProblemFound)]
    [InlineData("PK damaged", ExitCode.Refused)]
    public async Task Scan_log_reports_the_verdict(string log, ExitCode expected)
    {
        File.WriteAllText(_log, log);

        Assert.Equal(expected, await RunAsync("", "scan-log", _log));
    }

    [Theory]
    [InlineData]
    [InlineData("check")]
    [InlineData("unknown", "file")]
    [InlineData("repair", "a", "b", "c", "--force")]
    public async Task Wrong_usage_shows_the_help(params string[] args)
    {
        Assert.Equal(ExitCode.BadUsage, await RunAsync("", args));
        Assert.Contains("ssrepair check", _errors.ToString());
    }

    [Theory]
    [InlineData("check")]
    [InlineData("scan-log")]
    public async Task A_missing_file_fails_with_a_message(string command)
    {
        Assert.Equal(ExitCode.Failed, await RunAsync("", command, Path.Combine(_root, "missing")));
        Assert.StartsWith("Failed:", _errors.ToString());
    }

    [Fact]
    public async Task Cancelling_fails_and_writes_nothing()
    {
        var command = new CommandLine(TextReader.Null, _output, _errors);

        var result = await command.RunAsync(
            ["repair", _index, _backup, _newFolder, "--yes"], new CancellationToken(canceled: true));

        Assert.Equal(ExitCode.Failed, result);
        Assert.False(Directory.Exists(_newFolder));
    }

    private Task<ExitCode> RunAsync(string answer, params string[] args) =>
        new CommandLine(new StringReader(answer), _output, _errors)
            .RunAsync(args, TestContext.Current.CancellationToken);

    private void UseScenario(DamageScenario scenario)
    {
        var index = DamageScenarios.Create(scenario);
        File.WriteAllBytes(_index, index.Encrypted);
        File.WriteAllBytes(_backup, index.Backup);
    }
}

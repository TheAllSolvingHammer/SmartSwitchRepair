using SmartSwitchRepair.Core.Explanations;
using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Logs;
using SmartSwitchRepair.Core.Repair;

namespace SmartSwitchRepair.Cli;

/// <summary>Runs one command.</summary>
public sealed class CommandLine(TextReader input, TextWriter output, TextWriter errors)
{
    private const string IndexName = "SmartSwitchBackup.enc";
    private const string SkipQuestion = "--yes";

    public async Task<ExitCode> RunAsync(string[] args, CancellationToken cancellation = default)
    {
        try
        {
            return args switch
            {
                ["check", var index] => Check(index),
                ["repair", var index, var backup, var folder] =>
                    await RepairAsync(index, backup, folder, ask: true, cancellation),
                ["repair", var index, var backup, var folder, SkipQuestion] =>
                    await RepairAsync(index, backup, folder, ask: false, cancellation),
                ["scan-log", var log] => await ScanLogAsync(log, cancellation),
                ["help" or "--help" or "-h"] => ShowHelp(),
                _ => RejectUsage(),
            };
        }
        catch (OperationCanceledException)
        {
            errors.WriteLine("Cancelled. Nothing was written.");
            return ExitCode.Failed;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            errors.WriteLine($"Failed: {error.Message}");
            return ExitCode.Failed;
        }
    }

    private ExitCode Check(string index)
    {
        var result = IndexInspector.InspectFile(index);

        output.WriteLine(Explanation.Describe(result.Condition));

        foreach (var range in result.ZeroRanges)
        {
            output.WriteLine($"  empty from 0x{range.Start:x} to 0x{range.End:x} ({range.Length} bytes)");
        }

        return result.Condition switch
        {
            IndexCondition.NoDamageFound => ExitCode.Ok,
            IndexCondition.Damaged => ExitCode.ProblemFound,
            _ => ExitCode.Refused,
        };
    }

    private async Task<ExitCode> RepairAsync(
        string index, string backup, string folder, bool ask, CancellationToken cancellation)
    {
        var files = new OutputFiles(Path.GetFullPath(Path.Combine(folder, IndexName)));

        output.WriteLine("This will write three new files:");
        output.WriteLine($"  {files.Index}");
        output.WriteLine($"  {files.ExpectedText}");
        output.WriteLine($"  {files.Report}");
        output.WriteLine("The original files will not be changed.");

        if (ask && !await ConfirmAsync(cancellation))
        {
            output.WriteLine("Nothing was written.");
            return ExitCode.Refused;
        }

        var result = await new FileRepairer(new IndexRepairer())
            .RepairAsync(index, backup, files.Index, cancellation);

        output.WriteLine(Explanation.Describe(result));

        if (result.Status != FileRepairStatus.Written)
        {
            output.WriteLine("Nothing was written.");
            return ExitCode.Refused;
        }

        foreach (var category in result.Repair!.IncompleteCategories)
        {
            output.WriteLine($"  {category.Category}: {category.Kept} of {category.Declared} files are still listed. "
                + "Copy the others from the drive by hand after the restore.");
        }

        output.WriteLine();
        output.WriteLine(Messages.NextSteps);
        return ExitCode.Ok;
    }

    private async Task<bool> ConfirmAsync(CancellationToken cancellation)
    {
        output.Write("Continue? [y/N] ");
        var answer = await input.ReadLineAsync(cancellation);
        return answer?.Trim().ToLowerInvariant() is "y" or "yes";
    }

    private async Task<ExitCode> ScanLogAsync(string log, CancellationToken cancellation)
    {
        var result = await BugReportScanner.ScanFileAsync(log, cancellation);

        output.WriteLine(Explanation.Describe(result));

        return result.Verdict switch
        {
            LogVerdict.NothingFound => ExitCode.Ok,
            LogVerdict.UnreadableIndex or LogVerdict.AccountProblem => ExitCode.ProblemFound,
            _ => ExitCode.Refused,
        };
    }

    private ExitCode ShowHelp()
    {
        output.WriteLine(Messages.Usage);
        return ExitCode.Ok;
    }

    private ExitCode RejectUsage()
    {
        errors.WriteLine(Messages.Usage);
        return ExitCode.BadUsage;
    }
}

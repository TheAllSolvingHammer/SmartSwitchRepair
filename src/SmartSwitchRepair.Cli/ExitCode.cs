namespace SmartSwitchRepair.Cli;

/// <summary>The program's exit codes.</summary>
public enum ExitCode
{
    Ok = 0,
    ProblemFound = 1,
    Refused = 2,
    BadUsage = 3,
    Failed = 4,
}

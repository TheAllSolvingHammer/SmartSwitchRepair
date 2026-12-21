namespace SmartSwitchRepair.Core.Logs;

/// <summary>The verdict and how often each problem was seen.</summary>
public sealed record LogScanResult(LogVerdict Verdict, int UnreadableIndexCount = 0, int AccountFailureCount = 0);

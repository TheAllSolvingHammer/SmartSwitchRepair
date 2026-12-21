namespace SmartSwitchRepair.Core.Planning;

/// <summary>Where to cut damage out; the joined block replaces the one at ResumeAt.</summary>
public sealed record Cut(int KeepUntil, int ResumeAt, byte[] JoinedBlock);

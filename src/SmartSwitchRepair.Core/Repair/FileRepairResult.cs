namespace SmartSwitchRepair.Core.Repair;

/// <summary>The outcome of repairing files on disk.</summary>
public sealed record FileRepairResult(FileRepairStatus Status, RepairResult? Repair = null);

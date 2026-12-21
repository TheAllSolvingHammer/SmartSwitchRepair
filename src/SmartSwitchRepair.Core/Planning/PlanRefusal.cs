namespace SmartSwitchRepair.Core.Planning;

/// <summary>A refused repair and the categories around the damage.</summary>
public sealed record PlanRefusal(RefusalReason Reason, string? CategoryBefore, string? CategoryAfter);

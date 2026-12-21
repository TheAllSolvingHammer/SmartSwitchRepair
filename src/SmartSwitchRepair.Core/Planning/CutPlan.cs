namespace SmartSwitchRepair.Core.Planning;

/// <summary>The cuts to make, or why none are safe.</summary>
public sealed record CutPlan(IReadOnlyList<Cut> Cuts, PlanRefusal? Refusal);

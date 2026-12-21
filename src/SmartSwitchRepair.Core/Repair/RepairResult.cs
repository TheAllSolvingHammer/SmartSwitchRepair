using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Planning;

namespace SmartSwitchRepair.Core.Repair;

/// <summary>The outcome of a repair; the index is set only when it succeeded.</summary>
public sealed record RepairResult(RepairStatus Status)
{
    public RepairedIndex? Index { get; init; }

    public PlanRefusal? Refusal { get; init; }

    public PairCondition? Pair { get; init; }

    public ValidationResult? Validation { get; init; }

    public IReadOnlyList<ByteRange> ZeroRanges { get; init; } = [];

    public IReadOnlyList<Cut> Cuts { get; init; } = [];

    public IReadOnlyList<CategoryCount> IncompleteCategories { get; init; } = [];
}

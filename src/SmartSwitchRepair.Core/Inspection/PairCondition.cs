namespace SmartSwitchRepair.Core.Inspection;

/// <summary>Says whether a .backup belongs to an index.</summary>
public enum PairCondition
{
    Matches,
    DifferentLength,
    DifferentContent,
    NothingToCompare,
}

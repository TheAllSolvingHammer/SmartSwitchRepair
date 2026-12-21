namespace SmartSwitchRepair.Core.Inspection;

/// <summary>The state of a backup index.</summary>
public enum IndexCondition
{
    NotAnIndex,
    NoDamageFound,
    Damaged,
    StartLost,
    EndLost,
}

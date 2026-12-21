namespace SmartSwitchRepair.Core.Repair;

/// <summary>How a repair ended.</summary>
public enum RepairStatus
{
    Repaired,
    NotAnIndex,
    NoDamageFound,
    StartLost,
    EndLost,
    WrongBackup,
    NotSafe,
    CheckFailed,
}

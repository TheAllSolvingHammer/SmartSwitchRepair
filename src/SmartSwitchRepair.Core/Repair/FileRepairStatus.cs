namespace SmartSwitchRepair.Core.Repair;

/// <summary>What happened to the output files.</summary>
public enum FileRepairStatus
{
    Written,
    NotRepaired,
    OutputExists,
    OutputInBackupFolder,
    InputsChanged,
}

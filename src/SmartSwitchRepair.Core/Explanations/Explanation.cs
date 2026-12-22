using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Logs;
using SmartSwitchRepair.Core.Placement;
using SmartSwitchRepair.Core.Planning;
using SmartSwitchRepair.Core.Repair;

namespace SmartSwitchRepair.Core.Explanations;

/// <summary>Turns results into plain sentences.</summary>
public static class Explanation
{
    public static string Describe(IndexPlacement index) => index switch
    {
        IndexPlacement.Repaired => "SmartSwitchBackup.enc is an exact copy of the repaired index.",
        IndexPlacement.Missing => "Copy the repaired SmartSwitchBackup.enc into this folder.",
        IndexPlacement.StillDamaged =>
            "Move the old SmartSwitchBackup.enc out of this folder, then copy the repaired one in.",
        _ => "SmartSwitchBackup.enc is not the repaired index, or the copy is incomplete. Copy the repaired one again.",
    };

    public static string DescribeExtraFiles(IReadOnlyList<string> files) => files.Count == 0
        ? "Smart Switch cannot pick the wrong index."
        : $"Smart Switch may read the wrong one. Move out of this folder: {string.Join(", ", files)}. "
            + "Renaming is not enough.";

    public static string Describe(FolderPlacement folder, string? expected) => folder switch
    {
        FolderPlacement.Correct => "The folder names match the ones in the index.",
        FolderPlacement.Renamed =>
            $"Photos and videos would not be restored. The index expects this folder: {expected}",
        FolderPlacement.TooDeep =>
            "The names are right, but the backup must be directly on the drive, not inside another folder. "
            + $"The index expects: {expected}",
        _ => "The index does not name a backup folder, so this cannot be checked.",
    };

    public static string Describe(PairCondition condition) => condition switch
    {
        PairCondition.Matches => "This .backup belongs to your backup.",
        PairCondition.NothingToCompare =>
            "The damage is too small to prove that this .backup belongs to your backup. A repair would not be safe.",
        _ => "The .backup does not belong to this .enc. Use the one left by a restore attempt with this backup.",
    };

    public static string Describe(IndexCondition condition) => condition switch
    {
        IndexCondition.NoDamageFound => "No empty ranges found. This tool cannot help with this file.",
        IndexCondition.Damaged => "This file has the damage this tool looks for. Next, try a repair.",
        IndexCondition.StartLost => "The start of the file is missing. It cannot be repaired.",
        IndexCondition.EndLost => "The end of the file is missing. It cannot be repaired.",
        _ => "This is not a Smart Switch index, or the file was cut short.",
    };

    public static string Describe(LogScanResult result) => result.Verdict switch
    {
        LogVerdict.UnreadableIndex =>
            $"Smart Switch could not read the backup index (times seen: {result.UnreadableIndexCount}). "
            + "Run the check on SmartSwitchBackup.enc to see if it can be repaired.",
        LogVerdict.AccountProblem =>
            $"Smart Switch could not get the key from the Samsung account (times seen: {result.AccountFailureCount}). "
            + "This is usually temporary. Try the restore again later.",
        LogVerdict.NoLogInside => "This archive has no dumpstate.txt. Take a full bug report and try again.",
        LogVerdict.DamagedArchive => "This archive is damaged. Copy it from the phone again.",
        _ => "The known failure is not in this bug report. Take one right after a failed restore.",
    };

    public static string Describe(FileRepairResult result) => result.Status switch
    {
        FileRepairStatus.Written => "The index was repaired and checked.",
        FileRepairStatus.OutputExists => "The new folder already has these files. Choose an empty folder.",
        FileRepairStatus.OutputInBackupFolder => "Choose a folder that is not a backup folder.",
        FileRepairStatus.InputsChanged => "A file changed during the repair. Close other programs and try again.",
        _ => Describe(result.Repair!),
    };

    private static string Describe(RepairResult result) => result.Status switch
    {
        RepairStatus.NoDamageFound => Describe(IndexCondition.NoDamageFound),
        RepairStatus.StartLost => Describe(IndexCondition.StartLost),
        RepairStatus.EndLost => Describe(IndexCondition.EndLost),
        RepairStatus.WrongBackup =>
            Describe(result.Pair ?? PairCondition.DifferentContent),
        RepairStatus.NotSafe => Describe(result.Refusal!),
        RepairStatus.CheckFailed => "The repaired index did not pass the final check, so it was not saved.",
        _ => Describe(IndexCondition.NotAnIndex),
    };

    private static string Describe(PlanRefusal refusal) => refusal.Reason switch
    {
        RefusalReason.DamageAcrossLists =>
            $"The damage goes from {refusal.CategoryBefore} into {refusal.CategoryAfter}. A repair would not be safe.",
        RefusalReason.DamageNotPlaced => "It is not clear which data was damaged. A repair would not be safe.",
        _ => "There are not enough intact entries around the damage for a safe repair.",
    };
}

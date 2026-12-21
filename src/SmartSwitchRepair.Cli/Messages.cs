using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Logs;
using SmartSwitchRepair.Core.Planning;
using SmartSwitchRepair.Core.Repair;

namespace SmartSwitchRepair.Cli;

/// <summary>Turns results into plain sentences.</summary>
internal static class Messages
{
    public const string Usage = """
        Repairs a Samsung Smart Switch backup that fails at "decrypting".

        ssrepair check <SmartSwitchBackup.enc>
            Looks for damage. Changes nothing.

        ssrepair repair <SmartSwitchBackup.enc> <SmartSwitchBackup.backup> <new folder> [--yes]
            Writes a repaired copy to the new folder. The originals are not changed.
            --yes skips the question.

        ssrepair scan-log <bug report .zip or dumpstate.txt>
            Looks for this failure in a phone bug report. Changes nothing.

        Exit codes: 0 done or nothing wrong, 1 problem found, 2 refused, 3 wrong usage, 4 failed
        """;

    public const string NextSteps = """
        Next steps:
          1. Keep a full, untouched copy of the backup on another drive.
          2. Move the original SmartSwitchBackup.enc out of the backup folder. Renaming it is not enough.
          3. Copy the repaired SmartSwitchBackup.enc into the backup folder. Do not rename that folder.
          4. On the phone, delete SmartSwitch/tmp and clear the data of the Smart Switch app.
          5. Eject the drive, then restore as usual.
        Keep the .expected.json file private: it contains account details and file names.
        """;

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
            "The .backup does not belong to this .enc. Use the one left by a restore attempt with this backup.",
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

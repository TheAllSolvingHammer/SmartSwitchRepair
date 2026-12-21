namespace SmartSwitchRepair.Cli;

/// <summary>The help and the next steps.</summary>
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
}

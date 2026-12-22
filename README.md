<img src="src/SmartSwitchRepair.App/Assets/logo.png" width="96" alt="SmartSwitchRepair logo">

# SmartSwitchRepair

Repairs a Samsung Smart Switch backup that fails at **"decrypting"** when you restore it from a USB drive or SD card.

> **Early version.** Tested on Windows 10 with one real backup.
>
> **What has been tested:** an early version repaired one real backup, and the restore on the phone worked. The current version repairs that backup almost identically, keeping two more photos, but its result has not been restored on a phone. Keep an untouched copy of your backup.

## The problem

A Smart Switch backup has an index file, `SmartSwitchBackup.enc`, that lists everything in the backup. If the drive is unplugged too early, parts of that file can be left empty. Smart Switch then crashes while reading it, even though your photos and other data are still there.

## Is this your error?

**On the phone:** restoring from external storage stops at "decrypting". Smart Switch freezes, shows "not responding" or closes by itself, every time. Reinstalling it, clearing its data, using another version or resetting the phone does not help.

**In a phone bug report:** Smart Switch (`com.sec.android.easyMover`) crashes with these lines. The column number is different for every backup.

```
[SSM]JsonUtil: readJSONObject : exception - android.util.MalformedJsonException: Use JsonReader.setLenient(true) to accept malformed JSON at line 1 column 1234567
[SSM]MainApp: FATAL EXCEPTION: setConditionThread : exception - java.lang.IllegalStateException: Expected END_ARRAY but was END_OBJECT
```

You do not need a bug report to find out: the tool's check only reads `SmartSwitchBackup.enc`.

**A different problem:** "There was a problem authenticating your Samsung account. Try again later" is about the account, not this damage. Try again later.

## What the tool does

1. **Check** whether your backup has this exact damage.
2. **Repair** the index by cutting out the empty parts, using the decrypted copy Smart Switch leaves on the phone.
3. **Guide** you through a normal Smart Switch restore, and check that the repaired file and the backup folder are in the right place.

It works offline, never asks for a password and never changes your original backup. It cannot fix other Smart Switch errors, and it refuses when a repair would not be safe.

## Download

For 64-bit Windows 10 and 11: get the zip from this repository's **Releases** page, unzip it and run `SmartSwitchRepair.exe`. Nothing else needs to be installed. `ssrepair.exe` in the same zip is the command line version.

The program is not signed, so Windows may warn about an unknown publisher. First check that your download is the original: this must show the same checksum as the Releases page.

```
Get-FileHash SmartSwitchRepair-0.1.0-win-x64.zip
```

If it does, choose **More info**, then **Run anyway**. Windows 11 may block unsigned programs completely when Smart App Control is on.

## Getting help

Open an [issue](https://github.com/TheAllSolvingHammer/SmartSwitchRepair/issues) with your phone model, the step that failed and the message you see. You can attach `SmartSwitchBackup.enc.report.txt` from the repair: it has only sizes, checksums and category counts.

**Issues are public. Never attach these, because they contain personal data:**

- the backup, or any `.enc`, `.backup` or `.expected.json` file
- a phone bug report or log

Remove names and folder paths from messages and screenshots first.

## Build it yourself

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download), then run:

```
dotnet test SmartSwitchRepair.slnx
dotnet run --project src/SmartSwitchRepair.App
```

## Command line

Run `ssrepair.exe` from the zip, or `dotnet run --project src/SmartSwitchRepair.Cli -- help` from the source.

```
ssrepair check SmartSwitchBackup.enc
ssrepair repair SmartSwitchBackup.enc SmartSwitchBackup.backup new-folder
ssrepair scan-log bugreport.zip
```

`SmartSwitchBackup.enc` is in the backup folder on your drive. `SmartSwitchBackup.backup` is on the phone, in `SmartSwitch/tmp`, after a failed restore. Copy it before you open Smart Switch again.

## Where things are

| Folder | Contents |
|---|---|
| `src/SmartSwitchRepair.Core` | Checking and repairing the index |
| `src/SmartSwitchRepair.Platform` | Phone and drive access |
| `src/SmartSwitchRepair.Cli` | Command line version |
| `src/SmartSwitchRepair.App` | The app's windows |
| `tests` | Automated tests |
| `packaging` | Builds the release zip |

## License

[MIT](LICENSE): free to use, change and share. The licences of the included software are in `THIRD-PARTY-NOTICES.txt` in the zip.

Not affiliated with or endorsed by Samsung.

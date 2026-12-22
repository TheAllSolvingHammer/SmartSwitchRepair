<img src="src/SmartSwitchRepair.App/Assets/logo.png" width="96" alt="SmartSwitchRepair logo">

# SmartSwitchRepair

Repairs a Samsung Smart Switch backup that fails at **"decrypting"** when you restore it from a USB drive or SD card.

> **Work in progress.** The app and the command line version work, but there is no download yet.
>
> **What has been tested:** an early version repaired one real backup, and the restore on the phone worked. The current version repairs that backup almost identically, keeping two more photos, but its result has not been restored on a phone. Keep an untouched copy of your backup.

## The problem

A Smart Switch backup has an index file, `SmartSwitchBackup.enc`, that lists everything in the backup. If the drive is unplugged too early, parts of that file can be left empty. Smart Switch then crashes while reading it, even though your photos and other data are still there.

## What the tool does

1. **Check** whether your backup has this exact damage.
2. **Repair** the index by cutting out the empty parts, using the decrypted copy Smart Switch leaves on the phone.
3. **Guide** you through a normal Smart Switch restore, and check that the repaired file and the backup folder are in the right place.

It works offline, never asks for a password and never changes your original backup. It cannot fix other Smart Switch errors, and it refuses when a repair would not be safe.

## Download

Releases will appear on this repository's **Releases** page as a zip for Windows. Unzip it and run `SmartSwitchRepair.exe`; nothing else needs to be installed.

## Build it yourself

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download), then run:

```
dotnet test SmartSwitchRepair.slnx
dotnet run --project src/SmartSwitchRepair.App
```

## Command line

Start it with `dotnet run --project src/SmartSwitchRepair.Cli -- help`.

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

[MIT](LICENSE): free to use, change and share.

Not affiliated with or endorsed by Samsung.

# SmartSwitchRepair

Repairs a Samsung Smart Switch backup that fails at **"decrypting"** when you restore it from a USB drive or SD card.

> **Work in progress.** The repair is not implemented yet, so there is nothing to download for now.

## The problem

A Smart Switch backup has an index file, `SmartSwitchBackup.enc`, that lists everything in the backup. If the drive is unplugged too early, parts of that file can be left empty. Smart Switch then crashes while reading it, even though your photos and other data are still there.

## What the tool will do

1. **Check** whether your backup has this exact damage.
2. **Repair** the index by cutting out the empty parts, using the decrypted copy Smart Switch leaves on the phone.
3. **Guide** you through a normal Smart Switch restore.

It works offline, never asks for a password and never changes your original backup. It cannot fix other Smart Switch errors. The method has worked on one real backup so far.

## Download

Releases will appear on this repository's **Releases** page as a zip for Windows. Unzip it and run `SmartSwitchRepair.exe`; nothing else needs to be installed.

## Build it yourself

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download), then run:

```
dotnet test SmartSwitchRepair.slnx
dotnet run --project src/SmartSwitchRepair.App
```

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

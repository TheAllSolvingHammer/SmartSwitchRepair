using CommunityToolkit.Mvvm.Input;
using SmartSwitchRepair.App.Services;

namespace SmartSwitchRepair.App.ViewModels;

/// <summary>Explains how to restore with the repaired index.</summary>
public sealed partial class RestoreViewModel(IFileDialogs dialogs, RepairViewModel repair)
    : StepViewModel(4, "Restore")
{
    public IReadOnlyList<string> Instructions { get; } =
    [
        "1. Keep a full, untouched copy of the backup on another drive.",
        "2. Move the original SmartSwitchBackup.enc out of the backup folder. Renaming it is not enough.",
        "3. Copy the repaired SmartSwitchBackup.enc into the backup folder. Do not rename that folder.",
        "4. On the phone, delete SmartSwitch/tmp and clear the data of the Smart Switch app.",
        "5. Eject the drive, then restore as usual.",
    ];

    [RelayCommand]
    private Task OpenFolderAsync() => RunAsync(_ => dialogs.OpenFolderAsync(repair.OutputFolder));
}

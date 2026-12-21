using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace SmartSwitchRepair.App.Services;

/// <summary>Shows the system's file dialogs over a window.</summary>
public sealed class WindowFileDialogs(TopLevel window) : IFileDialogs
{
    public async Task<string?> PickFolderAsync(string title)
    {
        var folders = await window.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title });
        return folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
    }

    public async Task<string?> PickFileAsync(string title, string typeName, params string[] patterns)
    {
        var files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            FileTypeFilter = [new FilePickerFileType(typeName) { Patterns = patterns }, FilePickerFileTypes.All],
        });

        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }

    public Task OpenFolderAsync(string folder) =>
        window.Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(folder));
}

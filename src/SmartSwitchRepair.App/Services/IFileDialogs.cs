namespace SmartSwitchRepair.App.Services;

/// <summary>Asks the user for files and folders.</summary>
public interface IFileDialogs
{
    Task<string?> PickFolderAsync(string title);

    Task<string?> PickFileAsync(string title, string typeName, params string[] patterns);

    Task OpenFolderAsync(string folder);
}

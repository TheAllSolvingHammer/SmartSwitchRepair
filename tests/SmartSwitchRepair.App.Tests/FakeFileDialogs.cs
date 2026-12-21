using SmartSwitchRepair.App.Services;

namespace SmartSwitchRepair.App.Tests;

/// <summary>Answers file dialogs with fixed paths.</summary>
internal sealed class FakeFileDialogs : IFileDialogs
{
    public string? Folder { get; set; }

    public string? File { get; set; }

    public string? Opened { get; private set; }

    public Task<string?> PickFolderAsync(string title) => Task.FromResult(Folder);

    public Task<string?> PickFileAsync(string title, string typeName, params string[] patterns) =>
        Task.FromResult(File);

    public Task OpenFolderAsync(string folder)
    {
        Opened = folder;
        return Task.CompletedTask;
    }
}

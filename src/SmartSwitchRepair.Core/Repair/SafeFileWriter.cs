namespace SmartSwitchRepair.Core.Repair;

/// <summary>Writes a set of new files completely or not at all.</summary>
internal sealed class SafeFileWriter(string folder)
{
    private readonly List<(string Temporary, string Final)> _files = [];
    private readonly List<string> _created = [];
    private readonly bool _folderIsNew = !Directory.Exists(folder);

    public async Task WriteAsync(string path, byte[] content, CancellationToken cancellation)
    {
        Directory.CreateDirectory(folder);

        var temporary = Path.Combine(folder, $"{Guid.NewGuid():N}.tmp");
        _created.Add(temporary);

        await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
        {
            await stream.WriteAsync(content, cancellation);
            stream.Flush(flushToDisk: true);
        }

        var written = await File.ReadAllBytesAsync(temporary, cancellation);

        if (!written.AsSpan().SequenceEqual(content))
        {
            throw new IOException("A written file could not be read back correctly.");
        }

        _files.Add((temporary, path));
    }

    public void Publish()
    {
        foreach (var (temporary, final) in _files)
        {
            File.Move(temporary, final, overwrite: false);
            _created.Add(final);
        }

        _created.Clear();
    }

    public void Discard()
    {
        foreach (var path in _created)
        {
            File.Delete(path);
        }

        if (_folderIsNew && Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
        {
            Directory.Delete(folder);
        }
    }
}

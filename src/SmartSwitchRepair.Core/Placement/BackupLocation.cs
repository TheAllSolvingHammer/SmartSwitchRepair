using System.Text;
using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Structure;

namespace SmartSwitchRepair.Core.Placement;

/// <summary>Finds the backup folder named in an index, without the drive.</summary>
internal static class BackupLocation
{
    private const string PathField = "BackupFilePath";

    private static readonly string[] DriveFolders = ["/mnt/media_rw/", "/storage/"];

    public static string? Find(byte[] plaintext)
    {
        var folders = new Dictionary<string, int>();

        foreach (var list in IndexStructureReader.Read(plaintext, []).Segments.SelectMany(segment => segment.Lists))
        {
            foreach (var field in list.Entries.SelectMany(entry => entry.Fields))
            {
                if (field is { Name: PathField, IsPlainText: true }
                    && GetFolder(Read(plaintext, field.Value), list.Category) is { } folder)
                {
                    folders[folder] = folders.GetValueOrDefault(folder) + 1;
                }
            }
        }

        return folders.Count == 0 ? null : folders.MaxBy(folder => folder.Value).Key;
    }

    private static string Read(byte[] text, ByteRange range) => Encoding.UTF8.GetString(text, range.Start, range.Length);

    private static string? GetFolder(string path, string? category)
    {
        var drives = DriveFolders.FirstOrDefault(folder => path.StartsWith(folder, StringComparison.Ordinal));

        if (drives is null || category is null)
        {
            return null;
        }

        var names = path[drives.Length..].Split('/');
        var end = Array.IndexOf(names, category, startIndex: 1);

        return end > 1 ? string.Join('/', names[1..end]) : null;
    }
}

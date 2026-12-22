using System.Security.Cryptography;
using System.Text;
using SmartSwitchRepair.Core.Inspection;

namespace SmartSwitchRepair.Core.Placement;

/// <summary>Checks a backup folder before the restore; it only reads.</summary>
public static class PlacementChecker
{
    private const string IndexName = "SmartSwitchBackup.enc";

    public static async Task<PlacementResult> CheckAsync(
        string folder, PlacementTarget target, CancellationToken cancellation = default)
    {
        var fullFolder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        var extraFiles = FindExtraFiles(fullFolder);
        var index = await CheckIndexAsync(Path.Combine(fullFolder, IndexName), target.Hash, cancellation);

        if (target.Location is not { } location)
        {
            return new PlacementResult(index, extraFiles, FolderPlacement.Unknown, null);
        }

        var drive = Path.GetPathRoot(fullFolder)!;
        var expected = Path.Combine(drive, location.Replace('/', Path.DirectorySeparatorChar));

        return new PlacementResult(index, extraFiles, Compare(fullFolder, expected, drive), expected);
    }

    private static List<string> FindExtraFiles(string folder) =>
    [
        .. Directory.EnumerateFiles(folder)
            .Select(path => Path.GetFileName(path))
            .Where(name => name.StartsWith(IndexName, StringComparison.OrdinalIgnoreCase)
                && !name.Equals(IndexName, StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.OrdinalIgnoreCase),
    ];

    private static async Task<IndexPlacement> CheckIndexAsync(
        string path, string expectedHash, CancellationToken cancellation)
    {
        if (!File.Exists(path))
        {
            return IndexPlacement.Missing;
        }

        await using (var stream = File.OpenRead(path))
        {
            if (Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, cancellation)) == expectedHash)
            {
                return IndexPlacement.Repaired;
            }
        }

        return IndexInspector.InspectFile(path).Condition
            is IndexCondition.Damaged or IndexCondition.StartLost or IndexCondition.EndLost
            ? IndexPlacement.StillDamaged
            : IndexPlacement.Different;
    }

    private static FolderPlacement Compare(string folder, string expected, string drive)
    {
        var actualName = Normalize(folder);
        var expectedName = Normalize(expected);

        if (actualName == expectedName)
        {
            return FolderPlacement.Correct;
        }

        var belowDrive = Path.DirectorySeparatorChar + expectedName[drive.Length..];

        return actualName.EndsWith(belowDrive, StringComparison.Ordinal)
            ? FolderPlacement.TooDeep
            : FolderPlacement.Renamed;
    }

    private static string Normalize(string path) => path.Normalize(NormalizationForm.FormC).ToUpperInvariant();
}

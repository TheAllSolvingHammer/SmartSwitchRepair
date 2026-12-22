namespace SmartSwitchRepair.Core.Placement;

/// <summary>What a check of the backup folder found.</summary>
public sealed record PlacementResult(
    IndexPlacement Index,
    IReadOnlyList<string> ExtraFiles,
    FolderPlacement Folder,
    string? ExpectedFolder)
{
    public bool IsReady =>
        Index == IndexPlacement.Repaired
        && ExtraFiles.Count == 0
        && Folder is FolderPlacement.Correct or FolderPlacement.Unknown;
}

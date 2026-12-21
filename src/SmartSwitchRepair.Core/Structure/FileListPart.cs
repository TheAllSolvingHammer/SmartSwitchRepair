namespace SmartSwitchRepair.Core.Structure;

/// <summary>The readable part of a category's file list.</summary>
public sealed record FileListPart(
    string? Category,
    int? DeclaredCount,
    bool HasStart,
    bool HasEnd,
    IReadOnlyList<EntryPart> Entries);

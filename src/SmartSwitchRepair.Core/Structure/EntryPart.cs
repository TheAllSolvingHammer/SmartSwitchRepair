using SmartSwitchRepair.Core.Inspection;

namespace SmartSwitchRepair.Core.Structure;

/// <summary>The readable part of a file entry.</summary>
public sealed record EntryPart(ByteRange Range, bool HasStart, bool HasEnd, IReadOnlyList<EntryField> Fields)
{
    public bool IsWhole => HasStart && HasEnd;
}

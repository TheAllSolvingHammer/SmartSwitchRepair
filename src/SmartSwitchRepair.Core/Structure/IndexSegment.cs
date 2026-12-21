using SmartSwitchRepair.Core.Inspection;

namespace SmartSwitchRepair.Core.Structure;

/// <summary>An undamaged stretch of the index; its lists are empty when it cannot be placed.</summary>
public sealed record IndexSegment(ByteRange Range, IReadOnlyList<FileListPart> Lists);

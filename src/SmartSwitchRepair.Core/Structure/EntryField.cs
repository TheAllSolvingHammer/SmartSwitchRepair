using SmartSwitchRepair.Core.Inspection;

namespace SmartSwitchRepair.Core.Structure;

/// <summary>One field of a file entry and where it is.</summary>
public sealed record EntryField(string Name, ByteRange Whole, ByteRange Value, bool IsPlainText);

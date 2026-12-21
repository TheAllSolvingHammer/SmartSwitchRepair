namespace SmartSwitchRepair.Core.Inspection;

/// <summary>The result of checking a backup index.</summary>
public sealed record IndexInspection(
    IndexCondition Condition,
    long FileLength,
    IReadOnlyList<ByteRange> ZeroRanges,
    IReadOnlyList<ByteRange> DamagedPlaintextRanges);

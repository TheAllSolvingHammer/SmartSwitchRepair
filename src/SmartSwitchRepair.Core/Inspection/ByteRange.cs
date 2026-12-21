namespace SmartSwitchRepair.Core.Inspection;

/// <summary>A range of bytes; the end is not included.</summary>
public readonly record struct ByteRange(int Start, int End)
{
    public int Length => End - Start;
}

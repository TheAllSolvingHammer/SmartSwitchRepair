namespace SmartSwitchRepair.Core.Inspection;

/// <summary>Finds zero-filled damage in an encrypted backup index.</summary>
public static class IndexInspector
{
    public const int BlockSize = 16;
    public const long DefaultMaxFileLength = 1L << 30;

    private const int IvLength = BlockSize;
    private const int MinFileLength = IvLength + BlockSize;

    public static IndexInspection InspectFile(string path, long maxFileLength = DefaultMaxFileLength)
    {
        var length = new FileInfo(path).Length;

        return HasIndexLength(length) && length <= maxFileLength
            ? Inspect(File.ReadAllBytes(path))
            : NotAnIndex(length);
    }

    public static bool IsTooLarge(string path) => new FileInfo(path).Length > DefaultMaxFileLength;

    public static IndexInspection Inspect(ReadOnlySpan<byte> encrypted)
    {
        if (!HasIndexLength(encrypted.Length))
        {
            return NotAnIndex(encrypted.Length);
        }

        var zeroRanges = FindZeroRanges(encrypted);

        return new IndexInspection(
            Classify(zeroRanges, encrypted.Length),
            encrypted.Length,
            zeroRanges,
            ToDamagedPlaintext(zeroRanges, encrypted.Length - IvLength));
    }

    private static bool HasIndexLength(long length) =>
        length >= MinFileLength && length % BlockSize == 0;

    private static IndexInspection NotAnIndex(long length) =>
        new(IndexCondition.NotAnIndex, length, [], []);

    private static List<ByteRange> FindZeroRanges(ReadOnlySpan<byte> encrypted)
    {
        var ranges = new List<ByteRange>();
        var offset = IvLength;

        while (offset < encrypted.Length)
        {
            var start = offset;

            while (offset < encrypted.Length && IsZeroBlock(encrypted.Slice(offset, BlockSize)))
            {
                offset += BlockSize;
            }

            if (offset > start)
            {
                ranges.Add(new ByteRange(start, offset));
            }

            offset += BlockSize;
        }

        return ranges;
    }

    private static bool IsZeroBlock(ReadOnlySpan<byte> block) => !block.ContainsAnyExcept((byte)0);

    private static IndexCondition Classify(List<ByteRange> zeroRanges, int fileLength)
    {
        if (zeroRanges.Count == 0)
        {
            return IndexCondition.NoDamageFound;
        }

        if (zeroRanges[^1].End == fileLength)
        {
            return IndexCondition.EndLost;
        }

        return zeroRanges[0].Start == IvLength ? IndexCondition.StartLost : IndexCondition.Damaged;
    }

    private static List<ByteRange> ToDamagedPlaintext(List<ByteRange> zeroRanges, int plaintextLength)
    {
        var damaged = new List<ByteRange>();

        foreach (var zero in zeroRanges)
        {
            var range = new ByteRange(zero.Start - IvLength, Math.Min(zero.End, plaintextLength));

            if (damaged.Count > 0 && range.Start <= damaged[^1].End)
            {
                damaged[^1] = damaged[^1] with { End = range.End };
            }
            else
            {
                damaged.Add(range);
            }
        }

        return damaged;
    }
}

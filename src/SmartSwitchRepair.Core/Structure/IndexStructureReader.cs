using SmartSwitchRepair.Core.Inspection;

namespace SmartSwitchRepair.Core.Structure;

/// <summary>Maps the readable parts of a damaged index.</summary>
public static class IndexStructureReader
{
    private static ReadOnlySpan<byte> EntryPrefix => "{\"IsApp\":[{\"ListFileInfo\":[{"u8;

    public static IndexStructure Read(ReadOnlySpan<byte> plaintext, IReadOnlyList<ByteRange> damagedRanges)
    {
        var segments = new List<IndexSegment>();
        var start = 0;

        foreach (var damage in damagedRanges)
        {
            segments.Add(ReadSegment(plaintext, new ByteRange(start, damage.Start)));
            start = Math.Min(damage.End, plaintext.Length);
        }

        segments.Add(ReadSegment(plaintext, new ByteRange(start, plaintext.Length)));

        return new IndexStructure(segments);
    }

    private static IndexSegment ReadSegment(ReadOnlySpan<byte> plaintext, ByteRange range)
    {
        var text = plaintext[range.Start..range.End];
        var isLast = range.End == plaintext.Length;

        var lists = range.Start == 0
            ? SegmentParser.Parse(text, 0, isLast, resumesInsideEntry: false)
            : FindFirstEntry(text, range.Start, isLast);

        return new IndexSegment(range, lists ?? []);
    }

    private static List<FileListPart>? FindFirstEntry(ReadOnlySpan<byte> text, int textStart, bool isLast)
    {
        var buffer = new byte[EntryPrefix.Length + text.Length];
        EntryPrefix.CopyTo(buffer);
        text.CopyTo(buffer.AsSpan(EntryPrefix.Length));

        for (var position = 0; position < text.Length; position++)
        {
            if (!StartsWithFieldName(text[position..]))
            {
                continue;
            }

            EntryPrefix.CopyTo(buffer.AsSpan(position));

            var lists = SegmentParser.Parse(
                buffer.AsSpan(position),
                textStart + position - EntryPrefix.Length,
                isLast,
                resumesInsideEntry: true);

            if (lists is not null)
            {
                return lists;
            }
        }

        return null;
    }

    private static bool StartsWithFieldName(ReadOnlySpan<byte> text)
    {
        if (text[0] != (byte)'"')
        {
            return false;
        }

        var end = text[1..].IndexOf((byte)'"');

        return end > 0 && end + 2 < text.Length && text[end + 2] == (byte)':';
    }
}

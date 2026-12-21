using System.Buffers;
using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Structure;

namespace SmartSwitchRepair.Core.Planning;

/// <summary>Finds the nearest safe cut around one damaged range.</summary>
internal static class CutFinder
{
    private const int BlockSize = IndexInspector.BlockSize;
    private const int MaxDistance = 64;
    private const string JoinField = "BackupFilePath";

    private static readonly SearchValues<byte> UnsafeBytes = SearchValues.Create(
        [.. Enumerable.Range(0, 0x20).Select(value => (byte)value), (byte)'"', (byte)'\\', 0x7F]);

    public static FoundCut? Find(
        ReadOnlySpan<byte> encrypted,
        ReadOnlySpan<byte> backup,
        FileListPart before,
        FileListPart after,
        ByteRange damage,
        int earliestEntryStart)
    {
        var requiredFields = FindRequiredFields(before, after);
        var leftEntries = before.Entries
            .Where(entry => entry.HasStart && entry.Range.Start >= earliestEntryStart)
            .Reverse()
            .Take(MaxDistance)
            .ToList();
        var rightEntries = after.Entries.Where(entry => entry.HasEnd).Take(MaxDistance).ToList();

        for (var distance = 0; distance < leftEntries.Count + rightEntries.Count - 1; distance++)
        {
            for (var left = Math.Max(0, distance - rightEntries.Count + 1);
                left <= distance && left < leftEntries.Count;
                left++)
            {
                var right = distance - left;
                var cut = Join(encrypted, backup, leftEntries[left], rightEntries[right], damage, requiredFields);

                if (cut is not null)
                {
                    var lost = leftEntries.Take(left + 1).Count(entry => entry.IsWhole)
                        + rightEntries.Take(right + 1).Count(entry => entry.IsWhole);

                    return new FoundCut(cut, lost, rightEntries[right].Range.End);
                }
            }
        }

        return null;
    }

    private static HashSet<string> FindRequiredFields(FileListPart before, FileListPart after)
    {
        HashSet<string>? required = null;

        foreach (var entry in before.Entries.Concat(after.Entries).Where(entry => entry.IsWhole))
        {
            var names = entry.Fields.Select(field => field.Name);

            if (required is null)
            {
                required = [.. names];
            }
            else
            {
                required.IntersectWith(names);
            }
        }

        return required ?? [];
    }

    private static Cut? Join(
        ReadOnlySpan<byte> encrypted,
        ReadOnlySpan<byte> backup,
        EntryPart left,
        EntryPart right,
        ByteRange damage,
        HashSet<string> requiredFields)
    {
        var leftField = FindJoinField(left);
        var rightField = FindJoinField(right);

        if (leftField < 0 || rightField < 0 || !FieldsFit(left, leftField, right, rightField, requiredFields))
        {
            return null;
        }

        var leftValue = left.Fields[leftField].Value;
        var rightValue = right.Fields[rightField].Value;
        var firstResume = Math.Max(damage.End, RoundUp(rightValue.Start) - BlockSize);
        var joined = new byte[BlockSize];

        for (var keepUntil = RoundDown(leftValue.End); keepUntil >= leftValue.Start; keepUntil -= BlockSize)
        {
            for (var resumeAt = firstResume; resumeAt + BlockSize <= rightValue.End; resumeAt += BlockSize)
            {
                for (var i = 0; i < BlockSize; i++)
                {
                    joined[i] = (byte)(backup[resumeAt + i] ^ encrypted[resumeAt + i] ^ encrypted[keepUntil + i]);
                }

                if (!joined.AsSpan().ContainsAny(UnsafeBytes))
                {
                    return new Cut(keepUntil, resumeAt, joined);
                }
            }
        }

        return null;
    }

    private static int FindJoinField(EntryPart entry)
    {
        for (var i = 0; i < entry.Fields.Count; i++)
        {
            if (entry.Fields[i].Name == JoinField && entry.Fields[i].IsPlainText)
            {
                return i;
            }
        }

        return -1;
    }

    private static bool FieldsFit(
        EntryPart left, int leftField, EntryPart right, int rightField, HashSet<string> requiredFields)
    {
        var names = new HashSet<string>();
        var joinedFields = left.Fields.Take(leftField + 1).Concat(right.Fields.Skip(rightField + 1));

        return joinedFields.All(field => names.Add(field.Name)) && requiredFields.IsSubsetOf(names);
    }

    private static int RoundDown(int offset) => offset / BlockSize * BlockSize;

    private static int RoundUp(int offset) => RoundDown(offset + BlockSize - 1);
}

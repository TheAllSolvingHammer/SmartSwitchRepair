using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Structure;

namespace SmartSwitchRepair.Core.Repair;

/// <summary>Checks a repaired index without using the cut plan.</summary>
internal static class RepairValidator
{
    private const string JoinField = "BackupFilePath";

    public static ValidationResult Validate(
        byte[] encrypted, byte[] backup, IndexStructure damaged, RepairedIndex repaired)
    {
        if (!DecryptionCheck.DecryptsTo(encrypted, backup, repaired))
        {
            return ValidationResult.WrongDecryption;
        }

        var before = CategoryList.FromStructure(damaged);
        var after = CategoryList.FromStructure(IndexStructureReader.Read(repaired.Plaintext, []));

        if (after.Count == 0)
        {
            return ValidationResult.InvalidJson;
        }

        if (!before.Select(Identify).SequenceEqual(after.Select(Identify)))
        {
            return ValidationResult.CategoriesChanged;
        }

        if (!EntriesMatch(backup, before, repaired.Plaintext, after, damaged.Segments.Count - 1))
        {
            return ValidationResult.EntriesChanged;
        }

        return OtherTextMatches(backup, before, repaired.Plaintext, after)
            ? ValidationResult.Valid
            : ValidationResult.OtherTextChanged;
    }

    private static (string? Category, int? DeclaredCount) Identify(CategoryList list) =>
        (list.Category, list.DeclaredCount);

    private static bool EntriesMatch(
        byte[] oldText, List<CategoryList> before, byte[] newText, List<CategoryList> after, int allowedJoins)
    {
        foreach (var (oldList, newList) in before.Zip(after))
        {
            var next = 0;
            var joins = 0;

            foreach (var entry in newList.Entries)
            {
                var found = FindEntry(oldText, oldList.Entries, next, Slice(newText, entry.Range));

                if (found >= 0)
                {
                    next = found + 1;
                }
                else if (IsSafeJoin(oldText, oldList, newText, entry))
                {
                    joins++;
                }
                else
                {
                    return false;
                }
            }

            allowedJoins -= joins;

            var changed = joins > 0 || newList.Entries.Count != oldList.Entries.Count;

            if (allowedJoins < 0 || (changed && !oldList.IsDamaged))
            {
                return false;
            }
        }

        return true;
    }

    private static int FindEntry(byte[] oldText, List<EntryPart> entries, int first, ReadOnlySpan<byte> wanted)
    {
        for (var i = first; i < entries.Count; i++)
        {
            if (entries[i].IsWhole && Slice(oldText, entries[i].Range).SequenceEqual(wanted))
            {
                return i;
            }
        }

        return -1;
    }

    private static bool IsSafeJoin(byte[] oldText, CategoryList oldList, byte[] newText, EntryPart entry)
    {
        var names = new HashSet<string>();

        return entry.Fields.All(field =>
                names.Add(field.Name)
                && (field.Name == JoinField || IsOriginalField(oldText, oldList, newText, field)))
            && FindRequiredFields(oldList).IsSubsetOf(names);
    }

    private static HashSet<string> FindRequiredFields(CategoryList list)
    {
        var wholeEntries = list.Entries.Where(entry => entry.IsWhole).ToList();
        HashSet<string> required = [.. wholeEntries.SelectMany(entry => entry.Fields).Select(field => field.Name)];

        foreach (var entry in wholeEntries)
        {
            required.IntersectWith(entry.Fields.Select(field => field.Name));
        }

        return required;
    }

    private static bool IsOriginalField(byte[] oldText, CategoryList oldList, byte[] newText, EntryField wanted) =>
        oldList.Entries
            .SelectMany(entry => entry.Fields)
            .Any(field => field.Name == wanted.Name
                && Slice(oldText, field.Whole).SequenceEqual(Slice(newText, wanted.Whole)));

    private static bool OtherTextMatches(
        byte[] oldText, List<CategoryList> before, byte[] newText, List<CategoryList> after)
    {
        var oldStart = 0;
        var newStart = 0;

        foreach (var (oldList, newList) in before.Zip(after))
        {
            if (oldList.Entries.Count == 0 || newList.Entries.Count == 0)
            {
                if (oldList.Entries.Count != newList.Entries.Count)
                {
                    return false;
                }

                continue;
            }

            if (!Same(oldStart, oldList.Span.Start, newStart, newList.Span.Start))
            {
                return false;
            }

            oldStart = oldList.Span.End;
            newStart = newList.Span.End;
        }

        return Same(oldStart, oldText.Length, newStart, newText.Length);

        bool Same(int oldFrom, int oldTo, int newFrom, int newTo) =>
            oldText.AsSpan(oldFrom..oldTo).SequenceEqual(newText.AsSpan(newFrom..newTo));
    }

    private static ReadOnlySpan<byte> Slice(byte[] text, ByteRange range) => text.AsSpan(range.Start, range.Length);
}

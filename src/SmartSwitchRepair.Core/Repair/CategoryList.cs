using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Structure;

namespace SmartSwitchRepair.Core.Repair;

/// <summary>A category's whole file list, joined across damage.</summary>
internal sealed record CategoryList(string? Category, int? DeclaredCount, List<EntryPart> Entries)
{
    public bool IsDamaged { get; private set; }

    public ByteRange Span => new(Entries[0].Range.Start, Entries[^1].Range.End);

    public static List<CategoryList> FromStructure(IndexStructure structure)
    {
        var result = new List<CategoryList>();

        foreach (var part in structure.Segments.SelectMany(segment => segment.Lists))
        {
            if (result.Count > 0 && Continues(result[^1], part))
            {
                result[^1].Entries.AddRange(part.Entries);
                result[^1].IsDamaged = true;
            }
            else
            {
                result.Add(new CategoryList(part.Category, part.DeclaredCount, [.. part.Entries]));
            }
        }

        return result;
    }

    private static bool Continues(CategoryList list, FileListPart part) =>
        !part.HasStart && (part.Category == list.Category || (part.Category is null && !part.HasEnd));
}

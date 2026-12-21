namespace SmartSwitchRepair.Core.Structure;

/// <summary>The categories and entries found around the damage.</summary>
public sealed record IndexStructure(IReadOnlyList<IndexSegment> Segments)
{
    public DamagePlacement GetPlacement(int damagedRange)
    {
        var before = Segments[damagedRange].Lists.LastOrDefault();
        var after = Segments[damagedRange + 1].Lists.FirstOrDefault();

        if (before?.Category is null || after?.Category is null)
        {
            return DamagePlacement.Unknown;
        }

        return !before.HasEnd && !after.HasStart && before.Category == after.Category
            ? DamagePlacement.InsideOneList
            : DamagePlacement.AcrossLists;
    }
}

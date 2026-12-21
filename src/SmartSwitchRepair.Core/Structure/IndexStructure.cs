namespace SmartSwitchRepair.Core.Structure;

/// <summary>The categories and entries found around the damage.</summary>
public sealed record IndexStructure(IReadOnlyList<IndexSegment> Segments)
{
    public DamagePlacement GetPlacement(int damagedRange) => GetPlacement(damagedRange, damagedRange);

    public DamagePlacement GetPlacement(int firstDamagedRange, int lastDamagedRange)
    {
        var before = ListBefore(firstDamagedRange);
        var after = ListAfter(lastDamagedRange);

        if (before?.Category is null || after?.Category is null)
        {
            return DamagePlacement.Unknown;
        }

        return !before.HasEnd && !after.HasStart && before.Category == after.Category
            ? DamagePlacement.InsideOneList
            : DamagePlacement.AcrossLists;
    }

    public FileListPart? ListBefore(int damagedRange) => Segments[damagedRange].Lists.LastOrDefault();

    public FileListPart? ListAfter(int damagedRange) => Segments[damagedRange + 1].Lists.FirstOrDefault();
}

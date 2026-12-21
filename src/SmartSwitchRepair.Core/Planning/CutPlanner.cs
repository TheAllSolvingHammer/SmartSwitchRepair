using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Structure;

namespace SmartSwitchRepair.Core.Planning;

/// <summary>Chooses cuts that lose the fewest files.</summary>
public static class CutPlanner
{
    public static CutPlan Plan(
        ReadOnlySpan<byte> encrypted,
        ReadOnlySpan<byte> backup,
        IndexStructure structure,
        IReadOnlyList<ByteRange> damagedRanges)
    {
        var best = new PartialPlan?[damagedRanges.Count + 1];
        best[0] = new PartialPlan([], 0, 0);

        for (var end = 1; end <= damagedRanges.Count; end++)
        {
            for (var start = 0; start < end; start++)
            {
                if (best[start] is not { } previous
                    || structure.GetPlacement(start, end - 1) != DamagePlacement.InsideOneList)
                {
                    continue;
                }

                var damage = new ByteRange(damagedRanges[start].Start, damagedRanges[end - 1].End);
                var skipped = CountWholeEntries(structure, start + 1, end - 1);
                var found = CutFinder.Find(
                    encrypted,
                    backup,
                    structure.ListBefore(start)!,
                    structure.ListAfter(end - 1)!,
                    damage,
                    previous.LastEntryEnd);

                if (found is null)
                {
                    continue;
                }

                var lost = previous.LostEntries + skipped + found.LostEntries;

                if (best[end] is null || lost < best[end]!.LostEntries)
                {
                    best[end] = new PartialPlan([.. previous.Cuts, found.Cut], lost, found.ResumedEntryEnd);
                }
            }
        }

        return best[^1] is { } plan
            ? new CutPlan(plan.Cuts, null)
            : new CutPlan([], Explain(structure, damagedRanges.Count));
    }

    private static int CountWholeEntries(IndexStructure structure, int firstSegment, int lastSegment)
    {
        var count = 0;

        for (var segment = firstSegment; segment <= lastSegment; segment++)
        {
            count += structure.Segments[segment].Lists.Sum(list => list.Entries.Count(entry => entry.IsWhole));
        }

        return count;
    }

    private static PlanRefusal Explain(IndexStructure structure, int rangeCount)
    {
        var placements = Enumerable.Range(0, rangeCount).Select(range => structure.GetPlacement(range)).ToList();
        var refused = placements.IndexOf(DamagePlacement.AcrossLists);

        if (refused >= 0)
        {
            return CreateRefusal(RefusalReason.DamageAcrossLists, structure, refused);
        }

        refused = placements.IndexOf(DamagePlacement.Unknown);

        return refused >= 0
            ? CreateRefusal(RefusalReason.DamageNotPlaced, structure, refused)
            : CreateRefusal(RefusalReason.NoSafeCut, structure, 0);
    }

    private static PlanRefusal CreateRefusal(RefusalReason reason, IndexStructure structure, int range) =>
        new(reason, structure.ListBefore(range)?.Category, structure.ListAfter(range)?.Category);

    private sealed record PartialPlan(IReadOnlyList<Cut> Cuts, int LostEntries, int LastEntryEnd);
}

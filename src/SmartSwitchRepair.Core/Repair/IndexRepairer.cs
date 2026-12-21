using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Planning;
using SmartSwitchRepair.Core.Structure;

namespace SmartSwitchRepair.Core.Repair;

/// <summary>Repairs an index in memory.</summary>
public sealed class IndexRepairer
{
    private readonly Func<byte[], byte[], IndexStructure, IReadOnlyList<ByteRange>, CutPlan> _plan;

    public IndexRepairer()
        : this((encrypted, backup, structure, ranges) => CutPlanner.Plan(encrypted, backup, structure, ranges))
    {
    }

    internal IndexRepairer(Func<byte[], byte[], IndexStructure, IReadOnlyList<ByteRange>, CutPlan> plan) =>
        _plan = plan;

    public RepairResult Repair(byte[] encrypted, byte[] backup, CancellationToken cancellation = default)
    {
        var inspection = IndexInspector.Inspect(encrypted);

        if (inspection.Condition != IndexCondition.Damaged)
        {
            return new RepairResult(ToStatus(inspection.Condition)) { ZeroRanges = inspection.ZeroRanges };
        }

        var pair = PairMatcher.Match(encrypted, backup);
        var result = new RepairResult(RepairStatus.WrongBackup) { ZeroRanges = inspection.ZeroRanges, Pair = pair };

        if (pair != PairCondition.Matches)
        {
            return result;
        }

        cancellation.ThrowIfCancellationRequested();

        var ranges = inspection.DamagedPlaintextRanges;
        var structure = IndexStructureReader.Read(backup, ranges);
        var plan = _plan(encrypted, backup, structure, ranges);

        if (plan.Refusal is not null)
        {
            return result with { Status = RepairStatus.NotSafe, Refusal = plan.Refusal };
        }

        cancellation.ThrowIfCancellationRequested();

        var index = IndexBuilder.Build(encrypted, backup, plan.Cuts);
        var validation = RepairValidator.Validate(encrypted, backup, structure, index);

        if (validation != ValidationResult.Valid)
        {
            return result with { Status = RepairStatus.CheckFailed, Validation = validation };
        }

        return result with
        {
            Status = RepairStatus.Repaired,
            Validation = validation,
            Index = index,
            Cuts = plan.Cuts,
            IncompleteCategories = FindIncompleteCategories(index),
        };
    }

    private static RepairStatus ToStatus(IndexCondition condition) => condition switch
    {
        IndexCondition.NoDamageFound => RepairStatus.NoDamageFound,
        IndexCondition.StartLost => RepairStatus.StartLost,
        IndexCondition.EndLost => RepairStatus.EndLost,
        _ => RepairStatus.NotAnIndex,
    };

    private static List<CategoryCount> FindIncompleteCategories(RepairedIndex index) =>
    [
        .. CategoryList.FromStructure(IndexStructureReader.Read(index.Plaintext, []))
            .Where(list => list.DeclaredCount > list.Entries.Count)
            .Select(list => new CategoryCount(list.Category ?? "", list.Entries.Count, list.DeclaredCount!.Value)),
    ];
}

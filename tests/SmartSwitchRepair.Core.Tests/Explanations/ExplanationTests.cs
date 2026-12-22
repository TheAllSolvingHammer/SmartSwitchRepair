using SmartSwitchRepair.Core.Explanations;
using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Placement;
using SmartSwitchRepair.Core.Planning;
using SmartSwitchRepair.Core.Repair;
using Xunit;

namespace SmartSwitchRepair.Core.Tests.Explanations;

/// <summary>Tests the sentences shown to users.</summary>
public sealed class ExplanationTests
{
    [Fact]
    public void Every_reason_for_not_repairing_has_its_own_sentence()
    {
        var results = Enum.GetValues<RepairStatus>()
            .Except([RepairStatus.Repaired, RepairStatus.NotSafe])
            .Select(status => new RepairResult(status))
            .Concat(Enum.GetValues<RefusalReason>().Select(reason =>
                new RepairResult(RepairStatus.NotSafe) { Refusal = new PlanRefusal(reason, "PHOTO", "VIDEO") }))
            .Append(new RepairResult(RepairStatus.WrongBackup) { Pair = PairCondition.NothingToCompare })
            .Select(result => new FileRepairResult(FileRepairStatus.NotRepaired, result))
            .Concat(Enum.GetValues<FileRepairStatus>()
                .Except([FileRepairStatus.NotRepaired])
                .Select(status => new FileRepairResult(status)));

        var sentences = results.Select(Explanation.Describe).ToList();

        Assert.Equal(sentences.Count, sentences.Distinct().Count());
    }

    [Fact]
    public void Every_result_of_the_folder_check_has_its_own_sentence()
    {
        List<string> sentences =
        [
            .. Enum.GetValues<IndexPlacement>().Select(Explanation.Describe),
            .. Enum.GetValues<FolderPlacement>().Select(folder => Explanation.Describe(folder, "E:/backup")),
            Explanation.DescribeExtraFiles([]),
            Explanation.DescribeExtraFiles(["other"]),
        ];

        Assert.Equal(sentences.Count, sentences.Distinct().Count());
    }
}

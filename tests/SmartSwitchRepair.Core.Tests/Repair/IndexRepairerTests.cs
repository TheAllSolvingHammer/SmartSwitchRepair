using SmartSwitchRepair.Core.Repair;
using SmartSwitchRepair.Core.Tests.Synthetic;
using Xunit;

namespace SmartSwitchRepair.Core.Tests.Repair;

/// <summary>Tests a complete repair in memory.</summary>
public sealed class IndexRepairerTests
{
    [Theory]
    [InlineData(DamageScenario.InsideOneList)]
    [InlineData(DamageScenario.SeveralRangesInOneList)]
    [InlineData(DamageScenario.Gap32)]
    [InlineData(DamageScenario.Gap64)]
    [InlineData(DamageScenario.Gap96)]
    [InlineData(DamageScenario.Gap160)]
    [InlineData(DamageScenario.Gap256)]
    [InlineData(DamageScenario.Gap400)]
    public void The_repaired_index_decrypts_to_the_expected_text(DamageScenario scenario)
    {
        var index = DamageScenarios.Create(scenario);

        var result = new IndexRepairer().Repair(
            index.Encrypted, index.Backup, TestContext.Current.CancellationToken);

        Assert.Equal(RepairStatus.Repaired, result.Status);
        Assert.Equal(result.Index!.Plaintext, SyntheticIndex.Decrypt(result.Index.Encrypted));
        RepairedIndexAssert.IsCorrect(index, result.Index.Encrypted, result.Cuts.Count);

        var photo = Assert.Single(result.IncompleteCategories);
        Assert.Equal(("PHOTO", 400), (photo.Category, photo.Declared));
        Assert.InRange(photo.Kept, 300, 399);
    }

    [Theory]
    [InlineData(DamageScenario.None, RepairStatus.NoDamageFound)]
    [InlineData(DamageScenario.CoversStartOfFile, RepairStatus.StartLost)]
    [InlineData(DamageScenario.ReachesEnd, RepairStatus.EndLost)]
    [InlineData(DamageScenario.CrossesIntoNextCategory, RepairStatus.NotSafe)]
    [InlineData(DamageScenario.CoversStartOfList, RepairStatus.NotSafe)]
    public void An_unrepairable_index_gives_a_reason_and_no_result(DamageScenario scenario, RepairStatus expected)
    {
        var index = DamageScenarios.Create(scenario);

        var result = new IndexRepairer().Repair(
            index.Encrypted, index.Backup, TestContext.Current.CancellationToken);

        Assert.Equal(expected, result.Status);
        Assert.Null(result.Index);
    }

    [Fact]
    public void A_backup_that_does_not_belong_is_refused()
    {
        var index = DamageScenarios.Create(DamageScenario.InsideOneList);

        var result = new IndexRepairer().Repair(
            index.Encrypted, index.Backup[..^32], TestContext.Current.CancellationToken);

        Assert.Equal(RepairStatus.WrongBackup, result.Status);
    }
}

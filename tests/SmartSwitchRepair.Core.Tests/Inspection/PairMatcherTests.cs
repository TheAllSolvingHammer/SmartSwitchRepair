using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Tests.Synthetic;
using Xunit;

namespace SmartSwitchRepair.Core.Tests.Inspection;

/// <summary>Tests matching a .backup to its index.</summary>
public sealed class PairMatcherTests
{
    [Theory]
    [InlineData(DamageScenario.InsideOneList)]
    [InlineData(DamageScenario.SeveralRangesInOneList)]
    [InlineData(DamageScenario.Gap32)]
    [InlineData(DamageScenario.CoversStartOfFile)]
    [InlineData(DamageScenario.ReachesEnd)]
    public void Files_from_the_same_index_match(DamageScenario scenario)
    {
        var index = DamageScenarios.Create(scenario);

        Assert.Equal(PairCondition.Matches, PairMatcher.Match(index.Encrypted, index.Backup));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    [InlineData(4079)]
    public void A_changed_byte_inside_the_damage_is_refused(int position)
    {
        var index = DamageScenarios.Create(DamageScenario.InsideOneList);
        index.Backup[index.ZeroRanges[0].Start - 16 + position] ^= 1;

        Assert.Equal(PairCondition.DifferentContent, PairMatcher.Match(index.Encrypted, index.Backup));
    }

    [Fact]
    public void A_backup_from_another_index_of_the_same_size_is_refused()
    {
        var first = SyntheticJson.Create(new SyntheticCategory("PHOTO", 60));
        var second = SyntheticJson.Create(new SyntheticCategory("VIDEO", 60));
        var damage = new ByteRange(8192, 12288);

        var result = PairMatcher.Match(
            SyntheticIndex.Create(first, damage).Encrypted,
            SyntheticIndex.Create(second, damage).Backup);

        Assert.Equal(first.Length, second.Length);
        Assert.Equal(PairCondition.DifferentContent, result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(16)]
    public void A_backup_of_the_wrong_length_is_refused(int extraBlocks)
    {
        var index = DamageScenarios.Create(DamageScenario.InsideOneList);
        var backup = extraBlocks == 0 ? [] : index.Backup.Concat(new byte[extraBlocks]).ToArray();

        Assert.Equal(PairCondition.DifferentLength, PairMatcher.Match(index.Encrypted, backup));
    }

    [Fact]
    public void An_undamaged_index_has_nothing_to_compare()
    {
        var index = DamageScenarios.Create(DamageScenario.None);

        Assert.Equal(PairCondition.NothingToCompare, PairMatcher.Match(index.Encrypted, index.Backup));
    }
}

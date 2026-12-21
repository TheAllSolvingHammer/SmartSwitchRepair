using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Tests.Synthetic;
using Xunit;

namespace SmartSwitchRepair.Core.Tests.Inspection;

/// <summary>Tests damage detection.</summary>
public sealed class IndexInspectorTests
{
    [Theory]
    [InlineData(DamageScenario.None, IndexCondition.NoDamageFound)]
    [InlineData(DamageScenario.InsideOneList, IndexCondition.Damaged)]
    [InlineData(DamageScenario.SeveralRangesInOneList, IndexCondition.Damaged)]
    [InlineData(DamageScenario.CrossesIntoNextCategory, IndexCondition.Damaged)]
    [InlineData(DamageScenario.CoversStartOfList, IndexCondition.Damaged)]
    [InlineData(DamageScenario.Gap32, IndexCondition.Damaged)]
    [InlineData(DamageScenario.Gap400, IndexCondition.Damaged)]
    [InlineData(DamageScenario.ReachesEnd, IndexCondition.EndLost)]
    [InlineData(DamageScenario.CoversStartOfFile, IndexCondition.StartLost)]
    public void Reports_the_condition_and_exact_zero_ranges(DamageScenario scenario, IndexCondition expected)
    {
        var index = DamageScenarios.Create(scenario);

        var result = IndexInspector.Inspect(index.Encrypted);

        Assert.Equal(expected, result.Condition);
        Assert.Equal(index.ZeroRanges, result.ZeroRanges);
        Assert.Equal(index.Encrypted.Length, result.FileLength);
    }

    [Theory]
    [InlineData(DamageScenario.InsideOneList)]
    [InlineData(DamageScenario.SeveralRangesInOneList)]
    [InlineData(DamageScenario.Gap32)]
    [InlineData(DamageScenario.ReachesEnd)]
    [InlineData(DamageScenario.CoversStartOfFile)]
    public void Damaged_plaintext_ranges_cover_exactly_the_changed_blocks(DamageScenario scenario)
    {
        var index = DamageScenarios.Create(scenario);

        var result = IndexInspector.Inspect(index.Encrypted);

        for (var offset = 0; offset + 16 <= index.Backup.Length; offset += 16)
        {
            var changed = !index.Backup.AsSpan(offset, 16).SequenceEqual(index.OriginalPlaintext.AsSpan(offset, 16));
            var reported = result.DamagedPlaintextRanges.Any(range => range.Start <= offset && offset < range.End);
            Assert.Equal(changed, reported);
        }
    }

    [Fact]
    public void Touching_damaged_plaintext_ranges_are_joined()
    {
        var encrypted = Enumerable.Repeat((byte)1, 160).ToArray();
        encrypted.AsSpan(32, 16).Clear();
        encrypted.AsSpan(64, 16).Clear();

        var result = IndexInspector.Inspect(encrypted);

        Assert.Equal([new(32, 48), new(64, 80)], result.ZeroRanges);
        Assert.Equal([new(16, 80)], result.DamagedPlaintextRanges);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(16)]
    [InlineData(33)]
    [InlineData(4095)]
    public void A_file_with_the_wrong_size_is_not_an_index(int length)
    {
        var result = IndexInspector.Inspect(new byte[length]);

        Assert.Equal(IndexCondition.NotAnIndex, result.Condition);
        Assert.Empty(result.ZeroRanges);
    }

    [Fact]
    public void Checking_a_file_gives_the_same_result_and_leaves_it_unchanged()
    {
        var index = DamageScenarios.Create(DamageScenario.InsideOneList);
        var path = Path.GetTempFileName();

        try
        {
            File.WriteAllBytes(path, index.Encrypted);

            var result = IndexInspector.InspectFile(path);
            var tooLarge = IndexInspector.InspectFile(path, maxFileLength: 1024);

            Assert.Equal(IndexCondition.Damaged, result.Condition);
            Assert.Equal(index.ZeroRanges, result.ZeroRanges);
            Assert.Equal(IndexCondition.NotAnIndex, tooLarge.Condition);
            Assert.Equal(index.Encrypted, File.ReadAllBytes(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}

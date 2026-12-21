using System.Text;
using System.Text.Json;
using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Planning;
using SmartSwitchRepair.Core.Structure;
using SmartSwitchRepair.Core.Tests.Synthetic;
using Xunit;

namespace SmartSwitchRepair.Core.Tests.Planning;

/// <summary>Tests that every plan gives a correct index.</summary>
public sealed class CutPlannerTests
{
    [Theory]
    [InlineData(DamageScenario.InsideOneList, 1)]
    [InlineData(DamageScenario.SeveralRangesInOneList, 3)]
    [InlineData(DamageScenario.Gap32, 1)]
    [InlineData(DamageScenario.Gap64, 1)]
    [InlineData(DamageScenario.Gap96, 1)]
    [InlineData(DamageScenario.Gap160, 1)]
    [InlineData(DamageScenario.Gap256, 1)]
    [InlineData(DamageScenario.Gap400, 1)]
    public void Damage_inside_one_list_gets_a_correct_plan(DamageScenario scenario, int expectedCuts)
    {
        var index = DamageScenarios.Create(scenario);

        var plan = Plan(index);

        Assert.Null(plan.Refusal);
        Assert.Equal(expectedCuts, plan.Cuts.Count);
        AssertCorrect(index, plan);
    }

    [Theory]
    [InlineData(DamageScenario.CrossesIntoNextCategory, RefusalReason.DamageAcrossLists, "PHOTO", "VIDEO")]
    [InlineData(DamageScenario.CoversStartOfList, RefusalReason.DamageAcrossLists, "APKFILE", "PHOTO")]
    [InlineData(DamageScenario.ReachesEnd, RefusalReason.DamageNotPlaced, "VIDEO", null)]
    [InlineData(DamageScenario.CoversStartOfFile, RefusalReason.DamageNotPlaced, null, "APKFILE")]
    public void Unsafe_damage_is_refused_with_its_categories(
        DamageScenario scenario, RefusalReason reason, string? before, string? after)
    {
        var plan = Plan(DamageScenarios.Create(scenario));

        Assert.Empty(plan.Cuts);
        Assert.Equal(new PlanRefusal(reason, before, after), plan.Refusal);
    }

    [Fact]
    public void A_list_without_enough_intact_files_is_refused()
    {
        var plaintext = SyntheticJson.Create(new SyntheticCategory("PHOTO", 3, KeyOrderCount: 3));
        var entries = IndexStructureReader.Read(plaintext, []).Segments[0].Lists[0].Entries;
        var start = (entries[1].Range.Start / 16 + 1) * 16;
        var index = SyntheticIndex.Create(plaintext, new ByteRange(start + 16, start + 64));

        Assert.Equal(RefusalReason.NoSafeCut, Plan(index).Refusal?.Reason);
    }

    [Theory]
    [InlineData(4096, 0)]
    [InlineData(1024, 48)]
    [InlineData(512, 700)]
    public void Damage_anywhere_gives_a_correct_plan_or_a_refusal(int damageLength, int gap)
    {
        var plaintext = SyntheticJson.Create(
            new SyntheticCategory("CONTACT", 1),
            new SyntheticCategory("PHOTO", 45, KeyOrderCount: 2),
            new SyntheticCategory("VIDEO", 20));
        var total = gap == 0 ? damageLength : 2 * damageLength + gap / 16 * 16;
        var planned = 0;
        var refused = 0;

        for (var start = 16; start + total + 16 < plaintext.Length; start += 48)
        {
            ByteRange[] ranges = gap == 0
                ? [new(start, start + damageLength)]
                : [new(start, start + damageLength), new(start + total - damageLength, start + total)];
            var index = SyntheticIndex.Create(plaintext, ranges);
            var plan = Plan(index);

            if (plan.Refusal is null)
            {
                AssertCorrect(index, plan);
                planned++;
            }
            else
            {
                refused++;
            }
        }

        Assert.True(planned > 50, $"Only {planned} planned");
        Assert.True(refused > 0);
    }

    private static CutPlan Plan(SyntheticIndex index)
    {
        var damaged = IndexInspector.Inspect(index.Encrypted).DamagedPlaintextRanges;
        return CutPlanner.Plan(index.Encrypted, index.Backup, IndexStructureReader.Read(index.Backup, damaged), damaged);
    }

    private static void AssertCorrect(SyntheticIndex index, CutPlan plan)
    {
        var repaired = SyntheticIndex.Decrypt(Apply(index.Encrypted, plan.Cuts));
        using var before = JsonDocument.Parse(index.OriginalPlaintext);
        using var after = JsonDocument.Parse(Encoding.UTF8.GetString(repaired));
        var originals = Categories(before);
        var results = Categories(after);
        var joined = 0;

        Assert.Equal(originals.Select(TypeOf), results.Select(TypeOf));

        foreach (var (original, result) in originals.Zip(results))
        {
            var known = EntriesOf(original).Select(entry => entry.GetRawText()).ToHashSet();

            foreach (var entry in EntriesOf(result).Where(entry => !known.Contains(entry.GetRawText())))
            {
                var names = entry.EnumerateObject().Select(field => field.Name).ToList();

                Assert.Equal(TypeOf(original), entry.GetProperty("CategoryType").GetString());
                Assert.Equal(5, names.Count);
                Assert.Equal(5, names.Distinct().Count());
                joined++;
            }
        }

        Assert.Equal(plan.Cuts.Count, joined);
    }

    private static byte[] Apply(byte[] encrypted, IReadOnlyList<Cut> cuts)
    {
        var output = new List<byte>();
        var position = 0;

        foreach (var cut in cuts)
        {
            output.AddRange(encrypted[position..(cut.KeepUntil + 16)]);
            position = cut.ResumeAt + 16;
        }

        output.AddRange(encrypted[position..]);
        return [.. output];
    }

    private static List<JsonElement> Categories(JsonDocument json) =>
        [.. json.RootElement.GetProperty("IsApp").EnumerateArray()];

    private static string? TypeOf(JsonElement category) => category.GetProperty("Type").GetString();

    private static JsonElement.ArrayEnumerator EntriesOf(JsonElement category) =>
        category.GetProperty("ListFileInfo").EnumerateArray();
}

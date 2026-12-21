using System.Text;
using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Structure;
using SmartSwitchRepair.Core.Tests.Synthetic;
using Xunit;

namespace SmartSwitchRepair.Core.Tests.Structure;

/// <summary>Tests the map of categories and entries.</summary>
public sealed class IndexStructureReaderTests
{
    [Fact]
    public void Undamaged_index_shows_every_category_and_entry()
    {
        var index = DamageScenarios.Create(DamageScenario.None);

        var lists = Assert.Single(Read(index).Segments).Lists;

        Assert.Equal(["CONTACT", "APKFILE", "PHOTO", "VIDEO", "ALARM"], lists.Select(list => list.Category));
        Assert.All(lists, list => Assert.Equal(list.DeclaredCount, list.Entries.Count));
        Assert.All(lists, list => Assert.True(list.HasStart && list.HasEnd));
        Assert.All(lists.SelectMany(list => list.Entries), entry => Assert.True(entry.HasStart && entry.HasEnd));
    }

    [Theory]
    [InlineData(DamageScenario.InsideOneList, DamagePlacement.InsideOneList)]
    [InlineData(DamageScenario.SeveralRangesInOneList, DamagePlacement.InsideOneList)]
    [InlineData(DamageScenario.CrossesIntoNextCategory, DamagePlacement.AcrossLists)]
    [InlineData(DamageScenario.CoversStartOfList, DamagePlacement.AcrossLists)]
    [InlineData(DamageScenario.Gap32, DamagePlacement.Unknown)]
    [InlineData(DamageScenario.ReachesEnd, DamagePlacement.Unknown)]
    [InlineData(DamageScenario.CoversStartOfFile, DamagePlacement.Unknown)]
    public void Damage_is_placed_correctly(DamageScenario scenario, DamagePlacement expected)
    {
        var structure = Read(DamageScenarios.Create(scenario));

        for (var range = 0; range < structure.Segments.Count - 1; range++)
        {
            Assert.Equal(expected, structure.GetPlacement(range));
        }
    }

    [Theory]
    [InlineData(DamageScenario.None)]
    [InlineData(DamageScenario.SeveralRangesInOneList)]
    [InlineData(DamageScenario.CrossesIntoNextCategory)]
    [InlineData(DamageScenario.CoversStartOfFile)]
    public void Field_positions_point_at_the_original_text(DamageScenario scenario)
    {
        var index = DamageScenarios.Create(scenario);
        var lists = Read(index).Segments.SelectMany(segment => segment.Lists).ToList();

        Assert.NotEmpty(lists);

        foreach (var list in lists)
        {
            foreach (var field in list.Entries.SelectMany(entry => entry.Fields))
            {
                var original = Encoding.UTF8.GetString(index.OriginalPlaintext, field.Whole.Start, field.Whole.Length);
                var value = Encoding.UTF8.GetString(index.OriginalPlaintext, field.Value.Start, field.Value.Length);
                var quote = field.Name == "Length" ? "" : "\"";

                Assert.Equal($"\"{field.Name}\":{quote}{value}{quote}", original);
                Assert.Equal(field.Name != "Length" && !value.Contains('\\'), field.IsPlainText);

                if (field.Name == "CategoryType")
                {
                    Assert.Equal(list.Category, value);
                }
            }
        }
    }

    [Theory]
    [InlineData(16)]
    [InlineData(1024)]
    [InlineData(4096)]
    public void Damage_anywhere_is_never_wrongly_placed_inside_one_list(int damageLength)
    {
        var plaintext = SyntheticJson.Create(
            new SyntheticCategory("CONTACT", 1),
            new SyntheticCategory("EMPTY", 0),
            new SyntheticCategory("PHOTO", 25, KeyOrderCount: 5),
            new SyntheticCategory("VIDEO", 12));
        var trueLists = IndexStructureReader.Read(plaintext, []).Segments[0].Lists
            .Where(list => list.Entries.Count > 0)
            .ToList();
        var placedInside = 0;

        for (var start = 16; start + damageLength + 16 < plaintext.Length; start += 16)
        {
            var index = SyntheticIndex.Create(plaintext, new ByteRange(start, start + damageLength));
            var damage = Assert.Single(IndexInspector.Inspect(index.Encrypted).DamagedPlaintextRanges);
            var placement = Read(index).GetPlacement(0);

            if (placement == DamagePlacement.InsideOneList)
            {
                Assert.Contains(trueLists, list => IsWithin(damage, list.Entries, margin: 0));
                placedInside++;
            }
            else
            {
                Assert.DoesNotContain(trueLists, list => IsWithin(damage, list.Entries, margin: 1));
            }
        }

        Assert.True(placedInside > 0);
    }

    [Fact]
    public void Broken_characters_in_a_category_are_not_placed()
    {
        var plaintext = SyntheticJson.Create(new SyntheticCategory("PHOTO", 5));
        plaintext[plaintext.AsSpan().IndexOf("PHOTO"u8)] = 0x82;

        Assert.Empty(Assert.Single(IndexStructureReader.Read(plaintext, []).Segments).Lists);
    }

    private static bool IsWithin(ByteRange damage, IReadOnlyList<EntryPart> entries, int margin) =>
        entries.Count > 2 * margin
        && damage.Start >= entries[margin].Range.Start
        && damage.End <= entries[^(1 + margin)].Range.End;

    private static IndexStructure Read(SyntheticIndex index) =>
        IndexStructureReader.Read(index.Backup, IndexInspector.Inspect(index.Encrypted).DamagedPlaintextRanges);
}

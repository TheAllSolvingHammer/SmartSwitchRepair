using System.Text.Json;
using SmartSwitchRepair.TestData;
using Xunit;

namespace SmartSwitchRepair.Core.Tests;

/// <summary>Tests the made-up backups themselves.</summary>
public sealed class SyntheticIndexTests
{
    [Fact]
    public void Undamaged_index_decrypts_back_to_its_json()
    {
        var index = DamageScenarios.Create(DamageScenario.None);

        Assert.Equal(index.OriginalPlaintext, SyntheticIndex.Decrypt(index.Encrypted));
        Assert.Equal(index.OriginalPlaintext, index.Backup);

        using var json = JsonDocument.Parse(index.Backup);
        Assert.Equal(5, json.RootElement.GetProperty("IsApp").GetArrayLength());
    }

    [Theory]
    [MemberData(nameof(DamagedScenarios))]
    public void Every_zero_range_decrypts_to_one_repeated_block(DamageScenario scenario)
    {
        var index = DamageScenarios.Create(scenario);
        var blocks = new HashSet<string>();

        foreach (var range in index.ZeroRanges)
        {
            for (var offset = range.Start; offset + 32 <= Math.Min(range.End, index.Backup.Length); offset += 16)
            {
                blocks.Add(Convert.ToHexString(index.Backup, offset, 16));
            }
        }

        Assert.Single(blocks);
    }

    [Fact]
    public void Entries_of_one_category_can_have_different_key_orders()
    {
        var json = SyntheticJson.Create(new SyntheticCategory("PHOTO", 6, KeyOrderCount: 3));

        using var document = JsonDocument.Parse(json);
        var orders = document.RootElement.GetProperty("IsApp")[0].GetProperty("ListFileInfo")
            .EnumerateArray()
            .Select(entry => string.Join(',', entry.EnumerateObject().Select(field => field.Name)))
            .Distinct();

        Assert.Equal(3, orders.Count());
    }

    public static TheoryData<DamageScenario> DamagedScenarios() =>
        [.. Enum.GetValues<DamageScenario>().Where(scenario => scenario != DamageScenario.None)];
}

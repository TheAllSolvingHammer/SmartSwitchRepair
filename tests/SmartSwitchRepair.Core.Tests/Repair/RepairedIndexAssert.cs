using System.Text;
using System.Text.Json;
using SmartSwitchRepair.TestData;
using Xunit;

namespace SmartSwitchRepair.Core.Tests.Repair;

/// <summary>Decrypts a repaired index and compares it with the original.</summary>
public static class RepairedIndexAssert
{
    public static void IsCorrect(SyntheticIndex index, byte[] repaired, int expectedJoins)
    {
        using var before = JsonDocument.Parse(index.OriginalPlaintext);
        using var after = JsonDocument.Parse(Encoding.UTF8.GetString(SyntheticIndex.Decrypt(repaired)));
        var originals = Categories(before);
        var results = Categories(after);
        var joined = 0;

        Assert.Equal(originals.Select(TypeOf), results.Select(TypeOf));

        foreach (var (original, result) in originals.Zip(results))
        {
            var known = EntriesOf(original).Select(entry => entry.GetRawText()).ToHashSet();
            var knownFields = EntriesOf(original)
                .SelectMany(entry => entry.EnumerateObject())
                .Select(field => field.ToString())
                .ToHashSet();

            foreach (var entry in EntriesOf(result).Where(entry => !known.Contains(entry.GetRawText())))
            {
                var names = entry.EnumerateObject().Select(field => field.Name).ToList();

                Assert.Equal(TypeOf(original), entry.GetProperty("CategoryType").GetString());
                Assert.Equal(5, names.Count);
                Assert.Equal(5, names.Distinct().Count());
                Assert.All(
                    entry.EnumerateObject().Where(field => field.Name != "BackupFilePath"),
                    field => Assert.Contains(field.ToString(), knownFields));
                joined++;
            }
        }

        Assert.Equal(expectedJoins, joined);
        Assert.Equal(
            before.RootElement.GetProperty("Settings").GetRawText(),
            after.RootElement.GetProperty("Settings").GetRawText());
    }

    private static List<JsonElement> Categories(JsonDocument json) =>
        [.. json.RootElement.GetProperty("IsApp").EnumerateArray()];

    private static string? TypeOf(JsonElement category) => category.GetProperty("Type").GetString();

    private static JsonElement.ArrayEnumerator EntriesOf(JsonElement category) =>
        category.GetProperty("ListFileInfo").EnumerateArray();
}

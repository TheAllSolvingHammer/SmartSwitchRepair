using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SmartSwitchRepair.Core.Tests.Synthetic;

/// <summary>Writes index JSON with made-up files.</summary>
public static class SyntheticJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static byte[] Create(params SyntheticCategory[] categories)
    {
        var root = new JsonObject
        {
            ["Model"] = "TEST-MODEL",
            ["IsApp"] = new JsonArray([.. categories.Select(CreateCategory)]),
            ["Finished"] = true,
        };

        return JsonSerializer.SerializeToUtf8Bytes(root, Options);
    }

    private static JsonNode CreateCategory(SyntheticCategory category) => new JsonObject
    {
        ["Type"] = category.Type,
        ["ViewCount"] = category.EntryCount,
        ["FileListCount"] = category.EntryCount,
        ["ListFileInfo"] = new JsonArray(
            [.. Enumerable.Range(0, category.EntryCount).Select(number => CreateEntry(category, number))]),
    };

    private static JsonNode CreateEntry(SyntheticCategory category, int number)
    {
        var name = number % 10 == 0 ? $"Снимка \"{number:D5}\" é.jpg" : $"file_{number:D5}.jpg";
        var folder = $"{category.Type}/DCIM/Camera";

        KeyValuePair<string, JsonNode?>[] fields =
        [
            new("FileName", name),
            new("FilePath", $"/storage/emulated/0/{folder}/{name}"),
            new("BackupFilePath", $"/mnt/media_rw/TEST-0000/SmartSwitchBackup/{folder}/{name}"),
            new("Length", 1000 + number),
            new("CategoryType", category.Type),
        ];

        var shift = number % category.KeyOrderCount;
        return new JsonObject([.. fields[shift..], .. fields[..shift]]);
    }
}

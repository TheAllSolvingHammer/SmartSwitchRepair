using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SmartSwitchRepair.TestData;

/// <summary>Writes index JSON with made-up files.</summary>
public static class SyntheticJson
{
    public const string BackupLocation = "SmartSwitchBackup2/TEST-MODEL_0001/1700000000000";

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
            ["Settings"] = new JsonObject { ["Language"] = "en", ["Items"] = new JsonArray(1, 2, 3) },
            ["Accounts"] = new JsonArray(new JsonObject { ["Name"] = "test", ["CategoryType"] = "PHOTO" }),
            ["Finished"] = true,
        };

        return JsonSerializer.SerializeToUtf8Bytes(root, Options);
    }

    private static JsonNode CreateCategory(SyntheticCategory category) => new JsonObject
    {
        ["Status"] = "READY",
        ["Type"] = category.Type,
        ["Name"] = $"Category {category.Type}",
        ["ViewCount"] = category.EntryCount,
        ["FileListCount"] = category.EntryCount,
        ["ListFileInfo"] = new JsonArray(
            [.. Enumerable.Range(0, category.EntryCount).Select(number => CreateEntry(category, number))]),
        ["ListInfoFilePath"] = $"/{category.Type}/list.json",
    };

    private static JsonNode CreateEntry(SyntheticCategory category, int number)
    {
        var name = number % 10 == 0 ? $"Anna\u2019s \"{number:D5}\" \uD83D\uDDA4 }},{{.jpg" : $"file_{number:D5}.jpg";
        var folder = $"{category.Type}/DCIM/Camera";

        KeyValuePair<string, JsonNode?>[] fields =
        [
            new("FileName", name),
            new("FilePath", $"/storage/emulated/0/{folder}/{name}"),
            new("BackupFilePath", $"/mnt/media_rw/TEST-0000/{BackupLocation}/{folder}/{name}"),
            new("Length", 1000 + number),
            new("CategoryType", category.Type),
        ];

        var shift = number % category.KeyOrderCount;
        return new JsonObject([.. fields[shift..], .. fields[..shift]]);
    }
}

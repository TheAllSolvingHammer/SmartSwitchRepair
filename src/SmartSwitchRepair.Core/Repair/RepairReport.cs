using System.Globalization;
using System.Text;

namespace SmartSwitchRepair.Core.Repair;

/// <summary>Writes a report without personal data.</summary>
internal static class RepairReport
{
    public static string Create(
        int encryptedLength,
        string encryptedHash,
        int backupLength,
        string backupHash,
        RepairResult result,
        string outputHash)
    {
        var report = new StringBuilder();

        AddLine(report, $"input index: {encryptedLength} bytes, sha256 {encryptedHash}");
        AddLine(report, $"input backup: {backupLength} bytes, sha256 {backupHash}");

        foreach (var range in result.ZeroRanges)
        {
            AddLine(report, $"empty range: 0x{range.Start:x}-0x{range.End:x}, {range.Length} bytes");
        }

        foreach (var cut in result.Cuts)
        {
            AddLine(report, $"cut: 0x{cut.KeepUntil:x} to 0x{cut.ResumeAt:x}");
        }

        foreach (var category in result.IncompleteCategories)
        {
            AddLine(report, $"category {SafeName(category.Category)}: {category.Kept} of {category.Declared} files listed");
        }

        AddLine(report, $"output index: {result.Index!.Encrypted.Length} bytes, sha256 {outputHash}");

        return report.ToString();
    }

    private static void AddLine(StringBuilder report, FormattableString line) =>
        report.Append(line.ToString(CultureInfo.InvariantCulture)).Append('\n');

    private static string SafeName(string category) =>
        category.All(letter => char.IsAsciiLetterUpper(letter) || char.IsAsciiDigit(letter) || letter == '_')
            ? category
            : "(other)";
}

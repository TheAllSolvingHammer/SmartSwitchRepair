using System.Security.Cryptography;
using System.Text;
using SmartSwitchRepair.Core.Inspection;

namespace SmartSwitchRepair.Core.Repair;

/// <summary>Repairs an index file and saves the result in another folder.</summary>
public sealed class FileRepairer(IndexRepairer repairer)
{
    private const string BackupInfoFile = "SmartSwitchBackupInf.bk";

    public async Task<FileRepairResult> RepairAsync(
        string encryptedPath, string backupPath, string outputPath, CancellationToken cancellation = default)
    {
        var output = new OutputFiles(Path.GetFullPath(outputPath));
        var folder = Path.GetDirectoryName(output.Index)!;

        if (IsSameFolder(folder, Path.GetDirectoryName(Path.GetFullPath(encryptedPath))!))
        {
            return new FileRepairResult(FileRepairStatus.OutputInBackupFolder);
        }

        if (output.AnyExists)
        {
            return new FileRepairResult(FileRepairStatus.OutputExists);
        }

        if (IsInsideBackup(folder)
            || File.Exists(Path.Combine(folder, Path.GetFileName(encryptedPath))))
        {
            return new FileRepairResult(FileRepairStatus.OutputInBackupFolder);
        }

        if (IndexInspector.IsTooLarge(encryptedPath) || IndexInspector.IsTooLarge(backupPath))
        {
            return new FileRepairResult(FileRepairStatus.NotRepaired, new RepairResult(RepairStatus.NotAnIndex));
        }

        var encrypted = await File.ReadAllBytesAsync(encryptedPath, cancellation);
        var backup = await File.ReadAllBytesAsync(backupPath, cancellation);
        var encryptedHash = Hash(encrypted);
        var backupHash = Hash(backup);
        var result = repairer.Repair(encrypted, backup, cancellation);

        if (result.Index is not { } index)
        {
            return new FileRepairResult(FileRepairStatus.NotRepaired, result);
        }

        var report = RepairReport.Create(
            encrypted.Length, encryptedHash, backup.Length, backupHash, result, Hash(index.Encrypted));
        var writer = new SafeFileWriter(folder);

        try
        {
            await writer.WriteAsync(output.Report, Encoding.UTF8.GetBytes(report), cancellation);
            await writer.WriteAsync(output.ExpectedText, index.Plaintext, cancellation);
            await writer.WriteAsync(output.Index, index.Encrypted, cancellation);

            if (await HashFileAsync(encryptedPath, cancellation) != encryptedHash
                || await HashFileAsync(backupPath, cancellation) != backupHash)
            {
                writer.Discard();
                return new FileRepairResult(FileRepairStatus.InputsChanged, result);
            }

            writer.Publish();
        }
        catch
        {
            writer.Discard();
            throw;
        }

        return new FileRepairResult(FileRepairStatus.Written, result);
    }

    private static bool IsSameFolder(string first, string second) =>
        string.Equals(
            Path.TrimEndingDirectorySeparator(first),
            Path.TrimEndingDirectorySeparator(second),
            StringComparison.OrdinalIgnoreCase);

    private static bool IsInsideBackup(string folder)
    {
        for (var parent = folder; parent is not null; parent = Path.GetDirectoryName(parent))
        {
            if (File.Exists(Path.Combine(parent, BackupInfoFile)))
            {
                return true;
            }
        }

        return false;
    }

    private static string Hash(byte[] content) => Convert.ToHexStringLower(SHA256.HashData(content));

    private static async Task<string> HashFileAsync(string path, CancellationToken cancellation)
    {
        await using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, cancellation));
    }
}

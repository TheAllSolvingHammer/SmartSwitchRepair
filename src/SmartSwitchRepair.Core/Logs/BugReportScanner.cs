using System.IO.Compression;

namespace SmartSwitchRepair.Core.Logs;

/// <summary>Looks for the known Smart Switch failure in a bug report.</summary>
public static class BugReportScanner
{
    private const string SmartSwitchTag = "[SSM]";
    private const string LogName = "dumpstate.txt";

    public static async Task<LogScanResult> ScanFileAsync(string path, CancellationToken cancellation = default)
    {
        await using var file = File.OpenRead(path);

        if (!await IsArchiveAsync(file, cancellation))
        {
            return await ScanTextAsync(file, cancellation);
        }

        try
        {
            using var archive = new ZipArchive(file, ZipArchiveMode.Read);
            var log = archive.Entries.FirstOrDefault(IsLog);

            if (log is null)
            {
                return new LogScanResult(LogVerdict.NoLogInside);
            }

            await using var text = log.Open();
            return await ScanTextAsync(text, cancellation);
        }
        catch (InvalidDataException)
        {
            return new LogScanResult(LogVerdict.DamagedArchive);
        }
    }

    private static async Task<bool> IsArchiveAsync(Stream file, CancellationToken cancellation)
    {
        var start = new byte[2];
        var read = await file.ReadAtLeastAsync(start, start.Length, throwOnEndOfStream: false, cancellation);
        file.Position = 0;
        return read == start.Length && start.AsSpan().SequenceEqual("PK"u8);
    }

    private static bool IsLog(ZipArchiveEntry entry) =>
        entry.FullName == LogName
        || (entry.FullName.StartsWith("bugreport", StringComparison.Ordinal)
            && entry.FullName.EndsWith(".txt", StringComparison.Ordinal));

    private static async Task<LogScanResult> ScanTextAsync(Stream text, CancellationToken cancellation)
    {
        using var reader = new StreamReader(text);
        var indexOpened = false;
        var unreadable = 0;
        var accountFailures = 0;

        while (await reader.ReadLineAsync(cancellation) is { } line)
        {
            if (!line.Contains(SmartSwitchTag, StringComparison.Ordinal))
            {
                continue;
            }

            if (line.Contains("bkInfoFile is SmartSwitchBackup.backup", StringComparison.Ordinal))
            {
                indexOpened = true;
            }
            else if (indexOpened && line.Contains("MalformedJsonException", StringComparison.Ordinal))
            {
                unreadable++;
                indexOpened = false;
            }
            else if (line.Contains("getSamsungCertificateKey fail", StringComparison.Ordinal))
            {
                accountFailures++;
            }
        }

        var verdict = unreadable > 0 ? LogVerdict.UnreadableIndex
            : accountFailures > 0 ? LogVerdict.AccountProblem
            : LogVerdict.NothingFound;

        return new LogScanResult(verdict, unreadable, accountFailures);
    }
}

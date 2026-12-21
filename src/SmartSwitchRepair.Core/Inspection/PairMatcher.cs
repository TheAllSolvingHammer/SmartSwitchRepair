namespace SmartSwitchRepair.Core.Inspection;

/// <summary>Checks that a .backup is the decrypted form of an index.</summary>
public static class PairMatcher
{
    private const int BlockSize = IndexInspector.BlockSize;
    private const int MinComparedBlocks = 2;

    public static PairCondition MatchFiles(string encryptedPath, string backupPath)
    {
        var padding = new FileInfo(encryptedPath).Length - BlockSize - new FileInfo(backupPath).Length;

        return padding is < 1 or > BlockSize || IndexInspector.IsTooLarge(encryptedPath)
            ? PairCondition.DifferentLength
            : Match(File.ReadAllBytes(encryptedPath), File.ReadAllBytes(backupPath));
    }

    public static PairCondition Match(ReadOnlySpan<byte> encrypted, ReadOnlySpan<byte> backup)
    {
        var inspection = IndexInspector.Inspect(encrypted);
        var padding = encrypted.Length - BlockSize - backup.Length;

        if (inspection.Condition == IndexCondition.NotAnIndex || padding is < 1 or > BlockSize)
        {
            return PairCondition.DifferentLength;
        }

        Span<byte> expected = stackalloc byte[BlockSize];
        Span<byte> actual = stackalloc byte[BlockSize];
        var compared = 0;

        foreach (var range in inspection.ZeroRanges)
        {
            for (var offset = range.Start; offset < range.End && offset <= backup.Length; offset += BlockSize)
            {
                DecryptZeroBlock(encrypted, backup, offset, actual);

                if (compared == 0)
                {
                    actual.CopyTo(expected);
                }
                else if (!actual.SequenceEqual(expected))
                {
                    return PairCondition.DifferentContent;
                }

                compared++;
            }
        }

        return compared < MinComparedBlocks ? PairCondition.NothingToCompare : PairCondition.Matches;
    }

    private static void DecryptZeroBlock(
        ReadOnlySpan<byte> encrypted, ReadOnlySpan<byte> backup, int offset, Span<byte> result)
    {
        var previous = offset - BlockSize;

        for (var i = 0; i < BlockSize; i++)
        {
            result[i] = (byte)(backup[previous + i] ^ encrypted[previous + i]);
        }
    }
}

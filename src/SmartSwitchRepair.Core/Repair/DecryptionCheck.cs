using System.Runtime.InteropServices;
using SmartSwitchRepair.Core.Inspection;

namespace SmartSwitchRepair.Core.Repair;

/// <summary>Works out what a repaired index decrypts to, without the key.</summary>
internal static class DecryptionCheck
{
    private const int BlockSize = IndexInspector.BlockSize;

    public static bool DecryptsTo(byte[] encrypted, byte[] backup, RepairedIndex repaired)
    {
        var padding = encrypted.Length - BlockSize - backup.Length;

        if (repaired.Encrypted.Length != BlockSize + repaired.Plaintext.Length + padding
            || !repaired.Encrypted.AsSpan(0, BlockSize).SequenceEqual(encrypted.AsSpan(0, BlockSize)))
        {
            return false;
        }

        var knownBlocks = LearnBlocks(ToBlocks(encrypted), ToBlocks(AddPadding(backup, padding)));
        var newEncrypted = ToBlocks(repaired.Encrypted);
        var newPlaintext = ToBlocks(AddPadding(repaired.Plaintext, padding));

        for (var i = 0; i < newPlaintext.Length; i++)
        {
            if (!knownBlocks.TryGetValue(newEncrypted[i + 1], out var decrypted)
                || (decrypted ^ newEncrypted[i]) != newPlaintext[i])
            {
                return false;
            }
        }

        return true;
    }

    private static Dictionary<UInt128, UInt128> LearnBlocks(
        ReadOnlySpan<UInt128> encrypted, ReadOnlySpan<UInt128> plaintext)
    {
        var known = new Dictionary<UInt128, UInt128>(plaintext.Length);

        for (var i = 0; i < plaintext.Length; i++)
        {
            if (encrypted[i + 1] != UInt128.Zero)
            {
                known[encrypted[i + 1]] = plaintext[i] ^ encrypted[i];
            }
        }

        return known;
    }

    private static byte[] AddPadding(byte[] text, int padding)
    {
        var padded = new byte[text.Length + padding];
        text.CopyTo(padded, 0);
        padded.AsSpan(text.Length).Fill((byte)padding);
        return padded;
    }

    private static ReadOnlySpan<UInt128> ToBlocks(byte[] bytes) => MemoryMarshal.Cast<byte, UInt128>(bytes);
}

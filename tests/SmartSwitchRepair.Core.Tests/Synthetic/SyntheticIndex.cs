using System.Security.Cryptography;
using SmartSwitchRepair.Core.Inspection;

namespace SmartSwitchRepair.Core.Tests.Synthetic;

/// <summary>A made-up index, its encrypted file and its .backup.</summary>
public sealed record SyntheticIndex(
    byte[] OriginalPlaintext,
    byte[] Encrypted,
    byte[] Backup,
    IReadOnlyList<ByteRange> ZeroRanges)
{
    private static readonly byte[] TestKey = SHA256.HashData("synthetic test key"u8);
    private static readonly byte[] TestIv = SHA256.HashData("synthetic test iv"u8)[..16];

    public static SyntheticIndex Create(byte[] plaintext, params ByteRange[] zeroRanges)
    {
        using var aes = CreateAes();
        byte[] encrypted = [.. TestIv, .. aes.EncryptCbc(plaintext, TestIv)];

        foreach (var range in zeroRanges)
        {
            encrypted.AsSpan(range.Start, range.Length).Clear();
        }

        var backup = DecryptBlocks(encrypted)[..plaintext.Length];

        return new SyntheticIndex(plaintext, encrypted, backup, zeroRanges);
    }

    public static byte[] Decrypt(byte[] encrypted)
    {
        using var aes = CreateAes();
        return aes.DecryptCbc(encrypted.AsSpan(16), encrypted.AsSpan(0, 16));
    }

    private static byte[] DecryptBlocks(byte[] encrypted)
    {
        using var aes = CreateAes();
        return aes.DecryptCbc(encrypted.AsSpan(16), encrypted.AsSpan(0, 16), PaddingMode.None);
    }

    private static Aes CreateAes()
    {
        var aes = Aes.Create();
        aes.Key = TestKey;
        return aes;
    }
}

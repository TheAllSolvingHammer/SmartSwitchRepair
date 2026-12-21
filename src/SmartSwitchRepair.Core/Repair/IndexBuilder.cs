using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Planning;

namespace SmartSwitchRepair.Core.Repair;

/// <summary>Applies the cuts to the index.</summary>
internal static class IndexBuilder
{
    private const int BlockSize = IndexInspector.BlockSize;

    public static RepairedIndex Build(byte[] encrypted, byte[] backup, IReadOnlyList<Cut> cuts)
    {
        using var newEncrypted = new MemoryStream(encrypted.Length);
        using var newPlaintext = new MemoryStream(backup.Length);
        var position = 0;

        newEncrypted.Write(encrypted, 0, BlockSize);

        foreach (var cut in cuts)
        {
            newEncrypted.Write(encrypted, BlockSize + position, cut.KeepUntil - position);
            newEncrypted.Write(encrypted, BlockSize + cut.ResumeAt, BlockSize);
            newPlaintext.Write(backup, position, cut.KeepUntil - position);
            newPlaintext.Write(cut.JoinedBlock);
            position = cut.ResumeAt + BlockSize;
        }

        newEncrypted.Write(encrypted, BlockSize + position, encrypted.Length - BlockSize - position);
        newPlaintext.Write(backup, position, backup.Length - position);

        return new RepairedIndex(newEncrypted.ToArray(), newPlaintext.ToArray());
    }
}

using System.Security.Cryptography;
using SmartSwitchRepair.Core.Repair;

namespace SmartSwitchRepair.Core.Placement;

/// <summary>The index that should be in place and the folder it expects on the drive.</summary>
public sealed record PlacementTarget(string Hash, string? Location)
{
    public static PlacementTarget From(RepairedIndex index) => new(
        Convert.ToHexStringLower(SHA256.HashData(index.Encrypted)),
        BackupLocation.Find(index.Plaintext));
}

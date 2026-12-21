namespace SmartSwitchRepair.Core.Repair;

/// <summary>A repaired index and the text it decrypts to.</summary>
public sealed record RepairedIndex(byte[] Encrypted, byte[] Plaintext);

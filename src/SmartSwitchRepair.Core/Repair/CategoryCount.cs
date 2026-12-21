namespace SmartSwitchRepair.Core.Repair;

/// <summary>How many files a category still lists.</summary>
public sealed record CategoryCount(string Category, int Kept, int Declared);

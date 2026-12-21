namespace SmartSwitchRepair.Core.Planning;

/// <summary>A safe cut and what it costs.</summary>
internal sealed record FoundCut(Cut Cut, int LostEntries, int ResumedEntryEnd);

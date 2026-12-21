namespace SmartSwitchRepair.Core.Tests.Synthetic;

/// <summary>The kinds of damage used in tests.</summary>
public enum DamageScenario
{
    None,
    InsideOneList,
    SeveralRangesInOneList,
    CrossesIntoNextCategory,
    CoversStartOfList,
    Gap32,
    Gap64,
    Gap96,
    Gap160,
    Gap256,
    Gap400,
    ReachesEnd,
    CoversStartOfFile,
}

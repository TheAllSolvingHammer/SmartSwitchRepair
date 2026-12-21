namespace SmartSwitchRepair.Core.Planning;

/// <summary>Why a repair is not safe.</summary>
public enum RefusalReason
{
    DamageAcrossLists,
    DamageNotPlaced,
    NoSafeCut,
}

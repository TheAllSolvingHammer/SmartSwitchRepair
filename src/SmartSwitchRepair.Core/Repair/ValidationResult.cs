namespace SmartSwitchRepair.Core.Repair;

/// <summary>The outcome of checking a repaired index.</summary>
public enum ValidationResult
{
    Valid,
    WrongDecryption,
    InvalidJson,
    CategoriesChanged,
    EntriesChanged,
    OtherTextChanged,
}

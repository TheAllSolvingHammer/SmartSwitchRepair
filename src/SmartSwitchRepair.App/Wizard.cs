using SmartSwitchRepair.App.Services;
using SmartSwitchRepair.App.ViewModels;
using SmartSwitchRepair.Core.Repair;

namespace SmartSwitchRepair.App;

/// <summary>Builds the wizard and its steps.</summary>
public static class Wizard
{
    public static MainWindowViewModel Create(IFileDialogs dialogs, TimeProvider time, string outputParent)
    {
        var check = new CheckViewModel(dialogs);
        var phoneFile = new PhoneFileViewModel(dialogs, check);
        var repair = new RepairViewModel(
            dialogs, check, phoneFile, new FileRepairer(new IndexRepairer()), time, outputParent);

        return new MainWindowViewModel([check, phoneFile, repair, new RestoreViewModel(dialogs, check, repair)]);
    }
}

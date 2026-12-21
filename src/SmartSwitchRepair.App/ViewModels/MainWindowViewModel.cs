using CommunityToolkit.Mvvm.ComponentModel;

namespace SmartSwitchRepair.App.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    public string Title { get; } = "SmartSwitchRepair";

    public string Status { get; } = "Nothing is implemented yet.";
}

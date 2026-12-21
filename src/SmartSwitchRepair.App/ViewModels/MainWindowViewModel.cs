using CommunityToolkit.Mvvm.ComponentModel;

namespace SmartSwitchRepair.App.ViewModels;

/// <summary>Holds the text shown in the main window.</summary>
public sealed class MainWindowViewModel : ObservableObject
{
    public string Title { get; } = "SmartSwitchRepair";

    public string Status { get; } = "Nothing is implemented yet.";
}

using Avalonia.Headless.XUnit;
using SmartSwitchRepair.App.ViewModels;
using SmartSwitchRepair.App.Views;
using Xunit;

namespace SmartSwitchRepair.App.Tests;

/// <summary>Tests the main window.</summary>
public sealed class MainWindowTests
{
    [AvaloniaFact]
    public void Main_window_opens_with_its_title()
    {
        var window = new MainWindow { DataContext = new MainWindowViewModel() };

        window.Show();

        Assert.True(window.IsVisible);
        Assert.Equal("SmartSwitchRepair", window.Title);
    }
}

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using SmartSwitchRepair.App.Services;
using SmartSwitchRepair.App.Views;
using SmartSwitchRepair.Platform;

namespace SmartSwitchRepair.App;

/// <summary>Sets up the app and opens the main window.</summary>
public sealed class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new MainWindow();
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            window.DataContext = Wizard.Create(new WindowFileDialogs(window), TimeProvider.System, home);

            if (OperatingSystem.IsWindows())
            {
                TitleBarTheme.Follow(window, new WindowsTitleBar());
            }

            desktop.MainWindow = window;
        }

        base.OnFrameworkInitializationCompleted();
    }
}

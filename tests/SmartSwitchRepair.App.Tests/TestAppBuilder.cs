using Avalonia;
using Avalonia.Headless;
using SmartSwitchRepair.App.Tests;

[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]

namespace SmartSwitchRepair.App.Tests;

/// <summary>Starts the app without a screen for tests.</summary>
public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}

using Avalonia.Controls;
using Avalonia.Styling;
using SmartSwitchRepair.Platform;

namespace SmartSwitchRepair.App.Services;

/// <summary>Keeps a window's title bar in the app's theme.</summary>
public static class TitleBarTheme
{
    public static void Follow(Window window, ITitleBar titleBar)
    {
        window.ActualThemeVariantChanged += (_, _) => Apply(window, titleBar);
        Apply(window, titleBar);
    }

    private static void Apply(Window window, ITitleBar titleBar)
    {
        if (window.TryGetPlatformHandle() is { } handle)
        {
            titleBar.SetDark(handle.Handle, window.ActualThemeVariant == ThemeVariant.Dark);
        }
    }
}

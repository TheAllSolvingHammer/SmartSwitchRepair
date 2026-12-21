using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace SmartSwitchRepair.Platform;

/// <summary>Sets the title bar colour on Windows.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsTitleBar : ITitleBar
{
    private const int UseDarkMode = 20;
    private const uint NoSizeMoveOrderActivate = 0x0017;
    private const uint FrameChanged = 0x0020;

    public void SetDark(nint window, bool dark)
    {
        var value = dark ? 1 : 0;

        if (DwmSetWindowAttribute(window, UseDarkMode, ref value, sizeof(int)) == 0)
        {
            SetWindowPos(window, 0, 0, 0, 0, 0, NoSizeMoveOrderActivate | FrameChanged);
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
}

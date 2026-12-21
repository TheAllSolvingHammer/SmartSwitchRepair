namespace SmartSwitchRepair.Platform;

/// <summary>Sets the colour of a window's title bar.</summary>
public interface ITitleBar
{
    void SetDark(nint window, bool dark);
}

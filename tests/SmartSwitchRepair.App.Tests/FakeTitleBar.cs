using SmartSwitchRepair.Platform;

namespace SmartSwitchRepair.App.Tests;

/// <summary>Remembers the title bar colour.</summary>
internal sealed class FakeTitleBar : ITitleBar
{
    public bool? IsDark { get; private set; }

    public void SetDark(nint window, bool dark) => IsDark = dark;
}

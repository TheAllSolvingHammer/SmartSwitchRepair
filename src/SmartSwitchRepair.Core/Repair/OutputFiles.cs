namespace SmartSwitchRepair.Core.Repair;

/// <summary>The files a repair writes.</summary>
public sealed record OutputFiles(string Index)
{
    public string ExpectedText => Index + ".expected.json";

    public string Report => Index + ".report.txt";

    public bool AnyExists => File.Exists(Index) || File.Exists(ExpectedText) || File.Exists(Report);
}

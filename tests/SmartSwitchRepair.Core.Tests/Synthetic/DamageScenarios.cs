using System.Text;
using SmartSwitchRepair.Core.Inspection;

namespace SmartSwitchRepair.Core.Tests.Synthetic;

/// <summary>Builds a damaged index for each scenario.</summary>
public static class DamageScenarios
{
    private const int PageSize = 4096;
    private const int IvLength = 16;

    private static readonly byte[] Plaintext = SyntheticJson.Create(
        new SyntheticCategory("CONTACT", 1),
        new SyntheticCategory("APKFILE", 60),
        new SyntheticCategory("PHOTO", 400, KeyOrderCount: 3),
        new SyntheticCategory("VIDEO", 100),
        new SyntheticCategory("ALARM", 1));

    public static SyntheticIndex Create(DamageScenario scenario) =>
        SyntheticIndex.Create(Plaintext, GetZeroRanges(scenario));

    private static ByteRange[] GetZeroRanges(DamageScenario scenario)
    {
        var fileLength = IvLength + (Plaintext.Length / IvLength + 1) * IvLength;
        var photo = PageOf("PHOTO");
        var video = PageOf("VIDEO");
        var inside = photo + 4 * PageSize;

        return scenario switch
        {
            DamageScenario.None => [],
            DamageScenario.InsideOneList => [new(inside, inside + 4 * PageSize)],
            DamageScenario.SeveralRangesInOneList =>
            [
                new(inside, inside + PageSize),
                new(inside + 4 * PageSize, inside + 6 * PageSize),
                new(inside + 9 * PageSize, inside + 10 * PageSize),
            ],
            DamageScenario.CrossesIntoNextCategory => [new(video - PageSize, video + 2 * PageSize)],
            DamageScenario.CoversStartOfList => [new(photo - PageSize, photo + 2 * PageSize)],
            DamageScenario.Gap32 => WithGap(inside, 32),
            DamageScenario.Gap64 => WithGap(inside, 64),
            DamageScenario.Gap96 => WithGap(inside, 96),
            DamageScenario.Gap160 => WithGap(inside, 160),
            DamageScenario.Gap256 => WithGap(inside, 256),
            DamageScenario.Gap400 => WithGap(inside, 400),
            DamageScenario.ReachesEnd => [new(fileLength / PageSize * PageSize - PageSize, fileLength)],
            DamageScenario.CoversStartOfFile => [new(IvLength, PageSize)],
            _ => throw new ArgumentOutOfRangeException(nameof(scenario)),
        };
    }

    private static ByteRange[] WithGap(int start, int gap) =>
    [
        new(start, start + PageSize),
        new(start + PageSize + gap, start + 3 * PageSize),
    ];

    private static int PageOf(string type)
    {
        var marker = Encoding.UTF8.GetBytes($"\"Type\":\"{type}\"");
        return (Plaintext.AsSpan().IndexOf(marker) + IvLength) / PageSize * PageSize;
    }
}

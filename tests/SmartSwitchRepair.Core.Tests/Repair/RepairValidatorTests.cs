using SmartSwitchRepair.Core.Inspection;
using SmartSwitchRepair.Core.Planning;
using SmartSwitchRepair.Core.Repair;
using SmartSwitchRepair.Core.Structure;
using SmartSwitchRepair.Core.Tests.Synthetic;
using Xunit;

namespace SmartSwitchRepair.Core.Tests.Repair;

/// <summary>Tests that wrong repairs are caught.</summary>
public sealed class RepairValidatorTests
{
    private readonly SyntheticIndex _index = DamageScenarios.Create(DamageScenario.InsideOneList);
    private readonly IndexStructure _structure;
    private readonly Cut _cut;

    public RepairValidatorTests()
    {
        var damaged = IndexInspector.Inspect(_index.Encrypted).DamagedPlaintextRanges;
        _structure = IndexStructureReader.Read(_index.Backup, damaged);
        _cut = CutPlanner.Plan(_index.Encrypted, _index.Backup, _structure, damaged).Cuts.Single();
    }

    [Fact]
    public void A_correct_repair_is_accepted() => Assert.Equal(ValidationResult.Valid, Validate(_cut));

    [Fact]
    public void Leaving_the_damage_in_is_caught() =>
        Assert.Equal(
            ValidationResult.WrongDecryption,
            Validate(new RepairedIndex(_index.Encrypted, _index.Backup)));

    [Theory]
    [InlineData(5)]
    [InlineData(20_000)]
    [InlineData(-1)]
    public void A_changed_byte_in_the_result_is_caught(int position)
    {
        var repaired = IndexBuilder.Build(_index.Encrypted, _index.Backup, [_cut]);
        repaired.Encrypted[position < 0 ? repaired.Encrypted.Length + position : position] ^= 1;

        Assert.Equal(ValidationResult.WrongDecryption, Validate(repaired));
    }

    [Fact]
    public void A_wrong_joined_block_is_caught() =>
        Assert.Equal(ValidationResult.WrongDecryption, Validate(_cut with { JoinedBlock = new byte[16] }));

    [Fact]
    public void Losing_a_category_is_caught()
    {
        var video = Array.FindIndex([.. _structure.Segments[1].Lists], list => list.Category == "VIDEO");
        var entry = _structure.Segments[1].Lists[video].Entries[3];
        var path = entry.Fields.Single(field => field.Name == "BackupFilePath").Value;
        var cuts = Enumerable.Range(0, 6)
            .Select(step => MoveTo(_cut.KeepUntil, (path.Start / 16 + step) * 16))
            .Select(cut => Validate(cut));

        Assert.All(cuts, result => Assert.NotEqual(ValidationResult.Valid, result));
    }

    [Fact]
    public void Every_moved_cut_is_either_correct_or_caught()
    {
        var accepted = 0;
        var caught = 0;

        for (var left = -40; left <= 0; left++)
        {
            for (var right = 0; right <= 40; right++)
            {
                var cut = MoveTo(_cut.KeepUntil + left * 16, _cut.ResumeAt + right * 16);
                var repaired = IndexBuilder.Build(_index.Encrypted, _index.Backup, [cut]);

                if (Validate(repaired) == ValidationResult.Valid)
                {
                    RepairedIndexAssert.IsCorrect(_index, repaired.Encrypted, 1);
                    accepted++;
                }
                else
                {
                    caught++;
                }
            }
        }

        Assert.True(accepted > 0);
        Assert.True(caught > accepted);
    }

    private Cut MoveTo(int keepUntil, int resumeAt)
    {
        var joined = new byte[16];

        for (var i = 0; i < 16; i++)
        {
            joined[i] = (byte)(_index.Backup[resumeAt + i]
                ^ _index.Encrypted[resumeAt + i]
                ^ _index.Encrypted[keepUntil + i]);
        }

        return new Cut(keepUntil, resumeAt, joined);
    }

    private ValidationResult Validate(Cut cut) =>
        Validate(IndexBuilder.Build(_index.Encrypted, _index.Backup, [cut]));

    private ValidationResult Validate(RepairedIndex repaired) =>
        RepairValidator.Validate(_index.Encrypted, _index.Backup, _structure, repaired);
}

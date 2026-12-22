using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartSwitchRepair.App.Services;
using SmartSwitchRepair.Core.Explanations;
using SmartSwitchRepair.Core.Placement;
using SmartSwitchRepair.Core.Repair;

namespace SmartSwitchRepair.App.ViewModels;

/// <summary>Repairs the index into a new folder after the user confirms.</summary>
public sealed partial class RepairViewModel : StepViewModel
{
    private const string IndexName = "SmartSwitchBackup.enc";

    private readonly IFileDialogs _dialogs;
    private readonly CheckViewModel _check;
    private readonly PhoneFileViewModel _phoneFile;
    private readonly FileRepairer _repairer;
    private readonly TimeProvider _time;
    private string _parentFolder;

    public RepairViewModel(
        IFileDialogs dialogs,
        CheckViewModel check,
        PhoneFileViewModel phoneFile,
        FileRepairer repairer,
        TimeProvider time,
        string parentFolder)
        : base(3, "Repair")
    {
        _dialogs = dialogs;
        _check = check;
        _phoneFile = phoneFile;
        _repairer = repairer;
        _time = time;
        _parentFolder = parentFolder;
        OutputFolder = NameNewFolder();
    }

    [ObservableProperty]
    public partial string OutputFolder { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<string> Incomplete { get; private set; } = [];

    public PlacementTarget? Target { get; private set; }

    public IReadOnlyList<string> NewFiles { get; } =
    [
        $"{IndexName}: the repaired index",
        $"{IndexName}.expected.json: its readable text. Private: it has account details and file names",
        $"{IndexName}.report.txt: a short report without personal data",
    ];

    public override void Reset()
    {
        base.Reset();
        Target = null;
        Incomplete = [];
        OutputFolder = NameNewFolder();
    }

    [RelayCommand]
    private async Task ChooseFolderAsync()
    {
        if (await _dialogs.PickFolderAsync("Choose where to save the new folder") is { } folder)
        {
            _parentFolder = folder;
            Restart();
        }
    }

    [RelayCommand]
    private Task RepairAsync() => RunAsync(async cancellation =>
    {
        Notice = null;

        var output = Path.Combine(OutputFolder, IndexName);
        var result = await Task.Run(
            () => _repairer.RepairAsync(_check.IndexPath!, _phoneFile.BackupPath!, output, cancellation),
            cancellation);
        var text = Explanation.Describe(result);

        if (result.Status != FileRepairStatus.Written)
        {
            Notice = new Notice(NoticeKind.Problem, "Nothing was written", text);
            return;
        }

        var index = result.Repair!.Index!;
        Target = await Task.Run(() => PlacementTarget.From(index), CancellationToken.None);
        Incomplete =
        [
            .. result.Repair!.IncompleteCategories.Select(category =>
                $"{category.Category}: {category.Kept} of {category.Declared} files are still listed"),
        ];
        Notice = new Notice(NoticeKind.Good, "Repaired", text);
        IsDone = true;
    });

    private string NameNewFolder() => Path.Combine(
        _parentFolder,
        string.Create(CultureInfo.InvariantCulture, $"SmartSwitchRepair {_time.GetLocalNow():yyyy-MM-dd HHmmss}"));
}

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SmartSwitchRepair.App.ViewModels;

/// <summary>Moves between the steps and keeps them in order.</summary>
public sealed partial class MainWindowViewModel : ObservableObject
{
    public MainWindowViewModel(IReadOnlyList<StepViewModel> steps)
    {
        Steps = steps;
        Current = steps[0];

        foreach (var step in steps)
        {
            step.Restarted += (_, _) => ResetAfter(step);
            step.PropertyChanged += (_, change) =>
            {
                if (change.PropertyName is nameof(StepViewModel.IsDone) or nameof(StepViewModel.IsBusy))
                {
                    Refresh();
                }
            };
        }

        Refresh();
    }

    public string Title { get; } = "SmartSwitchRepair";

    public IReadOnlyList<StepViewModel> Steps { get; }

    public bool HasNext => Index < Steps.Count - 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNext))]
    public partial StepViewModel Current { get; private set; }

    private int Index => Steps.TakeWhile(step => step != Current).Count();

    public Task StopAsync()
    {
        Current.CancelCommand.Execute(null);
        return Current.Running;
    }

    [RelayCommand(CanExecute = nameof(CanOpen))]
    private void Open(StepViewModel? step)
    {
        Current = step!;
        Refresh();
    }

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void Next() => Open(Steps[Index + 1]);

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void Back() => Open(Steps[Index - 1]);

    private bool CanOpen(StepViewModel? step) =>
        step is not null && !Current.IsBusy && Steps.TakeWhile(earlier => earlier != step).All(earlier => earlier.IsDone);

    private bool CanGoNext() => HasNext && CanOpen(Steps[Index + 1]);

    private bool CanGoBack() => Index > 0 && !Current.IsBusy;

    private void ResetAfter(StepViewModel changed)
    {
        foreach (var step in Steps.SkipWhile(step => step != changed).Skip(1))
        {
            step.Reset();
        }
    }

    private void Refresh()
    {
        foreach (var step in Steps)
        {
            step.IsCurrent = step == Current;
            step.CanOpen = CanOpen(step);
        }

        OpenCommand.NotifyCanExecuteChanged();
        NextCommand.NotifyCanExecuteChanged();
        BackCommand.NotifyCanExecuteChanged();
    }
}

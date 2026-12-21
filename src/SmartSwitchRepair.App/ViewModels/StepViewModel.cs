using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SmartSwitchRepair.App.ViewModels;

/// <summary>One step of the wizard, with its running work and result.</summary>
public abstract partial class StepViewModel(int number, string title) : ObservableObject
{
    private CancellationTokenSource? _cancellation;

    public event EventHandler? Restarted;

    public int Number { get; } = number;

    public string Title { get; } = title;

    public Task Running { get; private set; } = Task.CompletedTask;

    public Notice? LatestNotice { get; protected set; }

    [ObservableProperty]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    public partial bool IsDone { get; protected set; }

    [ObservableProperty]
    public partial bool IsCurrent { get; set; }

    [ObservableProperty]
    public partial bool CanOpen { get; set; }

    [ObservableProperty]
    public partial Notice? Notice { get; protected set; }

    public virtual void Reset()
    {
        IsDone = false;
        Notice = null;
    }

    protected Task RunAsync(Func<CancellationToken, Task> work) => Running = RunCoreAsync(work);

    protected void Restart()
    {
        Reset();
        Restarted?.Invoke(this, EventArgs.Empty);
    }

    partial void OnNoticeChanged(Notice? value) => LatestNotice = value;

    private async Task RunCoreAsync(Func<CancellationToken, Task> work)
    {
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        IsBusy = true;

        try
        {
            await work(cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            Notice = new Notice(NoticeKind.Info, "Cancelled", "Nothing was changed. You can try again.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Notice = new Notice(NoticeKind.Problem, "That did not work", error.Message);
        }
        finally
        {
            _cancellation = null;
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Cancel() => _cancellation?.Cancel();
}

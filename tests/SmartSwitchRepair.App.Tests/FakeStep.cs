using SmartSwitchRepair.App.ViewModels;

namespace SmartSwitchRepair.App.Tests;

/// <summary>A step controlled by a test.</summary>
internal sealed class FakeStep(int number) : StepViewModel(number, $"Step {number}")
{
    public void Finish() => IsDone = true;

    public void StartAgain() => Restart();

    public Task WorkAsync(Func<CancellationToken, Task> work) => RunAsync(work);
}

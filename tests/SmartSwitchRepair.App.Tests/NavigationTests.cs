using SmartSwitchRepair.App.ViewModels;
using Xunit;

namespace SmartSwitchRepair.App.Tests;

/// <summary>Tests moving between steps.</summary>
public sealed class NavigationTests
{
    private readonly FakeStep _first = new(1);
    private readonly FakeStep _second = new(2);
    private readonly FakeStep _third = new(3);
    private readonly MainWindowViewModel _wizard;

    public NavigationTests() => _wizard = new MainWindowViewModel([_first, _second, _third]);

    [Fact]
    public void An_unfinished_step_blocks_every_later_step()
    {
        _second.Finish();

        Assert.False(_wizard.NextCommand.CanExecute(null));
        Assert.False(_wizard.OpenCommand.CanExecute(_second));
        Assert.False(_wizard.OpenCommand.CanExecute(_third));
        Assert.False(_wizard.BackCommand.CanExecute(null));
    }

    [Fact]
    public void Finished_steps_can_be_walked_in_both_directions()
    {
        _first.Finish();
        _wizard.NextCommand.Execute(null);
        _second.Finish();
        _wizard.NextCommand.Execute(null);

        Assert.Same(_third, _wizard.Current);
        Assert.False(_wizard.HasNext);

        _wizard.BackCommand.Execute(null);
        Assert.Same(_second, _wizard.Current);

        _wizard.OpenCommand.Execute(_first);
        Assert.True(_first.IsCurrent);
        Assert.False(_second.IsCurrent);
    }

    [Fact]
    public void Changing_a_step_clears_only_the_later_ones()
    {
        _first.Finish();
        _second.Finish();
        _third.Finish();

        _second.StartAgain();

        Assert.True(_first.IsDone);
        Assert.False(_second.IsDone);
        Assert.False(_third.IsDone);
    }

    [Fact]
    public async Task Cancelling_running_work_leaves_a_usable_step()
    {
        _first.Finish();
        var work = _first.WorkAsync(token => Task.Delay(Timeout.Infinite, token));

        Assert.True(_first.IsBusy);
        Assert.False(_wizard.NextCommand.CanExecute(null));

        await _wizard.StopAsync();
        await work;

        Assert.False(_first.IsBusy);
        Assert.Equal("Cancelled", _first.Notice?.Title);
        Assert.True(_wizard.NextCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_file_error_is_shown_and_the_step_stays_usable()
    {
        await _first.WorkAsync(_ => throw new IOException("The drive is gone."));

        Assert.False(_first.IsBusy);
        Assert.Equal("The drive is gone.", _first.Notice?.Text);
    }
}

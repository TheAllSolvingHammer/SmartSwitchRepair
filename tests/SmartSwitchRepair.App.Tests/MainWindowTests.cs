using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SmartSwitchRepair.App.Services;
using SmartSwitchRepair.App.ViewModels;
using SmartSwitchRepair.App.Views;
using Xunit;

namespace SmartSwitchRepair.App.Tests;

/// <summary>Tests the main window.</summary>
public sealed class MainWindowTests
{
    [AvaloniaFact]
    public void Main_window_opens_on_the_first_step()
    {
        var window = new MainWindow { DataContext = Wizard.Create(new FakeFileDialogs(), TimeProvider.System, "output") };

        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("SmartSwitchRepair", window.Title);
        Assert.Single(window.GetVisualDescendants().OfType<CheckView>());
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Text_wraps_on_every_step(int step)
    {
        var wizard = Wizard.Create(new FakeFileDialogs(), TimeProvider.System, "output");
        var window = new MainWindow { DataContext = new MainWindowViewModel([wizard.Steps[step]]) };

        window.Show();
        Dispatcher.UIThread.RunJobs();

        var view = window.GetVisualDescendants().OfType<UserControl>().Single();
        Assert.All(
            view.GetVisualDescendants().OfType<TextBlock>().Where(text => text is not AccessText),
            text => Assert.Equal(TextWrapping.Wrap, text.TextWrapping));
    }

    [AvaloniaFact]
    public async Task A_new_result_is_scrolled_into_view()
    {
        var dialogs = new FakeFileDialogs { Folder = Path.GetTempPath() };
        var wizard = Wizard.Create(dialogs, TimeProvider.System, "output");
        var check = (CheckViewModel)wizard.Current;
        var window = new MainWindow { DataContext = wizard, Width = 620, Height = 200, MinHeight = 0 };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        await check.ChooseFolderCommand.ExecuteAsync(null);
        Dispatcher.UIThread.RunJobs();

        Assert.True(window.GetVisualDescendants().OfType<ScrollViewer>().First().Offset.Y > 0);
    }

    [AvaloniaFact]
    public void Finish_appears_on_the_last_step_and_closes_the_app()
    {
        var first = new FakeStep(1);
        var wizard = new MainWindowViewModel([first, new FakeStep(2)]);
        var window = new MainWindow { DataContext = wizard };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var finish = window.FindControl<Button>("FinishButton")!;
        Assert.False(finish.IsVisible);

        first.Finish();
        wizard.NextCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        Assert.True(finish.IsVisible);

        finish.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.False(window.IsVisible);
    }

    [AvaloniaFact]
    public void The_title_bar_follows_the_theme()
    {
        var titleBar = new FakeTitleBar();
        var window = new MainWindow { RequestedThemeVariant = ThemeVariant.Dark };
        window.Show();

        TitleBarTheme.Follow(window, titleBar);
        Assert.True(titleBar.IsDark);

        window.RequestedThemeVariant = ThemeVariant.Light;
        Assert.False(titleBar.IsDark);
    }

    [AvaloniaFact]
    public void The_window_has_the_logo() => Assert.NotNull(new MainWindow().Icon);

    [AvaloniaFact]
    public async Task Closing_during_work_cancels_it_first()
    {
        var step = new FakeStep(1);
        var window = new MainWindow { DataContext = new MainWindowViewModel([step]) };
        var closed = new TaskCompletionSource();
        window.Closed += (_, _) => closed.SetResult();
        window.Show();
        var work = step.WorkAsync(token => Task.Delay(Timeout.Infinite, token));

        window.Close();
        await closed.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.True(work.IsCompleted);
        Assert.False(step.IsBusy);
    }
}

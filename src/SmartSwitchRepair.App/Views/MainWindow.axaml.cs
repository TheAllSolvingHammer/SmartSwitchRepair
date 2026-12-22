using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SmartSwitchRepair.App.ViewModels;

namespace SmartSwitchRepair.App.Views;

/// <summary>The main window.</summary>
public sealed partial class MainWindow : Window
{
    private MainWindowViewModel? _wizard;
    private Button? _lastButton;

    public MainWindow()
    {
        InitializeComponent();
        StepContent.AddHandler(GotFocusEvent, (_, change) => _lastButton = change.Source as Button, handledEventsToo: true);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (DataContext is not MainWindowViewModel wizard || wizard == _wizard)
        {
            return;
        }

        _wizard = wizard;
        wizard.PropertyChanged += (_, change) => FocusAfter(change, nameof(MainWindowViewModel.Current));

        foreach (var step in wizard.Steps)
        {
            step.PropertyChanged += (_, change) =>
            {
                FocusAfter(change, nameof(StepViewModel.IsBusy));

                if (change.PropertyName == nameof(StepViewModel.IsBusy) && !step.IsBusy)
                {
                    Dispatcher.UIThread.Post(() => ShowNotice(step.LatestNotice), DispatcherPriority.Background);
                }
            };
        }
    }

    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);

        if (_wizard is { Current.IsBusy: true } wizard)
        {
            e.Cancel = true;
            await wizard.StopAsync();
            Close();
        }
    }

    private void Finish(object? sender, RoutedEventArgs e) => Close();

    private void FocusAfter(PropertyChangedEventArgs change, string property)
    {
        if (change.PropertyName == property)
        {
            Dispatcher.UIThread.Post(FocusNextControl, DispatcherPriority.Loaded);
        }
    }

    private void ShowNotice(Notice? notice)
    {
        if (notice is not null)
        {
            StepContent.GetVisualDescendants().OfType<Border>()
                .FirstOrDefault(border => border.Classes.Contains("notice") && border.DataContext == (object)notice)
                ?.BringIntoView();
        }
    }

    private void FocusNextControl()
    {
        if (_wizard is { Current.IsBusy: true })
        {
            return;
        }

        var buttons = StepContent.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyEnabled);

        var target = NextButton.IsEffectivelyEnabled && NextButton.IsVisible ? NextButton
            : _wizard is { HasNext: false } ? buttons.FirstOrDefault(button => button == _lastButton) ?? buttons.FirstOrDefault()
            : buttons.FirstOrDefault();

        target?.Focus(NavigationMethod.Tab);
    }
}

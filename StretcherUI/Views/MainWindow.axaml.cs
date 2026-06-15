using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using StretcherUI.ViewModels;

namespace StretcherUI.Views;

/// <summary>
///     Main application window hosting the overall layout and active content.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>
    ///     Initializes the main window and loads its XAML components.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();

        // On losing activation (e.g. alt-tab) a key-up may never arrive, so all latched
        // inputs are cleared.
        Deactivated += (_, _) => (DataContext as MainWindowViewModel)?.ReleaseAllInputs();

        Opened += (_, _) => Dispatcher.UIThread.Post(
            () => (DataContext as MainWindowViewModel)?.NotifyStartupIssues(),
            DispatcherPriority.Background);
    }

    /// <summary>
    ///     Routes key presses to the Home-tab shortcut dispatch. Listening at the window level
    ///     ensures keys are received regardless of which child control has focus.
    /// </summary>
    /// <param name="e">Keyboard event data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // A control (e.g. a button or the Settings keybind overlay) already consumed the key.
        if (e.Handled) return;

        // Prevent stealing keys while the user is typing in a text field.
        if (FocusManager?.GetFocusedElement() is TextBox) return;

        if (DataContext is MainWindowViewModel viewModel && viewModel.TryHandleKey(e.Key, isPressed: true))
            e.Handled = true;
    }

    /// <summary>
    ///     Routes key releases to the shortcut dispatch so held-state (fire-once debounce) is cleared.
    /// </summary>
    /// <param name="e">Keyboard event data.</param>
    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (DataContext is MainWindowViewModel viewModel)
            viewModel.TryHandleKey(e.Key, isPressed: false);
    }
}

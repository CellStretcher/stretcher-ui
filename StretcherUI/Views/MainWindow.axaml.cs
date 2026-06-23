using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using StretcherUI.ViewModels;
using StretcherUI.Views.Components.Editor;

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

        // Tunnel so the window sees the press before a child control consumes it; lets a
        // click on blank space release a focused text field.
        AddHandler(PointerPressedEvent, OnWindowPointerPressed, RoutingStrategies.Tunnel);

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

        // Escape or Enter leaves a focused text field so the user can commit the
        // value and resume keyboard shortcuts without reaching for the mouse.
        if (e.Key is Key.Escape or Key.Enter && FocusManager?.GetFocusedElement() is TextBox)
        {
            RootPanel.Focus();
            e.Handled = true;
            return;
        }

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

    /// <summary>
    ///     Releases a focused text field when the user presses outside of any form control,
    ///     so clicking blank space commits and leaves the field.
    /// </summary>
    /// <param name="sender">The event source (unused).</param>
    /// <param name="e">Pointer event data.</param>
    private void OnWindowPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (FocusManager?.GetFocusedElement() is not TextBox) 
            return;
        
        if (StepDragHelper.IsInteractiveControl(e.Source)) 
            return;

        RootPanel.Focus();
    }
}

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using StretcherUI.ViewModels;

namespace StretcherUI.Views;

/// <summary>
///     User control that renders the settings tab content.
/// </summary>
public partial class SettingsView : UserControl
{
    /// <summary>
    ///     Initializes the settings view and loads its XAML components.
    /// </summary>
    public SettingsView()
    {
        InitializeComponent();
    }

    /// <summary>
    ///     Starts keybind capture for the shortcut row whose picker button was clicked.
    /// </summary>
    /// <param name="sender">The picker button that triggered the event.</param>
    /// <param name="e">Routed click event data.</param>
    private void ShortcutBindButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel settingsViewModel || sender is not Control
            {
                DataContext: ShortcutItemViewModel shortcut
            })
            return;

        settingsViewModel.BeginShortcutBinding(shortcut);
        FocusBindingOverlay();
        e.Handled = true;
    }

    /// <summary>
    ///     Handles clicks on a shortcut's clear button. Executes clear command
    ///     and marks the event handled so it does not bubble up to the picker button
    ///     and open the bind menu.
    /// </summary>
    /// <param name="sender">The clear button that was clicked.</param>
    /// <param name="e">Routed click event data.</param>
    private void ShortcutClearButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Command: { } command } button && command.CanExecute(button.CommandParameter))
            command.Execute(button.CommandParameter);

        e.Handled = true;
    }

    /// <summary>
    ///     Starts controller-binding capture for the shortcut row whose controller picker was clicked.
    ///     The captured input is delivered to the view model by the gamepad manager.
    /// </summary>
    /// <param name="sender">The picker button that triggered the event.</param>
    /// <param name="e">Routed click event data.</param>
    private void ControllerBindButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel settingsViewModel || sender is not Control
            {
                DataContext: ShortcutItemViewModel shortcut
            })
            return;

        settingsViewModel.BeginControllerBinding(shortcut);
        FocusBindingOverlay();
        e.Handled = true;
    }

    /// <summary>
    ///     Handles key input while the binding overlay is active.
    /// </summary>
    /// <param name="sender">The overlay receiving keyboard input.</param>
    /// <param name="e">Keyboard event data.</param>
    private void BindingOverlay_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not SettingsViewModel { IsBindingInProgress: true } settingsViewModel)
            return;

        if (e.Key == Key.Escape)
        {
            settingsViewModel.CancelShortcutBinding();
            e.Handled = true;
            return;
        }

        if (settingsViewModel.ApplyShortcutBinding(e.Key))
            e.Handled = true;
    }

    /// <summary>
    ///     Keeps keyboard focus on the overlay so the next key press can be captured.
    /// </summary>
    /// <param name="sender">The overlay handling the pointer event.</param>
    /// <param name="e">Pointer event data.</param>
    private void BindingOverlay_OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        FocusBindingOverlay();
        e.Handled = true;
    }

    /// <summary>
    ///     Schedules focus on the keybind overlay on the UI thread input priority.
    /// </summary>
    private void FocusBindingOverlay()
    {
        Dispatcher.UIThread.Post(() => BindingOverlay.Focus(), DispatcherPriority.Input);
    }
}
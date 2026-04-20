using Avalonia.Controls;
using Avalonia.Input;
using StretcherUI.ViewModels;

// ReSharper disable UnusedMember.Local
// Rider does not account that these event handlers are wired up to XAML-defined events, so they appear unused in code analysis.

namespace StretcherUI.Views.Components.Editor;

/// <summary>
///     Editor tile that renders a <see cref="ViewModels.StretchItemViewModel"/> as a colored
///     block with fields for the stretch amount and ramp duration. Acts as a drag source so
///     the user can reorder the step or move it between containers.
/// </summary>
public partial class StretchItemView : UserControl
{
    /// <summary>
    ///     Per-view press-origin tracker for the drag gesture.
    /// </summary>
    private readonly StepDragGesture _drag = new();

    /// <summary>
    ///     Initializes the view and loads its XAML-defined visual tree.
    /// </summary>
    public StretchItemView() => InitializeComponent();

    /// <summary>
    ///     Arms the drag gesture on a left-button press.
    /// </summary>
    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
        => _drag.HandlePressed(e, this);

    /// <summary>
    ///     Promotes the armed press into a drag once past the threshold.
    /// </summary>
    private async void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (DataContext is not StepItemViewModel vm) return;
        await _drag.HandleMovedAsync(e, this, vm, Bounds.Width, Bounds.Height);
    }

    /// <summary>
    ///     Disarms the gesture so a stray later move can't start a drag.
    /// </summary>
    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
        => _drag.HandleReleased();
}

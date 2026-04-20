using Avalonia.Controls;
using Avalonia.Input;
using StretcherUI.ViewModels;

// ReSharper disable UnusedMember.Local
// Rider does not account that these event handlers are wired up to XAML-defined events, so they appear unused in code analysis.

namespace StretcherUI.Views.Components.Editor;

/// <summary>
///     Editor tile that renders a <see cref="ViewModels.LoopItemViewModel"/> as a bracket-shaped
///     container: colored header with the iteration count, a left spine, a drop area for
///     nested child steps, and a bottom arm. The header acts as the loop's drag handle; the
///     body is a drop target for nested children.
/// </summary>
public partial class LoopItemView : UserControl
{
    /// <summary>
    ///     Per-view press-origin tracker for the header drag gesture.
    /// </summary>
    private readonly StepDragGesture _drag = new();

    /// <summary>
    ///     Initializes the view and loads its XAML-defined visual tree.
    /// </summary>
    public LoopItemView() => InitializeComponent();

    /// <summary>
    ///     Arms the drag gesture on a header press.
    /// </summary>
    private void OnHeaderPointerPressed(object? sender, PointerPressedEventArgs e)
        => _drag.HandlePressed(e, this);

    /// <summary>
    ///     Promotes the armed press into a drag once past the threshold.
    /// </summary>
    private async void OnHeaderPointerMoved(object? sender, PointerEventArgs e)
    {
        if (DataContext is not StepItemViewModel vm) return;
        await _drag.HandleMovedAsync(e, this, vm, Bounds.Width, Bounds.Height);
    }

    /// <summary>
    ///     Disarms the gesture so a stray later move can't start a drag.
    /// </summary>
    private void OnHeaderPointerReleased(object? sender, PointerReleasedEventArgs e)
        => _drag.HandleReleased();

    /// <summary>
    ///     Routes drag-over on the loop body to the shared drop-target logic.
    /// </summary>
    private void OnChildrenDragOver(object? sender, DragEventArgs e)
    {
        if (DataContext is not IStepContainer host) return;
        EditorDropTarget.HandleDragOver(ChildrenItems, host, e);
    }

    /// <summary>
    ///     Routes drop on the loop body to the shared drop-target logic.
    /// </summary>
    private void OnChildrenDrop(object? sender, DragEventArgs e)
    {
        if (DataContext is not IStepContainer host) return;
        EditorDropTarget.HandleDrop(host, e);
    }
}

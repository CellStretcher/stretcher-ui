using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using StretcherUI.ViewModels;

namespace StretcherUI.Views.Components.Editor;

/// <summary>
///     Per-view drag-gesture state for step drag sources. Encapsulates the press-origin
///     tracking, threshold check, interactive-control guard, and call into
///     <see cref="EditorDragSource.StartAsync"/>.
/// </summary>
internal sealed class StepDragGesture
{
    private Point? _pressOrigin;

    /// <summary>
    ///     Records the press origin when the gesture should be armed. No-op when the press
    ///     isn't left-button or originates inside an interactive child control (e.g. a
    ///     <see cref="TextBox"/> or <see cref="NumericUpDown"/>).
    /// </summary>
    public void HandlePressed(PointerPressedEventArgs e, Visual referenceFrame)
    {
        if (!e.GetCurrentPoint(referenceFrame).Properties.IsLeftButtonPressed) return;
        if (StepDragHelper.IsInteractiveControl(e.Source)) return;
        _pressOrigin = e.GetPosition(referenceFrame);
    }

    /// <summary>
    ///     Promotes the armed press into a drag once the pointer has crossed the threshold
    ///     while the left button is still held.
    /// </summary>
    public async Task HandleMovedAsync(
        PointerEventArgs e,
        Visual referenceFrame,
        StepItemViewModel vm,
        double ghostWidth,
        double ghostHeight)
    {
        if (_pressOrigin is not { } origin) return;
        if (!e.GetCurrentPoint(referenceFrame).Properties.IsLeftButtonPressed)
        {
            _pressOrigin = null;
            return;
        }
        if (!StepDragHelper.IsBeyondThreshold(origin, e.GetPosition(referenceFrame))) return;
        _pressOrigin = null;

        await EditorDragSource.StartAsync(e, vm, ghostWidth, ghostHeight);
    }

    /// <summary>
    ///     Clears the armed press so a release without a matching move doesn't leave the
    ///     gesture primed to start a drag on the next unrelated move event.
    /// </summary>
    public void HandleReleased() => _pressOrigin = null;
}

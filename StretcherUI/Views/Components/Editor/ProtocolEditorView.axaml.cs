using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using StretcherUI.Models.Editor;
using StretcherUI.ViewModels;

// ReSharper disable UnusedMember.Local
// Rider does not account that these event handlers are wired up to XAML-defined events, so they appear unused in code analysis.

namespace StretcherUI.Views.Components.Editor;

/// <summary>
///     Drag-and-drop editor pane that hosts the step-type palette and the editable protocol
///     step sequence. Wires drag-source behavior on the palette borders and drop-target
///     behavior on the top-level step list and the trash zone, plus auto-scroll on the
///     enclosing <see cref="ScrollViewer"/> while a drag is in progress.
/// </summary>
public partial class ProtocolEditorView : UserControl
{
    /// <summary>
    ///     Pixel distance from the viewport edge within which a drag triggers auto-scroll.
    /// </summary>
    private const double AutoScrollEdge = 30.0;

    /// <summary>
    ///     Pixels scrolled per <c>DragOver</c> event when the cursor is inside the auto-scroll
    ///     edge band.
    /// </summary>
    private const double AutoScrollStep = 12.0;

    /// <summary>
    ///     Cursor position when the user pressed on a palette border; null when no gesture is
    ///     in progress. Per-event-handler state is fine here because only one palette item can
    ///     be pressed at a time.
    /// </summary>
    private Point? _palettePressOrigin;

    /// <summary>
    ///     Initializes the protocol editor view and loads its XAML components, then wires the
    ///     auto-scroll handler onto the <see cref="ScrollViewer"/>.
    /// </summary>
    public ProtocolEditorView()
    {
        InitializeComponent();
        // Attach to the UserControl root so we catch DragOver events from every drop target
        // in the editor tree
        AddHandler(DragDrop.DragOverEvent, OnEditorScrollDragOver, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    /// <summary>
    ///     Pushes the latest scroll extent/viewport/offset out to the external
    ///     <see cref="ScrollBar"/>s and hides each one when its axis isn't scrollable.
    /// </summary>
    private void OnEditorScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        SyncScrollBars();
    }

    /// <summary>
    ///     Copies current extent/viewport/offset from the inner <see cref="ScrollViewer"/>
    ///     onto the two external <see cref="ScrollBar"/>s and hides each bar when its axis
    ///     isn't scrollable, so the bars stay visually in lockstep with content size and
    ///     programmatic scrolling.
    /// </summary>
    private void SyncScrollBars()
    {
        var maxX = Math.Max(0, EditorScroll.Extent.Width - EditorScroll.Viewport.Width);
        var maxY = Math.Max(0, EditorScroll.Extent.Height - EditorScroll.Viewport.Height);

        EditorVScrollBar.Minimum = 0;
        EditorVScrollBar.Maximum = maxY;
        EditorVScrollBar.ViewportSize = EditorScroll.Viewport.Height;
        EditorVScrollBar.Value = EditorScroll.Offset.Y;
        EditorVScrollBar.IsVisible = maxY > 0;

        EditorHScrollBar.Minimum = 0;
        EditorHScrollBar.Maximum = maxX;
        EditorHScrollBar.ViewportSize = EditorScroll.Viewport.Width;
        EditorHScrollBar.Value = EditorScroll.Offset.X;
        EditorHScrollBar.IsVisible = maxX > 0;
    }

    /// <summary>
    ///     Forwards the user's drag of the external vertical scrollbar back into the
    ///     <see cref="ScrollViewer"/>'s <c>Offset.Y</c>.
    /// </summary>
    private void OnEditorVerticalScroll(object? sender, ScrollEventArgs e)
    {
        EditorScroll.Offset = new Vector(EditorScroll.Offset.X, e.NewValue);
    }

    /// <summary>
    ///     Forwards the user's drag of the external horizontal scrollbar back into the
    ///     <see cref="ScrollViewer"/>'s <c>Offset.X</c>.
    /// </summary>
    private void OnEditorHorizontalScroll(object? sender, ScrollEventArgs e)
    {
        EditorScroll.Offset = new Vector(e.NewValue, EditorScroll.Offset.Y);
    }

    /// <summary>
    ///     Records the starting cursor position on a left-button press over a palette tile so
    ///     a subsequent pointer move past the drag threshold can spawn a palette drag.
    /// </summary>
    private void OnPalettePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Border) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _palettePressOrigin = e.GetPosition(this);
    }

    /// <summary>
    ///     Starts a palette drag once the pointer has crossed the drag threshold while still
    ///     pressed over the same tile.
    /// </summary>
    private async void OnPalettePointerMoved(object? sender, PointerEventArgs e)
    {
        if (_palettePressOrigin is not { } origin) return;
        if (sender is not Border border) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _palettePressOrigin = null;
            return;
        }
        var current = e.GetPosition(this);
        if (!StepDragHelper.IsBeyondThreshold(origin, current)) return;
        _palettePressOrigin = null;

        // Reject palette drags when no protocol is active — there's nowhere to drop them.
        if (DataContext is IStepContainer { Editor.ActiveProtocol: null }) return;

        if (border.Tag is not string tag) return;
        if (!Enum.TryParse<StepKind>(tag, out var kind)) return;

        await EditorDragSource.StartPaletteAsync(e, kind);
    }

    /// <summary>
    ///     Clears the pending palette press origin so a release without a matching drag-start
    ///     doesn't leave the control primed to start a drag on the next unrelated move event.
    /// </summary>
    private void OnPalettePointerReleased(object? sender, PointerReleasedEventArgs e) => _palettePressOrigin = null;

    /// <summary>
    ///     Routes <c>DragOver</c> events on the top-level step list to the shared drop-target
    ///     logic so cursor-driven placeholder updates work identically to nested loop bodies.
    /// </summary>
    private void OnStepsDragOver(object? sender, DragEventArgs e)
    {
        if (DataContext is not IStepContainer host) return;
        EditorDropTarget.HandleDragOver(StepsItems, host, e);
    }

    /// <summary>
    ///     Routes <c>Drop</c> events on the top-level step list to the shared drop-target
    ///     logic, inserting the dropped step into the active protocol's top-level steps.
    /// </summary>
    private void OnStepsDrop(object? sender, DragEventArgs e)
    {
        if (DataContext is not IStepContainer host) return;
        EditorDropTarget.HandleDrop(host, e);
    }

    /// <summary>
    ///     Forwards trash-zone <c>DragOver</c> events to the shared handler and toggles an
    ///     <c>over</c> CSS class so the zone can highlight when a valid drag is hovering.
    /// </summary>
    private void OnTrashDragOver(object? sender, DragEventArgs e)
    {
        EditorDropTarget.HandleTrashDragOver(e);
        if (sender is Border border && e.DragEffects == DragDropEffects.Move)
            border.Classes.Add("over");
    }

    /// <summary>
    ///     Removes the trash zone's <c>over</c> highlight class when the cursor leaves it
    ///     without dropping.
    /// </summary>
    private void OnTrashDragLeave(object? sender, DragEventArgs e)
    {
        if (sender is Border border) border.Classes.Remove("over");
    }

    /// <summary>
    ///     Clears the trash zone's <c>over</c> highlight class and delegates the actual
    ///     deletion to the shared drop-target handler.
    /// </summary>
    private void OnTrashDrop(object? sender, DragEventArgs e)
    {
        if (sender is Border border) border.Classes.Remove("over");
        EditorDropTarget.HandleTrashDrop(e);
    }

    /// <summary>
    ///     Auto-scrolls the editor's <see cref="ScrollViewer"/> when a drag cursor hovers
    ///     within <see cref="AutoScrollEdge"/> pixels of any viewport edge, nudging the
    ///     offset by <see cref="AutoScrollStep"/> per event.
    /// </summary>
    private void OnEditorScrollDragOver(object? sender, DragEventArgs e)
    {
        var cursor = e.GetPosition(EditorScroll);
        var width = EditorScroll.Bounds.Width;
        var height = EditorScroll.Bounds.Height;
        var dx = 0.0;
        var dy = 0.0;

        if (cursor.X < AutoScrollEdge) dx = -AutoScrollStep;
        else if (cursor.X > width - AutoScrollEdge) dx = AutoScrollStep;

        if (cursor.Y < AutoScrollEdge) dy = -AutoScrollStep;
        else if (cursor.Y > height - AutoScrollEdge) dy = AutoScrollStep;

        if (dx == 0 && dy == 0) return;
        EditorScroll.Offset = ClampOffset(EditorScroll.Offset + new Vector(dx, dy));
    }

    /// <summary>
    ///     Clamps a scroll offset so neither axis can be dragged below zero or past the
    ///     max scrollable distance, guarding auto-scroll from pushing the content out of view.
    /// </summary>
    private Vector ClampOffset(Vector offset)
    {
        var maxX = Math.Max(0, EditorScroll.Extent.Width - EditorScroll.Viewport.Width);
        var maxY = Math.Max(0, EditorScroll.Extent.Height - EditorScroll.Viewport.Height);
        var x = Math.Max(0, Math.Min(offset.X, maxX));
        var y = Math.Max(0, Math.Min(offset.Y, maxY));
        return new Vector(x, y);
    }
}

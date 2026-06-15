using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using StretcherUI.Models.Editor;
using StretcherUI.Models.Protocol;
using StretcherUI.ViewModels;

namespace StretcherUI.Views.Components.Editor;

/// <summary>
///     Shared drop-target logic for the editor's step containers (top-level
///     <see cref="ProtocolEditorViewModel"/> and each <see cref="LoopItemViewModel"/>).
///     Centralizes slot-index computation, placeholder migration across containers, and the
///     same-container insert-index adjustment that a swap requires after the source is removed.
/// </summary>
internal static class EditorDropTarget
{
    /// <summary>
    ///     Handles a <c>DragOver</c> event on a step container. Computes the target slot
    ///     under the cursor, migrates the drop placeholder into this container at that slot, and rejects
    ///     the drop with <see cref="DragDropEffects.None"/> when it would create a cycle.
    /// </summary>
    public static void HandleDragOver(ItemsControl items, IStepContainer host, DragEventArgs e)
    {
        var payload = e.DataTransfer.Contains(StepDragPayload.Format) ? StepDragPayload.Current : null;
        if (payload is null || host.Editor.ActiveProtocol is null || payload.Source is not null && WouldCreateCycle(payload.Source, host))
        {
            e.DragEffects = DragDropEffects.None;
            return;
        }

        var targetSlot = ComputeSlotIndex(items, host, e);

        if (payload.PlaceholderHost is { } previousHost && !ReferenceEquals(previousHost, host))
            previousHost.RemovePlaceholder();

        host.EnsurePlaceholderAt(targetSlot, payload.GhostWidth, payload.GhostHeight);
        payload.PlaceholderHost = host;
        e.DragEffects = DragDropEffects.Move;
        e.Handled = true;
    }

    /// <summary>
    ///     Handles a <c>Drop</c> event on a step container. Replaces the drop placeholder
    ///     with the actual step VM — either the moved <see cref="StepDragPayload.Source"/>
    ///     (after removing it from its origin container) or a freshly spawned VM for a palette
    ///     drag.
    /// </summary>
    public static void HandleDrop(IStepContainer host, DragEventArgs e)
    {
        var payload = e.DataTransfer.Contains(StepDragPayload.Format) ? StepDragPayload.Current : null;
        if (payload is null || host.Editor.ActiveProtocol is null)
        {
            e.DragEffects = DragDropEffects.None;
            return;
        }

        var placeholderIndex = host.IndexOfPlaceholder();
        if (placeholderIndex < 0)
        {
            e.DragEffects = DragDropEffects.None;
            return;
        }

        host.Items.RemoveAt(placeholderIndex);
        payload.PlaceholderHost = null;

        if (payload.Source is { } source)
        {
            if (WouldCreateCycle(source, host))
            {
                e.DragEffects = DragDropEffects.None;
                return;
            }

            var src = source.Parent;
            if (src is null)
            {
                e.DragEffects = DragDropEffects.None;
                return;
            }

            var sourceIndex = src.Items.IndexOf(source);
            if (sourceIndex < 0)
            {
                e.DragEffects = DragDropEffects.None;
                return;
            }

            var insertIndex = placeholderIndex;
            if (ReferenceEquals(src, host) && sourceIndex < insertIndex) insertIndex--;

            src.RemoveAt(sourceIndex);
            host.InsertAt(insertIndex, source);
        }
        else if (payload.PaletteKind is { } kind)
        {
            var step = CreateStep(kind, host.Editor);
            var vm = StepItemViewModel.Create(step, host.Editor);
            host.InsertAt(placeholderIndex, vm);
        }

        e.DragEffects = DragDropEffects.Move;
        e.Handled = true;
    }

    /// <summary>
    ///     Drops the source from its current container without re-inserting elsewhere.
    ///     Used by the trash zone. Palette drags (no source) are silently ignored.
    /// </summary>
    public static void HandleTrashDrop(DragEventArgs e)
    {
        var payload = e.DataTransfer.Contains(StepDragPayload.Format) ? StepDragPayload.Current : null;
        if (payload is null)
        {
            e.DragEffects = DragDropEffects.None;
            return;
        }

        payload.PlaceholderHost?.RemovePlaceholder();
        payload.PlaceholderHost = null;

        if (payload.Source is not { } source) { e.DragEffects = DragDropEffects.None; return; }
        var src = source.Parent;
        if (src is null) { e.DragEffects = DragDropEffects.None; return; }
        var index = src.Items.IndexOf(source);
        if (index < 0) { e.DragEffects = DragDropEffects.None; return; }

        src.RemoveAt(index);
        e.DragEffects = DragDropEffects.Move;
        e.Handled = true;
    }

    /// <summary>
    ///     Surface a Move effect on trash <c>DragOver</c> when a draggable step is over the
    ///     zone, otherwise None.
    /// </summary>
    public static void HandleTrashDragOver(DragEventArgs e)
    {
        var payload = e.DataTransfer.Contains(StepDragPayload.Format) ? StepDragPayload.Current : null;
        e.DragEffects = payload?.Source is not null ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    /// <summary>
    ///     Computes the prospective insert position under the cursor as a real-list slot
    ///     (0 = before first item, n = after last).
    /// </summary>
    private static int ComputeSlotIndex(ItemsControl items, IStepContainer host, DragEventArgs e)
    {
        var cursor = e.GetPosition(items);
        var realCount = 0;
        for (var i = 0; i < host.Items.Count; i++)
        {
            if (host.Items[i] is DropPlaceholderViewModel) continue;
            var container = items.ContainerFromIndex(i);
            if (container is null) { realCount++; continue; }
            var topLeft = container.TranslatePoint(new Point(0, 0), items) ?? new Point(0, container.Bounds.Y);
            var midpoint = topLeft.Y + container.Bounds.Height / 2;
            if (cursor.Y < midpoint) return realCount;
            realCount++;
        }
        return realCount;
    }

    /// <summary>
    ///     True when dropping <paramref name="source"/> into <paramref name="host"/> would
    ///     create a cycle — i.e. the source is a Loop and the target is somewhere inside the
    ///     source's own subtree (or the source itself).
    /// </summary>
    private static bool WouldCreateCycle(StepItemViewModel source, IStepContainer host)
    {
        if (source is not LoopItemViewModel loop) return false;
        if (ReferenceEquals(loop, host)) return true;
        return host is StepItemViewModel hostVm && loop.ContainsRecursively(hostVm);
    }

    /// <summary>
    ///     Builds a fresh <see cref="ProtocolStep"/> with sensible defaults for the given
    ///     palette <paramref name="kind"/>.
    /// </summary>
    private static ProtocolStep CreateStep(StepKind kind, EditorViewModel editor) => kind switch
    {
        StepKind.Stretch => new StretchStep
        {
            Amount = 100,
            DurationValue = 1000,
            DurationKind = DurationKind.Time,
            IsBalancedStretching = editor.AppContext.ConfigManager.Config.AlwaysStretchBalanced
        },
        StepKind.Wait => new WaitStep { Duration = 500 },
        StepKind.Loop => new LoopStep { Iterations = 2, Children = [] },
        _ => throw new NotSupportedException($"Unknown step kind: {kind}")
    };
}

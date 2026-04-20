using System;
using System.Threading.Tasks;
using Avalonia.Input;
using Serilog;
using StretcherUI.Models.Editor;
using StretcherUI.ViewModels;

namespace StretcherUI.Views.Components.Editor;

/// <summary>
///     Shared drag-source entry points for the protocol editor.
/// </summary>
internal static class EditorDragSource
{
    /// <summary>
    ///     Starts a drag for an existing step. The source is dimmed in place via
    ///     <see cref="StepItemViewModel.IsBeingDragged"/> while the drag runs; the
    ///     <see cref="StepDragPayload.PlaceholderHost"/> tracker is consulted on completion to
    ///     guarantee any container's placeholder is removed even when the user cancels with Esc.
    /// </summary>
    public static async Task StartAsync(
        PointerEventArgs e,
        StepItemViewModel source,
        double ghostWidth,
        double ghostHeight)
    {
        var payload = StepDragPayload.Begin(source, null, ghostWidth, ghostHeight);
        var transfer = BuildTransfer();
        try
        {
            source.IsBeingDragged = true;
            await DragDrop.DoDragDropAsync(e, transfer, DragDropEffects.Move);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Step drag failed.");
        }
        finally
        {
            source.IsBeingDragged = false;
            payload.PlaceholderHost?.RemovePlaceholder();
            StepDragPayload.End();
        }
    }

    /// <summary>
    ///     Starts a drag from the toolbar palette. No source dimming because there is no
    ///     existing item to dim; the placeholder alone provides drop feedback.
    /// </summary>
    public static async Task StartPaletteAsync(PointerEventArgs e, StepKind kind)
    {
        var (width, height) = kind switch
        {
            StepKind.Loop => (460.0, 140.0),
            _ => (460.0, 44.0)
        };
        var payload = StepDragPayload.Begin(null, kind, width, height);
        var transfer = BuildTransfer();
        try
        {
            await DragDrop.DoDragDropAsync(e, transfer, DragDropEffects.Move);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Palette drag failed for {Kind}.", kind);
        }
        finally
        {
            payload.PlaceholderHost?.RemovePlaceholder();
            StepDragPayload.End();
        }
    }

    /// <summary>
    ///     Builds a fresh <see cref="DataTransfer"/> carrying only the editor's marker format.
    /// </summary>
    private static DataTransfer BuildTransfer()
    {
        var transfer = new DataTransfer();
        transfer.Add(DataTransferItem.Create(StepDragPayload.Format, StepDragPayload.Token));
        return transfer;
    }
}

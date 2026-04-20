using Avalonia.Input;
using StretcherUI.Models.Editor;

namespace StretcherUI.ViewModels;

/// <summary>
///     Carrier object for the lifetime of a drag in the protocol editor. Exactly one of
///     <see cref="Source" /> or <see cref="PaletteKind" /> is set: <see cref="Source" /> for
///     moving an existing step between containers, <see cref="PaletteKind" /> for spawning a
///     new step from the toolbar palette.
/// </summary>
public sealed class StepDragPayload
{
    /// <summary>
    ///     Token value stored under <see cref="Format" />. Content is irrelevant, because only the
    ///     presence of the format matters.
    /// </summary>
    public const string Token = "step";

    /// <summary>
    ///     Custom data-transfer format.
    /// </summary>
    public static readonly DataFormat<string> Format =
        DataFormat.CreateStringApplicationFormat("StretcherUI.StepDrag");

    /// <summary>
    ///     The payload of the in-flight drag, or <c>null</c> when no editor drag is active.
    ///     Set by <see cref="Begin" /> and cleared by <see cref="End" />; drop handlers read
    ///     this after confirming the drag carries <see cref="Format" />.
    /// </summary>
    public static StepDragPayload? Current { get; private set; }

    /// <summary>
    ///     The step being moved. <c>null</c> when the drag originates from the palette.
    /// </summary>
    public StepItemViewModel? Source { get; private init; }

    /// <summary>
    ///     The kind of step to spawn on drop. <c>null</c> when the drag is a move.
    /// </summary>
    public StepKind? PaletteKind { get; private init; }

    /// <summary>
    ///     Width of the dragged item's rendered visual at the moment the drag started.
    ///     The drop placeholder is sized to this so the gap matches the prospective insert.
    /// </summary>
    public double GhostWidth { get; private init; }

    /// <summary>
    ///     Height of the dragged item's rendered visual at the moment the drag started.
    ///     The drop placeholder is sized to this so the gap matches the prospective insert.
    /// </summary>
    public double GhostHeight { get; private init; }

    /// <summary>
    ///     Container that currently owns the drop placeholder, or <c>null</c> when no
    ///     container is hosting one.
    /// </summary>
    public IStepContainer? PlaceholderHost { get; set; }

    /// <summary>
    ///     Records a new drag payload as the active one and returns it. Always paired with a
    ///     matching <see cref="End" /> in a <c>finally</c> block on the caller's drag-source side.
    /// </summary>
    public static StepDragPayload Begin(
        StepItemViewModel? source,
        StepKind? paletteKind,
        double ghostWidth,
        double ghostHeight)
    {
        var payload = new StepDragPayload
        {
            Source = source,
            PaletteKind = paletteKind,
            GhostWidth = ghostWidth,
            GhostHeight = ghostHeight
        };
        Current = payload;
        return payload;
    }

    /// <summary>
    ///     Clears the active payload. Called by the drag source's <c>finally</c> after
    ///     <c>DoDragDropAsync</c> returns (whether the drop succeeded, was rejected, or was
    ///     canceled with Esc).
    /// </summary>
    public static void End()
    {
        Current = null;
    }
}
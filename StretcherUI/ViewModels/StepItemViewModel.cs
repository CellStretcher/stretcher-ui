using System;
using StretcherUI.Models.Protocol;

namespace StretcherUI.ViewModels;

/// <summary>
///     Base class for view models that back a single <see cref="ProtocolStep" /> in the editor.
/// </summary>
public abstract class StepItemViewModel : ViewModelBase
{
    /// <summary>
    ///     Editor view model this step belongs to; used by subclasses to notify the active
    ///     protocol has been mutated so dependent views (e.g. the preview graph) refresh.
    /// </summary>
    private readonly EditorViewModel _editor;

    /// <summary>
    ///     Initializes the base with the owning <paramref name="editor" />.
    /// </summary>
    /// <param name="editor">Editor view model whose active protocol contains this step.</param>
    protected StepItemViewModel(EditorViewModel editor)
    {
        _editor = editor;
    }

    /// <summary>
    ///     Re-raises the editor's <c>ActiveProtocol</c> change notification so bindings that
    ///     depend on the protocol's nested state (e.g. the preview graph) rebuild, and marks
    ///     the active protocol as dirty so Apply/Restore become enabled. Call after mutating
    ///     the underlying <see cref="ProtocolStep" /> in a property setter when the edit
    ///     affects what the preview graph renders.
    /// </summary>
    protected void NotifyProtocolMutated()
    {
        _editor.NotifyActiveProtocolChanged();
        _editor.MarkActiveProtocolDirty();
    }

    /// <summary>
    ///     Marks the active protocol as dirty without triggering a graph rebuild. Use for
    ///     edits to fields the preview graph doesn't visualize (e.g. a step's balanced-stretch
    ///     toggle), so Apply/Restore light up but the graph doesn't re-render.
    /// </summary>
    protected void MarkDirty()
    {
        _editor.MarkActiveProtocolDirty();
    }

    /// <summary>
    ///     Creates the concrete <see cref="StepItemViewModel" /> matching the runtime type of
    ///     <paramref name="step" />. <see cref="LoopStep.Children" /> are wrapped recursively.
    /// </summary>
    /// <param name="step">The protocol step to wrap.</param>
    /// <param name="editor">Editor view model propagated to the created step VM.</param>
    /// <exception cref="NotSupportedException">
    ///     Thrown when <paramref name="step" /> is not a known <see cref="ProtocolStep" /> subtype.
    /// </exception>
    public static StepItemViewModel Create(ProtocolStep step, EditorViewModel editor)
    {
        return step switch
        {
            StretchStep s => new StretchItemViewModel(s, editor),
            WaitStep w => new WaitItemViewModel(w, editor),
            LoopStep l => new LoopItemViewModel(l, editor),
            _ => throw new NotSupportedException($"Unknown protocol step type: {step.GetType()}")
        };
    }
}
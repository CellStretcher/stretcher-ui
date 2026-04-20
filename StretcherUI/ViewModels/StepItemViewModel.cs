using System;
using StretcherUI.Models.Protocol;

namespace StretcherUI.ViewModels;

/// <summary>
///     Base class for view models that back a single <see cref="ProtocolStep" /> in the editor.
/// </summary>
public abstract class StepItemViewModel : ViewModelBase
{
    /// <summary>
    ///     Backing field for <see cref="IsBeingDragged"/>.
    /// </summary>
    private bool _isBeingDragged;

    /// <summary>
    ///     Initializes the base with the owning <paramref name="editor" />.
    /// </summary>
    /// <param name="editor">
    ///     Editor view model whose active protocol contains this step, or <c>null</c> for
    ///     the drop placeholder.
    /// </param>
    protected StepItemViewModel(EditorViewModel? editor)
    {
        OwnerEditor = editor;
    }

    /// <summary>
    ///     The underlying <see cref="ProtocolStep" /> this view model wraps. <c>null</c> only
    ///     for the drop placeholder, which has no model. Concrete step VMs override this to
    ///     expose their backing step so the drag-and-drop machinery can move it between
    ///     containers without re-creating the model.
    /// </summary>
    public virtual ProtocolStep? BackingStep => null;

    /// <summary>
    ///     The owning editor view model. Exposed for container implementations that need to
    ///     forward it (e.g. <see cref="LoopItemViewModel"/> implementing
    ///     <see cref="IStepContainer.Editor"/>); <c>null</c> only on the drop placeholder.
    /// </summary>
    protected EditorViewModel? OwnerEditor { get; }

    /// <summary>
    ///     Container that currently owns this step. Set by <see cref="IStepContainer.InsertAt"/>
    ///     and during initial wrapping in the constructors of container view models. Lets
    ///     drop handlers locate and remove the source from its origin without having to walk
    ///     the editor tree.
    /// </summary>
    public IStepContainer? Parent { get; internal set; }

    /// <summary>
    ///     True while the user is actively dragging this item. Bound to a <c>dragging</c> CSS
    ///     class on the item view's root border so the dragged source dims in place.
    /// </summary>
    public bool IsBeingDragged
    {
        get => _isBeingDragged;
        set => SetProperty(ref _isBeingDragged, value);
    }

    /// <summary>
    ///     Re-raises the editor's <c>ActiveProtocol</c> change notification so bindings that
    ///     depend on the protocol's nested state (e.g. the preview graph) rebuild, and marks
    ///     the active protocol as dirty so Apply/Restore become enabled. Call after mutating
    ///     the underlying <see cref="ProtocolStep" /> in a property setter when the edit
    ///     affects what the preview graph renders.
    /// </summary>
    protected internal void NotifyProtocolMutated()
    {
        if (OwnerEditor is null) return;
        
        OwnerEditor.NotifyActiveProtocolChanged();
        OwnerEditor.MarkActiveProtocolDirty();
    }

    /// <summary>
    ///     Marks the active protocol as dirty without triggering a graph rebuild. Use for
    ///     edits to fields the preview graph doesn't visualize (e.g. a step's balanced-stretch
    ///     toggle), so Apply/Restore light up but the graph doesn't re-render.
    /// </summary>
    protected void MarkDirty()
    {
        OwnerEditor?.MarkActiveProtocolDirty();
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

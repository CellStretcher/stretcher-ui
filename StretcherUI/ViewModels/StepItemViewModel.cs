using System;
using StretcherUI.Models.Protocol;

namespace StretcherUI.ViewModels;

/// <summary>
///     Base class for view models that back a single <see cref="ProtocolStep"/> in the editor.
/// </summary>
public abstract class StepItemViewModel : ViewModelBase
{
    /// <summary>
    ///     Creates the concrete <see cref="StepItemViewModel"/> matching the runtime type of
    ///     <paramref name="step"/>. <see cref="LoopStep.Children"/> are wrapped recursively.
    /// </summary>
    /// <param name="step">The protocol step to wrap.</param>
    /// <param name="editor">Editor view model propagated to the created step VM.</param>
    /// <exception cref="NotSupportedException">
    ///     Thrown when <paramref name="step"/> is not a known <see cref="ProtocolStep"/> subtype.
    /// </exception>
    public static StepItemViewModel Create(ProtocolStep step, EditorViewModel editor) => step switch
    {
        StretchStep s => new StretchItemViewModel(s, editor),
        WaitStep w => new WaitItemViewModel(w, editor),
        LoopStep l => new LoopItemViewModel(l, editor),
        _ => throw new NotSupportedException($"Unknown protocol step type: {step.GetType()}")
    };
}

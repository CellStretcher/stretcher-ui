using System;
using System.Collections.Generic;
using System.Linq;

namespace StretcherUI.Models.Protocol;

/// <summary>
///     A named, user-authored sequence of steps that can be saved, loaded, and executed by the stretcher.
/// </summary>
public class Protocol
{
    /// <summary>
    ///     Human-readable name shown in the UI and used as the default filename when saving.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    ///     Optional free-form description of the protocol's purpose or intended use.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    ///     Ordered list of steps executed from first to last when the protocol runs.
    /// </summary>
    public List<ProtocolStep> Steps { get; set; } = [];
    
    /// <summary>
    ///     Creates a deep copy of this protocol. The returned instance shares no mutable
    ///     state with the original, so edits to one do not affect the other. Nested
    ///     <see cref="LoopStep"/> children are cloned recursively.
    /// </summary>
    public Protocol Clone()
    {
        return new Protocol
        {
            Name = Name,
            Description = Description,
            Steps = Steps.Select(CloneStep).ToList()
        };
    }

    /// <summary>
    ///     Deep-copies a single <see cref="ProtocolStep"/>, preserving its concrete type.
    ///     <see cref="LoopStep.Children"/> are cloned recursively so nested loops stay
    ///     independent of the source tree.
    /// </summary>
    /// <exception cref="NotSupportedException">
    ///     Thrown when <paramref name="step"/> is not one of the known step types
    ///     (<see cref="StretchStep"/>, <see cref="WaitStep"/>, <see cref="LoopStep"/>).
    /// </exception>
    private static ProtocolStep CloneStep(ProtocolStep step) => step switch
    {
        StretchStep s => new StretchStep
        {
            Amount = s.Amount,
            DurationValue = s.DurationValue,
            DurationKind = s.DurationKind,
            IsBalancedStretching = s.IsBalancedStretching
        },
        WaitStep w => new WaitStep { Duration = w.Duration },
        LoopStep l => new LoopStep
        {
            Iterations = l.Iterations,
            Children = l.Children.Select(CloneStep).ToList()
        },
        _ => throw new NotSupportedException($"Unknown protocol step type: {step.GetType()}")
    };
}

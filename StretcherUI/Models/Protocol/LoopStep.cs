using System.Collections.Generic;
using Newtonsoft.Json;

namespace StretcherUI.Models.Protocol;

/// <summary>
///     Protocol step that repeats a sequence of child steps a fixed number of times.
/// </summary>
public class LoopStep : IProtocolStep
{
    /// <summary>
    ///     Discriminator used during JSON (de)serialization to identify this step as a <see cref="StepType.Loop"/>.
    /// </summary>
    public StepType Type => StepType.Loop;

    /// <summary>
    ///     Number of times <see cref="Children"/> should be executed in sequence.
    /// </summary>
    public int Iterations { get; set; }

    /// <summary>
    ///     Steps executed in order on each iteration. May contain nested <see cref="LoopStep"/> instances.
    /// </summary>
    public List<IProtocolStep> Children { get; set; } = [];
}

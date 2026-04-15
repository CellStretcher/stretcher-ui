using System.Collections.Generic;

namespace StretcherUI.Models.Protocol;

/// <summary>
///     Protocol step that repeats a sequence of child steps a fixed number of times.
/// </summary>
public class LoopStep : IProtocolStep
{
    /// <summary>
    ///     Number of times <see cref="Children"/> should be executed in sequence.
    /// </summary>
    public int Iterations { get; set; }

    /// <summary>
    ///     Steps executed in order on each iteration. May contain nested <see cref="LoopStep"/> instances.
    /// </summary>
    public List<IProtocolStep> Children { get; set; } = [];
}

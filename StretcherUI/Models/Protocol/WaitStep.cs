using System;
using Newtonsoft.Json;

namespace StretcherUI.Models.Protocol;

/// <summary>
///     Protocol step that pauses execution for a fixed duration before continuing to the next step.
/// </summary>
public class WaitStep : IProtocolStep
{
    /// <summary>
    ///     Discriminator used during JSON (de)serialization to identify this step as a <see cref="StepType.Wait"/>.
    /// </summary>
    public StepType Type => StepType.Wait;

    /// <summary>
    ///     Length of the pause in milliseconds. Must be non-negative.
    /// </summary>
    public int Duration { get; set; }
}

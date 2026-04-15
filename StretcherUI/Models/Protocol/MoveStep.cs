using Newtonsoft.Json;

namespace StretcherUI.Models.Protocol;

/// <summary>
///     Protocol step that moves the stretcher to a target position.
/// </summary>
public class MoveStep : IProtocolStep
{
    /// <summary>
    ///     Discriminator used during JSON (de)serialization to identify this step as a <see cref="StepType.Move"/>.
    /// </summary>
    public StepType Type => StepType.Move;

    /// <summary>
    ///     Target position to move to.
    /// </summary>
    public double Position { get; set; }
}

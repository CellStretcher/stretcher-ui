namespace StretcherUI.Models.Protocol;

/// <summary>
///     Marker interface for a single step within a <see cref="Protocol"/>.
///     Implemented by <see cref="MoveStep"/>, <see cref="WaitStep"/>, and <see cref="LoopStep"/>.
/// </summary>
public interface IProtocolStep
{
    /// <summary>
    ///     Discriminator identifying the concrete step kind. Used during JSON (de)serialization
    ///     to select the matching <see cref="IProtocolStep"/> implementation.
    /// </summary>
    StepType Type { get; }
}

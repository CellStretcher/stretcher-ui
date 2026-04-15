namespace StretcherUI.Models.Protocol;

/// <summary>
///     Protocol step that moves the stretcher to a target position.
/// </summary>
public class MoveStep : IProtocolStep
{
    /// <summary>
    ///     Target position to move to.
    /// </summary>
    public double Position { get; set; }
}

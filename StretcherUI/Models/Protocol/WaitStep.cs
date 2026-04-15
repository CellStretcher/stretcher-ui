namespace StretcherUI.Models.Protocol;

/// <summary>
///     Protocol step that pauses execution for a fixed duration before continuing to the next step.
/// </summary>
public class WaitStep : IProtocolStep
{
    /// <summary>
    ///     Length of the pause in milliseconds. Must be non-negative.
    /// </summary>
    public int Duration { get; set; }
}

namespace StretcherUI.Models.Protocol;

/// <summary>
///     Protocol step that stretches/contracts the membrane.
/// </summary>
public class StretchStep : ProtocolStep
{
    /// <summary>
    ///     Target value to stretch/contract in percent.
    /// </summary>
    public double Amount { get; set; }

    /// <summary>
    ///     Length of the ramp from the current position to <see cref="Amount"/>, in milliseconds.
    ///     Must be non-negative; a value of zero means move as quickly as the hardware allows.
    /// </summary>
    public int Duration { get; set; }

    /// <summary>
    ///     Whether this step should be driven in balanced-stretching mode.
    /// </summary>
    public bool IsBalancedStretching { get; set; }
}

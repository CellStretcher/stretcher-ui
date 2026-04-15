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
}

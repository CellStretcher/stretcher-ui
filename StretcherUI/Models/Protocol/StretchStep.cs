using Newtonsoft.Json;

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
    ///     Numeric duration value; its meaning depends on <see cref="DurationKind"/>.
    ///     When <see cref="DurationKind"/> is <see cref="Protocol.DurationKind.Time"/> this is
    ///     milliseconds; when <see cref="Protocol.DurationKind.SpeedPercent"/> it is a
    ///     speed percentage in <c>0..100</c>. Must be non-negative.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public double DurationValue { get; set; }

    /// <summary>
    ///     How <see cref="DurationValue"/> should be interpreted: as absolute time or as
    ///     a fraction of the stretcher's maximum speed.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public DurationKind DurationKind { get; set; } = DurationKind.Time;

    /// <summary>
    ///     Whether this step should be driven in balanced-stretching mode.
    /// </summary>
    public bool IsBalancedStretching { get; set; }
}

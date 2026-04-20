namespace StretcherUI.Models.Protocol;

/// <summary>
///     How a <see cref="StretchStep"/>'s duration value should be interpreted.
/// </summary>
public enum DurationKind
{
    /// <summary>
    ///     Value is an absolute duration in milliseconds — the step reaches its target
    ///     <see cref="StretchStep.Amount"/> in exactly that many milliseconds regardless
    ///     of device configuration.
    /// </summary>
    Time,

    /// <summary>
    ///     Value is a speed percentage in <c>0..100</c> — the step moves at that fraction
    ///     of the stretcher's maximum speed, and the actual wall-clock duration depends on
    ///     the distance to the target.
    /// </summary>
    SpeedPercent
}

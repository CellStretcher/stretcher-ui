namespace StretcherUI.Models.Units;

/// <summary>
///     Display unit for a distance-like value such as the Controls step size or a
///     stretch target amount.
/// </summary>
public enum DistanceUnit
{
    /// <summary>
    ///     Raw motor steps. Canonical for the Controls step size slider; not offered for
    ///     <see cref="Protocol.StretchStep.Amount"/> because a stretch target is a membrane
    ///     position, not a motor step count.
    /// </summary>
    Steps,

    /// <summary>
    ///     Micrometers (µm).
    /// </summary>
    Micrometer,

    /// <summary>
    ///     Millimeters (mm).
    /// </summary>
    Millimeter,

    /// <summary>
    ///     Percent of the rest position. Canonical for <see cref="Protocol.StretchStep.Amount"/>.
    /// </summary>
    Percent
}

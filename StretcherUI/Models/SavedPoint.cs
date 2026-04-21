namespace StretcherUI.Models;

/// <summary>
///     Represents a saved point on the stretcher membrane.
/// </summary>
public class SavedPoint
{
    /// <summary>
    ///     Human-readable label shown in the saved points list.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    ///     Optional free-form description of the point.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    ///     Captured horizontal position ratio returned by the stretcher.
    /// </summary>
    public float XRatio { get; set; }

    /// <summary>
    ///     Captured vertical position ratio returned by the stretcher.
    /// </summary>
    public float YRatio { get; set; }
}

namespace StretcherUI.Models;

/// <summary>
///     Operating mode used.
/// </summary>
public enum OperatingMode
{
    /// <summary>
    ///     Normal operation using a stretcher device.
    /// </summary>
    Normal,

    /// <summary>
    ///     Allows using the UI without a stretcher device.
    /// </summary>
    Debug,

    /// <summary>
    ///     Allows using the UI without a stretcher device, all actions
    ///     are simulated as close to the real behavior as possible.
    /// </summary>
    Mock
}
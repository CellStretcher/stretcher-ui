namespace StretcherUI.Models.GamePad;

/// <summary>
///     Types of inputs during shortcut capturing.
/// </summary>
public enum ControllerInputType
{
    /// <summary>
    ///     Not capturing; inputs drive their bound actions as normal.
    /// </summary>
    None,

    /// <summary>
    ///     Waiting for the next button press.
    /// </summary>
    Button,

    /// <summary>
    ///     Waiting for the next stick deflection.
    /// </summary>
    Stick,

    /// <summary>
    ///     Waiting for the next trigger pull.
    /// </summary>
    Trigger
}
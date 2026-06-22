namespace StretcherUI.Models.GamePad;

/// <summary>
///     Game-controller analog sticks that can be bound to a logical <see cref="InputAction"/>,
///     decoupled from the underlying SDL axis type. <see cref="None"/> represents an unbound stick.
/// </summary>
public enum ControllerStick
{
    /// <summary>
    ///     No stick assigned.
    /// </summary>
    None,

    /// <summary>
    ///     The left analog stick.
    /// </summary>
    LS,

    /// <summary>
    ///     The right analog stick.
    /// </summary>
    RS
}

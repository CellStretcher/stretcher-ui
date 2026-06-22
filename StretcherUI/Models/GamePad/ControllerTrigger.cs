namespace StretcherUI.Models.GamePad;

/// <summary>
///     Game-controller analog triggers that can be bound to a logical <see cref="InputAction"/>,
///     decoupled from the underlying SDL axis type. <see cref="None"/> represents an unbound trigger.
/// </summary>
public enum ControllerTrigger
{
    /// <summary>
    ///     No trigger assigned.
    /// </summary>
    None,

    /// <summary>
    ///     The left analog trigger.
    /// </summary>
    LT,

    /// <summary>
    ///     The right analog trigger.
    /// </summary>
    RT
}

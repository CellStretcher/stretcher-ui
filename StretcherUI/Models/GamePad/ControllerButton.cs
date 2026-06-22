namespace StretcherUI.Models.GamePad;

/// <summary>
///     Game-controller buttons that can be bound to a logical <see cref="InputAction"/>, decoupled
///     from the underlying SDL button type. <see cref="None"/> represents an unbound button.
/// </summary>
public enum ControllerButton
{
    /// <summary>
    ///     No button assigned.
    /// </summary>
    None,

    /// <summary>
    ///     Directional pad, left.
    /// </summary>
    Left,

    /// <summary>
    ///     Directional pad, right.
    /// </summary>
    Right,

    /// <summary>
    ///     Directional pad, up.
    /// </summary>
    Up,

    /// <summary>
    ///     Directional pad, down.
    /// </summary>
    Down,

    /// <summary>
    ///     Left shoulder/bumper button.
    /// </summary>
    LB,

    /// <summary>
    ///     Right shoulder/bumper button.
    /// </summary>
    RB,

    /// <summary>
    ///     Bottom face button (e.g. A on Xbox).
    /// </summary>
    A,

    /// <summary>
    ///     Right face button (e.g. B on Xbox).
    /// </summary>
    B,

    /// <summary>
    ///     Left face button (e.g. X on Xbox).
    /// </summary>
    X,

    /// <summary>
    ///     Top face button (e.g. Y on Xbox).
    /// </summary>
    Y,

    /// <summary>
    ///     Back/select/view button.
    /// </summary>
    Back,

    /// <summary>
    ///     Guide/home button.
    /// </summary>
    Guide,

    /// <summary>
    ///     Start/menu button.
    /// </summary>
    Start,

    /// <summary>
    ///     Left stick click.
    /// </summary>
    LSB,

    /// <summary>
    ///     Right stick click.
    /// </summary>
    RSB
}

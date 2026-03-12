using Avalonia.Input;

namespace StretcherUI.Models;

/// <summary>
///     Represents the stretcher configuration, including behavior flags,
///     default movement values, and keybindings.
/// </summary>
public class StretcherConfig
{
    /// <summary>
    ///     Indicates whether stretching should always keep both sides balanced.
    /// </summary>
    public bool AlwaysStretchBalanced { get; set; } = false;

    /// <summary>
    ///     Default step size used for movement and stretch operations.
    /// </summary>
    public int DefaultStepSize { get; set; } = 1000;

    /// <summary>
    ///     Default operation speed.
    /// </summary>
    public int DefaultSpeed { get; set; } = 50;

    /// <summary>
    ///     Keybind used to move left.
    /// </summary>
    public Key KeybindMoveLeft { get; set; } = Key.A;

    /// <summary>
    ///     Keybind used to move right.
    /// </summary>
    public Key KeybindMoveRight { get; set; } = Key.D;

    /// <summary>
    ///     Keybind used to move forward.
    /// </summary>
    public Key KeybindMoveForward { get; set; } = Key.W;

    /// <summary>
    ///     Keybind used to move backward.
    /// </summary>
    public Key KeybindMoveBackward { get; set; } = Key.S;

    /// <summary>
    ///     Keybind used to start stretching.
    /// </summary>
    public Key KeybindStretch { get; set; } = Key.Q;

    /// <summary>
    ///     Keybind used to start compression.
    /// </summary>
    public Key KeybindCompress { get; set; } = Key.E;

    /// <summary>
    ///     Keybind used to stop the current action.
    /// </summary>
    public Key KeybindStop { get; set; } = Key.Space;
}
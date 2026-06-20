using System.ComponentModel.DataAnnotations;
using Avalonia.Input;
using Serilog.Events;
using StretcherUI.Models.GamePad;

namespace StretcherUI.Models;

/// <summary>
///     Represents the configuration, including behavior flags,
///     default movement values, and keybindings.
/// </summary>
public class Config
{
    /// <summary>
    ///     Indicates whether stretching should always keep both sides balanced.
    /// </summary>
    public bool AlwaysStretchBalanced { get; set; }

    /// <summary>
    ///     Default step size used for movement and stretch operations.
    /// </summary>
    [Range(0, int.MaxValue)]
    public int DefaultStepSize { get; set; } = 1000;
    
    /// <summary>
    ///     Default rotation of the stretcher in degrees.
    /// </summary>
    /// <remarks>
    ///		A rotation of 180 means that movements are flipped.
    /// </remarks>
    [Range(0, 360)]
    public int DefaultRotation { get; set; }

    /// <summary>
    ///     Default operation speed in percentage.
    /// </summary>
    [Range(0f, 100)]
    public float DefaultSpeed { get; set; } = 50;

    /// <summary>
    ///     Default operation speed in milliseconds.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int DefaultSpeedMs { get; set; } = 1000;
    
    /// <summary>
    ///     Operating mode used for development and testing.
    /// </summary>
    public OperatingMode OperatingMode { get; set; } = OperatingMode.Normal;

    /// <summary>
    ///     Minimum Serilog level written to the console and log files.
    /// </summary>
    public LogEventLevel MinimumLogLevel { get; set; } = LogEventLevel.Verbose;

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
    ///     Keybind used to start contraction.
    /// </summary>
    public Key KeybindContract { get; set; } = Key.E;

    /// <summary>
    ///     Keybind used to stop the current action.
    /// </summary>
    public Key KeybindStop { get; set; } = Key.Space;
    
    /// <summary>
    ///     Keybind used to create a point at the current position.
    /// </summary>
    public Key KeybindCreatePoint { get; set; } = Key.U;

    /// <summary>
    ///     Keybind used to pause or resume the running protocol.
    /// </summary>
    public Key KeybindPauseResume { get; set; } = Key.P;

    /// <summary>
    ///     Keybind used to cancel the running protocol after the current step.
    /// </summary>
    public Key KeybindCancelProtocol { get; set; } = Key.C;

    /// <summary>
    ///     Keybind used to set the current gap as 100%.
    /// </summary>
    public Key KeybindSetOneHundred { get; set; } = Key.T;

    /// <summary>
    ///     Keybind used to go to 100%.
    /// </summary>
    public Key KeybindGoToOneHundred { get; set; } = Key.Z;

    /// <summary>
    ///     Controller button used to move left.
    /// </summary>
    public ControllerButton ControllerMoveLeft { get; set; } = ControllerButton.Left;

    /// <summary>
    ///     Controller button used to move right.
    /// </summary>
    public ControllerButton ControllerMoveRight { get; set; } = ControllerButton.Right;

    /// <summary>
    ///     Controller button used to move forward.
    /// </summary>
    public ControllerButton ControllerMoveForward { get; set; } = ControllerButton.Up;

    /// <summary>
    ///     Controller button used to move backward.
    /// </summary>
    public ControllerButton ControllerMoveBackward { get; set; } = ControllerButton.Down;

    /// <summary>
    ///     Controller button used to start stretching.
    /// </summary>
    public ControllerButton ControllerStretch { get; set; } = ControllerButton.LB;

    /// <summary>
    ///     Controller button used to start contraction.
    /// </summary>
    public ControllerButton ControllerContract { get; set; } = ControllerButton.RB;

    /// <summary>
    ///     Controller button used to create a point at the current position.
    /// </summary>
    public ControllerButton ControllerCreatePoint { get; set; } = ControllerButton.A;

    /// <summary>
    ///     Controller button used to pause or resume the running protocol.
    /// </summary>
    public ControllerButton ControllerPauseResume { get; set; } = ControllerButton.None;

    /// <summary>
    ///     Controller button used to cancel the running protocol after the current step.
    /// </summary>
    public ControllerButton ControllerCancelProtocol { get; set; } = ControllerButton.None;

    /// <summary>
    ///     Controller button used to set the current gap as 100%.
    /// </summary>
    public ControllerButton ControllerSetOneHundred { get; set; } = ControllerButton.Y;

    /// <summary>
    ///     Controller button used to go to 100%.
    /// </summary>
    public ControllerButton ControllerGoToOneHundred { get; set; } = ControllerButton.X;

    /// <summary>
    ///     Controller button used to stop the current action.
    /// </summary>
    public ControllerButton ControllerStop { get; set; } = ControllerButton.B;

    /// <summary>
    ///     Controller stick used for free movement.
    /// </summary>
    public ControllerStick ControllerMoveStick { get; set; } = ControllerStick.LS;

    /// <summary>
    ///     Controller trigger used to start stretching.
    /// </summary>
    public ControllerTrigger ControllerStretchTrigger { get; set; } = ControllerTrigger.LT;

    /// <summary>
    ///     Controller trigger used to start contraction.
    /// </summary>
    public ControllerTrigger ControllerContractTrigger { get; set; } = ControllerTrigger.RT;

    /// <summary>
    ///     Returns a shallow copy of this instance.
    /// </summary>
    public Config Clone() => (Config)MemberwiseClone();
}
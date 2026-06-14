namespace StretcherUI.Models;

/// <summary>
///     Logical input actions, decoupled from the physical input that triggers them.
///     Physical sources resolve to an <see cref="InputAction"/>; only logical actions
///     reach the view models.
/// </summary>
public enum InputAction
{
    /// <summary>
    ///     Move the stretcher by given parameters.
    /// </summary>
    Move,
    
    /// <summary>
    ///     Move the stretcher to the left.
    /// </summary>
    MoveLeft,

    /// <summary>
    ///     Move the stretcher to the right.
    /// </summary>
    MoveRight,

    /// <summary>
    ///     Move the stretcher forward.
    /// </summary>
    MoveForward,

    /// <summary>
    ///     Move the stretcher backward.
    /// </summary>
    MoveBackward,

    /// <summary>
    ///     Start stretching the membrane.
    /// </summary>
    Stretch,

    /// <summary>
    ///     Start contracting the membrane.
    /// </summary>
    Contract,

    /// <summary>
    ///     Stop the current action.
    /// </summary>
    Stop,

    /// <summary>
    ///     Create a saved point at the current position.
    /// </summary>
    CreatePoint,

    /// <summary>
    ///     Pause or resume the protocol currently running.
    /// </summary>
    PauseResumeProtocol,

    /// <summary>
    ///     Cancel the protocol currently running once the active step finishes.
    /// </summary>
    CancelProtocol,

    /// <summary>
    ///     Set the current gap as the 100% reference.
    /// </summary>
    SetOneHundred,

    /// <summary>
    ///     Move to the saved 100% position.
    /// </summary>
    GoToOneHundred
}

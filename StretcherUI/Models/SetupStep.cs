namespace StretcherUI.Models;

/// <summary>
///     Represents the steps of the stretcher setup process.
/// </summary>
public enum SetupStep
{
    /// <summary>
    ///     No active setup step; the overlay is hidden when the device is ready.
    /// </summary>
    None,

    /// <summary>
    ///     Prompts the user to select and connect to a serial port.
    /// </summary>
    ConnectPort,

    /// <summary>
    ///     The device is connected but not yet initialized.
    /// </summary>
    Initialize,

    /// <summary>
    ///     Displays the initialization warning and waits for the user to acknowledge and confirm.
    /// </summary>
    InitializeWarning,

    /// <summary>
    ///     The initialize command has been sent; the warning screen remains visible while the
    ///     device initializes and moves to the align position.
    /// </summary>
    Initializing,

    /// <summary>
    ///     The arms have reached the alignment position; the user can align or close.
    /// </summary>w
    AlignReady,

    /// <summary>
    ///     Displays the alignment-tool removal warning and waits for the user to acknowledge
    ///     and confirm before proceeding to membrane insertion.
    /// </summary>
    RemoveAlignmentToolsWarning,

    /// <summary>
    ///     The user inserts and adjusts the membrane with stretch/contract controls.
    /// </summary>
    InsertMembrane
}

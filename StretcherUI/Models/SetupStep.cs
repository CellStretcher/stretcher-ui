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
    ///     Displays the initialization warning and, after confirmation, stays visible
    ///     while the device initializes, retrieves its version, and moves to the align position.
    /// </summary>
    InitializeWarning,

    /// <summary>
    ///     The arms have reached the alignment position; the user can align or close.
    /// </summary>
    AlignReady,

    /// <summary>
    ///     The user inserts and adjusts the membrane with stretch/contract controls.
    /// </summary>
    InsertMembrane
}

namespace StretcherUI.Models;

/// <summary>
///     The input source the shortcut capture overlay is currently listening to.
/// </summary>
public enum BindingMode
{
    /// <summary>
    ///     No capture in progress.
    /// </summary>
    None,

    /// <summary>
    ///     Capturing a keyboard key.
    /// </summary>
    Keyboard,

    /// <summary>
    ///     Capturing a controller control.
    /// </summary>
    Controller
}
namespace StretcherUI.Models.Editor;

/// <summary>
///     Identifies the kind of step spawned by a palette drag in the protocol editor.
///     Each value maps to a concrete <see cref="Protocol.ProtocolStep" /> subtype that the
///     drop handler instantiates.
/// </summary>
public enum StepKind
{
    /// <summary>
    ///     Spawns a new <see cref="Protocol.LoopStep" /> with no children.
    /// </summary>
    Loop,

    /// <summary>
    ///     Spawns a new <see cref="Protocol.StretchStep" />.
    /// </summary>
    Stretch,

    /// <summary>
    ///     Spawns a new <see cref="Protocol.WaitStep" />.
    /// </summary>
    Wait
}
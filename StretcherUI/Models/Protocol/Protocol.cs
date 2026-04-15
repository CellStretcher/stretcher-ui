using System.Collections.Generic;

namespace StretcherUI.Models.Protocol;

/// <summary>
///     A named, user-authored sequence of steps that can be saved, loaded, and executed by the stretcher.
/// </summary>
public class Protocol
{
    /// <summary>
    ///     Human-readable name shown in the UI and used as the default filename when saving.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    ///     Optional free-form description of the protocol's purpose or intended use.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    ///     Ordered list of steps executed from first to last when the protocol runs.
    /// </summary>
    public List<IProtocolStep> Steps { get; set; } = [];
}

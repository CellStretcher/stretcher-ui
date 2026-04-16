namespace StretcherUI.Models.Protocol;

/// <summary>
///     Mutable cursor carried through <see cref="ProtocolTimeline.Build"/>'s recursive walk.
///     Tracks the time and stretch amount reached so far so that each step can emit its
///     endpoint relative to the previous one without recomputing the prefix.
/// </summary>
internal sealed class BuilderState
{
    /// <summary>
    ///     Elapsed protocol time, in milliseconds, at the current position in the walk.
    ///     Advanced by every <see cref="StretchStep"/> and <see cref="WaitStep"/>.
    /// </summary>
    public double TimeMs { get; set; }

    /// <summary>
    ///     Last stretch amount (percent of rest position) emitted onto the timeline.
    ///     Carried across <see cref="WaitStep"/>s so their endpoints hold the prior level.
    /// </summary>
    public double CurrentAmount { get; set; }
}

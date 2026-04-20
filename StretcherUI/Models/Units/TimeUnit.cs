namespace StretcherUI.Models.Units;

/// <summary>
///     Display unit for a time-or-speed value. <see cref="SpeedPercent"/> swaps the
///     semantics from "absolute duration" to "percent of max speed" — both Controls' Speed
///     dropdown and Stretch steps' Duration dropdown offer it as one of three choices.
/// </summary>
public enum TimeUnit
{
    /// <summary>
    ///     Milliseconds. Canonical storage unit for absolute-time durations.
    /// </summary>
    Milliseconds,

    /// <summary>
    ///     Seconds. Display-only convenience; values are normalized back to milliseconds
    ///     internally.
    /// </summary>
    Seconds,

    /// <summary>
    ///     Percent of the stretcher's maximum speed. Selecting this switches the value's
    ///     semantics from "how long it takes" to "how fast it moves"; for
    ///     <see cref="Protocol.StretchStep"/> this flips
    ///     <see cref="Protocol.DurationKind"/> to <see cref="Protocol.DurationKind.SpeedPercent"/>.
    /// </summary>
    SpeedPercent
}

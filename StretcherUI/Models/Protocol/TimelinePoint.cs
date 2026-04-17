namespace StretcherUI.Models.Protocol;

/// <summary>
///     Single point on the protocol timeline graph: a stretch amount reached at a cumulative time.
/// </summary>
/// <param name="TimeMs">Cumulative time from protocol start, in milliseconds.</param>
/// <param name="Amount">Stretch amount in percent (100 = rest).</param>
public readonly record struct TimelinePoint(double TimeMs, double Amount);

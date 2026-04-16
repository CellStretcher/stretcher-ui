using System;
using System.Collections.Generic;

namespace StretcherUI.Models.Protocol;

/// <summary>
///     Flattens a <see cref="Protocol"/> into an ordered list of <see cref="TimelinePoint"/>s
///     suitable for plotting as a stretch-over-time polyline.
/// </summary>
public static class ProtocolTimeline
{
    /// <summary>
    ///     Position the membrane is assumed to be at before the first step runs.
    ///     <see cref="StretchStep.Duration"/> is documented as the ramp from the current
    ///     position, so the polyline must start somewhere; 100 % (rest) is that somewhere.
    /// </summary>
    private const double StartingPosition = 100.0;

    /// <summary>
    ///     Builds the timeline for <paramref name="protocol"/>. Returns an empty list when the
    ///     protocol is null or has no steps. <see cref="LoopStep"/> iterations are expanded
    ///     inline, so the returned time axis equals real execution time.
    /// </summary>
    public static IReadOnlyList<TimelinePoint> Build(Protocol? protocol)
    {
        if (protocol is null || protocol.Steps.Count == 0)
            return [];

        var points = new List<TimelinePoint> { new(0, StartingPosition) };
        var state = new BuilderState { TimeMs = 0, CurrentAmount = StartingPosition };
        AppendSteps(protocol.Steps, points, state);
        return points;
    }

    /// <summary>
    ///     Recursively walks <paramref name="steps"/> in order, appending a
    ///     <see cref="TimelinePoint"/> to <paramref name="points"/> at the end of each
    ///     <see cref="StretchStep"/> and <see cref="WaitStep"/>, and re-entering itself
    ///     for each <see cref="LoopStep"/> iteration. <paramref name="state"/> tracks the
    ///     cumulative time and the last stretch amount across the traversal.
    /// </summary>
    /// <param name="steps">Ordered steps to flatten (either a protocol's top-level steps or a loop's children).</param>
    /// <param name="points">Point buffer that accumulates the resulting polyline vertices.</param>
    /// <param name="state">Running cursor updated in place as steps are processed.</param>
    /// <exception cref="NotSupportedException">Thrown when a <see cref="ProtocolStep"/> subtype is not recognized.</exception>
    private static void AppendSteps(
        IReadOnlyList<ProtocolStep> steps,
        List<TimelinePoint> points,
        BuilderState state)
    {
        foreach (var step in steps)
        {
            switch (step)
            {
                case StretchStep s:
                    state.TimeMs += s.Duration;
                    state.CurrentAmount = s.Amount;
                    points.Add(new TimelinePoint(state.TimeMs, state.CurrentAmount));
                    break;

                case WaitStep w:
                    state.TimeMs += w.Duration;
                    points.Add(new TimelinePoint(state.TimeMs, state.CurrentAmount));
                    break;

                case LoopStep l:
                    for (var i = 0; i < l.Iterations; i++)
                    {
                        AppendSteps(l.Children, points, state);
                    }
                    break;

                default:
                    throw new NotSupportedException($"Unknown protocol step type: {step.GetType()}");
            }
        }
    }
}

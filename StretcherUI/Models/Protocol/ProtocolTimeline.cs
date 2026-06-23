using System;
using System.Collections.Generic;
using Stretcher.Models;
using Stretcher.Utils;

namespace StretcherUI.Models.Protocol;

/// <summary>
///     Flattens a <see cref="Protocol"/> into an ordered list of <see cref="TimelinePoint"/>s
///     suitable for plotting as a stretch-over-time polyline.
/// </summary>
public static class ProtocolTimeline
{
    /// <summary>
    ///     Position the membrane is assumed to be at before the first step runs.
    ///     <see cref="StretchStep.DurationValue"/> for <see cref="DurationKind.Time"/> steps
    ///     is documented as the ramp from the current position, so the polyline must start
    ///     somewhere; 100 % (rest) is that somewhere.
    /// </summary>
    private const double StartingPosition = 100.0;

    /// <summary>
    ///     Builds the timeline for <paramref name="protocol"/>. Returns an empty list when the
    ///     protocol is null or has no steps. <see cref="LoopStep"/> iterations are expanded
    ///     inline, so the returned time axis equals real execution time.
    ///     Pass <paramref name="speedContext"/> so <see cref="DurationKind.SpeedPercent"/>
    ///     steps can be resolved to wall-clock milliseconds via the stretcher firmware model;
    ///     when <c>null</c> those steps contribute zero time (a vertical jump in the graph).
    /// </summary>
    public static IReadOnlyList<TimelinePoint> Build(Protocol? protocol, SpeedPercentContext? speedContext = null)
    {
        if (protocol is null || protocol.Steps.Count == 0)
            return [];

        var points = new List<TimelinePoint> { new(0, StartingPosition) };
        var state = new BuilderState { TimeMs = 0, CurrentAmount = StartingPosition };
        AppendSteps(protocol.Steps, points, state, speedContext);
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
    /// <param name="speedContext">Firmware model used to resolve <see cref="DurationKind.SpeedPercent"/> steps.</param>
    /// <exception cref="NotSupportedException">Thrown when a <see cref="ProtocolStep"/> subtype is not recognized.</exception>
    private static void AppendSteps(
        IReadOnlyList<ProtocolStep> steps,
        List<TimelinePoint> points,
        BuilderState state,
        SpeedPercentContext? speedContext)
    {
        foreach (var step in steps)
        {
            switch (step)
            {
                case StretchStep s:
                    state.TimeMs += ResolveStretchDurationMs(s, state.CurrentAmount, speedContext);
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
                        AppendSteps(l.Children, points, state, speedContext);
                    }
                    break;

                default:
                    throw new NotSupportedException($"Unknown protocol step type: {step.GetType()}");
            }
        }
    }

    /// <summary>
    ///     Returns the wall-clock milliseconds a <see cref="StretchStep"/> will take given
    ///     the membrane's current amount. For <see cref="DurationKind.Time"/> steps this is
    ///     the stored value; for <see cref="DurationKind.SpeedPercent"/> steps it's the
    ///     resolved duration from the firmware model, or zero when no context is supplied
    ///     or the device's 100 % reference has not been set.
    /// </summary>
    private static double ResolveStretchDurationMs(
        StretchStep step, double currentAmountPercent, SpeedPercentContext? speedContext)
    {
        if (step.DurationKind == DurationKind.Time)
            return step.DurationValue;

        if (speedContext is null || speedContext.StepsInHundredPercent <= 0)
            return 0;

        var deltaPercent = Math.Abs(step.Amount - currentAmountPercent);
        var deltaSteps = (int)Math.Round(deltaPercent / 100.0 * speedContext.StepsInHundredPercent);
        if (deltaSteps <= 0) return 0;

        var config = speedContext.Config;
        var minMs = StretcherUtils.GetMaxSpeedTime(deltaSteps, config, true);
        var maxMs = StretcherUtils.GetMinSpeedTime(deltaSteps, true, config, true);
        var time = Time.FromSpeedPercentage((float)step.DurationValue);
        return time.Resolve(minMs, maxMs, config);
    }

    /// <summary>
    ///     Returns whether <paramref name="protocol"/> contains any <see cref="StretchStep"/>
    ///     whose duration is a <see cref="DurationKind.SpeedPercent"/>, searching recursively
    ///     through nested <see cref="LoopStep"/> children.
    /// </summary>
    public static bool UsesSpeedPercent(Protocol? protocol)
        => protocol is not null && AnyUsesSpeedPercent(protocol.Steps);

    /// <summary>
    ///     Recursively reports whether any step in <paramref name="steps"/> (or, for loops,
    ///     their children) is a <see cref="StretchStep"/> using
    ///     <see cref="DurationKind.SpeedPercent"/>.
    /// </summary>
    private static bool AnyUsesSpeedPercent(IReadOnlyList<ProtocolStep> steps)
    {
        foreach (var step in steps)
        {
            switch (step)
            {
                case StretchStep { DurationKind: DurationKind.SpeedPercent }:
                    return true;
                case LoopStep l when AnyUsesSpeedPercent(l.Children):
                    return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     Firmware context needed to convert a <see cref="DurationKind.SpeedPercent"/> step
    ///     into wall-clock milliseconds for the timeline preview.
    /// </summary>
    public sealed class SpeedPercentContext
    {
        /// <summary>
        ///     Initializes the context with the firmware config and the number of motor steps
        ///     the device considers to be 100 % stretch.
        /// </summary>
        public SpeedPercentContext(StretcherConfig config, int stepsInHundredPercent)
        {
            Config = config;
            StepsInHundredPercent = stepsInHundredPercent;
        }

        /// <summary>
        ///     Firmware configuration used by the stretcher SDK to derive min/max movement times.
        /// </summary>
        public StretcherConfig Config { get; }

        /// <summary>
        ///     Number of motor steps equivalent to 100 % stretch on the currently homed device.
        ///     A non-positive value indicates the device has not been homed yet.
        /// </summary>
        public int StepsInHundredPercent { get; }
    }
}

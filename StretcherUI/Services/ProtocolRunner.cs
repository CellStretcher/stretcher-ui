using System;
using System.Collections.Generic;
using Stretcher.Models;
using StretcherUI.Models.Protocol;

namespace StretcherUI.Services;

/// <summary>
///     Drives a <see cref="Stretcher.Stretcher"/> through the steps of a <see cref="Protocol"/>,
///     issuing one movement command per <see cref="StretchStep"/>.
/// </summary>
public static class ProtocolRunner
{
    /// <summary>
    ///     Runs <paramref name="protocol"/> on <paramref name="stretcher"/>, stopping at the first
    ///     <see cref="StretchStep"/> whose movement is rejected. Returns that step's raw
    ///     <see cref="MovementResult"/> and reports the offending step via <paramref name="failedStep"/>.
    /// </summary>
    /// <param name="stretcher">The stretcher to drive (a simulation stretcher when validating).</param>
    /// <param name="protocol">The protocol whose steps are executed in order.</param>
    /// <param name="failedStep">
    ///     On return, the step that failed validation, or <c>null</c> when every step passed.
    /// </param>
    /// <returns>
    ///     The failing step's <see cref="MovementResult"/>, or <see cref="MovementResult.Success"/>
    ///     when all steps pass.
    /// </returns>
    public static MovementResult Run(Stretcher.Stretcher stretcher, Protocol protocol, out ProtocolStep? failedStep)
    {
        return RunSteps(stretcher, protocol.Steps, out failedStep);
    }

    /// <summary>
    ///     Recursively walks <paramref name="steps"/> in order, issuing a movement for each
    ///     <see cref="StretchStep"/> and re-entering itself for each <see cref="LoopStep"/>
    ///     iteration. Returns as soon as a stretch step is rejected.
    /// </summary>
    /// <param name="stretcher">The stretcher to drive.</param>
    /// <param name="steps">Ordered steps to run.</param>
    /// <param name="failedStep">
    ///     On return, the step that failed, or <c>null</c> when every step in this branch passed.
    /// </param>
    /// <returns>The failing step's result, or <see cref="MovementResult.Success"/> when none fail.</returns>
    /// <exception cref="NotSupportedException">Thrown when a <see cref="ProtocolStep"/> subtype is not recognized.</exception>
    private static MovementResult RunSteps(
        Stretcher.Stretcher stretcher,
        IReadOnlyList<ProtocolStep> steps,
        out ProtocolStep? failedStep)
    {
        failedStep = null;

        foreach (var step in steps)
        {
            switch (step)
            {
                case StretchStep s:
                    var time = s.DurationKind == DurationKind.Time
                        ? Time.FromMilliseconds((int)s.DurationValue)
                        : Time.FromSpeedPercentage((float)s.DurationValue);

                    var res = stretcher.GoTo((float)s.Amount, time, s.IsBalancedStretching);
                    if (res.Status != MovementResultStatus.Success || res.Errors.Count != 0)
                    {
                        failedStep = s;
                        return res;
                    }

                    break;

                case WaitStep:
                    // Nothing to validate for a pause; real execution will apply the delay here.
                    break;

                case LoopStep l:
                    for (var i = 0; i < l.Iterations; i++)
                    {
                        var loopRes = RunSteps(stretcher, l.Children, out failedStep);
                        if (failedStep is not null)
                            return loopRes;
                    }

                    break;

                default:
                    throw new NotSupportedException($"Unknown protocol step type: {step.GetType()}");
            }
        }

        return MovementResult.Success();
    }
}

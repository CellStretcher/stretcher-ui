using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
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
    ///     Poll interval, in milliseconds, used while waiting for a real movement to start and finish.
    /// </summary>
    private const int PollIntervalMs = 50;

    /// <summary>
    ///     Maximum time, in milliseconds, to wait for an issued movement to enter the
    ///     <see cref="OperationalState.Moving"/> state before assuming it already completed. Bounds
    ///     the wait so a move that finishes before the first poll cannot stall execution.
    /// </summary>
    private const int MoveEngageTimeoutMs = 1000;

    /// <summary>
    ///     Validates <paramref name="protocol"/> against <paramref name="stretcher"/> (a simulation
    ///     stretcher whose movements complete instantly), stopping at the first <see cref="StretchStep"/>
    ///     whose movement is rejected. Returns that step's raw <see cref="MovementResult"/> and reports
    ///     the offending step via <paramref name="failedStep"/>.
    /// </summary>
    /// <param name="stretcher">The simulation stretcher to validate against.</param>
    /// <param name="protocol">The protocol whose steps are checked in order.</param>
    /// <param name="failedStep">
    ///     On return, the step that failed validation, or <c>null</c> when every step passed.
    /// </param>
    /// <returns>
    ///     The failing step's <see cref="MovementResult"/>, or <see cref="MovementResult.Success"/>
    ///     when all steps pass.
    /// </returns>
    /// <remarks>
    ///     Runs the shared walker in non-live mode, where the only suspension points (move-completion
    ///     polling and wait delays) are skipped, so the returned task always completes synchronously.
    ///     Blocking on it here therefore cannot deadlock, even on the UI thread.
    /// </remarks>
    public static MovementResult Run(Stretcher.Stretcher stretcher, Protocol protocol, out ProtocolStep? failedStep)
    {
        var (result, failed) = RunSteps(stretcher, protocol.Steps, live: false, controller: null, CancellationToken.None)
            .GetAwaiter().GetResult();
        failedStep = failed;
        return result;
    }

    /// <summary>
    ///     Runs <paramref name="protocol"/> on a real <paramref name="stretcher"/>, awaiting each
    ///     movement's completion before issuing the next step and applying <see cref="WaitStep"/>
    ///     delays. The <paramref name="controller"/> can pause the run between steps and request a
    ///     graceful cancellation that takes effect once the active movement finishes. Stops at the
    ///     first rejected <see cref="StretchStep"/>.
    /// </summary>
    /// <param name="stretcher">The real stretcher to drive.</param>
    /// <param name="protocol">The protocol whose steps are executed in order.</param>
    /// <param name="controller">Controls pause/resume and graceful cancellation of the run.</param>
    /// <returns>
    ///     A tuple of the failing step's <see cref="MovementResult"/> and that step, or
    ///     <see cref="MovementResult.Success"/> and <c>null</c> when every step passed.
    /// </returns>
    /// <exception cref="OperationCanceledException">Thrown when the controller's token is signalled.</exception>
    public static Task<(MovementResult Result, ProtocolStep? FailedStep)> RunAsync(
        Stretcher.Stretcher stretcher,
        Protocol protocol,
        ProtocolRunController controller)
    {
        return RunSteps(stretcher, protocol.Steps, live: true, controller, controller.Token);
    }

    /// <summary>
    ///     Recursively walks <paramref name="steps"/> in order, issuing a movement for each
    ///     <see cref="StretchStep"/> and re-entering itself for each <see cref="LoopStep"/> iteration.
    ///     When <paramref name="live"/> is <c>true</c> it awaits each movement's completion and honors
    ///     <see cref="WaitStep"/> delays (hardware execution); when <c>false</c> it skips both and runs
    ///     to completion synchronously (validation). Returns as soon as a stretch step is rejected.
    /// </summary>
    /// <param name="stretcher">The stretcher to drive.</param>
    /// <param name="steps">Ordered steps to run.</param>
    /// <param name="live">Whether to wait for real hardware between steps and apply wait delays.</param>
    /// <param name="controller">Pause/resume coordinator for live runs, or <c>null</c> for validation.</param>
    /// <param name="cancellationToken">Token used to abort execution at step boundaries.</param>
    /// <returns>The failing step's result and the step, or <see cref="MovementResult.Success"/> and <c>null</c>.</returns>
    /// <exception cref="NotSupportedException">Thrown when a <see cref="ProtocolStep"/> subtype is not recognized.</exception>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is signalled.</exception>
    private static async Task<(MovementResult Result, ProtocolStep? FailedStep)> RunSteps(
        Stretcher.Stretcher stretcher,
        IReadOnlyList<ProtocolStep> steps,
        bool live,
        ProtocolRunController? controller,
        CancellationToken cancellationToken)
    {
        foreach (var step in steps)
        {
            if (controller is not null)
                await controller.WaitWhilePausedAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            switch (step)
            {
                case StretchStep s:
                    var res = stretcher.GoTo((float)s.Amount, ResolveTime(s), s.IsBalancedStretching);
                    if (IsRejected(res))
                        return (res, s);

                    if (live)
                        await WaitForMoveCompletionAsync(stretcher);
                    break;

                case WaitStep w:
                    if (live && w.Duration > 0)
                        await Task.Delay(w.Duration, cancellationToken);
                    break;

                case LoopStep l:
                    for (var i = 0; i < l.Iterations; i++)
                    {
                        var (loopRes, failed) = await RunSteps(stretcher, l.Children, live, controller, cancellationToken);
                        if (failed is not null)
                            return (loopRes, failed);
                    }

                    break;

                default:
                    throw new NotSupportedException($"Unknown protocol step type: {step.GetType()}");
            }
        }

        return (MovementResult.Success(), null);
    }

    /// <summary>
    ///     Resolves a <see cref="StretchStep"/>'s duration into a <see cref="Time"/>, interpreting
    ///     <see cref="StretchStep.DurationValue"/> as either absolute milliseconds or a speed
    ///     percentage according to its <see cref="StretchStep.DurationKind"/>.
    /// </summary>
    /// <param name="step">The stretch step whose duration is resolved.</param>
    /// <returns>The corresponding <see cref="Time"/>.</returns>
    private static Time ResolveTime(StretchStep step) =>
        step.DurationKind == DurationKind.Time
            ? Time.FromMilliseconds((int)step.DurationValue)
            : Time.FromSpeedPercentage((float)step.DurationValue);

    /// <summary>
    ///     Whether a movement was rejected, i.e. it did not succeed or carries validation errors.
    /// </summary>
    /// <param name="result">The movement result to inspect.</param>
    /// <returns><c>true</c> when the movement was rejected; otherwise <c>false</c>.</returns>
    private static bool IsRejected(MovementResult result) =>
        result.Status != MovementResultStatus.Success || result.Errors.Count != 0;

    /// <summary>
    ///     Waits for an issued movement to engage and then complete by polling the stretcher's
    ///     <see cref="OperationalState"/>. First waits — bounded by <see cref="MoveEngageTimeoutMs"/> —
    ///     for the device to enter <see cref="OperationalState.Moving"/>, then waits for it to leave
    ///     that state. The wait is uncancellable so the active movement always runs to completion.
    /// </summary>
    /// <param name="stretcher">The stretcher whose state is polled.</param>
    private static async Task WaitForMoveCompletionAsync(Stretcher.Stretcher stretcher)
    {
        var stopwatch = Stopwatch.StartNew();
        while (stretcher.State.OperationalState != OperationalState.Moving
               && stopwatch.ElapsedMilliseconds < MoveEngageTimeoutMs)
        {
            await Task.Delay(PollIntervalMs);
        }

        while (stretcher.State.OperationalState == OperationalState.Moving)
            await Task.Delay(PollIntervalMs);
    }
}

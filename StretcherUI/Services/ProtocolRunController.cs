using System;
using System.Threading;
using System.Threading.Tasks;

namespace StretcherUI.Services;

/// <summary>
///     Coordinates pause/resume and graceful cancellation of a single protocol run.
/// </summary>
public sealed class ProtocolRunController : IDisposable
{
    /// <summary>
    ///     Guards <see cref="_resumeSource"/> and <see cref="IsPaused"/> against concurrent
    ///     access from the UI thread (pause/resume) and the runner thread (gate await).
    /// </summary>
    private readonly Lock _gate = new();

    /// <summary>
    ///     Signals graceful cancellation; its token is checked by the runner at each step boundary.
    /// </summary>
    private readonly CancellationTokenSource _cts = new();

    /// <summary>
    ///     Completion source whose task the runner awaits between steps. Completed while running,
    ///     replaced with an incomplete source while paused, and completed again on resume.
    /// </summary>
    private TaskCompletionSource _resumeSource = CreateCompletedSource();

    /// <summary>
    ///     Raised on the runner thread when a requested pause actually takes effect, i.e. the runner
    ///     has reached a step boundary and is about to suspend. Handlers must marshal to the UI thread.
    /// </summary>
    public event Action? PauseStarted;

    /// <summary>
    ///     Token signaled when the run is canceled. The runner observes it only at step
    ///     boundaries, so the active movement always completes first.
    /// </summary>
    public CancellationToken Token => _cts.Token;

    /// <summary>
    ///     Whether the run is currently paused. Toggled by <see cref="Pause"/> and <see cref="Resume"/>.
    /// </summary>
    private bool IsPaused { get; set; }

    /// <summary>
    ///     Releases the underlying <see cref="CancellationTokenSource"/>.
    /// </summary>
    public void Dispose() => _cts.Dispose();

    /// <summary>
    ///     Suspends the run at the next step boundary. Has no effect if already paused or canceled.
    /// </summary>
    public void Pause()
    {
        using (_gate.EnterScope())
        {
            if (IsPaused) return;
            IsPaused = true;
            _resumeSource = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }

    /// <summary>
    ///     Resumes a paused run, allowing the runner to proceed to the next step. Has no effect
    ///     if not paused.
    /// </summary>
    public void Resume()
    {
        using (_gate.EnterScope())
        {
            if (!IsPaused) return;
            IsPaused = false;
            _resumeSource.TrySetResult();
        }
    }

    /// <summary>
    ///     Requests graceful cancellation. Releases a paused run so it can observe the request,
    ///     then signals the token; the runner stops after the movement currently in flight finishes.
    /// </summary>
    public void Cancel()
    {
        Resume();
        _cts.Cancel();
    }

    /// <summary>
    ///     Completes once the run is not paused, used by the runner at each step boundary. Raises
    ///     <see cref="PauseStarted"/> when it must actually suspend, and throws
    ///     <see cref="OperationCanceledException"/> if cancellation is requested while paused.
    /// </summary>
    /// <param name="cancellationToken">Token observed while waiting for a resume.</param>
    /// <returns>A task that completes when the run is resumed or running.</returns>
    public Task WaitWhilePausedAsync(CancellationToken cancellationToken)
    {
        Task gate;
        using (_gate.EnterScope())
            gate = _resumeSource.Task;

        if (gate.IsCompleted)
            return gate;

        PauseStarted?.Invoke();
        return gate.WaitAsync(cancellationToken);
    }

    /// <summary>
    ///     Creates an already-completed source representing the running (not paused) state.
    /// </summary>
    /// <returns>A completed <see cref="TaskCompletionSource"/>.</returns>
    private static TaskCompletionSource CreateCompletedSource()
    {
        var source = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        source.SetResult();
        return source;
    }
}

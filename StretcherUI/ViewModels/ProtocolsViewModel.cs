using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using Stretcher.Manager;
using Stretcher.Models;
using StretcherUI.Models;
using StretcherUI.Models.Protocol;
using StretcherUI.Services;
using StretcherUI.Util;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides state for the protocols section on the home tab, exposing the protocol
///     currently loaded for execution and its flattened timeline for the preview graph.
///     Also drives the protocol selection dialog opened by the section's "Select" button.
/// </summary>
public sealed class ProtocolsViewModel : ViewModelBase
{
    /// <summary>
    ///     Shared application context used to access the config.
    /// </summary>
    private readonly SharedContext _appContext;

    /// <summary>
    ///     Callback supplied by the main window that switches the app to the Editor tab,
    ///     optionally loading the given protocol for editing.
    /// </summary>
    private readonly Action<Protocol?> _navigateToEditor;

    /// <summary>
    ///     Backing field for <see cref="ActiveProtocol"/>.
    /// </summary>
    private Protocol? _activeProtocol;

    /// <summary>
    ///     Backing field for <see cref="Points"/>.
    /// </summary>
    private IReadOnlyList<TimelinePoint>? _points;

    /// <summary>
    ///     Backing field for <see cref="IsSelectOverlayVisible"/>.
    /// </summary>
    private bool _isSelectOverlayVisible;

    /// <summary>
    ///     Backing field for <see cref="HasProtocols"/>.
    /// </summary>
    private bool _hasProtocols;

    /// <summary>
    ///     Backing field for <see cref="IsValidationResultVisible"/>.
    /// </summary>
    private bool _isValidationResultVisible;

    /// <summary>
    ///     Backing field for <see cref="ValidationResultTitle"/>.
    /// </summary>
    private string _validationResultTitle = string.Empty;

    /// <summary>
    ///     Backing field for <see cref="ValidationResultMessage"/>.
    /// </summary>
    private string _validationResultMessage = string.Empty;

    /// <summary>
    ///     Backing field for <see cref="ShowEditorLink"/>.
    /// </summary>
    private bool _showEditorLink;

    /// <summary>
    ///     Backing field for <see cref="IsValidationSuccess"/>.
    /// </summary>
    private bool _isValidationSuccess;

    /// <summary>
    ///     Backing field for <see cref="EstimatedExecutionTime"/>.
    /// </summary>
    private string _estimatedExecutionTime = string.Empty;

    /// <summary>
    ///     Backing field for <see cref="HasValidationWarning"/>.
    /// </summary>
    private bool _hasValidationWarning;

    /// <summary>
    ///     Backing field for <see cref="ValidationWarningMessage"/>.
    /// </summary>
    private string _validationWarningMessage = string.Empty;

    /// <summary>
    ///     Backing field for <see cref="IsRunning"/>.
    /// </summary>
    private bool _isRunning;

    /// <summary>
    ///     Backing field for <see cref="IsPaused"/>.
    /// </summary>
    private bool _isPaused;

    /// <summary>
    ///     Backing field for <see cref="IsCancelling"/>.
    /// </summary>
    private bool _isCancelling;

    /// <summary>
    ///     Backing field for <see cref="IsValidating"/>.
    /// </summary>
    private bool _isValidating;

    /// <summary>
    ///     Controller for the protocol run currently in flight, or <c>null</c> when no protocol is
    ///     running. Drives pause/resume and the graceful cancellation signalled by <see cref="RequestStop"/>.
    /// </summary>
    private ProtocolRunController? _runController;

    /// <summary>
    ///     Backing field for <see cref="PlayheadTimeMs"/>.
    /// </summary>
    private double? _playheadTimeMs;

    /// <summary>
    ///     Polls the device while a protocol runs, repositioning <see cref="PlayheadTimeMs"/> within
    ///     the segment reported by <see cref="_playheadPhase"/>.
    /// </summary>
    private readonly DispatcherTimer _playheadTimer;

    /// <summary>
    ///     Timeline segment currently executing, reported by the runner as each step begins, or
    ///     <c>null</c> before the first step.
    /// </summary>
    private RunPhase? _playheadPhase;

    /// <summary>
    ///     Elapsed time within the current segment, used to interpolate the playhead across a
    ///     <see cref="WaitStep"/> whose stretch amount does not change.
    /// </summary>
    private readonly Stopwatch _phaseStopwatch = new();

    /// <summary>
    ///     Initializes the view model with the shared application context.
    /// </summary>
    /// <param name="appContext">Shared context providing access to the stretcher and its configuration.</param>
    /// <param name="navigateToEditor">
    ///     Callback that switches the app to the Editor tab, optionally loading the given protocol.
    /// </param>
    public ProtocolsViewModel(SharedContext appContext, Action<Protocol?> navigateToEditor)
    {
        _appContext = appContext;
        _navigateToEditor = navigateToEditor;

        OpenSelectOverlayCommand = new RelayCommand(OpenSelectOverlay, () => !IsRunning && !IsValidating);
        CancelSelectCommand = new RelayCommand(() => IsSelectOverlayVisible = false);
        GoToEditorCommand = new RelayCommand(GoToEditor);
        PlayCommand = new AsyncRelayCommand(ValidateActiveProtocolAsync, () => !IsRunning && !IsValidating);
        DismissValidationResultCommand = new RelayCommand(() => IsValidationResultVisible = false);
        GoToEditorFromValidationCommand = new RelayCommand(GoToEditorFromValidation);
        StartCommand = new AsyncRelayCommand(StartProtocolAsync, () => !IsRunning);
        PauseResumeCommand = (RelayCommand)appContext.InputHandler.RegisterCommand(
            InputAction.PauseResumeProtocol, TogglePause);
        CancelCommand = (RelayCommand)appContext.InputHandler.RegisterCommand(
            InputAction.CancelProtocol, CancelProtocol, () => !IsCancelling);

        appContext.ProtocolManager.ProtocolsChanged += OnProtocolsChanged;
        appContext.HundredPercentReferenceChanged += RebuildPoints;

        _playheadTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        _playheadTimer.Tick += OnPlayheadTick;
    }

    /// <summary>
    ///     Rows shown in the protocol selection dialog. Rebuilt from the protocol manager's
    ///     current contents every time the dialog opens.
    /// </summary>
    public ObservableCollection<ProtocolSelectItemViewModel> SelectableProtocols { get; } = [];

    /// <summary>
    ///     Whether the protocol selection dialog is currently shown.
    /// </summary>
    public bool IsSelectOverlayVisible
    {
        get => _isSelectOverlayVisible;
        private set => SetProperty(ref _isSelectOverlayVisible, value);
    }

    /// <summary>
    ///     True when at least one protocol is loaded. Drives the dialog's empty-state placeholder.
    /// </summary>
    public bool HasProtocols
    {
        get => _hasProtocols;
        private set => SetProperty(ref _hasProtocols, value);
    }

    /// <summary>
    ///     Opens the protocol selection dialog with a fresh snapshot of the loaded protocols.
    ///     Disabled while a protocol is running.
    /// </summary>
    public RelayCommand OpenSelectOverlayCommand { get; }

    /// <summary>
    ///     Closes the protocol selection dialog without changing the active protocol.
    /// </summary>
    public RelayCommand CancelSelectCommand { get; }

    /// <summary>
    ///     Closes the protocol selection dialog and switches the app to the Editor tab,
    ///     where protocols can be created and imported.
    /// </summary>
    public RelayCommand GoToEditorCommand { get; }

    /// <summary>
    ///     Validates the active protocol against the stretcher's current position and settings
    ///     and shows the result dialog. Disabled while a protocol is running or already validating.
    /// </summary>
    public AsyncRelayCommand PlayCommand { get; }

    /// <summary>
    ///     Dismisses the validation result dialog.
    /// </summary>
    public RelayCommand DismissValidationResultCommand { get; }

    /// <summary>
    ///     Closes the validation result dialog and switches to the Editor tab so the protocol can
    ///     be adjusted.
    /// </summary>
    public RelayCommand GoToEditorFromValidationCommand { get; }

    /// <summary>
    ///     Starts the validated protocol on the device. Disabled while a protocol is already running.
    /// </summary>
    public AsyncRelayCommand StartCommand { get; }

    /// <summary>
    ///     Toggles the running protocol between paused and resumed. Pausing takes effect once the
    ///     active step finishes. Bound to the pause/resume button shown while a protocol is executing.
    /// </summary>
    public RelayCommand PauseResumeCommand { get; }

    /// <summary>
    ///     Requests a graceful cancellation of the running protocol. The active movement finishes
    ///     before execution stops; the device is never halted mid-movement. Bound to the cancel
    ///     button shown while a protocol is executing.
    /// </summary>
    public RelayCommand CancelCommand { get; }

    /// <summary>
    ///     Whether a protocol is currently executing on the device. Gates <see cref="StartCommand"/>
    ///     and <see cref="PlayCommand"/> and is observed by the home view model to suppress conflicting
    ///     shortcuts while a run is in flight.
    /// </summary>
    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (SetProperty(ref _isRunning, value))
            {
                PlayCommand.NotifyCanExecuteChanged();
                StartCommand.NotifyCanExecuteChanged();
                OpenSelectOverlayCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>
    ///     Whether the running protocol is currently paused. Drives the pause/resume button's icon
    ///     so it shows a resume action while paused and a pause action while running.
    /// </summary>
    public bool IsPaused
    {
        get => _isPaused;
        private set => SetProperty(ref _isPaused, value);
    }

    /// <summary>
    ///     Whether a graceful cancellation has been requested but the run has not yet stopped. While
    ///     true the pause/resume and cancel buttons are disabled and the cancel button shows a spinner,
    ///     since the cancel only takes effect once the active step finishes.
    /// </summary>
    public bool IsCancelling
    {
        get => _isCancelling;
        private set
        {
            if (SetProperty(ref _isCancelling, value))
                CancelCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>
    ///     Whether the active protocol is currently being validated.
    /// </summary>
    public bool IsValidating
    {
        get => _isValidating;
        private set
        {
            if (!SetProperty(ref _isValidating, value)) 
                return;
            
            PlayCommand.NotifyCanExecuteChanged();
            OpenSelectOverlayCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>
    ///     Whether the validation result dialog reports success. Drives the estimated-duration line
    ///     and the start button.
    /// </summary>
    public bool IsValidationSuccess
    {
        get => _isValidationSuccess;
        private set => SetProperty(ref _isValidationSuccess, value);
    }

    /// <summary>
    ///     Human-readable estimated execution time of the active protocol, shown on a successful
    ///     validation.
    /// </summary>
    public string EstimatedExecutionTime
    {
        get => _estimatedExecutionTime;
        private set => SetProperty(ref _estimatedExecutionTime, value);
    }

    /// <summary>
    ///     Whether the validation result dialog should show a cautionary note.
    /// </summary>
    public bool HasValidationWarning
    {
        get => _hasValidationWarning;
        private set => SetProperty(ref _hasValidationWarning, value);
    }

    /// <summary>
    ///     Cautionary note shown on a successful validation when the device is not at the 100% rest
    ///     position. Visible only while <see cref="HasValidationWarning"/> is true.
    /// </summary>
    public string ValidationWarningMessage
    {
        get => _validationWarningMessage;
        private set => SetProperty(ref _validationWarningMessage, value);
    }

    /// <summary>
    ///     Whether the validation result dialog (success or error) is currently shown.
    /// </summary>
    public bool IsValidationResultVisible
    {
        get => _isValidationResultVisible;
        private set => SetProperty(ref _isValidationResultVisible, value);
    }

    /// <summary>
    ///     Headline of the validation result dialog.
    /// </summary>
    public string ValidationResultTitle
    {
        get => _validationResultTitle;
        private set => SetProperty(ref _validationResultTitle, value);
    }

    /// <summary>
    ///     Body text of the validation result dialog.
    /// </summary>
    public string ValidationResultMessage
    {
        get => _validationResultMessage;
        private set => SetProperty(ref _validationResultMessage, value);
    }

    /// <summary>
    ///     Whether the validation result dialog should offer the "Go to editor" link. Shown for
    ///     results the editor can resolve (an invalid or empty protocol), hidden otherwise (e.g.
    ///     a missing 100% reference, which is set from the controls section, or a success).
    /// </summary>
    public bool ShowEditorLink
    {
        get => _showEditorLink;
        private set => SetProperty(ref _showEditorLink, value);
    }

    /// <summary>
    ///     The protocol currently loaded for execution, or null when none is loaded.
    ///     Setting it rebuilds <see cref="Points"/> and refreshes <see cref="ActiveProtocolName"/>.
    /// </summary>
    public Protocol? ActiveProtocol
    {
        get => _activeProtocol;
        set
        {
            if (!SetProperty(ref _activeProtocol, value)) return;
            OnPropertyChanged(nameof(ActiveProtocolName));
            RebuildPoints();
        }
    }

    /// <summary>
    ///     Name of the active protocol, or <c>null</c> when none is loaded. 
    /// </summary>
    public string? ActiveProtocolName => _activeProtocol?.Name;

    /// <summary>
    ///     Timeline points rendered by the preview graph. <c>null</c> when no protocol is
    ///     loaded (the graph shows its placeholder); an empty list when the loaded protocol
    ///     has no steps; otherwise the flattened polyline vertices.
    /// </summary>
    public IReadOnlyList<TimelinePoint>? Points
    {
        get => _points;
        private set => SetProperty(ref _points, value);
    }

    /// <summary>
    ///     Cumulative time, in milliseconds, of the running protocol's current position, driving the
    ///     preview graph's vertical progress line. <c>null</c> when no protocol is running, which
    ///     hides the line.
    /// </summary>
    public double? PlayheadTimeMs
    {
        get => _playheadTimeMs;
        private set => SetProperty(ref _playheadTimeMs, value);
    }

    /// <summary>
    ///     Rebuilds <see cref="SelectableProtocols"/> from the protocol manager's current
    ///     contents (so edits made in the editor are always reflected) and shows the dialog.
    /// </summary>
    private void OpenSelectOverlay()
    {
        SelectableProtocols.Clear();
        foreach (var protocol in _appContext.ProtocolManager.Protocols)
        {
            SelectableProtocols.Add(new ProtocolSelectItemViewModel(
                protocol,
                ReferenceEquals(protocol, ActiveProtocol),
                SelectProtocol));
        }

        HasProtocols = SelectableProtocols.Count > 0;
        IsSelectOverlayVisible = true;
    }

    /// <summary>
    ///     Sets <paramref name="protocol"/> as the active protocol and closes the dialog.
    /// </summary>
    /// <param name="protocol">The protocol chosen in the selection dialog.</param>
    private void SelectProtocol(Protocol protocol)
    {
        ActiveProtocol = protocol;
        IsSelectOverlayVisible = false;
    }

    /// <summary>
    ///     Closes the dialog and invokes the navigation callback to switch to the Editor tab.
    /// </summary>
    private void GoToEditor()
    {
        IsSelectOverlayVisible = false;
        _navigateToEditor(null);
    }

    /// <summary>
    ///     Keeps <see cref="ActiveProtocol"/> in sync with persisted protocol changes made
    ///     elsewhere (e.g. the editor). Clears the selection when the active protocol was
    ///     deleted; otherwise refreshes the name binding and the preview graph, since
    ///     <see cref="Protocol"/> instances are shared and do not raise change notifications.
    /// </summary>
    private void OnProtocolsChanged()
    {
        if (_activeProtocol is null)
            return;

        if (!_appContext.ProtocolManager.Protocols.Contains(_activeProtocol))
        {
            ActiveProtocol = null;
            return;
        }

        OnPropertyChanged(nameof(ActiveProtocol));
        OnPropertyChanged(nameof(ActiveProtocolName));
        RebuildPoints();
    }

    /// <summary>
    ///     Validates <see cref="ActiveProtocol"/> by running it on a throwaway stretcher backed by
    ///     a <see cref="SimulationSerialManager"/>, seeded from the real device's current position
    ///     and settings. Stops at the first invalid step and shows an error dialog naming the step
    ///     and reason; shows a success dialog when every step is valid. The real device is never
    ///     touched.
    /// </summary>
    private async Task ValidateActiveProtocolAsync()
    {
        if (_activeProtocol is null || _activeProtocol.Steps.Count == 0)
        {
            ShowValidationResult("Validation failed", "Add at least one step before validating.",
                showEditorLink: true);
            return;
        }

        var realStretcher = _appContext.Stretcher;
        if (realStretcher.StepsInHundredPercent <= 0)
        {
            ShowValidationResult(
                "Validation failed",
                "Set the 100% reference before validating a protocol.",
                showEditorLink: false);
            return;
        }

        var protocol = _activeProtocol;
        IsValidating = true;
        try
        {
            // The simulation run is a blocking call, so it is performed off the UI thread to keep
            // the spinner animating and the window responsive while validation is in flight.
            var (result, failedStep) = await Task.Run(() =>
            {
                var simSerialManager = new SimulationSerialManager();
                var validationStretcher = new Stretcher.Stretcher(simSerialManager, _appContext.StretcherConfigManager);
                var config = _appContext.StretcherConfigManager.StretcherConfig with { AutoCorrectInvalidMovements = false };
                simSerialManager.SetUpForValidation(validationStretcher, realStretcher.MotorPositions, config);
                validationStretcher.SetHundredPercent(realStretcher.StepsInHundredPercent);
                validationStretcher.Rotation = realStretcher.Rotation;
                validationStretcher.State.IsMembraneMounted = realStretcher.State.IsMembraneMounted;

                var runResult = ProtocolRunner.Run(validationStretcher, protocol, out var failed);
                return (runResult, failed);
            });

            if (result is { Status: MovementResultStatus.Success, Errors.Count: 0 })
            {
                var totalMs = 0.0;
                if (_points is { Count: > 0 })
                    totalMs = _points[^1].TimeMs;

                EstimatedExecutionTime = $"Estimated duration: {FormatDuration(totalMs)}";
                ShowValidationResult("Protocol is valid", "All steps can be executed from the current position.",
                    showEditorLink: false);
                IsValidationSuccess = true;
                SetStartingPositionWarning(realStretcher);
                return;
            }

            ShowValidationResult("Validation failed", BuildFailureMessage(failedStep, result), showEditorLink: true);
        }
        finally
        {
            IsValidating = false;
        }
    }

    /// <summary>
    ///     Closes the validation result dialog and navigates to the Editor tab, loading the
    ///     validated protocol so it opens for editing automatically.
    /// </summary>
    private void GoToEditorFromValidation()
    {
        IsValidationResultVisible = false;
        _navigateToEditor(_activeProtocol);
    }

    /// <summary>
    ///     Runs the validated active protocol on the real stretcher. Shows a toast when execution
    ///     starts and another when it ends - success, an aborted run, or a rejected step. Re-entry
    ///     is guarded by <see cref="IsRunning"/>; validation (which gates this command's caller) has
    ///     already confirmed the protocol is executable from the current position.
    /// </summary>
    private async Task StartProtocolAsync()
    {
        if (IsRunning || _activeProtocol is null)
            return;

        IsValidationResultVisible = false;

        var protocol = _activeProtocol;
        var controller = new ProtocolRunController();

        controller.PauseStarted += () =>
            Dispatcher.UIThread.Post(() => Toast.Info($"Protocol '{protocol.Name}' paused."));
        _runController = controller;
        IsRunning = true;
        IsPaused = false;
        IsCancelling = false;

        StartPlayhead();
        // Reports the running segment on the UI thread.
        var progress = new Progress<RunPhase>(OnRunPhase);
        Toast.Info($"Running protocol '{protocol.Name}'.");

        try
        {
            var (result, failedStep) =
                await Task.Run(() => ProtocolRunner.RunAsync(_appContext.Stretcher, protocol, controller, progress),
                    controller.Token);

            if (failedStep is null)
                Toast.Success($"Protocol '{protocol.Name}' finished.");
            else
                Toast.Error(BuildFailureMessage(failedStep, result));
        }
        catch (OperationCanceledException)
        {
            Toast.Warning($"Protocol '{protocol.Name}' cancelled.");
        }
        catch (Exception e)
        {
            Log.Error(e, "Protocol '{Name}' execution failed.", protocol.Name);
            Toast.Error($"Protocol '{protocol.Name}' could not be run.");
        }
        finally
        {
            StopPlayhead();
            IsRunning = false;
            IsPaused = false;
            IsCancelling = false;
            _runController = null;
            controller.Dispose();
        }
    }

    /// <summary>
    ///     Requests a graceful cancellation of the protocol run currently in flight, if any. The
    ///     active movement finishes before execution stops.
    /// </summary>
    private void RequestStop()
    {
        _runController?.Cancel();
    }

    /// <summary>
    ///     Shows the preview graph's progress line at the timeline origin and begins polling to
    ///     track the device once the first step is reported.
    /// </summary>
    private void StartPlayhead()
    {
        _playheadPhase = null;
        PlayheadTimeMs = 0;
        _playheadTimer.Start();
    }

    /// <summary>
    ///     Stops polling and hides the progress line.
    /// </summary>
    private void StopPlayhead()
    {
        _playheadTimer.Stop();
        _phaseStopwatch.Reset();
        _playheadPhase = null;
        PlayheadTimeMs = null;
    }

    /// <summary>
    ///     Records the timeline segment the run just entered and repositions the playhead at its
    ///     start. Raised on the UI thread by the run's <see cref="Progress{T}"/> as each step begins.
    /// </summary>
    /// <param name="phase">The segment now executing.</param>
    private void OnRunPhase(RunPhase phase)
    {
        _playheadPhase = phase;
        _phaseStopwatch.Restart();
        UpdatePlayheadPosition();
    }

    /// <summary>
    ///     Polls the device and repositions the playhead within the current segment.
    /// </summary>
    private void OnPlayheadTick(object? sender, EventArgs e) => UpdatePlayheadPosition();

    /// <summary>
    ///     Places the playhead within the executing segment by mapping the device's live state onto
    ///     the segment's time span.
    /// </summary>
    private void UpdatePlayheadPosition()
    {
        if (_playheadPhase is not { } phase || _points is not { } points)
            return;

        var index = phase.SegmentIndex;
        if (index < 1 || index >= points.Count)
            return;

        var start = points[index - 1];
        var end = points[index];

        double fraction;
        if (phase.IsStretch)
        {
            var positions = _appContext.Stretcher.MotorPositions;
            var current = phase.Motor switch
            {
                TrackedMotor.LeftArm => positions.LeftArmX,
                TrackedMotor.RightArm => positions.RightArmX,
                _ => positions.Y
            };
            fraction = phase.Delta <= 0 ? 1.0 : (double)Math.Abs(current - phase.Start) / phase.Delta;
        }
        else
        {
            fraction = _phaseStopwatch.Elapsed.TotalMilliseconds / (end.TimeMs - start.TimeMs);
        }

        fraction = Math.Clamp(fraction, 0.0, 1.0);
        PlayheadTimeMs = start.TimeMs + fraction * (end.TimeMs - start.TimeMs);
    }

    /// <summary>
    ///     Toggles the running protocol between paused and resumed, mirroring the controller's state
    ///     into <see cref="IsPaused"/> and toasting the outcome.
    /// </summary>
    private void TogglePause()
    {
        var controller = _runController;
        if (controller is null || IsCancelling)
            return;

        var name = _activeProtocol?.Name;
        if (IsPaused)
        {
            controller.Resume();
            Toast.Info($"Protocol '{name}' resumed.");
        }
        else
        {
            controller.Pause();
            Toast.Info($"Pause queued - protocol '{name}' will pause after the current step.");
        }

        IsPaused = !IsPaused;
    }

    /// <summary>
    ///     Requests a graceful cancellation of the running protocol, stopping it once the active
    ///     movement finishes without halting the device mid-movement.
    /// </summary>
    private void CancelProtocol()
    {
        if (_runController is null || IsCancelling)
            return;

        var wasPaused = IsPaused;
        IsCancelling = true;
        RequestStop();

        if (!wasPaused)
            Toast.Info($"Stop queued - protocol '{_activeProtocol?.Name}' will stop after the current step.");
    }

    /// <summary>
    ///     Populates and shows the validation result dialog.
    /// </summary>
    /// <param name="title">Dialog headline.</param>
    /// <param name="message">Dialog body text.</param>
    /// <param name="showEditorLink">Whether to offer the "Go to editor" link.</param>
    private void ShowValidationResult(string title, string message, bool showEditorLink)
    {
        ValidationResultTitle = title;
        ValidationResultMessage = message;
        ShowEditorLink = showEditorLink;
        IsValidationSuccess = false;
        HasValidationWarning = false;
        IsValidationResultVisible = true;
    }

    /// <summary>
    ///     Sets the cautionary note shown on a successful validation when the device is not at the
    ///     set 100% position.
    /// </summary>
    /// <param name="realStretcher">The live device whose current position is checked.</param>
    private void SetStartingPositionWarning(Stretcher.Stretcher realStretcher)
    {
        var currentPercent = realStretcher.GetCurrentStretchPercentage();
        if (float.IsInfinity(currentPercent) || Math.Abs(currentPercent - 100.0) <= 0.1)
            return;

        ValidationWarningMessage =
            $"The device is at {currentPercent.ToString("0.#", CultureInfo.InvariantCulture)}%, not the set 100% " +
            "position. The protocol will start from here, not from 100%. To run it from the start, either go " +
            "back to 100% or set the current position as the new 100%.";
        HasValidationWarning = true;
    }

    /// <summary>
    ///     Formats a duration in milliseconds as a short, human-readable string (e.g. "12.3 s" or
    ///     "2 min 5 s").
    /// </summary>
    /// <param name="milliseconds">The duration to format.</param>
    /// <returns>The formatted duration.</returns>
    private static string FormatDuration(double milliseconds)
    {
        var totalSeconds = milliseconds / 1000.0;
        if (totalSeconds < 60)
            return $"{totalSeconds.ToString("0.#", CultureInfo.InvariantCulture)} s";

        var minutes = (int)(totalSeconds / 60);
        var seconds = (int)Math.Round(totalSeconds - minutes * 60);
        if (seconds == 60)
        {
            minutes++;
            seconds = 0;
        }

        return $"{minutes} min {seconds} s";
    }

    /// <summary>
    ///     Builds a human-readable failure message from the offending step and its movement result.
    /// </summary>
    /// <param name="failedStep">The step that failed validation, if known.</param>
    /// <param name="result">The raw movement result carrying the validation errors.</param>
    /// <returns>A sentence describing which step failed and why.</returns>
    private static string BuildFailureMessage(ProtocolStep? failedStep, MovementResult result)
    {
        var reason = result.Errors.Count > 0
            ? ValidationErrorText(result.Errors[0].Error)
            : "the movement was rejected";

        var detail = failedStep is StretchStep stretch
            ? $"Stretch to {stretch.Amount.ToString("0.#", CultureInfo.InvariantCulture)}% {reason}."
            : $"A step {reason}.";

        return $"With the currently set 100%, the protocol is not executable. {detail}";
    }

    /// <summary>
    ///     Maps a <see cref="ValidationError"/> to a readable clause for the failure message.
    /// </summary>
    /// <param name="error">The validation error reported by the stretcher.</param>
    /// <returns>A clause that completes the sentence "Stretch to X% &lt;clause&gt;.".</returns>
    private static string ValidationErrorText(ValidationError error) => MovementFeedback.Describe(error);

    /// <summary>
    ///     Rebuilds <see cref="Points"/> from <see cref="ActiveProtocol"/>. Sets <c>null</c>
    ///     when no protocol is loaded so the graph control renders its placeholder.
    /// </summary>
    private void RebuildPoints()
    {
        if (_activeProtocol is null)
        {
            Points = null;
            return;
        }

        var context = new ProtocolTimeline.SpeedPercentContext(
            _appContext.StretcherConfigManager.StretcherConfig,
            _appContext.Stretcher.StepsInHundredPercent);
        Points = ProtocolTimeline.Build(_activeProtocol, context);
    }
}

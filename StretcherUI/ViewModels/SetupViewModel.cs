using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using Stretcher.Manager;
using Stretcher.Models;
using Stretcher.Utils;
using StretcherUI.Models;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides state and behavior for the setup wizard overlay (connect, initialize, align, membrane insertion).
/// </summary>
public sealed class SetupViewModel : ViewModelBase
{
    /// <summary>
    ///     Shared application context providing access to the stretcher and serial manager.
    /// </summary>
    private readonly SharedContext _appContext;

    /// <summary>
    ///     Backing field for <see cref="IsOverlayVisible"/>.
    ///     Defaults to <c>true</c> so the setup overlay is shown on first paint — it is only hidden
    ///     once <see cref="UpdateStatus"/> confirms the device has reached <see cref="OperationalState.Initialized"/>.
    /// </summary>
    private bool _isOverlayVisible = true;

    /// <summary>
    ///     Backing field for <see cref="CurrentStep"/>.
    /// </summary>
    private SetupStep _currentStep;

    /// <summary>
    ///     Backing field for <see cref="SelectedPort"/>.
    /// </summary>
    private KeyValuePair<string, string>? _selectedPort;

    /// <summary>
    ///     Backing field for <see cref="IsBusy"/>.
    /// </summary>
    private bool _isBusy;

    /// <summary>
    ///     Backing field for <see cref="IsConnecting"/>.
    /// </summary>
    private bool _isConnecting;

    /// <summary>
    ///     Backing field for <see cref="IsWarningAcknowledged"/>.
    /// </summary>
    private bool _isWarningAcknowledged;

    /// <summary>
    ///     Backing field for <see cref="IsAlignmentToolsRemovedAcknowledged"/>.
    /// </summary>
    private bool _isAlignmentToolsRemovedAcknowledged;

    /// <summary>
    ///     Set to <c>true</c> after the Move command has been sent; used by
    ///     <see cref="UpdateStatus"/> to wait for <c>IsMoveInProgress</c> to clear
    ///     before transitioning to <see cref="SetupStep.AlignReady"/>.
    /// </summary>
    private bool _moveCommandSent;

    /// <summary>
    ///     Backing field for <see cref="MembraneSliderValue"/>.
    /// </summary>
    private int _membraneSliderValue = 50;

    /// <summary>
    ///     Backing field for <see cref="IsReInitialize"/>.
    /// </summary>
    private bool _isReInitialize;

    /// <summary>
    ///     Initializes commands and state for the setup wizard.
    /// </summary>
    /// <param name="appContext">Shared context providing access to the stretcher and serial manager.</param>
    public SetupViewModel(SharedContext appContext)
    {
        _appContext = appContext;

        AvailablePorts = new ObservableCollection<KeyValuePair<string, string>>();

        StartSetupCommand = new AsyncRelayCommand(StartSetupAsync);
        RefreshPortsCommand = new AsyncRelayCommand(RefreshPortsAsync);
        ConnectCommand = new AsyncRelayCommand(ConnectAsync, CanConnect);
        InitializeCommand = new RelayCommand(ShowInitializeWarning);
        ConfirmInitializeCommand = new AsyncRelayCommand(ConfirmInitializeAsync);
        CancelInitializeCommand = new RelayCommand(CancelInitialize);
        ConfirmReAlignCommand = new AsyncRelayCommand(ConfirmReAlignAsync);
        GoHomeCommand = new RelayCommand(GoHome);
        AlignContinueCommand = new RelayCommand(AlignContinue);
        StretchCommand = new RelayCommand(Stretch);
        ContractCommand = new RelayCommand(Contract);
        FinishAlignCommand = new RelayCommand(FinishAlign);
        ConfirmRemoveAlignmentToolsCommand = new RelayCommand(ConfirmRemoveAlignmentTools);
        CancelRemoveAlignmentToolsCommand = new RelayCommand(CancelRemoveAlignmentTools);
    }

    /// <summary>
    ///     Controls whether the full-screen setup overlay is shown.
    /// </summary>
    public bool IsOverlayVisible
    {
        get => _isOverlayVisible;
        private set => SetProperty(ref _isOverlayVisible, value);
    }

    /// <summary>
    ///     The active setup step. Setting this raises change notifications for all
    ///     step-visibility properties so the UI shows only the current panel.
    /// </summary>
    private SetupStep CurrentStep
    {
        get => _currentStep;
        set
        {
            if (!SetProperty(ref _currentStep, value))
                return;

            OnPropertyChanged(nameof(IsPreSetupVisible));
            OnPropertyChanged(nameof(IsConnectStepVisible));
            OnPropertyChanged(nameof(IsInitializeStepVisible));
            OnPropertyChanged(nameof(IsWarningStepVisible));
            OnPropertyChanged(nameof(IsAlignWarningVisible));
            OnPropertyChanged(nameof(IsAlignReadyVisible));
            OnPropertyChanged(nameof(IsRemoveAlignmentToolsWarningVisible));
            OnPropertyChanged(nameof(IsInsertMembraneVisible));
        }
    }

    /// <summary>
    ///     True when the overlay is shown but no step has been started yet.
    /// </summary>
    public bool IsPreSetupVisible => CurrentStep == SetupStep.None && IsOverlayVisible;

    /// <summary>
    ///     True when the port-selection step is active.
    /// </summary>
    public bool IsConnectStepVisible => CurrentStep == SetupStep.ConnectPort;

    /// <summary>
    ///     True when the "device not initialized" prompt is active.
    /// </summary>
    public bool IsInitializeStepVisible => CurrentStep == SetupStep.Initialize;

    /// <summary>
    ///     True when the initialization warning / loading step is active.
    /// </summary>
    public bool IsWarningStepVisible => CurrentStep is SetupStep.InitializeWarning or SetupStep.Initializing;

    /// <summary>
    ///     True when the re-alignment warning step is active (entered via the navbar "Align device"
    ///     action); the arms move back to the align position once the user confirms.
    /// </summary>
    public bool IsAlignWarningVisible => CurrentStep == SetupStep.AlignWarning;

    /// <summary>
    ///     True when the arms have reached the align position and the user can proceed.
    /// </summary>
    public bool IsAlignReadyVisible => CurrentStep == SetupStep.AlignReady;

    /// <summary>
    ///     True when the alignment-tool removal warning is active.
    /// </summary>
    public bool IsRemoveAlignmentToolsWarningVisible =>
        CurrentStep == SetupStep.RemoveAlignmentToolsWarning;

    /// <summary>
    ///     True when the membrane insertion controls are active.
    /// </summary>
    public bool IsInsertMembraneVisible => CurrentStep == SetupStep.InsertMembrane;

    /// <summary>
    ///     Available serial ports as key (port name) / value (display name) pairs.
    /// </summary>
    public ObservableCollection<KeyValuePair<string, string>> AvailablePorts { get; }

    /// <summary>
    ///     The currently selected serial port, or <c>null</c> if none is chosen.
    /// </summary>
    public KeyValuePair<string, string>? SelectedPort
    {
        get => _selectedPort;
        set
        {
            if (SetProperty(ref _selectedPort, value))
                ConnectCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>
    ///     Indicates whether a long-running operation is in progress; disables interactive controls.
    /// </summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(CanConfirmInitialize));
            }
        }
    }

    /// <summary>
    ///     True while a connect attempt is in flight. Drives the Connect button's spinner
    ///     without being raised during port-list refreshes (which also use <see cref="IsBusy"/>).
    /// </summary>
    public bool IsConnecting
    {
        get => _isConnecting;
        private set => SetProperty(ref _isConnecting, value);
    }

    /// <summary>
    ///     Bound to the warning toggle; must be true before initialization can proceed.
    /// </summary>
    public bool IsWarningAcknowledged
    {
        get => _isWarningAcknowledged;
        set
        {
            if (SetProperty(ref _isWarningAcknowledged, value))
                OnPropertyChanged(nameof(CanConfirmInitialize));
        }
    }

    /// <summary>
    ///     Bound to the alignment-tool-removal toggle; must be true before the user can
    ///     proceed from the alignment step to membrane insertion.
    /// </summary>
    public bool IsAlignmentToolsRemovedAcknowledged
    {
        get => _isAlignmentToolsRemovedAcknowledged;
        set
        {
            if (SetProperty(ref _isAlignmentToolsRemovedAcknowledged, value))
                OnPropertyChanged(nameof(CanConfirmRemoveAlignmentTools));
        }
    }

    /// <summary>
    ///     Speed percentage (1–100) used for stretch and contract operations during membrane insertion.
    /// </summary>
    public int MembraneSliderValue
    {
        get => _membraneSliderValue;
        set => SetProperty(ref _membraneSliderValue, value);
    }

    /// <summary>
    ///     True when the warning step was entered via the navbar "Initialize device" action on an
    ///     already-initialized device.
    /// </summary>
    public bool IsReInitialize
    {
        get => _isReInitialize;
        private set => SetProperty(ref _isReInitialize, value);
    }

    /// <summary>
    ///     True when the user has acknowledged the warning and no operation is running.
    /// </summary>
    public bool CanConfirmInitialize => IsWarningAcknowledged && !IsBusy;

    /// <summary>
    ///     True when the user has confirmed the alignment tools have been removed.
    /// </summary>
    public bool CanConfirmRemoveAlignmentTools => IsAlignmentToolsRemovedAcknowledged;

    /// <summary>
    ///     Evaluates device state and enters the appropriate setup step.
    /// </summary>
    public IAsyncRelayCommand StartSetupCommand { get; }

    /// <summary>
    ///     Re-scans available serial ports.
    /// </summary>
    public IAsyncRelayCommand RefreshPortsCommand { get; }

    /// <summary>
    ///     Connects to <see cref="SelectedPort"/> and advances the setup flow.
    /// </summary>
    public IAsyncRelayCommand ConnectCommand { get; }

    /// <summary>
    ///     Shows the initialization warning step.
    /// </summary>
    public IRelayCommand InitializeCommand { get; }

    /// <summary>
    ///     Sends the initialize command after the user acknowledges the warning.
    /// </summary>
    public IAsyncRelayCommand ConfirmInitializeCommand { get; }

    /// <summary>
    ///     Returns from the warning step to the initialize prompt.
    /// </summary>
    public IRelayCommand CancelInitializeCommand { get; }

    /// <summary>
    ///     Moves the arms back to the align position after the user acknowledges the re-alignment
    ///     warning, then advances to the align-ready step.
    /// </summary>
    public IAsyncRelayCommand ConfirmReAlignCommand { get; }

    /// <summary>
    ///     Closes the setup overlay and returns to the home screen.
    /// </summary>
    public IRelayCommand GoHomeCommand { get; }

    /// <summary>
    ///     Advances from the align-ready step to the membrane insertion step.
    /// </summary>
    public IRelayCommand AlignContinueCommand { get; }

    /// <summary>
    ///     Stretches the membrane by a distance and speed derived from <see cref="MembraneSliderValue"/>.
    /// </summary>
    public IRelayCommand StretchCommand { get; }

    /// <summary>
    ///     Contracts the membrane by a distance and speed derived from <see cref="MembraneSliderValue"/>.
    /// </summary>
    public IRelayCommand ContractCommand { get; }

    /// <summary>
    ///     Saves the current position as 100% reference and closes the overlay.
    /// </summary>
    public IRelayCommand FinishAlignCommand { get; }

    /// <summary>
    ///     Advances from the alignment-tool removal warning to the membrane insertion step.
    /// </summary>
    public IRelayCommand ConfirmRemoveAlignmentToolsCommand { get; }

    /// <summary>
    ///     Returns from the alignment-tool removal warning to the align-ready step.
    /// </summary>
    public IRelayCommand CancelRemoveAlignmentToolsCommand { get; }

    /// <summary>
    ///     Determines the current device state and navigates to the appropriate setup step.
    /// </summary>
    private async Task StartSetupAsync()
    {
        CurrentStep = SetupStep.ConnectPort;
        await RefreshPortsAsync();
    }

    /// <summary>
    ///     Disconnects the current device and reopens the port-selection step so the user can
    ///     connect a different device. Invoked from the navbar hamburger menu.
    /// </summary>
    public async Task StartConnectNewDeviceAsync()
    {
        IsOverlayVisible = true;
        CurrentStep = SetupStep.ConnectPort;

        _appContext.SuppressNextDisconnectNotification = true;
        await Task.Run(() => _appContext.Stretcher.Disconnect());
        await RefreshPortsAsync();
    }

    /// <summary>
    ///     Reopens the initialization warning step so the user can re-run initialization.
    ///     Suppresses the poller's auto-advance so an already-initialized device stays on the warning.
    /// </summary>
    public void StartReInitialize()
    {
        IsReInitialize = true;
        IsWarningAcknowledged = false;
        IsOverlayVisible = true;
        CurrentStep = SetupStep.InitializeWarning;
    }

    /// <summary>
    ///     Opens the re-alignment warning step so the user can confirm the device is clear before
    ///     the arms move back to the align position. The move and transition to AlignReady happen
    ///     once the user confirms via <see cref="ConfirmReAlignAsync"/>.
    /// </summary>
    public void StartReAlign()
    {
        IsWarningAcknowledged = false;
        IsAlignmentToolsRemovedAcknowledged = false;
        IsOverlayVisible = true;
        CurrentStep = SetupStep.AlignWarning;
    }

    /// <summary>
    ///     Refreshes the list of available serial ports.
    /// </summary>
    private async Task RefreshPortsAsync()
    {
        IsBusy = true;

        try
        {
            var ports = await Task.Run(StretcherUtils.GetSerialPorts);

            if (_appContext.ConfigManager.Config.OperatingMode != OperatingMode.Normal)
            {
                var port = SimulationSerialManager.PortNameUninitialized;
                ports.Add(port, port);
                port = SimulationSerialManager.PortNameInitialized;
                ports.Add(port, port);
            }

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                AvailablePorts.Clear();
                SelectedPort = null;

                foreach (var port in ports)
                    AvailablePorts.Add(port);

                SelectedPort = null;
            });
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    ///     Returns whether a connection attempt is allowed (port selected and not busy).
    /// </summary>
    private bool CanConnect() => SelectedPort != null && !IsBusy;

    /// <summary>
    ///     Connects to the selected serial port and advances to the next setup step.
    /// </summary>
    private async Task ConnectAsync()
    {
        if (SelectedPort == null)
        {
            Log.Error("Selected port is not set");
            return;
        }

        var portName = SelectedPort.Value.Key;
        IsBusy = true;
        IsConnecting = true;

        try
        {
            await Task.Run(() =>
            {
                try
                {
                    _appContext.Stretcher.Connect(portName);
                }
                catch (Exception e)
                {
                    Log.Error("Failed to connect to stretcher on port {Port}: {Error}", portName, e.Message);
                    return;
                }

                // Query status after connecting so a previously-initialized device is detected,
                // this skips the init flow when the UI restarted mid-session or the hardware
                // disconnected briefly without losing its initialized state.
                if (_appContext.Stretcher.State.OperationalState >= OperationalState.Connected)
                {
                    // order of execution is important otherwise a short delay is needed or the
                    // health check gets lost (likely a firmware issue)
                    _appContext.Stretcher.GetStatus();
                    _appContext.Stretcher.GetStatus(false);
                }
            });

            var stopWatch = System.Diagnostics.Stopwatch.StartNew();
            while (_appContext.Stretcher.State.OperationalState is not OperationalState.Initialized)
            {
                // Wait slightly longer than the 250ms timeout to ensure smooth screen transitions
                if (stopWatch.Elapsed > TimeSpan.FromMilliseconds(275))
                    break;
                
                Task.Delay(1).Wait();
            }

            if (_appContext.Stretcher.State.OperationalState < OperationalState.Connected)
                return;

            _appContext.Stretcher.GetVersion();

            if (_appContext.Stretcher.State.OperationalState == OperationalState.Connected)
                await Dispatcher.UIThread.InvokeAsync(() => CurrentStep = SetupStep.Initialize);
            
            if (_appContext.Stretcher.State.OperationalState == OperationalState.Initialized)
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    _appContext.Stretcher.State.IsMembraneMounted = true;
                    CurrentStep = SetupStep.None;
                    IsOverlayVisible = false;
                });
        }
        finally
        {
            IsConnecting = false;
            IsBusy = false;
        }
    }

    /// <summary>
    ///     Resets acknowledgement state and shows the initialization warning step.
    /// </summary>
    private void ShowInitializeWarning()
    {
        IsReInitialize = false;
        IsWarningAcknowledged = false;
        CurrentStep = SetupStep.InitializeWarning;
    }

    /// <summary>
    ///     Sends the initialize command to the stretcher. The polling timer in
    ///     <see cref="UpdateStatus"/> detects completion and automatically triggers
    ///     <see cref="MoveToAlignPositionAsync"/>.
    /// </summary>
    private async Task ConfirmInitializeAsync()
    {
        IsReInitialize = false;
        IsBusy = true;
        CurrentStep = SetupStep.Initializing;

        await Task.Run(() => _appContext.Stretcher.Initialize());
    }

    /// <summary>
    ///     Returns to the initialize step, cancelling the warning.
    /// </summary>
    private void CancelInitialize()
    {
        IsReInitialize = false;
        CurrentStep = SetupStep.Initialize;
    }

    /// <summary>
    ///     Moves the arms back to the align position after the user acknowledges the re-alignment
    ///     warning, waits for the move to complete, then advances to the align-ready step.
    /// </summary>
    private async Task ConfirmReAlignAsync()
    {
        IsBusy = true;

        await MoveToAlignPositionAsync();
        await WaitForMoveCompletionAsync();

        IsBusy = false;
        CurrentStep = SetupStep.AlignReady;
    }

    /// <summary>
    ///     Waits for an issued move to engage and then complete by polling the operational state.
    /// </summary>
    private async Task WaitForMoveCompletionAsync()
    {
        const int pollIntervalMs = 50;
        const int engageTimeoutMs = 1000;

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        while (_appContext.Stretcher.State.OperationalState != OperationalState.Moving
               && stopwatch.ElapsedMilliseconds < engageTimeoutMs)
            await Task.Delay(pollIntervalMs);

        while (_appContext.Stretcher.State.OperationalState == OperationalState.Moving)
            await Task.Delay(pollIntervalMs);
    }

    /// <summary>
    ///     Closes the setup overlay and returns to the home screen.
    /// </summary>
    private void GoHome()
    {
        IsReInitialize = false;
        CurrentStep = SetupStep.None;
        IsOverlayVisible = false;
    }

    /// <summary>
    ///     Calls GetVersion, then moves the stretcher arms to the alignment position.
    ///     The polling timer in <see cref="UpdateStatus"/> detects move completion
    ///     and transitions to AlignReady.
    /// </summary>
    private async Task MoveToAlignPositionAsync()
    {
        var config = _appContext.StretcherConfigManager.StretcherConfig;
        await Task.Run(() =>
        {
            _appContext.Stretcher.GoTo(new MotorPositions(
                4825,
                4825,
                (int)Math.Round((config.YMin + config.YMax) / 2.0)
            ), Time.FromSpeedPercentage(100));
        });
    }

    /// <summary>
    ///     Advances from the align-ready step to the alignment-tool removal warning step.
    /// </summary>
    private void AlignContinue()
    {
        IsAlignmentToolsRemovedAcknowledged = false;
        CurrentStep = SetupStep.RemoveAlignmentToolsWarning;
    }

    /// <summary>
    ///     Advances from the alignment-tool removal warning to the insert-membrane step.
    /// </summary>
    private void ConfirmRemoveAlignmentTools()
    {
        CurrentStep = SetupStep.InsertMembrane;
    }

    /// <summary>
    ///     Returns from the alignment-tool removal warning to the align-ready step.
    /// </summary>
    private void CancelRemoveAlignmentTools()
    {
        CurrentStep = SetupStep.AlignReady;
    }

    /// <summary>
    ///     Stretches the membrane using distance and speed derived from <see cref="MembraneSliderValue"/>.
    ///     Distance = 400 / (100 / slider), Speed = slider%.
    /// </summary>
    private void Stretch()
    {
        if (_appContext.Stretcher.State.OperationalState is OperationalState.Moving)
            return;

        var distance = (int)Math.Round(400.0 / (100.0f / MembraneSliderValue));
        _appContext.Stretcher.Stretch(Distance.FromSteps(distance), Time.FromSpeedPercentage(MembraneSliderValue));
    }

    /// <summary>
    ///     Contracts the membrane using distance and speed derived from <see cref="MembraneSliderValue"/>.
    ///     Distance = 400 / (100 / slider), Speed = slider%.
    /// </summary>
    private void Contract()
    {
        if (_appContext.Stretcher.State.OperationalState is OperationalState.Moving)
            return;

        var distance = (int)Math.Round(400.0 / (100.0f / MembraneSliderValue));
        _appContext.Stretcher.Contract(Distance.FromSteps(distance), Time.FromSpeedPercentage(MembraneSliderValue));
    }

    /// <summary>
    ///     Marks setup as complete, saves the current position as 100% reference, and closes the overlay.
    /// </summary>
    private void FinishAlign()
    {
        _appContext.Stretcher.SetHundredPercent();
        CurrentStep = SetupStep.None;
        IsOverlayVisible = false;
    }

    /// <summary>
    ///     Polls device state and transitions between setup steps accordingly.
    ///     Called by the parent HomeViewModel's dispatcher timer and the stretcher data-update event.
    /// </summary>
    public void UpdateStatus()
    {
        Dispatcher.UIThread.Post(() =>
        {
            var state = _appContext.Stretcher.State.OperationalState;

            // Handle disconnection at any point in the flow by returning to the port selection step.
            if (state == OperationalState.Disconnected
                && CurrentStep is not (SetupStep.None or SetupStep.ConnectPort))
            {
                ReturnToConnectPort();
                return;
            }

            switch (CurrentStep)
            {
                // Overlay is hidden only when the device is fully initialized.
                // Condition: no active step — idle polling to decide whether the wizard needs to open.
                case SetupStep.None:
                    IsOverlayVisible = state < OperationalState.Initialized;
                    OnPropertyChanged(nameof(IsPreSetupVisible));
                    break;

                // Port opened but device is not yet initialized — prompt the user to initialize.
                // Condition: user is on the port step and the device is Connected but below Initialized.
                case SetupStep.ConnectPort when state is OperationalState.Connected:
                    CurrentStep = SetupStep.Initialize;
                    break;

                // Initialization finished — move to the alignment position.
                // Condition: user is on the Initializing step, device reached Initialized, and no move is pending or in flight.
                case SetupStep.Initializing
                    when state >= OperationalState.Initialized && !_moveCommandSent:
                    IsBusy = true;
                    _moveCommandSent = true;
                    _ = MoveToAlignPositionAsync();
                    break;

                // A fresh initialization and its alignment move have completed
                case SetupStep.Initializing when _moveCommandSent && state is not OperationalState.Moving:
                    IsBusy = false;
                    _moveCommandSent = false;
                    CurrentStep = SetupStep.AlignReady;
                    break;

                // The status request reveals the device is already initialized
                // Alignment stays reachable via the navbar "Align device" action.
                case SetupStep.Initialize or SetupStep.InitializeWarning
                    when state is OperationalState.Initialized && !IsReInitialize:
                    IsBusy = false;
                    _moveCommandSent = false;
                    _appContext.Stretcher.State.IsMembraneMounted = true;
                    CurrentStep = SetupStep.None;
                    IsOverlayVisible = false;
                    break;
                
                // Alignment position reached
                case SetupStep.AlignReady:
                    _appContext.Stretcher.State.IsMembraneMounted = true;
                    break;
            }
        });
    }

    /// <summary>
    ///     Resets busy state, returns to the port-selection step, and refreshes available ports.
    /// </summary>
    private void ReturnToConnectPort()
    {
        IsBusy = false;
        CurrentStep = SetupStep.ConnectPort;
        _ = RefreshPortsAsync();
    }
}

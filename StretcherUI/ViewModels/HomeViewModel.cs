using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Stretcher.Models;
using Stretcher.Utils;
using StretcherUI.Models;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides state and behavior for the home tab content.
/// </summary>
public sealed class HomeViewModel : ViewModelBase
{
    /// <summary>
    ///     Shared application context providing access to the stretcher and serial manager.
    /// </summary>
    private readonly SharedContext _appContext;

    /// <summary>
    ///     Timer that polls device state every 250 ms to drive automatic step transitions.
    /// </summary>
    private readonly DispatcherTimer _pollTimer;

    /// <summary>
    ///     Backing field for <see cref="IsOverlayVisible"/>.
    /// </summary>
    private bool _isOverlayVisible;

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
    ///     Backing field for <see cref="IsWarningAcknowledged"/>.
    /// </summary>
    private bool _isWarningAcknowledged;

    /// <summary>
    ///     Set to <c>true</c> after the Move command has been sent; used by
    ///     <see cref="UpdateStatus"/> to wait for <c>IsMoveInProgress</c> to clear
    ///     before transitioning to <see cref="SetupStep.AlignReady"/>.
    /// </summary>
    private bool _moveCommandSent;

    /// <summary>
    ///     Guards against duplicate invocations of <see cref="MoveToAlignPositionAsync"/>
    ///     from the polling timer while an earlier call is still in flight.
    /// </summary>
    private bool _moveInFlight;

    /// <summary>
    ///     Backing field for <see cref="MembraneSliderValue"/>.
    /// </summary>
    private int _membraneSliderValue = 50;

    /// <summary>
    ///     Initializes commands, wires up the data-update event, and starts the polling timer.
    /// </summary>
    /// <param name="appContext">Shared context providing access to the stretcher and serial manager.</param>
    public HomeViewModel(SharedContext appContext)
    {
        _appContext = appContext;
        AppContext = appContext;

        AvailablePorts = new ObservableCollection<KeyValuePair<string, string>>();

        StartSetupCommand = new AsyncRelayCommand(StartSetupAsync);
        RefreshPortsCommand = new AsyncRelayCommand(RefreshPortsAsync);
        ConnectCommand = new AsyncRelayCommand(ConnectAsync, CanConnect);
        InitializeCommand = new RelayCommand(ShowInitializeWarning);
        ConfirmInitializeCommand = new AsyncRelayCommand(ConfirmInitializeAsync);
        CancelInitializeCommand = new RelayCommand(CancelInitialize);
        GoHomeCommand = new RelayCommand(GoHome);
        AlignContinueCommand = new RelayCommand(AlignContinue);
        StretchCommand = new RelayCommand(Stretch);
        ContractCommand = new RelayCommand(Contract);
        FinishAlignCommand = new RelayCommand(FinishAlign);

        _appContext.Stretcher.DataUpdateHandler += UpdateStatus;

        _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _pollTimer.Tick += (_, _) => UpdateStatus();
        _pollTimer.Start();
    }

    /// <summary>
    ///     Exposes the shared application context for data binding.
    /// </summary>
    public SharedContext AppContext { get; }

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
    public SetupStep CurrentStep
    {
        get => _currentStep;
        private set
        {
            if (!SetProperty(ref _currentStep, value)) 
                return;
            
            OnPropertyChanged(nameof(IsPreSetupVisible));
            OnPropertyChanged(nameof(IsConnectStepVisible));
            OnPropertyChanged(nameof(IsInitializeStepVisible));
            OnPropertyChanged(nameof(IsWarningStepVisible));
            OnPropertyChanged(nameof(IsAlignReadyVisible));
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
    public bool IsWarningStepVisible => CurrentStep == SetupStep.InitializeWarning;

    /// <summary>
    ///     True when the arms have reached the align position and the user can proceed.
    /// </summary>
    public bool IsAlignReadyVisible => CurrentStep == SetupStep.AlignReady;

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
    ///     Speed percentage (1–100) used for stretch and contract operations.
    /// </summary>
    public int MembraneSliderValue
    {
        get => _membraneSliderValue;
        set => SetProperty(ref _membraneSliderValue, value);
    }

    /// <summary>
    ///     True when the user has acknowledged the warning and no operation is running.
    /// </summary>
    public bool CanConfirmInitialize => IsWarningAcknowledged && !IsBusy;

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
    ///     Determines the current device state and navigates to the appropriate setup step.
    /// </summary>
    private async Task StartSetupAsync()
    {
        var isConnected = _appContext.SerialManager.IsConnected;
        var isInitialized = _appContext.Stretcher.IsInitialized;

        if (isConnected && isInitialized)
        {
            await MoveToAlignPositionAsync();
        }
        else if (isConnected)
        {
            CurrentStep = SetupStep.Initialize;
        }
        else
        {
            CurrentStep = SetupStep.ConnectPort;
            await RefreshPortsAsync();
        }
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
        if (SelectedPort == null) return;

        var portName = SelectedPort.Value.Key;
        IsBusy = true;

        try
        {
            await Task.Run(() => _appContext.Stretcher.Connect(portName));

            if (_appContext.Stretcher.IsInitialized)
            {
                await MoveToAlignPositionAsync();
                return;
            }

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                CurrentStep = SetupStep.Initialize;
            });
        }
        finally
        {
            if (!_moveCommandSent)
                IsBusy = false;
        }
    }

    /// <summary>
    ///     Resets acknowledgement state and shows the initialization warning step.
    /// </summary>
    private void ShowInitializeWarning()
    {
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
        IsBusy = true;

        await Task.Run(() => _appContext.Stretcher.Initialize());
    }

    /// <summary>
    ///     Returns to the initialize step, cancelling the warning.
    /// </summary>
    private void CancelInitialize()
    {
        CurrentStep = SetupStep.Initialize;
    }

    /// <summary>
    ///     Closes the setup overlay and returns to the home screen.
    /// </summary>
    private void GoHome()
    {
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
        IsBusy = true;
        _moveCommandSent = false;
        _moveInFlight = true;
        CurrentStep = SetupStep.InitializeWarning;

        await Task.Run(() =>
        {
            _appContext.Stretcher.GetVersion();

            var targetLeftX = 4825 - _appContext.Stretcher.MotorPositions.LeftArmX;
            var targetRightX = 4825 - _appContext.Stretcher.MotorPositions.RightArmX;
            var targetY = 900 - _appContext.Stretcher.MotorPositions.Y;

            _appContext.Stretcher.Move(
                Distance.FromSteps(targetRightX),
                Distance.FromSteps(targetLeftX),
                Distance.FromSteps(targetY),
                Time.FromSpeedPercentage(100)
            );

            _moveCommandSent = true;
        });
    }

    /// <summary>
    ///     Advances from the align-ready step to the insert-membrane step.
    /// </summary>
    private void AlignContinue()
    {
        CurrentStep = SetupStep.InsertMembrane;
    }

    /// <summary>
    ///     Stretches the membrane using distance and speed derived from <see cref="MembraneSliderValue"/>.
    ///     Distance = 400 / (100 / slider), Speed = slider%.
    /// </summary>
    private void Stretch()
    {
        if (_appContext.Stretcher.IsMoveInProgress)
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
        if (_appContext.Stretcher.IsMoveInProgress)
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
    ///     Called by the dispatcher timer and the stretcher data-update event.
    /// </summary>
    private void UpdateStatus()
    {
        Dispatcher.UIThread.Post(() =>
        {
            var isConnected = _appContext.SerialManager.IsConnected;
            var isInitialized = _appContext.Stretcher.IsInitialized;

            switch (CurrentStep)
            {
                case SetupStep.None:
                {
                    if (!isConnected || !isInitialized)
                    {
                        IsOverlayVisible = true;
                    }
                    else
                    {
                        IsOverlayVisible = false;
                    }

                    OnPropertyChanged(nameof(IsPreSetupVisible));
                    break;
                }
                case SetupStep.ConnectPort when isConnected && isInitialized:
                    _ = MoveToAlignPositionAsync();
                    break;
                case SetupStep.ConnectPort:
                {
                    if (isConnected)
                    {
                        CurrentStep = SetupStep.Initialize;
                    }

                    break;
                }
                case SetupStep.Initialize or SetupStep.InitializeWarning when !isConnected:
                    CurrentStep = SetupStep.ConnectPort;
                    _ = RefreshPortsAsync();
                    break;
                case SetupStep.Initialize or SetupStep.InitializeWarning:
                {
                    if (isInitialized && !_moveCommandSent && !_moveInFlight)
                    {
                        _ = MoveToAlignPositionAsync();
                    }
                    else if (_moveCommandSent && !_appContext.Stretcher.IsMoveInProgress)
                    {
                        IsBusy = false;
                        _moveCommandSent = false;
                        _moveInFlight = false;
                        _appContext.Stretcher.IsSetupComplete = true;
                        CurrentStep = SetupStep.AlignReady;
                    }

                    break;
                }
                case SetupStep.AlignReady or SetupStep.InsertMembrane:
                {
                    if (!isConnected)
                    {
                        IsBusy = false;
                        CurrentStep = SetupStep.ConnectPort;
                        _ = RefreshPortsAsync();
                    }

                    break;
                }
            }
        });
    }
}

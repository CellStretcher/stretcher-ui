using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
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
    ///     Backing field for <see cref="IsHundredPercentConfirmVisible"/>.
    /// </summary>
    private bool _isHundredPercentConfirmVisible;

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
    ///     Backing field for <see cref="StepSizeValue"/>.
    /// </summary>
    private double _stepSizeValue;

    /// <summary>
    ///     Backing field for <see cref="StepSizeUnitIndex"/>.
    /// </summary>
    private int _stepSizeUnitIndex;

    /// <summary>
    ///     Backing field for <see cref="SpeedValue"/>.
    /// </summary>
    private double _speedValue;

    /// <summary>
    ///     Backing field for <see cref="SpeedUnitIndex"/>.
    /// </summary>
    private int _speedUnitIndex;

    /// <summary>
    ///     Backing field for <see cref="IsBalancedStretching"/>.
    /// </summary>
    private bool _isBalancedStretching;

    /// <summary>
    ///     Backing field for <see cref="IsAutoDistance"/>.
    /// </summary>
    private bool _isAutoDistance;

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

        var config = _appContext.ConfigManager.Config;
        _stepSizeValue = config.DefaultStepSize;
        _stepSizeUnitIndex = 0;
        _speedValue = config.DefaultSpeed;
        _speedUnitIndex = 0;
        _isBalancedStretching = config.AlwaysStretchBalanced;
        _appContext.Stretcher.Rotation = config.DefaultRotation;

        MoveLeftCommand = new RelayCommand(DoMoveLeft);
        MoveRightCommand = new RelayCommand(DoMoveRight);
        MoveForwardCommand = new RelayCommand(DoMoveForward);
        MoveBackwardCommand = new RelayCommand(DoMoveBackward);
        ControlsStretchCommand = new RelayCommand(ControlsStretch);
        ControlsContractCommand = new RelayCommand(ControlsContract);
        SetAsHundredPercentCommand = new RelayCommand(SetAsHundredPercent);
        ConfirmSetHundredPercentCommand = new RelayCommand(ConfirmSetHundredPercent);
        CancelSetHundredPercentCommand = new RelayCommand(() => IsHundredPercentConfirmVisible = false);
        GoToHundredPercentCommand = new RelayCommand(GoToHundredPercent);
        SetStepSizeUnitCommand = new RelayCommand<string>(s => StepSizeUnitIndex = int.Parse(s!, CultureInfo.InvariantCulture));
        SetSpeedUnitCommand = new RelayCommand<string>(s => SpeedUnitIndex = int.Parse(s!, CultureInfo.InvariantCulture));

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
        private set
        {
            if (!SetProperty(ref _isOverlayVisible, value))
                return;

            OnPropertyChanged(nameof(IsAnyOverlayVisible));
        }
    }

    /// <summary>
    ///     Controls whether the "Set as 100%" confirmation overlay is shown.
    /// </summary>
    public bool IsHundredPercentConfirmVisible
    {
        get => _isHundredPercentConfirmVisible;
        private set
        {
            if (!SetProperty(ref _isHundredPercentConfirmVisible, value))
                return;

            OnPropertyChanged(nameof(IsAnyOverlayVisible));
        }
    }

    /// <summary>
    ///     True when any overlay is visible. Used to apply the blur effect to main content.
    /// </summary>
    public bool IsAnyOverlayVisible => IsOverlayVisible || IsHundredPercentConfirmVisible;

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
    ///     Available units for the step size dropdown.
    /// </summary>
    private string[] StepSizeUnits { get; } = ["steps", "µm", "mm", "%"];

    /// <summary>
    ///     Display label for the currently selected step size unit.
    /// </summary>
    public string StepSizeSelectedUnit => StepSizeUnits[StepSizeUnitIndex];

    /// <summary>
    ///     Step size value in the currently selected unit.
    /// </summary>
    public double StepSizeValue
    {
        get => _stepSizeValue;
        set
        {
            var clamped = Math.Max(value, StepSizeSliderMin);

            // In µm mode, snap to nearest multiple of MicrometersPerStep
            if (_stepSizeUnitIndex == 1)
            {
                var step = _appContext.StretcherConfigManager.StretcherConfig.MicrometersPerStep;
                if (step > 0)
                    clamped = Math.Round(Math.Round(clamped / step) * step, 1);
            }

            if (SetProperty(ref _stepSizeValue, clamped))
                OnPropertyChanged(nameof(StepSizeDisplayValue));
        }
    }

    /// <summary>
    ///     Index of the current step size unit: 0 = steps, 1 = µm, 2 = mm, 3 = %.
    /// </summary>
    private int StepSizeUnitIndex
    {
        get => _stepSizeUnitIndex;
        set
        {
            if (value == _stepSizeUnitIndex) return;

            var oldSteps = StepSizeInSteps;
            SetProperty(ref _stepSizeUnitIndex, value);
            OnPropertyChanged(nameof(StepSizeSliderMin));
            OnPropertyChanged(nameof(StepSizeSliderMax));
            OnPropertyChanged(nameof(StepSizeTickFrequency));
            OnPropertyChanged(nameof(IsStepSizeSnapToTick));
            OnPropertyChanged(nameof(StepSizeDisplayValue));
            OnPropertyChanged(nameof(StepSizeSelectedUnit));

            // Convert the current value to the new unit
            var micrometersPerStep = _appContext.StretcherConfigManager.StretcherConfig.MicrometersPerStep;
            StepSizeValue = _stepSizeUnitIndex switch
            {
                1 => Math.Round(oldSteps * micrometersPerStep, 1),
                2 => Math.Round(oldSteps * micrometersPerStep / 1000.0),
                3 => _appContext.Stretcher.StepsInHundredPercent > 0
                    ? Math.Round(oldSteps * 100.0 / _appContext.Stretcher.StepsInHundredPercent, 1)
                    : 0,
                _ => oldSteps
            };
        }
    }

    /// <summary>
    ///     Minimum value for the step size slider based on the current unit.
    /// </summary>
    public double StepSizeSliderMin => _stepSizeUnitIndex switch
    {
        1 => Math.Round(_appContext.StretcherConfigManager.StretcherConfig.MicrometersPerStep, 1),
        2 => 1,
        3 => 0.1,
        _ => 1
    };

    /// <summary>
    ///     Tick frequency for the step size slider. In µm mode, snaps to multiples of MicrometersPerStep.
    /// </summary>
    public double StepSizeTickFrequency => _stepSizeUnitIndex switch
    {
        1 => Math.Round(_appContext.StretcherConfigManager.StretcherConfig.MicrometersPerStep, 1),
        _ => 1
    };

    /// <summary>
    ///     Whether the step size slider should snap to ticks.
    /// </summary>
    public bool IsStepSizeSnapToTick => _stepSizeUnitIndex == 1;

    /// <summary>
    ///     Maximum value for the step size slider based on the current unit.
    /// </summary>
    public double StepSizeSliderMax => _stepSizeUnitIndex switch
    {
        1 => 2000,
        2 => 2000,
        3 => 100,
        _ => 20000
    };

    /// <summary>
    ///     Formatted display string for the step size value, also used as two-way text input.
    /// </summary>
    public string StepSizeDisplayValue
    {
        get => _stepSizeUnitIndex switch
        {
            1 or 3 => StepSizeValue.ToString("F1", CultureInfo.InvariantCulture),
            _ => ((int)StepSizeValue).ToString(CultureInfo.InvariantCulture)
        };
        set
        {
            if (double.TryParse(value, NumberStyles.Float,
                    CultureInfo.CurrentCulture, out var parsed) ||
                double.TryParse(value, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out parsed))
            {
                StepSizeValue = parsed;
            }
        }
    }

    /// <summary>
    ///     Converts the current step size value to a <see cref="Distance"/>.
    /// </summary>
    private Distance StepSizeDistance => _stepSizeUnitIndex switch
    {
        1 => Distance.FromSteps((int)Math.Round(StepSizeValue * _appContext.StretcherConfigManager.StretcherConfig.StepsPerMicrometer)),
        2 => Distance.FromSteps((int)Math.Round(StepSizeValue * 1000 * _appContext.StretcherConfigManager.StretcherConfig.StepsPerMicrometer)),
        3 => Distance.FromPercentage((float)StepSizeValue),
        _ => Distance.FromSteps((int)StepSizeValue)
    };

    /// <summary>
    ///     Converts the current step size value to steps (for unit conversion).
    /// </summary>
    private int StepSizeInSteps => _stepSizeUnitIndex switch
    {
        1 => (int)Math.Round(StepSizeValue * _appContext.StretcherConfigManager.StretcherConfig.StepsPerMicrometer),
        2 => (int)Math.Round(StepSizeValue * 1000 * _appContext.StretcherConfigManager.StretcherConfig.StepsPerMicrometer),
        3 => _appContext.Stretcher.StepsInHundredPercent > 0
            ? (int)Math.Round(StepSizeValue / 100.0 * _appContext.Stretcher.StepsInHundredPercent)
            : 0,
        _ => (int)StepSizeValue
    };

    /// <summary>
    ///     Available units for the speed dropdown.
    /// </summary>
    public string[] SpeedUnits { get; } = ["%", "ms"];

    /// <summary>
    ///     Display label for the currently selected speed unit.
    /// </summary>
    public string SpeedSelectedUnit => SpeedUnits[SpeedUnitIndex];

    /// <summary>
    ///     Speed value in the currently selected unit.
    /// </summary>
    public double SpeedValue
    {
        get => _speedValue;
        set
        {
            var clamped = Math.Max(value, SpeedSliderMin);
            if (SetProperty(ref _speedValue, clamped))
                OnPropertyChanged(nameof(SpeedDisplayValue));
        }
    }

    /// <summary>
    ///     Index of the current speed unit: 0 = %, 1 = ms.
    /// </summary>
    private int SpeedUnitIndex
    {
        get => _speedUnitIndex;
        set
        {
            if (value == _speedUnitIndex) return;
            SetProperty(ref _speedUnitIndex, value);
            OnPropertyChanged(nameof(SpeedSliderMin));
            OnPropertyChanged(nameof(SpeedSliderMax));
            OnPropertyChanged(nameof(SpeedDisplayValue));
            OnPropertyChanged(nameof(SpeedSelectedUnit));

            // Reset to a sensible default for the new unit
            SpeedValue = _speedUnitIndex switch
            {
                1 => 1000, // ms default
                _ => 50    // % default
            };
        }
    }

    /// <summary>
    ///     Minimum value for the speed slider based on the current unit.
    /// </summary>
    public double SpeedSliderMin => _speedUnitIndex switch
    {
        1 => 1,
        _ => 0
    };

    /// <summary>
    ///     Maximum value for the speed slider based on the current unit.
    /// </summary>
    public double SpeedSliderMax => _speedUnitIndex switch
    {
        1 => 20000,
        _ => 100
    };

    /// <summary>
    ///     Formatted display string for the speed value, also used as two-way text input.
    /// </summary>
    public string SpeedDisplayValue
    {
        get => _speedUnitIndex switch
        {
            1 => ((int)SpeedValue).ToString(CultureInfo.InvariantCulture),
            _ => SpeedValue.ToString("F1", CultureInfo.InvariantCulture)
        };
        set
        {
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out var parsed) ||
                double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                SpeedValue = parsed;
        }
    }

    /// <summary>
    ///     Converts the current speed value to a <see cref="Time"/> for motor commands.
    /// </summary>
    private Time EffectiveTime => _speedUnitIndex switch
    {
        1 => Time.FromMilliseconds((int)SpeedValue),
        _ => Time.FromSpeedPercentage((float)SpeedValue)
    };

    /// <summary>
    ///     When true, stretch/contract operations use balanced variants that maintain membrane position.
    /// </summary>
    public bool IsBalancedStretching
    {
        get => _isBalancedStretching;
        set => SetProperty(ref _isBalancedStretching, value);
    }

    /// <summary>
    ///     When true, distance is automatically calculated from speed using the membrane formula
    ///     and the manual distance slider is disabled.
    /// </summary>
    public bool IsAutoDistance
    {
        get => _isAutoDistance;
        set
        {
            if (SetProperty(ref _isAutoDistance, value))
                OnPropertyChanged(nameof(IsDistanceEnabled));
        }
    }

    /// <summary>
    ///     True when the distance slider should be interactive (Auto Distance is off).
    /// </summary>
    public bool IsDistanceEnabled => !IsAutoDistance;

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
    ///     Moves the stretcher to the left.
    /// </summary>
    public IRelayCommand MoveLeftCommand { get; }

    /// <summary>
    ///     Moves the stretcher to the right.
    /// </summary>
    public IRelayCommand MoveRightCommand { get; }

    /// <summary>
    ///     Moves the stretcher forward.
    /// </summary>
    public IRelayCommand MoveForwardCommand { get; }

    /// <summary>
    ///     Moves the stretcher backward.
    /// </summary>
    public IRelayCommand MoveBackwardCommand { get; }

    /// <summary>
    ///     Stretches the membrane using the current step size and speed. Uses balanced mode if enabled.
    /// </summary>
    public IRelayCommand ControlsStretchCommand { get; }

    /// <summary>
    ///     Contracts the membrane using the current step size and speed. Uses balanced mode if enabled.
    /// </summary>
    public IRelayCommand ControlsContractCommand { get; }

    /// <summary>
    ///     Shows the confirmation overlay for setting the 100% reference point.
    /// </summary>
    public IRelayCommand SetAsHundredPercentCommand { get; }

    /// <summary>
    ///     Confirms setting the current arm position as the 100% reference point.
    /// </summary>
    public IRelayCommand ConfirmSetHundredPercentCommand { get; }

    /// <summary>
    ///     Cancels the "Set as 100%" confirmation and dismisses the overlay.
    /// </summary>
    public IRelayCommand CancelSetHundredPercentCommand { get; }

    /// <summary>
    ///     Moves the membrane to the saved 100% position.
    /// </summary>
    public IRelayCommand GoToHundredPercentCommand { get; }

    /// <summary>
    ///     Changes the step size unit by index (invoked from the unit dropdown).
    /// </summary>
    public IRelayCommand<string> SetStepSizeUnitCommand { get; }

    /// <summary>
    ///     Changes the speed unit by index (invoked from the unit dropdown).
    /// </summary>
    public IRelayCommand<string> SetSpeedUnitCommand { get; }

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
    ///     Returns the effective distance for control commands, using the membrane formula
    ///     when Auto Distance is enabled, otherwise the manual step size.
    /// </summary>
    private Distance EffectiveDistance => IsAutoDistance
        ? Distance.FromSteps((int)Math.Round(400.0 / (100.0 / SpeedValue)))
        : StepSizeDistance;

    /// <summary>
    ///     Moves the stretcher to the left by <see cref="EffectiveDistance"/> at <see cref="EffectiveTime"/>.
    /// </summary>
    private void DoMoveLeft()
    {
        if (_appContext.Stretcher.IsMoveInProgress) return;
        _appContext.Stretcher.MoveLeft(EffectiveDistance, EffectiveTime);
    }

    /// <summary>
    ///     Moves the stretcher to the right by <see cref="EffectiveDistance"/> at <see cref="EffectiveTime"/>.
    /// </summary>
    private void DoMoveRight()
    {
        if (_appContext.Stretcher.IsMoveInProgress) return;
        _appContext.Stretcher.MoveRight(EffectiveDistance, EffectiveTime);
    }

    /// <summary>
    ///     Moves the stretcher forward by <see cref="EffectiveDistance"/> at <see cref="EffectiveTime"/>.
    /// </summary>
    private void DoMoveForward()
    {
        if (_appContext.Stretcher.IsMoveInProgress) return;
        _appContext.Stretcher.MoveForward(EffectiveDistance, EffectiveTime);
    }

    /// <summary>
    ///     Moves the stretcher backward by <see cref="EffectiveDistance"/> at <see cref="EffectiveTime"/>.
    /// </summary>
    private void DoMoveBackward()
    {
        if (_appContext.Stretcher.IsMoveInProgress) return;
        _appContext.Stretcher.MoveBackward(EffectiveDistance, EffectiveTime);
    }

    /// <summary>
    ///     Stretches the membrane using <see cref="EffectiveDistance"/> and <see cref="EffectiveTime"/>.
    ///     Uses balanced mode when <see cref="IsBalancedStretching"/> is enabled.
    /// </summary>
    private void ControlsStretch()
    {
        if (_appContext.Stretcher.IsMoveInProgress) return;

        if (IsBalancedStretching)
            _appContext.Stretcher.StretchBalanced(EffectiveDistance, EffectiveTime);
        else
            _appContext.Stretcher.Stretch(EffectiveDistance, EffectiveTime);
    }

    /// <summary>
    ///     Contracts the membrane using <see cref="EffectiveDistance"/> and <see cref="EffectiveTime"/>.
    ///     Uses balanced mode when <see cref="IsBalancedStretching"/> is enabled.
    /// </summary>
    private void ControlsContract()
    {
        if (_appContext.Stretcher.IsMoveInProgress) return;

        if (IsBalancedStretching)
            _appContext.Stretcher.ContractBalanced(EffectiveDistance, EffectiveTime);
        else
            _appContext.Stretcher.Contract(EffectiveDistance, EffectiveTime);
    }

    /// <summary>
    ///     Shows the confirmation overlay before setting the 100% reference point.
    /// </summary>
    private void SetAsHundredPercent()
    {
        IsHundredPercentConfirmVisible = true;
    }

    /// <summary>
    ///     Called when the user confirms setting the 100% reference point. Dismisses the overlay and commits.
    /// </summary>
    private void ConfirmSetHundredPercent()
    {
        IsHundredPercentConfirmVisible = false;
        _appContext.Stretcher.SetHundredPercent();
    }

    /// <summary>
    ///     Moves the membrane to the saved 100% position, stretching or contracting as needed.
    ///     Uses balanced mode when <see cref="IsBalancedStretching"/> is enabled.
    /// </summary>
    private void GoToHundredPercent()
    {
        if (_appContext.Stretcher.IsMoveInProgress) return;

        var current = _appContext.Stretcher.GetCurrentStretchPercentage();
        var diff = 1.0f - current;

        if (diff > 0)
        {
            if (IsBalancedStretching)
                _appContext.Stretcher.StretchBalanced(Distance.FromPercentage(diff * 100), EffectiveTime);
            else
                _appContext.Stretcher.Stretch(Distance.FromPercentage(diff * 100), EffectiveTime);
        }
        else if (diff < 0)
        {
            if (IsBalancedStretching)
                _appContext.Stretcher.ContractBalanced(Distance.FromPercentage(Math.Abs(diff) * 100), EffectiveTime);
            else
                _appContext.Stretcher.Contract(Distance.FromPercentage(Math.Abs(diff) * 100), EffectiveTime);
        }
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

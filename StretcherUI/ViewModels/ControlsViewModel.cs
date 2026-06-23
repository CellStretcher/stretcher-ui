using System;
using CommunityToolkit.Mvvm.Input;
using Stretcher.Models;
using StretcherUI.Models;
using StretcherUI.Models.Units;
using StretcherUI.Util;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides state and behavior for the controls section (movement, stretch/contract, step size/speed units, 100% reference).
/// </summary>
public sealed class ControlsViewModel : ViewModelBase
{
    /// <summary>
    ///     How long after a movement-issuing click the "still moving" warning is suppressed, so a
    ///     rapid burst of clicks that all hit the same in-progress movement does not spam the user.
    /// </summary>
    private static readonly TimeSpan MovementWarningSuppressWindow = TimeSpan.FromMilliseconds(250);

    /// <summary>
    ///     Shared application context providing access to the stretcher and serial manager.
    /// </summary>
    private readonly SharedContext _appContext;

    /// <summary>
    ///     When the most recent movement-issuing click was accepted, used to suppress the
    ///     in-progress warning for clicks that closely follow it.
    /// </summary>
    private DateTime _lastMovementIssuedAt;

    /// <summary>
    ///     Backing field for <see cref="IsHundredPercentConfirmVisible"/>.
    /// </summary>
    private bool _isHundredPercentConfirmVisible;

    /// <summary>
    ///     Backing field for <see cref="IsGoToHundredPercentConfirmVisible"/>.
    /// </summary>
    private bool _isGoToHundredPercentConfirmVisible;

    /// <summary>
    ///     Backing field for <see cref="StepSizeValue"/>.
    /// </summary>
    private double _stepSizeValue;

    /// <summary>
    ///     Backing field for <see cref="StepSizeUnit"/>.
    /// </summary>
    private DistanceUnit _stepSizeUnit;

    /// <summary>
    ///     Backing field for <see cref="SpeedValue"/>.
    /// </summary>
    private double _speedValue;

    /// <summary>
    ///     Backing field for <see cref="SpeedUnit"/>.
    /// </summary>
    private TimeUnit _speedUnit;

    /// <summary>
    ///     Backing field for <see cref="IsBalancedStretching"/>.
    /// </summary>
    private bool _isBalancedStretching;

    /// <summary>
    ///     Backing field for <see cref="IsAutoDistance"/>.
    /// </summary>
    private bool _isAutoDistance;

    /// <summary>
    ///     Initializes commands and state for the controls section.
    /// </summary>
    /// <param name="appContext">Shared context providing access to the stretcher and serial manager.</param>
    public ControlsViewModel(SharedContext appContext)
    {
        _appContext = appContext;

        var config = _appContext.ConfigManager.Config;
        _stepSizeValue = config.DefaultStepSize;
        _stepSizeUnit = DistanceUnit.Steps;
        _speedValue = config.DefaultSpeed;
        _speedUnit = TimeUnit.SpeedPercent;
        _isBalancedStretching = config.AlwaysStretchBalanced;
        _appContext.Stretcher.Rotation = config.DefaultRotation;

        var handler = appContext.InputHandler;
        
        MoveLeftCommand = handler.RegisterCommand(InputAction.MoveLeft, DoMoveLeft);
        MoveRightCommand = handler.RegisterCommand(InputAction.MoveRight, DoMoveRight);
        MoveForwardCommand = handler.RegisterCommand(InputAction.MoveForward, DoMoveForward);
        MoveBackwardCommand = handler.RegisterCommand(InputAction.MoveBackward, DoMoveBackward);
        ControlsStretchCommand = handler.RegisterCommand(InputAction.Stretch, ControlsStretch);
        ControlsContractCommand = handler.RegisterCommand(InputAction.Contract, ControlsContract);
        SetAsHundredPercentCommand = handler.RegisterCommand(InputAction.SetOneHundred, SetAsHundredPercent);
        handler.RegisterCommand<(float, float)>(InputAction.Move, DoMove);
        ConfirmSetHundredPercentCommand = new RelayCommand(ConfirmSetHundredPercent);
        CancelSetHundredPercentCommand = new RelayCommand(() => IsHundredPercentConfirmVisible = false);
        GoToHundredPercentCommand = handler.RegisterCommand(InputAction.GoToOneHundred, ShowGoToHundredPercentConfirm);
        ConfirmGoToHundredPercentCommand = new RelayCommand(ConfirmGoToHundredPercent);
        CancelGoToHundredPercentCommand = new RelayCommand(() => IsGoToHundredPercentConfirmVisible = false);
        SetStepSizeUnitCommand = new RelayCommand<string>(s => StepSizeUnit = Enum.Parse<DistanceUnit>(s!));
        SetSpeedUnitCommand = new RelayCommand<string>(s => SpeedUnit = Enum.Parse<TimeUnit>(s!));
    }

    /// <summary>
    ///     Controls whether the "Set as 100%" confirmation overlay is shown.
    /// </summary>
    public bool IsHundredPercentConfirmVisible
    {
        get => _isHundredPercentConfirmVisible;
        set => SetProperty(ref _isHundredPercentConfirmVisible, value);
    }

    /// <summary>
    ///     Controls whether the "Go to 100%" confirmation overlay is shown.
    /// </summary>
    public bool IsGoToHundredPercentConfirmVisible
    {
        get => _isGoToHundredPercentConfirmVisible;
        set => SetProperty(ref _isGoToHundredPercentConfirmVisible, value);
    }

    /// <summary>
    ///     Display label for the currently selected step size unit.
    /// </summary>
    public string StepSizeSelectedUnit => UnitFormatter.Label(_stepSizeUnit);

    /// <summary>
    ///     Step size value in the currently selected unit.
    /// </summary>
    public double StepSizeValue
    {
        get => _stepSizeValue;
        set
        {
            var clamped = Math.Max(value, StepSizeSliderMin);

            if (_stepSizeUnit == DistanceUnit.Micrometer)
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
    ///     Current step size unit. Setting switches slider bounds/snapping and converts the
    ///     current value into the new unit via its steps-canonical intermediate.
    /// </summary>
    private DistanceUnit StepSizeUnit
    {
        get => _stepSizeUnit;
        set
        {
            if (value == _stepSizeUnit) return;

            var oldSteps = StepSizeInSteps;
            SetProperty(ref _stepSizeUnit, value);
            OnPropertyChanged(nameof(StepSizeSliderMin));
            OnPropertyChanged(nameof(StepSizeSliderMax));
            OnPropertyChanged(nameof(StepSizeTickFrequency));
            OnPropertyChanged(nameof(IsStepSizeSnapToTick));
            OnPropertyChanged(nameof(StepSizeDisplayValue));
            OnPropertyChanged(nameof(StepSizeSelectedUnit));

            var micrometersPerStep = _appContext.StretcherConfigManager.StretcherConfig.MicrometersPerStep;
            StepSizeValue = _stepSizeUnit switch
            {
                DistanceUnit.Micrometer => Math.Round(oldSteps * micrometersPerStep, 1),
                DistanceUnit.Millimeter => Math.Round(oldSteps * micrometersPerStep / 1000.0),
                DistanceUnit.Percent => _appContext.Stretcher.StepsInHundredPercent > 0
                    ? Math.Round(oldSteps * 100.0 / _appContext.Stretcher.StepsInHundredPercent, 1)
                    : 0,
                _ => oldSteps
            };
        }
    }

    /// <summary>
    ///     Minimum value for the step size slider based on the current unit.
    /// </summary>
    public double StepSizeSliderMin => _stepSizeUnit switch
    {
        DistanceUnit.Micrometer => Math.Round(_appContext.StretcherConfigManager.StretcherConfig.MicrometersPerStep, 1),
        DistanceUnit.Millimeter => 1,
        DistanceUnit.Percent => 0.1,
        _ => 1
    };

    /// <summary>
    ///     Tick frequency for the step size slider. In µm mode, snaps to multiples of MicrometersPerStep.
    /// </summary>
    public double StepSizeTickFrequency => _stepSizeUnit switch
    {
        DistanceUnit.Micrometer => Math.Round(_appContext.StretcherConfigManager.StretcherConfig.MicrometersPerStep, 1),
        _ => 1
    };

    /// <summary>
    ///     Whether the step size slider should snap to ticks.
    /// </summary>
    public bool IsStepSizeSnapToTick => _stepSizeUnit == DistanceUnit.Micrometer;

    /// <summary>
    ///     Maximum value for the step size slider based on the current unit.
    /// </summary>
    public double StepSizeSliderMax => _stepSizeUnit switch
    {
        DistanceUnit.Micrometer => 2000,
        DistanceUnit.Millimeter => 2000,
        DistanceUnit.Percent => 100,
        _ => 20000
    };

    /// <summary>
    ///     Formatted display string for the step size value, also used as two-way text input.
    /// </summary>
    public string StepSizeDisplayValue
    {
        get => _stepSizeUnit switch
        {
            DistanceUnit.Micrometer or DistanceUnit.Percent => StepSizeValue.ToString("F1",
                System.Globalization.CultureInfo.InvariantCulture),
            _ => ((int)StepSizeValue).ToString(System.Globalization.CultureInfo.InvariantCulture)
        };
        set
        {
            if (UnitFormatter.TryParseDouble(value, out var parsed))
                StepSizeValue = parsed;
        }
    }

    /// <summary>
    ///     Converts the current step size value to a <see cref="Distance"/>.
    /// </summary>
    private Distance StepSizeDistance => _stepSizeUnit switch
    {
        DistanceUnit.Micrometer => Distance.FromSteps(
            (int)Math.Round(StepSizeValue * _appContext.StretcherConfigManager.StretcherConfig.StepsPerMicrometer)),
        DistanceUnit.Millimeter => Distance.FromSteps(
            (int)Math.Round(StepSizeValue * 1000 * _appContext.StretcherConfigManager.StretcherConfig.StepsPerMicrometer)),
        DistanceUnit.Percent => Distance.FromPercentage((float)StepSizeValue),
        _ => Distance.FromSteps((int)StepSizeValue)
    };

    /// <summary>
    ///     Converts the current step size value to steps (for unit conversion).
    /// </summary>
    private int StepSizeInSteps => _stepSizeUnit switch
    {
        DistanceUnit.Micrometer => (int)Math.Round(StepSizeValue *
                                                   _appContext.StretcherConfigManager.StretcherConfig
                                                       .StepsPerMicrometer),
        DistanceUnit.Millimeter => (int)Math.Round(StepSizeValue * 1000 *
                                                   _appContext.StretcherConfigManager.StretcherConfig
                                                       .StepsPerMicrometer),
        DistanceUnit.Percent => _appContext.Stretcher.StepsInHundredPercent > 0
            ? (int)Math.Round(StepSizeValue / 100.0 * _appContext.Stretcher.StepsInHundredPercent)
            : 0,
        _ => (int)StepSizeValue
    };

    /// <summary>
    ///     Display label for the currently selected speed unit.
    /// </summary>
    public string SpeedSelectedUnit => UnitFormatter.Label(_speedUnit);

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
    ///     Current speed unit. Setting resets the slider to a sensible default because the
    ///     absolute-time and speed-percent domains do not share a canonical scale.
    /// </summary>
    private TimeUnit SpeedUnit
    {
        get => _speedUnit;
        set
        {
            if (value == _speedUnit) return;
            SetProperty(ref _speedUnit, value);
            OnPropertyChanged(nameof(SpeedSliderMin));
            OnPropertyChanged(nameof(SpeedSliderMax));
            OnPropertyChanged(nameof(SpeedDisplayValue));
            OnPropertyChanged(nameof(SpeedSelectedUnit));

            SpeedValue = _speedUnit switch
            {
                TimeUnit.Milliseconds => 1000,
                TimeUnit.Seconds => 1,
                _ => 50
            };
        }
    }

    /// <summary>
    ///     Minimum value for the speed slider based on the current unit.
    /// </summary>
    public double SpeedSliderMin => _speedUnit switch
    {
        TimeUnit.Milliseconds => 1,
        TimeUnit.Seconds => 0.001,
        _ => IsAutoDistance ? 0.1 : 0
    };

    /// <summary>
    ///     Maximum value for the speed slider based on the current unit.
    /// </summary>
    public double SpeedSliderMax => _speedUnit switch
    {
        TimeUnit.Milliseconds => 20000,
        TimeUnit.Seconds => 20,
        _ => 100
    };

    /// <summary>
    ///     Formatted display string for the speed value, also used as two-way text input.
    /// </summary>
    public string SpeedDisplayValue
    {
        get => _speedUnit switch
        {
            TimeUnit.Milliseconds => ((int)SpeedValue).ToString(System.Globalization.CultureInfo.InvariantCulture),
            TimeUnit.Seconds => SpeedValue.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
            _ => SpeedValue.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)
        };
        set
        {
            if (UnitFormatter.TryParseDouble(value, out var parsed))
                SpeedValue = parsed;
        }
    }

    /// <summary>
    ///     Converts the current speed value to a <see cref="Time"/> for motor commands.
    /// </summary>
    internal Time EffectiveTime => _speedUnit switch
    {
        TimeUnit.Milliseconds => Time.FromMilliseconds((int)SpeedValue),
        TimeUnit.Seconds => Time.FromMilliseconds((int)Math.Round(SpeedValue * 1000.0)),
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
            if (!SetProperty(ref _isAutoDistance, value)) return;
            OnPropertyChanged(nameof(IsDistanceEnabled));
            OnPropertyChanged(nameof(SpeedSliderMin));
            SpeedValue = _speedValue;
        }
    }

    /// <summary>
    ///     True when the distance slider should be interactive (Auto Distance is off).
    /// </summary>
    public bool IsDistanceEnabled => !IsAutoDistance;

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
    ///     Shows the confirmation overlay before moving the membrane to the saved 100% position.
    /// </summary>
    public IRelayCommand GoToHundredPercentCommand { get; }

    /// <summary>
    ///     Confirms moving the membrane to the saved 100% position.
    /// </summary>
    public IRelayCommand ConfirmGoToHundredPercentCommand { get; }

    /// <summary>
    ///     Cancels the "Go to 100%" confirmation and dismisses the overlay.
    /// </summary>
    public IRelayCommand CancelGoToHundredPercentCommand { get; }

    /// <summary>
    ///     Changes the step size unit (invoked from the unit dropdown; parameter is a
    ///     <see cref="DistanceUnit"/> member name).
    /// </summary>
    public IRelayCommand<string> SetStepSizeUnitCommand { get; }

    /// <summary>
    ///     Changes the speed unit (invoked from the unit dropdown; parameter is a
    ///     <see cref="TimeUnit"/> member name).
    /// </summary>
    public IRelayCommand<string> SetSpeedUnitCommand { get; }

    /// <summary>
    ///     Returns the effective distance for control commands, using the membrane formula
    ///     when Auto Distance is enabled, otherwise the manual step size.
    /// </summary>
    private Distance GetEffectiveDistance()
    {
        if (!IsAutoDistance)
            return StepSizeDistance;
        
        var steps = (int)Math.Ceiling(400.0 / (100.0 / SpeedValue));
        steps = steps < 2 ? 2 : steps;
        return Distance.FromSteps(steps);

    }

    /// <summary>
    ///     Returns true when a movement request must be rejected because the stretcher is still
    ///     executing its previous movement, surfacing a warning toast that explains why.
    /// </summary>
    /// <param name="silent">When true, suppresses the warning toast (used by analog input paths).</param>
    private bool RejectIfMoving(bool silent = false)
    {
        if (_appContext.Stretcher.State.OperationalState is not OperationalState.Moving)
        {
            _lastMovementIssuedAt = DateTime.UtcNow;
            return false;
        }

        var sincePrevious = DateTime.UtcNow - _lastMovementIssuedAt;
        if (!silent && sincePrevious >= MovementWarningSuppressWindow)
            Toast.Warning("Please wait - the stretcher is still completing its previous movement.");
        return true;
    }

    /// <summary>
    ///     Surfaces feedback for a movement command based on its result status: an error toast when
    ///     the movement failed, a warning when it executed only after being corrected to stay within
    ///     limits, and nothing on a clean success.
    /// </summary>
    /// <param name="result">The result returned by the stretcher movement command.</param>
    private static void ReportMovement(MovementResult result)
    {
        switch (result.Status)
        {
            case MovementResultStatus.Success:
                break;
            case MovementResultStatus.SuccessAfterCorrection:
                Toast.Warning("Movement was adjusted to stay within the device limits.");
                break;
            default:
                Toast.Error($"Movement not possible: it {MovementFeedback.DescribeRejection(result)}.");
                break;
        }
    }

    /// <summary>
    ///     Moves the stretcher according to a stick vector.
    /// </summary>
    /// <param name="stick">The (x, y) stick deflection, each component normalized to [-1, 1].</param>
    private void DoMove((float stickX, float stickY) stick)
    {
        if (RejectIfMoving(silent: true)) return;

        var (stickX, stickY) = stick;

        var magnitude = MathF.Sqrt(stickX * stickX + stickY * stickY);
        var angle = MathF.Atan2(stickY, stickX);
        var (steps, speed) = StepsFromMagnitude(magnitude, 2, true);

        var xSteps = (int)Math.Round(steps * Math.Cos(angle));
        var ySteps = (int)Math.Round(steps * Math.Sin(angle));

        if (xSteps == 1) xSteps = 2;
        if (ySteps == 1) ySteps = 2;

        var time = Time.FromSpeedPercentage((float)speed);
        _appContext.Stretcher.Move(Distance.FromSteps(xSteps), Distance.FromSteps(ySteps), time);
    }

    /// <summary>
    ///     Maps a normalized stick magnitude in [0, 1] to a speed percentage.
    /// </summary>
    /// <param name="magnitude">The magnitude of the analog input.</param>
    /// <param name="limit">Indicates whether the speed should be limited to the current setting.</param>
    private double SpeedFromMagnitude(double magnitude, bool limit = false)
    {
        var effectivePercentage = 100.0;

        if (limit)
        {
            effectivePercentage = Math.Clamp(SpeedValue / SpeedSliderMax * 100.0, 0.01, 100);
            
            if (SpeedUnit != TimeUnit.SpeedPercent)
                effectivePercentage = Math.Clamp(100 - effectivePercentage, 0.01, 100);
            
        }
        
        var param = effectivePercentage * 5;
        return (1 / param * Math.Pow(param, magnitude) - 1 / param + 1 / param * magnitude) * effectivePercentage;
    }

    /// <summary>
    ///     Maps a normalized analog magnitude in [0, 1] to the total step count and speed percentage.
    /// </summary>
    /// <param name="magnitude">The analog deflection in [0, 1].</param>
    /// <param name="minSteps">Floor for the returned step count.</param>
    /// <param name="limitSpeed">Indicates whether the speed should be limited to the current setting.</param>
    private (int steps, double speed) StepsFromMagnitude(float magnitude, int minSteps, bool limitSpeed = false)
    {
        var speed = SpeedFromMagnitude(Math.Min(magnitude, 1f), limitSpeed);
        var steps = (int)Math.Ceiling(200.0 / (100.0 / speed));
        return (steps < minSteps ? minSteps : steps, speed);
    }

    /// <summary>
    ///     Converts an analog magnitude in [0, 1] into the distance and time for a stretch/contract.
    /// </summary>
    private (Distance distance, Time time) AnalogStretchParams(float magnitude)
    {
        var (steps, speed) = StepsFromMagnitude(magnitude, 4);
        return (Distance.FromSteps(steps), Time.FromSpeedPercentage((float)speed));
    }

    /// <summary>
    ///     Moves the stretcher to the left by <see cref="GetEffectiveDistance"/> at <see cref="EffectiveTime"/>.
    /// </summary>
    private void DoMoveLeft()
    {
        if (RejectIfMoving()) return;
        ReportMovement(_appContext.Stretcher.MoveLeft(GetEffectiveDistance(), EffectiveTime));
    }

    /// <summary>
    ///     Moves the stretcher to the right by <see cref="GetEffectiveDistance"/> at <see cref="EffectiveTime"/>.
    /// </summary>
    private void DoMoveRight()
    {
        if (RejectIfMoving()) return;
        ReportMovement(_appContext.Stretcher.MoveRight(GetEffectiveDistance(), EffectiveTime));
    }

    /// <summary>
    ///     Moves the stretcher forward by <see cref="GetEffectiveDistance"/> at <see cref="EffectiveTime"/>.
    /// </summary>
    private void DoMoveForward()
    {
        if (RejectIfMoving()) return;
        ReportMovement(_appContext.Stretcher.MoveForward(GetEffectiveDistance(), EffectiveTime));
    }

    /// <summary>
    ///     Moves the stretcher backward by <see cref="GetEffectiveDistance"/> at <see cref="EffectiveTime"/>.
    /// </summary>
    private void DoMoveBackward()
    {
        if (RejectIfMoving()) return;
        ReportMovement(_appContext.Stretcher.MoveBackward(GetEffectiveDistance(), EffectiveTime));
    }

    /// <summary>
    ///     Stretches the membrane, using balanced mode when <see cref="IsBalancedStretching"/> is enabled.
    ///     Without payload (keyboard/button) <see cref="GetEffectiveDistance"/> and
    ///     <see cref="EffectiveTime"/> is used, with an analog magnitude (a trigger, passed as a <see cref="float"/>)
    ///     distance and speed is derived from that.
    /// </summary>
    /// <param name="data">
    ///     A <see cref="float"/> trigger magnitude in [0, 1], or <c>null</c> for fixed step/speed.
    /// </param>
    private void ControlsStretch(object? data)
    {
        if (RejectIfMoving(silent: data is float)) return;

        var (distance, time) = data is float magnitude
            ? AnalogStretchParams(magnitude)
            : (GetEffectiveDistance(), EffectiveTime);

        var result = IsBalancedStretching
            ? _appContext.Stretcher.StretchBalanced(distance, time)
            : _appContext.Stretcher.Stretch(distance, time);

        if (data is not float)
            ReportMovement(result);
    }

    /// <summary>
    ///     Contracts the membrane, using balanced mode when <see cref="IsBalancedStretching"/> is enabled.
    ///     Without payload (keyboard/button) <see cref="GetEffectiveDistance"/> and
    ///     <see cref="EffectiveTime"/> is used, with an analog magnitude (a trigger, passed as a <see cref="float"/>)
    ///     distance and speed is derived from that.
    /// </summary>
    /// <param name="data">
    ///     A <see cref="float"/> trigger magnitude in [0, 1], or <c>null</c> for fixed step/speed.
    /// </param>
    private void ControlsContract(object? data)
    {
        if (RejectIfMoving(silent: data is float)) return;

        var (distance, time) = data is float magnitude
            ? AnalogStretchParams(magnitude)
            : (GetEffectiveDistance(), EffectiveTime);

        var result = IsBalancedStretching
            ? _appContext.Stretcher.ContractBalanced(distance, time)
            : _appContext.Stretcher.Contract(distance, time);

        // Analog (trigger) input fires continuously, so only the discrete button/key path reports.
        if (data is not float)
            ReportMovement(result);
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
        _appContext.NotifyHundredPercentReferenceChanged();
        Toast.Success("Current position set as the 100% reference.");
    }

    /// <summary>
    ///     Shows the confirmation overlay before moving the membrane to the saved 100% position.
    /// </summary>
    private void ShowGoToHundredPercentConfirm()
    {
        IsGoToHundredPercentConfirmVisible = true;
    }

    /// <summary>
    ///     Called when the user confirms moving to the saved 100% position.
    /// </summary>
    private void ConfirmGoToHundredPercent()
    {
        IsGoToHundredPercentConfirmVisible = false;
        ReportMovement(_appContext.Stretcher.GoTo(100, Time.FromSpeedPercentage(100), IsBalancedStretching));
    }
}

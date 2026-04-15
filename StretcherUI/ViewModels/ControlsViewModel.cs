using System;
using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Stretcher.Models;
using StretcherUI.Models;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides state and behavior for the controls section (movement, stretch/contract, step size/speed units, 100% reference).
/// </summary>
public sealed class ControlsViewModel : ViewModelBase
{
    /// <summary>
    ///     Shared application context providing access to the stretcher and serial manager.
    /// </summary>
    private readonly SharedContext _appContext;

    /// <summary>
    ///     Backing field for <see cref="IsHundredPercentConfirmVisible"/>.
    /// </summary>
    private bool _isHundredPercentConfirmVisible;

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
    ///     Initializes commands and state for the controls section.
    /// </summary>
    /// <param name="appContext">Shared context providing access to the stretcher and serial manager.</param>
    public ControlsViewModel(SharedContext appContext)
    {
        _appContext = appContext;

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
        _ => IsAutoDistance ? 0.1 : 0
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
    ///     Returns the effective distance for control commands, using the membrane formula
    ///     when Auto Distance is enabled, otherwise the manual step size.
    /// </summary>
    private Distance EffectiveDistance => IsAutoDistance
        ? Distance.FromSteps((int)Math.Ceiling(400.0 / (100.0 / SpeedValue)))
        : StepSizeDistance;

    /// <summary>
    ///     Moves the stretcher to the left by <see cref="EffectiveDistance"/> at <see cref="EffectiveTime"/>.
    /// </summary>
    private void DoMoveLeft()
    {
        if (_appContext.Stretcher.State.OperationalState is OperationalState.Moving) return;
        _appContext.Stretcher.MoveLeft(EffectiveDistance, EffectiveTime);
    }

    /// <summary>
    ///     Moves the stretcher to the right by <see cref="EffectiveDistance"/> at <see cref="EffectiveTime"/>.
    /// </summary>
    private void DoMoveRight()
    {
        if (_appContext.Stretcher.State.OperationalState is OperationalState.Moving) return;
        _appContext.Stretcher.MoveRight(EffectiveDistance, EffectiveTime);
    }

    /// <summary>
    ///     Moves the stretcher forward by <see cref="EffectiveDistance"/> at <see cref="EffectiveTime"/>.
    /// </summary>
    private void DoMoveForward()
    {
        if (_appContext.Stretcher.State.OperationalState is OperationalState.Moving) return;
        _appContext.Stretcher.MoveForward(EffectiveDistance, EffectiveTime);
    }

    /// <summary>
    ///     Moves the stretcher backward by <see cref="EffectiveDistance"/> at <see cref="EffectiveTime"/>.
    /// </summary>
    private void DoMoveBackward()
    {
        if (_appContext.Stretcher.State.OperationalState is OperationalState.Moving) return;
        _appContext.Stretcher.MoveBackward(EffectiveDistance, EffectiveTime);
    }

    /// <summary>
    ///     Stretches the membrane using <see cref="EffectiveDistance"/> and <see cref="EffectiveTime"/>.
    ///     Uses balanced mode when <see cref="IsBalancedStretching"/> is enabled.
    /// </summary>
    private void ControlsStretch()
    {
        if (_appContext.Stretcher.State.OperationalState is OperationalState.Moving) return;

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
        if (_appContext.Stretcher.State.OperationalState is OperationalState.Moving) return;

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
        if (_appContext.Stretcher.State.OperationalState is OperationalState.Moving) return;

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
}

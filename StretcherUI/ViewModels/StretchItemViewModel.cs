using System;
using CommunityToolkit.Mvvm.Input;
using IconPacks.Avalonia.Material;
using StretcherUI.Models.Protocol;
using StretcherUI.Models.Units;
using StretcherUI.Util;

namespace StretcherUI.ViewModels;

/// <summary>
///     Editor view model that wraps a <see cref="StretchStep"/> and exposes its
///     parameters as observable properties. Mutations write through to the underlying step.
/// </summary>
public class StretchItemViewModel : StepItemViewModel
{
    /// <summary>
    ///     Underlying step this view model wraps. Property setters mutate it directly.
    /// </summary>
    private readonly StretchStep _step;

    /// <summary>
    ///     Display-only unit for <see cref="Amount"/>.
    /// </summary>
    private DistanceUnit _amountUnit = DistanceUnit.Percent;

    /// <summary>
    ///     Display-only unit for the duration textbox. <see cref="TimeUnit.SpeedPercent"/>
    ///     switches <see cref="StretchStep.DurationKind"/> to
    ///     <see cref="DurationKind.SpeedPercent"/>,
    /// </summary>
    private TimeUnit _durationUnit;

    /// <summary>
    ///     Initializes the view model over the given <paramref name="step"/>.
    /// </summary>
    /// <param name="step">The stretch step to expose to the editor.</param>
    /// <param name="editor">Editor view model used to refresh dependent views after edits.</param>
    public StretchItemViewModel(StretchStep step, EditorViewModel editor) : base(editor)
    {
        _step = step;
        _durationUnit = step.DurationKind == DurationKind.SpeedPercent
            ? TimeUnit.SpeedPercent
            : TimeUnit.Milliseconds;
        SetAmountUnitCommand = new RelayCommand<string>(s => AmountUnit = Enum.Parse<DistanceUnit>(s!));
        SetDurationUnitCommand = new RelayCommand<string>(s => DurationUnit = Enum.Parse<TimeUnit>(s!));
    }

    /// <inheritdoc />
    public override ProtocolStep BackingStep => _step;

    /// <summary>
    ///     Target stretch/contract value in percent of the rest position.
    /// </summary>
    public double Amount
    {
        get => _step.Amount;
        set
        {
            if (_step.Amount.Equals(value)) return;
            _step.Amount = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(AmountDisplayValue));
            NotifyProtocolMutated();
        }
    }

    /// <summary>
    ///     Current display unit for <see cref="Amount"/>. Switching does not mutate the
    ///     backing step or mark the protocol dirty — only the visible formatting changes.
    /// </summary>
    public DistanceUnit AmountUnit
    {
        get => _amountUnit;
        private set
        {
            if (value == _amountUnit) return;
            _amountUnit = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(AmountUnitLabel));
            OnPropertyChanged(nameof(AmountDisplayValue));
        }
    }

    /// <summary>
    ///     Short unit suffix ("%", "mm", "µm") shown next to the amount textbox.
    /// </summary>
    public string AmountUnitLabel => UnitFormatter.Label(_amountUnit);

    /// <summary>
    ///     Amount formatted in <see cref="AmountUnit"/> for the textbox; setter parses the
    ///     user's input back to canonical percent before writing to <see cref="Amount"/>.
    ///     When the device hasn't been homed (StepsInHundredPercent ≤ 0), mm/µm parsing
    ///     silently no-ops rather than corrupting <see cref="StretchStep.Amount"/>.
    /// </summary>
    public string AmountDisplayValue
    {
        get
        {
            var (umPerStep, stepsInHundred) = GetHardwareRefs();
            return UnitFormatter.FormatPercent(_step.Amount, _amountUnit, umPerStep, stepsInHundred);
        }
        set
        {
            if (!UnitFormatter.TryParseDouble(value, out var parsed)) return;

            var (umPerStep, stepsInHundred) = GetHardwareRefs();
            if (!UnitFormatter.TryDisplayToPercent(parsed, _amountUnit, umPerStep, stepsInHundred, out var percent))
                return;

            Amount = percent;
        }
    }

    /// <summary>
    ///     Current display unit for the duration field. <see cref="TimeUnit.SpeedPercent"/>
    ///     flips the backing step's <see cref="StretchStep.DurationKind"/>; swapping between
    ///     <see cref="TimeUnit.Milliseconds"/> and <see cref="TimeUnit.Seconds"/> is purely
    ///     cosmetic. Crossing the kind boundary resets <see cref="StretchStep.DurationValue"/>
    ///     to a sensible default because the two domains don't share a canonical scale.
    /// </summary>
    public TimeUnit DurationUnit
    {
        get => _durationUnit;
        private set
        {
            if (value == _durationUnit) return;

            var wasSpeedPercent = _durationUnit == TimeUnit.SpeedPercent;
            var nowSpeedPercent = value == TimeUnit.SpeedPercent;
            _durationUnit = value;

            if (wasSpeedPercent != nowSpeedPercent)
            {
                _step.DurationKind = nowSpeedPercent ? DurationKind.SpeedPercent : DurationKind.Time;
                _step.DurationValue = nowSpeedPercent ? 50 : 1000;
                OnPropertyChanged(nameof(Duration));
                NotifyProtocolMutated();
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(DurationUnitLabel));
            OnPropertyChanged(nameof(DurationIconKind));
            OnPropertyChanged(nameof(DurationTooltip));
            OnPropertyChanged(nameof(DurationDisplayValue));
        }
    }

    /// <summary>
    ///     Short unit suffix ("ms", "s", "%") shown next to the duration textbox.
    /// </summary>
    public string DurationUnitLabel => UnitFormatter.Label(_durationUnit);

    /// <summary>
    ///     Icon shown next to the duration textbox. Swaps from the timer outline to a
    ///     speedometer when the value is being interpreted as a speed percentage.
    /// </summary>
    public PackIconMaterialKind DurationIconKind => _durationUnit == TimeUnit.SpeedPercent
        ? PackIconMaterialKind.Speedometer
        : PackIconMaterialKind.TimerOutline;

    /// <summary>
    ///     Tooltip text for the duration textbox. Describes the value's meaning under the
    ///     currently selected unit — absolute ramp time vs. fraction of max speed.
    /// </summary>
    public string DurationTooltip => _durationUnit == TimeUnit.SpeedPercent
        ? "Movement speed as a percentage of the stretcher's maximum speed."
        : "Ramp time from the current position to the target amount.";

    /// <summary>
    ///     Duration formatted in <see cref="DurationUnit"/> for the textbox; setter parses
    ///     the user's input and writes it back through <see cref="Duration"/>.
    /// </summary>
    public string DurationDisplayValue
    {
        get => _durationUnit switch
        {
            TimeUnit.SpeedPercent => UnitFormatter.FormatSpeedPercent(_step.DurationValue),
            _ => UnitFormatter.FormatMilliseconds(_step.DurationValue, _durationUnit)
        };
        set
        {
            if (!UnitFormatter.TryParseDouble(value, out var parsed)) return;

            if (_durationUnit == TimeUnit.SpeedPercent)
            {
                Duration = parsed;
                return;
            }

            Duration = UnitFormatter.DisplayToMilliseconds(parsed, _durationUnit);
        }
    }

    /// <summary>
    ///     Raw numeric value stored in <see cref="StretchStep.DurationValue"/>. Milliseconds
    ///     when <see cref="StretchStep.DurationKind"/> is <see cref="DurationKind.Time"/>,
    ///     a speed percent otherwise.
    /// </summary>
    public double Duration
    {
        get => _step.DurationValue;
        set
        {
            if (_step.DurationValue.Equals(value)) return;
            _step.DurationValue = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DurationDisplayValue));
            NotifyProtocolMutated();
        }
    }

    /// <summary>
    ///     Whether this step should run in balanced-stretching mode.
    /// </summary>
    public bool IsBalancedStretching
    {
        get => _step.IsBalancedStretching;
        set
        {
            if (_step.IsBalancedStretching == value) return;
            _step.IsBalancedStretching = value;
            OnPropertyChanged();
            MarkDirty();
        }
    }

    /// <summary>
    ///     Command invoked by the Amount unit dropdown; parameter is a
    ///     <see cref="DistanceUnit"/> member name.
    /// </summary>
    public IRelayCommand<string> SetAmountUnitCommand { get; }

    /// <summary>
    ///     Command invoked by the Duration unit dropdown; parameter is a
    ///     <see cref="TimeUnit"/> member name.
    /// </summary>
    public IRelayCommand<string> SetDurationUnitCommand { get; }

    /// <summary>
    ///     Reads the current hardware reference values needed to convert between percent
    ///     and mm/µm. Returns zeros when no editor is wired in (e.g. the drop placeholder),
    ///     which forces absolute-unit conversion to fall back.
    /// </summary>
    private (double micrometersPerStep, int stepsInHundredPercent) GetHardwareRefs()
    {
        var ctx = OwnerEditor?.AppContext;
        if (ctx is null) return (0, 0);
        return (ctx.StretcherConfigManager.StretcherConfig.MicrometersPerStep,
            ctx.Stretcher.StepsInHundredPercent);
    }
}

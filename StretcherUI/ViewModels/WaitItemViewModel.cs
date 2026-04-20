using System;
using CommunityToolkit.Mvvm.Input;
using StretcherUI.Models.Protocol;
using StretcherUI.Models.Units;
using StretcherUI.Util;

namespace StretcherUI.ViewModels;

/// <summary>
///     Editor view model that wraps a <see cref="WaitStep"/> and exposes its duration as
///     an observable property. Mutations write through to the underlying step.
/// </summary>
public class WaitItemViewModel : StepItemViewModel
{
    /// <summary>
    ///     Underlying step this view model wraps. Property setters mutate it directly.
    /// </summary>
    private readonly WaitStep _step;

    /// <summary>
    ///     Display-only unit for the duration textbox. Session-only; the backing
    ///     <see cref="WaitStep.Duration"/> always stays in milliseconds.
    /// </summary>
    private TimeUnit _durationUnit = TimeUnit.Milliseconds;

    /// <summary>
    ///     Initializes the view model over the given <paramref name="step"/>.
    /// </summary>
    /// <param name="step">The wait step to expose to the editor.</param>
    /// <param name="editor">Editor view model used to refresh dependent views after edits.</param>
    public WaitItemViewModel(WaitStep step, EditorViewModel editor) : base(editor)
    {
        _step = step;
        SetDurationUnitCommand = new RelayCommand<string>(s =>
        {
            var parsed = Enum.Parse<TimeUnit>(s!);
            if (parsed == TimeUnit.SpeedPercent) return;
            DurationUnit = parsed;
        });
    }

    /// <inheritdoc />
    public override ProtocolStep BackingStep => _step;

    /// <summary>
    ///     Pause length in milliseconds before execution continues to the next step.
    /// </summary>
    public int Duration
    {
        get => _step.Duration;
        set
        {
            if (_step.Duration == value) return;
            _step.Duration = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DurationDisplayValue));
            NotifyProtocolMutated();
        }
    }

    /// <summary>
    ///     Current display unit for the duration field.
    /// </summary>
    public TimeUnit DurationUnit
    {
        get => _durationUnit;
        private set
        {
            if (value == _durationUnit) return;
            _durationUnit = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DurationUnitLabel));
            OnPropertyChanged(nameof(DurationDisplayValue));
        }
    }

    /// <summary>
    ///     Short unit suffix ("ms", "s") shown next to the duration textbox.
    /// </summary>
    public string DurationUnitLabel => UnitFormatter.Label(_durationUnit);

    /// <summary>
    ///     Duration formatted in <see cref="DurationUnit"/>; setter parses the user's input
    ///     in that unit, rounds to an integer, and writes it back through
    ///     <see cref="Duration"/>.
    /// </summary>
    public string DurationDisplayValue
    {
        get => UnitFormatter.FormatMilliseconds(_step.Duration, _durationUnit);
        set
        {
            if (!UnitFormatter.TryParseDouble(value, out var parsed)) return;
            var ms = UnitFormatter.DisplayToMilliseconds(parsed, _durationUnit);
            Duration = (int)Math.Round(ms);
        }
    }

    /// <summary>
    ///     Command invoked by the Duration unit dropdown; parameter is a
    ///     <see cref="TimeUnit"/> member name. <see cref="TimeUnit.SpeedPercent"/> is
    ///     ignored because a pause has no speed domain.
    /// </summary>
    public IRelayCommand<string> SetDurationUnitCommand { get; }
}

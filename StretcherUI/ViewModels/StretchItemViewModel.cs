using StretcherUI.Models.Protocol;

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
    ///     Initializes the view model over the given <paramref name="step"/>.
    /// </summary>
    /// <param name="step">The stretch step to expose to the editor.</param>
    /// <param name="editor">Editor view model used to refresh dependent views after edits.</param>
    public StretchItemViewModel(StretchStep step, EditorViewModel editor) : base(editor)
    {
        _step = step;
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
            NotifyProtocolMutated();
        }
    }

    /// <summary>
    ///     Ramp duration from the current position to <see cref="Amount"/>, in milliseconds.
    /// </summary>
    public int Duration
    {
        get => _step.Duration;
        set
        {
            if (_step.Duration == value) return;
            _step.Duration = value;
            OnPropertyChanged();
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
}

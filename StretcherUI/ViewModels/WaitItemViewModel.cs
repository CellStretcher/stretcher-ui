using StretcherUI.Models.Protocol;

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
    ///     Initializes the view model over the given <paramref name="step"/>.
    /// </summary>
    /// <param name="step">The wait step to expose to the editor.</param>
    /// <param name="editor">Editor view model used to refresh dependent views after edits.</param>
    public WaitItemViewModel(WaitStep step, EditorViewModel editor) : base(editor)
    {
        _step = step;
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
            NotifyProtocolMutated();
        }
    }
}

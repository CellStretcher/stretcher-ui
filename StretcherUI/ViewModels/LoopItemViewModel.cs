using System.Collections.ObjectModel;
using System.Linq;
using StretcherUI.Models.Protocol;

namespace StretcherUI.ViewModels;

/// <summary>
///     Editor view model that wraps a <see cref="LoopStep"/>, exposing its iteration count and
///     wrapping each child step as a <see cref="StepItemViewModel"/>. Mutations write through
///     to the underlying step.
/// </summary>
public class LoopItemViewModel : StepItemViewModel
{
    /// <summary>
    ///     Underlying step this view model wraps. Property setters mutate it directly.
    /// </summary>
    private readonly LoopStep _step;

    /// <summary>
    ///     Initializes the view model over <paramref name="step"/> and recursively wraps
    ///     every entry in <see cref="LoopStep.Children"/> via <see cref="StepItemViewModel.Create"/>.
    /// </summary>
    /// <param name="step">The loop step to expose to the editor.</param>
    /// <param name="editor">Editor view model propagated to nested children and used to refresh dependent views after edits.</param>
    public LoopItemViewModel(LoopStep step, EditorViewModel editor) : base(editor)
    {
        _step = step;
        Children = new ObservableCollection<StepItemViewModel>(
            step.Children.Select(child => Create(child, editor)));
    }

    /// <summary>
    ///     Number of times <see cref="Children"/> is executed in sequence.
    /// </summary>
    public int Iterations
    {
        get => _step.Iterations;
        set
        {
            if (_step.Iterations == value) return;
            _step.Iterations = value;
            OnPropertyChanged();
            NotifyProtocolMutated();
        }
    }

    /// <summary>
    ///     View models for the nested child steps executed on each iteration. Bound by the
    ///     editor's <c>ItemsControl</c> so nested loops render recursively.
    /// </summary>
    public ObservableCollection<StepItemViewModel> Children { get; }
}

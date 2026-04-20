using System.Collections.ObjectModel;
using System.Linq;
using StretcherUI.Models.Protocol;

namespace StretcherUI.ViewModels;

/// <summary>
///     Editor view model that wraps a <see cref="LoopStep"/>, exposing its iteration count and
///     wrapping each child step as a <see cref="StepItemViewModel"/>. Mutations write through
///     to the underlying step.
/// </summary>
public class LoopItemViewModel : StepItemViewModel, IStepContainer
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
        foreach (var child in Children)
            child.Parent = this;
    }

    /// <inheritdoc />
    public override ProtocolStep BackingStep => _step;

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

    /// <inheritdoc />
    ObservableCollection<StepItemViewModel> IStepContainer.Items => Children;

    /// <inheritdoc />
    EditorViewModel IStepContainer.Editor => OwnerEditor!;

    /// <inheritdoc />
    public void InsertAt(int index, StepItemViewModel vm)
    {
        if (vm.BackingStep is null) return;
        Children.Insert(index, vm);
        _step.Children.Insert(index, vm.BackingStep);
        vm.Parent = this;
        NotifyProtocolMutated();
    }

    /// <inheritdoc />
    public void RemoveAt(int index)
    {
        var vm = Children[index];
        Children.RemoveAt(index);
        _step.Children.RemoveAt(index);
        if (vm.Parent == this) vm.Parent = null;
        NotifyProtocolMutated();
    }

    /// <summary>
    ///     True when <paramref name="vm"/> is this loop or appears anywhere in its children
    ///     recursively. Used by drag-and-drop to reject drops that would create a cycle..
    /// </summary>
    public bool ContainsRecursively(StepItemViewModel vm)
    {
        if (ReferenceEquals(vm, this)) return true;
        foreach (var child in Children)
        {
            if (ReferenceEquals(child, vm)) return true;
            if (child is LoopItemViewModel nested && nested.ContainsRecursively(vm)) return true;
        }
        return false;
    }
}

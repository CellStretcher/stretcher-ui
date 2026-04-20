using System.Collections.ObjectModel;
using StretcherUI.Models.Protocol;

namespace StretcherUI.ViewModels;

/// <summary>
///     Uniform abstraction over any container that holds an ordered sequence of
///     <see cref="StepItemViewModel"/> entries.
/// </summary>
public interface IStepContainer
{
    /// <summary>
    ///     Backing collection of step view models displayed by the container's
    ///     <c>ItemsControl</c>. Drag-and-drop reads this directly to look up indices and
    ///     to insert/remove the transient <see cref="DropPlaceholderViewModel"/>; real-step
    ///     mutations go through <see cref="InsertAt"/> / <see cref="RemoveAt"/> so the
    ///     underlying <see cref="ProtocolStep"/> list stays in sync.
    /// </summary>
    ObservableCollection<StepItemViewModel> Items { get; }

    /// <summary>
    ///     Editor view model that owns the active protocol this container belongs to.
    /// </summary>
    EditorViewModel Editor { get; }

    /// <summary>
    ///     Inserts a step view model at <paramref name="index"/>, mutating both the VM
    ///     collection and the underlying model list atomically. Sets the inserted item's
    ///     <see cref="StepItemViewModel.Parent"/> to this container and flags the active
    ///     protocol as dirty so Apply/Restore become enabled and the preview graph rebuilds.
    /// </summary>
    void InsertAt(int index, StepItemViewModel vm);

    /// <summary>
    ///     Removes the step at <paramref name="index"/>, mutating both the VM collection
    ///     and the underlying model list atomically, then flags the active protocol as dirty.
    /// </summary>
    void RemoveAt(int index);
}

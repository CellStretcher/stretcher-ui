using System.Collections.ObjectModel;
using System.ComponentModel;
using StretcherUI.Models.Protocol;

namespace StretcherUI.ViewModels;

/// <summary>
///     Backs the drag-and-drop editor pane, exposing the step palette and a view model
///     wrapping of the active protocol's steps. Rebuilds whenever
///     <see cref="EditorViewModel.ActiveProtocol"/> changes so the editor stays in sync
///     with the selection in the protocol list.
/// </summary>
public class ProtocolEditorViewModel : ViewModelBase, IStepContainer
{
    /// <summary>
    ///     Source view model whose <see cref="EditorViewModel.ActiveProtocol"/> drives
    ///     the step sequence; subscribed to in the constructor to trigger rebuilds.
    /// </summary>
    private readonly EditorViewModel _editor;

    /// <summary>
    ///     The protocol reference the step list was last built against. Used to skip
    ///     rebuilds when <see cref="EditorViewModel.ActiveProtocol"/> is re-raised by
    ///     in-place edits (<see cref="EditorViewModel.NotifyActiveProtocolChanged"/>)
    ///     without the underlying instance changing — rebuilding in that case would
    ///     tear down and recreate every step VM on every keystroke.
    /// </summary>
    private Protocol? _lastProtocol;

    /// <summary>
    ///     Backing field for <see cref="PlaceholderMessage"/>. <c>null</c> when the step
    ///     list should render; otherwise holds the centered message shown instead.
    /// </summary>
    private string? _placeholderMessage;

    /// <summary>
    ///     Initializes the editor view model and performs an initial rebuild so bindings
    ///     see a populated <see cref="Steps"/> collection immediately.
    /// </summary>
    /// <param name="editor">Editor view model whose active protocol is being edited.</param>
    public ProtocolEditorViewModel(EditorViewModel editor)
    {
        _editor = editor;
        Steps = [];
        Steps.CollectionChanged += (_, _) => OnPropertyChanged(nameof(ShowPlaceholder));
        _editor.PropertyChanged += OnEditorPropertyChanged;
        RebuildFromActiveProtocol();
    }

    /// <summary>
    ///     View models for the active protocol's top-level steps. Empty when no protocol
    ///     is selected or the selected protocol has no steps — in which case
    ///     <see cref="PlaceholderMessage"/> is set and the placeholder is shown instead.
    /// </summary>
    public ObservableCollection<StepItemViewModel> Steps { get; }

    /// <summary>
    ///     Centered message shown in place of the step list. <c>null</c> when a non-empty
    ///     protocol is selected; otherwise "No protocol selected" or "Protocol has no steps",
    ///     matching the preview graph's placeholder text.
    /// </summary>
    public string? PlaceholderMessage
    {
        get => _placeholderMessage;
        private set
        {
            if (SetProperty(ref _placeholderMessage, value))
                OnPropertyChanged(nameof(ShowPlaceholder));
        }
    }

    /// <summary>
    ///     True when the centered placeholder should be shown instead of the step list.
    ///     Suppressed while the step list contains anything (including a transient
    ///     <see cref="DropPlaceholderViewModel"/>) so dragging from the palette into an
    ///     initially empty protocol reveals the drop gap immediately.
    /// </summary>
    public bool ShowPlaceholder => _placeholderMessage is not null && Steps.Count == 0;

    /// <inheritdoc />
    ObservableCollection<StepItemViewModel> IStepContainer.Items => Steps;

    /// <inheritdoc />
    EditorViewModel IStepContainer.Editor => _editor;

    /// <inheritdoc />
    public void InsertAt(int index, StepItemViewModel vm)
    {
        var protocol = _editor.ActiveProtocol;
        if (protocol is null || vm.BackingStep is null) return;
        Steps.Insert(index, vm);
        protocol.Steps.Insert(index, vm.BackingStep);
        vm.Parent = this;
        if (PlaceholderMessage is not null) PlaceholderMessage = null;
        _editor.NotifyActiveProtocolChanged();
        _editor.MarkActiveProtocolDirty();
    }

    /// <inheritdoc />
    public void RemoveAt(int index)
    {
        var protocol = _editor.ActiveProtocol;
        if (protocol is null) return;
        var vm = Steps[index];
        Steps.RemoveAt(index);
        protocol.Steps.RemoveAt(index);
        if (vm.Parent == this) vm.Parent = null;
        if (Steps.Count == 0) PlaceholderMessage = "Protocol has no steps";
        _editor.NotifyActiveProtocolChanged();
        _editor.MarkActiveProtocolDirty();
    }

    /// <summary>
    ///     Rebuilds <see cref="Steps"/> whenever the editor's active protocol reference
    ///     changes. Re-raises of the property against the same instance (emitted by step
    ///     VMs to refresh the preview graph) are ignored so editing a single step doesn't
    ///     tear down and recreate the entire editor tree.
    /// </summary>
    private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(EditorViewModel.ActiveProtocol)) return;
        if (ReferenceEquals(_editor.ActiveProtocol, _lastProtocol)) return;
        RebuildFromActiveProtocol();
    }

    /// <summary>
    ///     Refreshes <see cref="Steps"/> and <see cref="PlaceholderMessage"/> from the
    ///     editor's current active protocol. Exposed publicly so
    ///     <see cref="EditorViewModel"/>'s Restore path can force a rebuild after swapping
    ///     the protocol's <see cref="Protocol.Steps"/> list in place — that mutation keeps
    ///     the same <see cref="Protocol"/> reference, so the normal property-change path
    ///     skips the rebuild via its ref-equality guard.
    /// </summary>
    public void RebuildFromActiveProtocol()
    {
        Steps.Clear();
        var protocol = _editor.ActiveProtocol;
        _lastProtocol = protocol;
        if (protocol is null)
        {
            PlaceholderMessage = "No protocol selected";
            return;
        }

        if (protocol.Steps.Count == 0)
        {
            PlaceholderMessage = "Protocol has no steps";
            return;
        }

        foreach (var step in protocol.Steps)
        {
            var vm = StepItemViewModel.Create(step, _editor);
            vm.Parent = this;
            Steps.Add(vm);
        }
        PlaceholderMessage = null;
    }
}

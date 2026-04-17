using CommunityToolkit.Mvvm.Input;
using StretcherUI.Models;
using StretcherUI.Models.Protocol;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides state and behavior for the editor tab content.
/// </summary>
public sealed class EditorViewModel : ViewModelBase
{
    /// <summary>
    ///     Backing field for <see cref="ActiveProtocol"/>; the protocol currently loaded in the preview pane.
    /// </summary>
    private Protocol? _activeProtocol;

    /// <summary>
    ///     Item queued for deletion while the confirmation overlay is open; null when nothing is pending.
    /// </summary>
    private ProtocolItemModel? _pendingDeleteTarget;

    /// <summary>
    ///     Backing field for <see cref="IsDeleteConfirmVisible"/>.
    /// </summary>
    private bool _isDeleteConfirmVisible;

    /// <summary>
    ///     Backing field for <see cref="PendingDeleteName"/>.
    /// </summary>
    private string _pendingDeleteName = string.Empty;

    /// <summary>
    ///     Initializes the editor, wires the rename overlay's visibility into
    ///     <see cref="IsAnyOverlayVisible"/>, and builds the protocol list.
    /// </summary>
    /// <param name="appContext">Shared application context forwarded to child view models.</param>
    public EditorViewModel(SharedContext appContext)
    {
        AppContext = appContext;
        RenameOverlay = new RenameProtocolOverlayViewModel();
        RenameOverlay.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(RenameProtocolOverlayViewModel.IsVisible))
                OnPropertyChanged(nameof(IsAnyOverlayVisible));
        };
        ConfirmDeleteCommand = new RelayCommand(ConfirmDelete);
        CancelDeleteCommand = new RelayCommand(CancelDelete);
        ProtocolList = new ProtocolListViewModel(appContext, this);
        Visualization = new ProtocolVisualizationViewModel(this);
        ProtocolEditorViewModel = new ProtocolEditorViewModel(appContext);
    }

    /// <summary>
    ///     Exposes the shared application context for data binding.
    /// </summary>
    public SharedContext AppContext { get; }

    /// <summary>
    ///     The protocol list shown in the left pane of the editor.
    /// </summary>
    public ProtocolListViewModel ProtocolList { get; }

    /// <summary>
    ///     Drag-and-drop editor view model backing the left pane of the editor.
    /// </summary>
    public ProtocolEditorViewModel ProtocolEditorViewModel { get; }

    /// <summary>
    ///     Flattened timeline of the active protocol, bound by the bottom-left graph.
    /// </summary>
    public ProtocolVisualizationViewModel Visualization { get; }

    /// <summary>
    ///     The rename overlay shown on top of the editor when renaming a protocol.
    /// </summary>
    public RenameProtocolOverlayViewModel RenameOverlay { get; }

    /// <summary>
    ///     True when any overlay is visible. Used to apply the blur effect to main content.
    /// </summary>
    public bool IsAnyOverlayVisible => RenameOverlay.IsVisible || IsDeleteConfirmVisible;

    /// <summary>
    ///     Whether the destructive delete-confirmation overlay is currently shown.
    /// </summary>
    public bool IsDeleteConfirmVisible
    {
        get => _isDeleteConfirmVisible;
        private set
        {
            if (!SetProperty(ref _isDeleteConfirmVisible, value)) return;
            OnPropertyChanged(nameof(IsAnyOverlayVisible));
        }
    }

    /// <summary>
    ///     Name of the protocol queued for deletion, surfaced in the confirmation prompt.
    /// </summary>
    public string PendingDeleteName
    {
        get => _pendingDeleteName;
        private set => SetProperty(ref _pendingDeleteName, value);
    }

    /// <summary>
    ///     Confirms the pending deletion and closes the overlay.
    /// </summary>
    public RelayCommand ConfirmDeleteCommand { get; }

    /// <summary>
    ///     Dismisses the delete-confirmation overlay without deleting.
    /// </summary>
    public RelayCommand CancelDeleteCommand { get; }

    /// <summary>
    ///     The protocol currently loaded in the preview pane. Setting to null clears the preview.
    /// </summary>
    public Protocol? ActiveProtocol
    {
        get => _activeProtocol;
        set
        {
            if (_activeProtocol == value) return;
            _activeProtocol = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    ///     Opens the delete-confirmation overlay targeting the given item. The deletion itself only
    ///     runs once the user invokes <see cref="ConfirmDeleteCommand"/>.
    /// </summary>
    public void RequestDelete(ProtocolItemModel target)
    {
        _pendingDeleteTarget = target;
        PendingDeleteName = target.Name;
        IsDeleteConfirmVisible = true;
    }

    /// <summary>
    ///     Re-raises <see cref="ActiveProtocol"/> change notifications so bindings to nested properties
    ///     (e.g. <c>ActiveProtocol.Name</c>) refresh after external mutations.
    /// </summary>
    public void NotifyActiveProtocolChanged() => OnPropertyChanged(nameof(ActiveProtocol));

    /// <summary>
    ///     Closes the overlay and deletes the pending target, if any.
    /// </summary>
    private void ConfirmDelete()
    {
        var target = _pendingDeleteTarget;
        CloseDeleteOverlay();
        target?.ConfirmDelete();
    }

    /// <summary>
    ///     Closes the delete-confirmation overlay without deleting.
    /// </summary>
    private void CancelDelete() => CloseDeleteOverlay();

    /// <summary>
    ///     Hides the overlay and clears the pending target.
    /// </summary>
    private void CloseDeleteOverlay()
    {
        IsDeleteConfirmVisible = false;
        _pendingDeleteTarget = null;
    }
}

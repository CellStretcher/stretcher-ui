using CommunityToolkit.Mvvm.Input;
using Serilog;
using System;
using StretcherUI.Models;
using StretcherUI.Models.Protocol;
using StretcherUI.Util;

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
    ///     Deep clone of <see cref="ActiveProtocol"/> captured at the moment it became active
    ///     (or after a successful <see cref="ApplyCommand"/>). Used by <see cref="RestoreCommand"/>
    ///     to revert in-memory step edits back to the last clean state without re-reading disk.
    /// </summary>
    private Protocol? _activeProtocolSnapshot;

    /// <summary>
    ///     Backing field for <see cref="HasUnsavedChanges"/>.
    /// </summary>
    private bool _hasUnsavedChanges;

    /// <summary>
    ///     Item queued for deletion while the confirmation overlay is open; null when nothing is pending.
    /// </summary>
    private ProtocolItemModel? _pendingDeleteTarget;

    /// <summary>
    ///     Action queued while the switch-confirmation overlay is open; null when no switch is pending.
    /// </summary>
    private Action? _pendingSwitchAction;

    /// <summary>
    ///     Backing field for <see cref="IsDeleteConfirmVisible"/>.
    /// </summary>
    private bool _isDeleteConfirmVisible;

    /// <summary>
    ///     Backing field for <see cref="IsSwitchConfirmVisible"/>.
    /// </summary>
    private bool _isSwitchConfirmVisible;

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
        RenameOverlay = new EditOverlayViewModel();
        RenameOverlay.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(EditOverlayViewModel.IsVisible))
                OnPropertyChanged(nameof(IsAnyOverlayVisible));
        };
        ConfirmDeleteCommand = new RelayCommand(ConfirmDelete);
        CancelDeleteCommand = new RelayCommand(CancelDelete);
        ApplyCommand = new RelayCommand(ExecuteApply, CanApplyOrRestore);
        RestoreCommand = new RelayCommand(ExecuteRestore, CanApplyOrRestore);
        ConfirmSwitchCommand = new RelayCommand(ConfirmSwitch);
        CancelSwitchCommand = new RelayCommand(CancelSwitch);
        ProtocolList = new ProtocolListViewModel(appContext, this);
        Visualization = new ProtocolVisualizationViewModel(this);
        ProtocolEditorViewModel = new ProtocolEditorViewModel(this);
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
    public EditOverlayViewModel RenameOverlay { get; }

    /// <summary>
    ///     True when any overlay is visible. Used to apply the blur effect to main content.
    /// </summary>
    public bool IsAnyOverlayVisible =>
        RenameOverlay.IsVisible || IsDeleteConfirmVisible || IsSwitchConfirmVisible;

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
    ///     Whether the switch-confirmation overlay is currently shown. Opened when the user
    ///     tries to activate a different protocol while the current one has unsaved step edits.
    /// </summary>
    public bool IsSwitchConfirmVisible
    {
        get => _isSwitchConfirmVisible;
        private set
        {
            if (!SetProperty(ref _isSwitchConfirmVisible, value)) return;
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
    ///     True when the active protocol has step edits that have not yet been persisted via
    ///     <see cref="ApplyCommand"/>. Flipped by step view models through
    ///     <see cref="MarkActiveProtocolDirty"/>; cleared by Apply, Restore, and by activating
    ///     a new protocol.
    /// </summary>
    public bool HasUnsavedChanges
    {
        get => _hasUnsavedChanges;
        private set
        {
            if (!SetProperty(ref _hasUnsavedChanges, value)) return;
            ApplyCommand.NotifyCanExecuteChanged();
            RestoreCommand.NotifyCanExecuteChanged();
        }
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
    ///     Persists the active protocol's current in-memory state to disk via
    ///     <see cref="Services.ProtocolManager.SaveProtocol(Protocol)"/> and refreshes the
    ///     snapshot. Disabled unless there are unsaved step edits.
    /// </summary>
    public RelayCommand ApplyCommand { get; }

    /// <summary>
    ///     Reverts the active protocol's steps to the snapshot taken when it became active
    ///     (or to the state persisted by the last <see cref="ApplyCommand"/>), rebuilds the
    ///     step editor, and clears the dirty flag.
    /// </summary>
    public RelayCommand RestoreCommand { get; }

    /// <summary>
    ///     Confirms discarding the current protocol's unsaved edits and runs the queued
    ///     <see cref="_pendingSwitchAction"/>.
    /// </summary>
    public RelayCommand ConfirmSwitchCommand { get; }

    /// <summary>
    ///     Dismisses the switch overlay and keeps the current active protocol.
    /// </summary>
    public RelayCommand CancelSwitchCommand { get; }

    /// <summary>
    ///     The protocol currently loaded in the preview pane. Setting to a new instance
    ///     captures a deep-clone snapshot for the Restore path and clears
    ///     <see cref="HasUnsavedChanges"/>. Any unsaved step edits on the outgoing protocol
    ///     are reverted from its snapshot before the switch so they don't silently leak
    ///     forward — user-initiated list clicks should go through <see cref="RequestActivate"/>
    ///     first to give the user a chance to Apply before that revert happens.
    /// </summary>
    public Protocol? ActiveProtocol
    {
        get => _activeProtocol;
        set
        {
            if (_activeProtocol == value) return;
            if (_hasUnsavedChanges)
                RestoreStepsFromSnapshot();
            _activeProtocol = value;
            _activeProtocolSnapshot = value?.Clone();
            HasUnsavedChanges = false;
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
    ///     Entry point for user-initiated activation from the protocol list. If the current
    ///     protocol has unsaved step edits, opens the switch-guard overlay; otherwise assigns
    ///     <see cref="ActiveProtocol"/> directly.
    /// </summary>
    public void RequestActivate(Protocol target)
    {
        if (ReferenceEquals(target, _activeProtocol)) return;
        RequestSwitch(() => ActiveProtocol = target);
    }

    /// <summary>
    ///     Shared gate for any operation that replaces the active protocol (activation,
    ///     new-protocol creation, import). When there are unsaved step edits, queues
    ///     <paramref name="performSwitch"/> behind the switch-guard overlay so the user
    ///     can Apply or Discard first. Otherwise runs it immediately.
    /// </summary>
    /// <param name="performSwitch">
    ///     The side-effectful work to perform on confirmation. which should mutate <see cref="ActiveProtocol"/>.
    /// </param>
    public void RequestSwitch(Action performSwitch)
    {
        if (HasUnsavedChanges)
        {
            _pendingSwitchAction = performSwitch;
            IsSwitchConfirmVisible = true;
            return;
        }

        performSwitch();
    }

    /// <summary>
    ///     Re-raises <see cref="ActiveProtocol"/> change notifications so bindings to nested properties
    ///     (e.g. <c>ActiveProtocol.Name</c>) refresh after external mutations.
    /// </summary>
    public void NotifyActiveProtocolChanged() => OnPropertyChanged(nameof(ActiveProtocol));

    /// <summary>
    ///     Marks the active protocol as having unsaved step edits. Called by
    ///     <see cref="StepItemViewModel.NotifyProtocolMutated"/> — the narrowest choke point
    ///     so unrelated re-raises of <see cref="ActiveProtocol"/> (e.g. after rename) don't
    ///     spuriously enable Apply/Restore.
    /// </summary>
    public void MarkActiveProtocolDirty()
    {
        if (_activeProtocol is null) return;
        HasUnsavedChanges = true;
    }

    /// <summary>
    ///     Closes the overlay and deletes the pending target, if any.
    /// </summary>
    private void ConfirmDelete()
    {
        var target = _pendingDeleteTarget;
        var name = target?.Name;
        CloseDeleteOverlay();
        target?.ConfirmDelete();

        if (target is not null)
            Toast.Success($"Protocol '{name}' deleted.");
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

    /// <summary>
    ///     Gate for <see cref="ApplyCommand"/> and <see cref="RestoreCommand"/> — both require
    ///     an active protocol with unsaved edits.
    /// </summary>
    private bool CanApplyOrRestore() => _activeProtocol is not null && _hasUnsavedChanges;

    /// <summary>
    ///     Persists the active protocol via <see cref="Services.ProtocolManager.SaveProtocol(Protocol)"/>
    ///     and refreshes the snapshot. On failure (e.g. name clash, schema validation), leaves
    ///     the dirty flag set so the user can retry or Restore.
    /// </summary>
    private void ExecuteApply()
    {
        if (_activeProtocol is null) return;

        try
        {
            AppContext.ProtocolManager.SaveProtocol(_activeProtocol);
        }
        catch (ArgumentException e)
        {
            Log.Warning(e, "Failed to apply protocol edits for '{Name}'.", _activeProtocol.Name);
            Toast.Error($"Could not save '{_activeProtocol.Name}': {e.Message}");
            return;
        }

        _activeProtocolSnapshot = _activeProtocol.Clone();
        HasUnsavedChanges = false;
        Toast.Success($"Protocol '{_activeProtocol.Name}' saved.");
    }

    /// <summary>
    ///     Reverts the active protocol's step list to the snapshot, forces the step editor
    ///     to rebuild, and clears the dirty flag.
    /// </summary>
    private void ExecuteRestore()
    {
        if (_activeProtocol is null || _activeProtocolSnapshot is null) return;

        RestoreStepsFromSnapshot();
        HasUnsavedChanges = false;
        ProtocolEditorViewModel.RebuildFromActiveProtocol();
        NotifyActiveProtocolChanged();
        Toast.Info($"Unsaved changes to '{_activeProtocol.Name}' discarded.");
    }

    /// <summary>
    ///     Copies the snapshot's steps back onto the active protocol. Clones before assigning
    ///     so the snapshot itself stays untouched and remains valid for further restores.
    /// </summary>
    private void RestoreStepsFromSnapshot()
    {
        if (_activeProtocol is null || _activeProtocolSnapshot is null) return;
        _activeProtocol.Steps = _activeProtocolSnapshot.Clone().Steps;
    }

    /// <summary>
    ///     Handles the user confirming the switch: discards the current protocol's unsaved
    ///     edits (restoring it to its snapshot) and runs the queued switch action.
    /// </summary>
    private void ConfirmSwitch()
    {
        var action = _pendingSwitchAction;
        CloseSwitchOverlay();
        if (action is null) return;

        RestoreStepsFromSnapshot();
        HasUnsavedChanges = false;
        ProtocolEditorViewModel.RebuildFromActiveProtocol();

        action();
    }

    /// <summary>
    ///     Handles the user cancelling the switch: keeps the current active protocol and its
    ///     unsaved edits intact.
    /// </summary>
    private void CancelSwitch() => CloseSwitchOverlay();

    /// <summary>
    ///     Hides the switch overlay and clears the pending action.
    /// </summary>
    private void CloseSwitchOverlay()
    {
        IsSwitchConfirmVisible = false;
        _pendingSwitchAction = null;
    }
}

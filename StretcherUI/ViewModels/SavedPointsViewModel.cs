using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using StretcherUI.Models;
using StretcherUI.Util;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides state and behavior for the saved points section: a list of named stretcher
///     positions the operator can capture, rename inline, revisit, and delete.
/// </summary>
public sealed partial class SavedPointsViewModel : ViewModelBase
{
    /// <summary>
    ///     Matches the auto-generated "Point N" name so <see cref="NameCounter.NextFreeNumber"/>
    ///     can pick the lowest unused integer across current items.
    /// </summary>
    private static readonly Regex DefaultNamePattern = PointRegex();

    /// <summary>
    ///     Shared application context used to read the stretcher's current position ratio on add.
    /// </summary>
    private readonly SharedContext _appContext;

    /// <summary>
    ///     Controls view model used to read the operator-selected speed when moving to a saved point.
    /// </summary>
    private readonly ControlsViewModel _controls;

    /// <summary>
    ///     Backing field for <see cref="IsDeleteConfirmVisible"/>.
    /// </summary>
    private bool _isDeleteConfirmVisible;

    /// <summary>
    ///     Backing field for <see cref="PendingDeleteName"/>.
    /// </summary>
    private string _pendingDeleteName = string.Empty;

    /// <summary>
    ///     Item currently queued for deletion pending user confirmation. Null when no overlay is open.
    /// </summary>
    private SavedPointItemModel? _pendingDelete;

    /// <summary>
    ///     Backing field for <see cref="IsMoveConfirmVisible"/>.
    /// </summary>
    private bool _isMoveConfirmVisible;

    /// <summary>
    ///     Backing field for <see cref="PendingMoveName"/>.
    /// </summary>
    private string _pendingMoveName = string.Empty;

    /// <summary>
    ///     Item currently queued for a move pending user confirmation. Null when no overlay is open.
    /// </summary>
    private SavedPointItemModel? _pendingMove;

    /// <summary>
    ///     Initializes the empty points collection and the add/confirm/cancel commands.
    /// </summary>
    /// <param name="appContext">Shared context providing access to the stretcher.</param>
    /// <param name="controls">Controls view model whose selected speed is reused when moving to a saved point.</param>
    public SavedPointsViewModel(SharedContext appContext, ControlsViewModel controls)
    {
        _appContext = appContext;
        _controls = controls;
        Points = [];
        Points.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IsEmpty));
        RenameOverlay = new EditOverlayViewModel();
        RenameOverlay.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(EditOverlayViewModel.IsVisible))
                OnPropertyChanged(nameof(IsRenameOverlayVisible));
        };

        AddCommand = appContext.InputHandler.RegisterCommand(InputAction.CreatePoint, AddPoint);
        ConfirmDeleteCommand = new RelayCommand(ConfirmDelete);
        CancelDeleteCommand = new RelayCommand(CancelDelete);
        ConfirmMoveCommand = new RelayCommand(ConfirmMove);
        CancelMoveCommand = new RelayCommand(CancelMove);
    }

    /// <summary>
    ///     Backing field for <see cref="IsProtocolRunning"/>.
    /// </summary>
    private bool _isProtocolRunning;

    /// <summary>
    ///     Whether a protocol is currently executing. Set by the home view model so each row's
    ///     "move to point" button can be disabled while a run is in flight, without disabling the
    ///     rest of the section.
    /// </summary>
    public bool IsProtocolRunning
    {
        get => _isProtocolRunning;
        set => SetProperty(ref _isProtocolRunning, value);
    }

    /// <summary>
    ///     Bindable collection of saved points displayed in the list.
    /// </summary>
    public ObservableCollection<SavedPointItemModel> Points { get; }

    /// <summary>
    ///     True when <see cref="Points"/> is empty. Drives the "No points saved" placeholder.
    /// </summary>
    public bool IsEmpty => Points.Count == 0;

    /// <summary>
    ///     Shared rename-and-describe overlay opened from a row's edit command.
    /// </summary>
    public EditOverlayViewModel RenameOverlay { get; }

    /// <summary>
    ///     Proxy for <c>RenameOverlay.IsVisible</c> exposed on this view model so
    ///     <c>HomeViewModel</c> can observe overlay visibility without subscribing to the nested
    ///     view model directly.
    /// </summary>
    public bool IsRenameOverlayVisible => RenameOverlay.IsVisible;

    /// <summary>
    ///     Captures the stretcher's current position ratio as a new point with the default
    ///     "Point N" name (lowest unused positive integer) and appends it to <see cref="Points"/>.
    /// </summary>
    public IRelayCommand AddCommand { get; }

    /// <summary>
    ///     Confirms the pending deletion, removes the item from <see cref="Points"/>, and closes the overlay.
    /// </summary>
    public RelayCommand ConfirmDeleteCommand { get; }

    /// <summary>
    ///     Cancels the pending deletion and closes the overlay without changes.
    /// </summary>
    public RelayCommand CancelDeleteCommand { get; }

    /// <summary>
    ///     Confirms the pending move, drives the stretcher to the captured position, and closes the overlay.
    /// </summary>
    public RelayCommand ConfirmMoveCommand { get; }

    /// <summary>
    ///     Cancels the pending move and closes the overlay without moving.
    /// </summary>
    public RelayCommand CancelMoveCommand { get; }

    /// <summary>
    ///     Controls visibility of the delete confirmation overlay. Bound to
    ///     <c>ConfirmationOverlayView.IsOpen</c> on <c>HomeView</c>.
    /// </summary>
    public bool IsDeleteConfirmVisible
    {
        get => _isDeleteConfirmVisible;
        set => SetProperty(ref _isDeleteConfirmVisible, value);
    }

    /// <summary>
    ///     Name of the point queued for deletion. Surfaced in the overlay body while
    ///     <see cref="IsDeleteConfirmVisible"/> is true.
    /// </summary>
    public string PendingDeleteName
    {
        get => _pendingDeleteName;
        set => SetProperty(ref _pendingDeleteName, value);
    }

    /// <summary>
    ///     Controls visibility of the move confirmation overlay. Bound to
    ///     <c>ConfirmationOverlayView.IsOpen</c> on <c>HomeView</c>.
    /// </summary>
    public bool IsMoveConfirmVisible
    {
        get => _isMoveConfirmVisible;
        set => SetProperty(ref _isMoveConfirmVisible, value);
    }

    /// <summary>
    ///     Name of the point queued for a move. Surfaced in the overlay body while
    ///     <see cref="IsMoveConfirmVisible"/> is true.
    /// </summary>
    public string PendingMoveName
    {
        get => _pendingMoveName;
        set => SetProperty(ref _pendingMoveName, value);
    }

    /// <summary>
    ///     Currently selected item, or null when nothing is selected.
    /// </summary>
    private SavedPointItemModel? _selected;

    /// <summary>
    ///     Toggles <paramref name="item"/> as the current selection: clicking an unselected item
    ///     selects it (and clears any prior selection); clicking the already-selected item clears it.
    /// </summary>
    /// <param name="item">The item the user clicked in either the list or on the membrane.</param>
    internal void ToggleSelection(SavedPointItemModel item)
    {
        if (ReferenceEquals(_selected, item))
        {
            item.IsSelected = false;
            _selected = null;
            return;
        }

        if (_selected is not null)
            _selected.IsSelected = false;

        item.IsSelected = true;
        _selected = item;
    }

    /// <summary>
    ///     Opens the delete confirmation overlay targeting <paramref name="item"/>.
    ///     The actual removal runs only when the user confirms; see <see cref="ConfirmDelete"/>.
    /// </summary>
    /// <param name="item">The item the user asked to delete.</param>
    internal void RequestDelete(SavedPointItemModel item)
    {
        _pendingDelete = item;
        PendingDeleteName = item.PointName;
        IsDeleteConfirmVisible = true;
    }

    /// <summary>
    ///     Opens the move confirmation overlay targeting <paramref name="item"/>.
    ///     The actual movement runs only when the user confirms; see <see cref="ConfirmMove"/>.
    /// </summary>
    /// <param name="item">The item the user asked to move to.</param>
    internal void RequestMove(SavedPointItemModel item)
    {
        _pendingMove = item;
        PendingMoveName = item.PointName;
        IsMoveConfirmVisible = true;
    }

    /// <summary>
    ///     Captures the stretcher's current position ratio, wraps it in a <see cref="SavedPoint"/>
    ///     named with the next free integer, and appends an item model to <see cref="Points"/>.
    /// </summary>
    private void AddPoint()
    {
        float xRatio, yRatio;
        try
        {
            (xRatio, yRatio) = _appContext.Stretcher.GetCurrentPositionRatio();
        }
        catch (Exception e)
        {
            Log.Warning(e, "Failed to capture the current position for a new saved point.");
            Toast.Error("Could not save point: the current device position is unavailable.");
            return;
        }

        var number = NameCounter.NextFreeNumber(DefaultNamePattern, Points.Select(p => p.Name));
        var point = new SavedPoint
        {
            Name = $"Point {number}",
            XRatio = xRatio,
            YRatio = yRatio
        };
        Points.Add(new SavedPointItemModel(_appContext, _controls, this, point));
        Toast.Success($"Point '{point.Name}' saved.");
    }

    /// <summary>
    ///     Removes the pending item from <see cref="Points"/> and closes the overlay.
    /// </summary>
    private void ConfirmDelete()
    {
        if (_pendingDelete is not null)
        {
            var name = _pendingDelete.PointName;
            if (ReferenceEquals(_selected, _pendingDelete))
                _selected = null;
            Points.Remove(_pendingDelete);
            CloseOverlay();
            Toast.Success($"Point '{name}' deleted.");
            return;
        }

        CloseOverlay();
    }

    /// <summary>
    ///     Closes the overlay without mutating <see cref="Points"/>.
    /// </summary>
    private void CancelDelete()
    {
        CloseOverlay();
    }

    /// <summary>
    ///     Drives the stretcher to the pending item's captured position and closes the overlay.
    /// </summary>
    private void ConfirmMove()
    {
        _pendingMove?.ExecuteMove();
        CloseMoveOverlay();
    }

    /// <summary>
    ///     Closes the move overlay without driving the stretcher.
    /// </summary>
    private void CancelMove()
    {
        CloseMoveOverlay();
    }

    /// <summary>
    ///     Clears the pending target and hides the overlay.
    /// </summary>
    private void CloseOverlay()
    {
        _pendingDelete = null;
        PendingDeleteName = string.Empty;
        IsDeleteConfirmVisible = false;
    }

    /// <summary>
    ///     Clears the pending move target and hides the move overlay.
    /// </summary>
    private void CloseMoveOverlay()
    {
        _pendingMove = null;
        PendingMoveName = string.Empty;
        IsMoveConfirmVisible = false;
    }

    [GeneratedRegex(@"^Point (\d+)$", RegexOptions.Compiled)]
    private static partial Regex PointRegex();
}

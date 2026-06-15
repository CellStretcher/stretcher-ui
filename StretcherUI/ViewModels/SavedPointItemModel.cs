using CommunityToolkit.Mvvm.Input;
using StretcherUI.Models;
using StretcherUI.Util;

namespace StretcherUI.ViewModels;

/// <summary>
///     View model wrapping a single <see cref="SavedPoint"/> for display in the saved points list.
///     Exposes bindable name/description accessors and the per-row commands (edit, move, delete)
///     that the saved points row template wires into its buttons.
/// </summary>
public class SavedPointItemModel : ViewModelBase
{
    /// <summary>
    ///     Application-wide shared context used to reach the stretcher for <see cref="MoveCommand"/>.
    /// </summary>
    private readonly SharedContext _appContext;

    /// <summary>
    ///     Controls view model whose selected speed is reused by <see cref="MoveCommand"/>.
    /// </summary>
    private readonly ControlsViewModel _controls;

    /// <summary>
    ///     Underlying point model this item wraps.
    /// </summary>
    private readonly SavedPoint _point;

    /// <summary>
    ///     Backing field for <see cref="IsSelected"/>.
    /// </summary>
    private bool _isSelected;

    /// <summary>
    ///     Backing field for <see cref="IsHovered"/>.
    /// </summary>
    private bool _isHovered;

    /// <summary>
    ///     Initializes a new item wrapping <paramref name="point"/> and wires up its per-row commands.
    /// </summary>
    /// <param name="appContext">Shared context used by the move command to drive the stretcher.</param>
    /// <param name="controls">Controls view model to get the selected movement speed.</param>
    /// <param name="parent">Owning view model; hosts the shared rename and delete overlays.</param>
    /// <param name="point">The point model this item wraps.</param>
    public SavedPointItemModel(SharedContext appContext, ControlsViewModel controls, SavedPointsViewModel parent, SavedPoint point)
    {
        _appContext = appContext;
        _controls = controls;
        var parent1 = parent;
        _point = point;

        StartEditCommand = new RelayCommand(() =>
            parent1.RenameOverlay.Show("Edit Saved Point", Name, Description, ApplyEdit));
        MoveCommand = new RelayCommand(() => parent1.RequestMove(this));
        DeleteCommand = new RelayCommand(() => parent1.RequestDelete(this));
        SelectCommand = new RelayCommand(() => parent1.ToggleSelection(this));
    }

    /// <summary>
    ///     True when this item is a currently highlighted saved point.
    /// </summary>
    public bool IsSelected
    {
        get => _isSelected;
        internal set
        {
            if (SetProperty(ref _isSelected, value))
                OnPropertyChanged(nameof(IsHighlighted));
        }
    }

    /// <summary>
    ///     True while the pointer is over either the list row or the membrane marker for this item.
    ///     Used for bidirectional hover sync: hovering one representation highlights the other.
    /// </summary>
    public bool IsHovered
    {
        get => _isHovered;
        internal set
        {
            if (SetProperty(ref _isHovered, value))
                OnPropertyChanged(nameof(IsHighlighted));
        }
    }

    /// <summary>
    ///     True when the item is either selected or hovered.
    /// </summary>
    public bool IsHighlighted => _isSelected || _isHovered;

    /// <summary>
    ///     Toggles this item as the current selection via the parent view model, ensuring only
    ///     one item is selected at a time. Invoked by both the list row and the membrane marker.
    /// </summary>
    public RelayCommand SelectCommand { get; }

    /// <summary>
    ///     Bindable point name. Reads pass through to <see cref="SavedPoint.Name"/>;
    ///     the setter short-circuits when unchanged and raises <c>PropertyChanged</c> otherwise.
    /// </summary>
    public string Name
    {
        get => _point.Name;
        set
        {
            if (_point.Name == value) return;
            _point.Name = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    ///     Bindable point description. Reads pass through to <see cref="SavedPoint.Description"/>;
    ///     the setter short-circuits when unchanged and raises <c>PropertyChanged</c> otherwise.
    /// </summary>
    public string Description
    {
        get => _point.Description;
        set
        {
            if (_point.Description == value) return;
            _point.Description = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DescriptionOrPlaceholder));
        }
    }

    /// <summary>
    ///     Description surfaced in the row's hover tooltip. Falls back to "No description" when
    ///     <see cref="Description"/> is null or whitespace so the tooltip always carries useful text.
    /// </summary>
    public string DescriptionOrPlaceholder =>
        string.IsNullOrWhiteSpace(_point.Description) ? "No description" : _point.Description;

    /// <summary>
    ///     Opens the shared rename-and-describe overlay targeting this item.
    /// </summary>
    public RelayCommand StartEditCommand { get; }

    /// <summary>
    ///     Requests a move to this item through the parent, which opens the confirmation overlay.
    ///     The actual stretcher command runs only after the user confirms; see <see cref="ExecuteMove"/>.
    /// </summary>
    public RelayCommand MoveCommand { get; }

    /// <summary>
    ///     Requests deletion of this item through the parent, which opens the confirmation overlay.
    /// </summary>
    public RelayCommand DeleteCommand { get; }

    /// <summary>
    ///     Gets the name for display inside the confirmation overlay without exposing the wrapped point.
    /// </summary>
    internal string PointName => _point.Name;

    /// <summary>
    ///     Captured horizontal position ratio, exposed for marker placement on the visualizer.
    /// </summary>
    internal float XRatio => _point.XRatio;

    /// <summary>
    ///     Captured vertical position ratio, exposed for marker placement on the visualizer.
    /// </summary>
    internal float YRatio => _point.YRatio;

    /// <summary>
    ///     Applies the edited values from the rename overlay to the underlying point.
    ///     Passed to the overlay as the apply callback.
    /// </summary>
    private void ApplyEdit(string name, string description)
    {
        var changed = _point.Name != name || _point.Description != description;
        Name = name;
        Description = description;

        if (changed)
            Toast.Success($"Point '{name}' updated.");
    }

    /// <summary>
    ///     Executes the move: sends the captured ratios to the stretcher using the speed
    ///     currently selected in the controls section. Called by the parent view model once
    ///     the user has confirmed the move in the overlay.
    /// </summary>
    internal void ExecuteMove()
    {
        var result = _appContext.Stretcher.GoTo(_point.XRatio, _point.YRatio, _controls.EffectiveTime);

        if (MovementFeedback.TryGetRejection(result, out var reason))
            Toast.Warning($"Cannot move to '{_point.Name}': it {reason}.");
        else
            Toast.Info($"Moving to '{_point.Name}'.");
    }
}

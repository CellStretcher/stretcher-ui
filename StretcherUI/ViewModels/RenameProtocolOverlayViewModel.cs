using System;
using CommunityToolkit.Mvvm.Input;

namespace StretcherUI.ViewModels;

/// <summary>
///     Backs the modal overlay used to rename a protocol and edit its description.
/// </summary>
public class RenameProtocolOverlayViewModel : ViewModelBase
{
    /// <summary>
    ///     Backing field for <see cref="DraftDescription" />.
    /// </summary>
    private string _draftDescription = string.Empty;

    /// <summary>
    ///     Backing field for <see cref="DraftName" />.
    /// </summary>
    private string _draftName = string.Empty;

    /// <summary>
    ///     Backing field for <see cref="ErrorMessage" />.
    /// </summary>
    private string? _errorMessage;

    /// <summary>
    ///     Backing field for <see cref="IsVisible" />.
    /// </summary>
    private bool _isVisible;

    /// <summary>
    ///     Item currently being renamed. Null while the overlay is closed.
    /// </summary>
    private ProtocolItemModel? _target;

    /// <summary>
    ///     Initializes the overlay's commands. The overlay stays hidden until <see cref="Show" /> is called.
    /// </summary>
    public RenameProtocolOverlayViewModel()
    {
        ApplyCommand = new RelayCommand(Apply, CanApply);
        CancelCommand = new RelayCommand(Cancel);
    }

    /// <summary>
    ///     Whether the overlay is currently shown on top of the editor.
    /// </summary>
    public bool IsVisible
    {
        get => _isVisible;
        private set => SetProperty(ref _isVisible, value);
    }

    /// <summary>
    ///     Draft name edited in the overlay's title field. Bound two-way.
    /// </summary>
    public string DraftName
    {
        get => _draftName;
        set
        {
            if (!SetProperty(ref _draftName, value)) return;
            ErrorMessage = null;
            ApplyCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>
    ///     Draft description edited in the overlay's description field. Bound two-way.
    /// </summary>
    public string DraftDescription
    {
        get => _draftDescription;
        set => SetProperty(ref _draftDescription, value);
    }

    /// <summary>
    ///     User-facing error message surfaced when applying fails (e.g. duplicate name).
    /// </summary>
    public string? ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    /// <summary>
    ///     Applies the drafted name/description to the target item and closes the overlay.
    ///     Disabled while <see cref="DraftName" /> is empty or whitespace.
    /// </summary>
    public RelayCommand ApplyCommand { get; }

    /// <summary>
    ///     Closes the overlay without saving changes.
    /// </summary>
    public RelayCommand CancelCommand { get; }

    /// <summary>
    ///     Opens the overlay with the given item's current name and description as the initial draft values.
    /// </summary>
    /// <param name="target">The item to rename when <see cref="ApplyCommand" /> executes.</param>
    public void Show(ProtocolItemModel target)
    {
        _target = target;
        DraftName = target.Name;
        DraftDescription = target.Description;
        ErrorMessage = null;
        IsVisible = true;
    }

    /// <summary>
    ///     Guard for <see cref="ApplyCommand" />. Returns true when the draft name is non-empty.
    /// </summary>
    private bool CanApply()
    {
        return !string.IsNullOrWhiteSpace(DraftName);
    }

    /// <summary>
    ///     Forwards the drafted name and description to the target item. Surfaces manager errors
    ///     (e.g. duplicate name) in <see cref="ErrorMessage" /> and keeps the overlay open so the
    ///     user can correct the input.
    /// </summary>
    private void Apply()
    {
        if (_target is null) return;

        try
        {
            _target.ApplyRename(DraftName.Trim(), DraftDescription);
        }
        catch (ArgumentException ex)
        {
            ErrorMessage = ex.Message;
            return;
        }

        Close();
    }

    /// <summary>
    ///     Closes the overlay without saving changes.
    /// </summary>
    private void Cancel()
    {
        Close();
    }

    /// <summary>
    ///     Hides the overlay, drops the target reference, and clears any lingering error message.
    /// </summary>
    private void Close()
    {
        IsVisible = false;
        _target = null;
        ErrorMessage = null;
    }
}
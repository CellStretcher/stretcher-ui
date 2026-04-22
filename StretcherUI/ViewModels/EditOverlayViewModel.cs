using System;
using CommunityToolkit.Mvvm.Input;

namespace StretcherUI.ViewModels;

/// <summary>
///     Reusable modal view model that drives a "name + description" edit dialog.
///     Consumers configure the dialog per invocation by passing a title, the initial draft values,
///     and an <see cref="Action{T1,T2}"/> callback that applies the result. Surfaces
///     <see cref="ArgumentException"/> thrown by the callback as an inline error and keeps the
///     overlay open so the user can correct their input.
/// </summary>
public class EditOverlayViewModel : ViewModelBase
{
    /// <summary>
    ///     Backing field for <see cref="Title"/>.
    /// </summary>
    private string _title = string.Empty;

    /// <summary>
    ///     Backing field for <see cref="DraftDescription"/>.
    /// </summary>
    private string _draftDescription = string.Empty;

    /// <summary>
    ///     Backing field for <see cref="DraftName"/>.
    /// </summary>
    private string _draftName = string.Empty;

    /// <summary>
    ///     Backing field for <see cref="ErrorMessage"/>.
    /// </summary>
    private string? _errorMessage;

    /// <summary>
    ///     Backing field for <see cref="IsVisible"/>.
    /// </summary>
    private bool _isVisible;

    /// <summary>
    ///     Callback supplied by the caller at <see cref="Show"/> time. Receives the trimmed name and
    ///     the raw description and is expected to throw <see cref="ArgumentException"/> for validation
    ///     errors that should be surfaced to the user.
    /// </summary>
    private Action<string, string>? _onApply;

    /// <summary>
    ///     Initializes the overlay's commands. The overlay stays hidden until <see cref="Show"/> is called.
    /// </summary>
    public EditOverlayViewModel()
    {
        ApplyCommand = new RelayCommand(Apply, CanApply);
        CancelCommand = new RelayCommand(Cancel);
    }

    /// <summary>
    ///     Whether the overlay is currently shown on top of its parent view.
    /// </summary>
    public bool IsVisible
    {
        get => _isVisible;
        private set => SetProperty(ref _isVisible, value);
    }

    /// <summary>
    ///     Header text for the dialog, supplied by the caller (e.g. "Rename Protocol", "Edit Saved Point").
    /// </summary>
    public string Title
    {
        get => _title;
        private set => SetProperty(ref _title, value);
    }

    /// <summary>
    ///     Draft name edited in the overlay's title field. Bound two-way.
    ///     Clears any lingering <see cref="ErrorMessage"/> and re-evaluates <see cref="ApplyCommand"/>
    ///     on change.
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
    ///     User-facing error message surfaced when the apply callback throws <see cref="ArgumentException"/>.
    /// </summary>
    public string? ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    /// <summary>
    ///     Invokes the caller-supplied apply callback with the trimmed name and the current description.
    ///     Disabled while <see cref="DraftName"/> is empty or whitespace.
    /// </summary>
    public RelayCommand ApplyCommand { get; }

    /// <summary>
    ///     Closes the overlay without invoking the apply callback.
    /// </summary>
    public RelayCommand CancelCommand { get; }

    /// <summary>
    ///     Opens the overlay with the given header, initial draft values, and apply callback.
    ///     Replaces any previously captured callback. The overlay remains open on validation errors
    ///     so the user can correct their input.
    /// </summary>
    /// <param name="title">Header text shown at the top of the dialog.</param>
    /// <param name="initialName">Initial value for the name input.</param>
    /// <param name="initialDescription">Initial value for the description input.</param>
    /// <param name="onApply">
    ///     Callback invoked with the trimmed name and the raw description when the user confirms.
    ///     Throw <see cref="ArgumentException"/> to surface validation errors inline.
    /// </param>
    public void Show(string title, string initialName, string initialDescription, Action<string, string> onApply)
    {
        Title = title;
        DraftName = initialName;
        DraftDescription = initialDescription;
        _onApply = onApply;
        ErrorMessage = null;
        IsVisible = true;
    }

    /// <summary>
    ///     Guard for <see cref="ApplyCommand"/>. Returns true when the draft name is non-empty.
    /// </summary>
    private bool CanApply()
    {
        return !string.IsNullOrWhiteSpace(DraftName);
    }

    /// <summary>
    ///     Invokes the captured apply callback. On <see cref="ArgumentException"/> surfaces the message
    ///     in <see cref="ErrorMessage"/> and leaves the overlay open so the user can retry.
    /// </summary>
    private void Apply()
    {
        if (_onApply is null) return;

        try
        {
            _onApply(DraftName.Trim(), DraftDescription);
        }
        catch (ArgumentException ex)
        {
            ErrorMessage = ex.Message;
            return;
        }

        Close();
    }

    /// <summary>
    ///     Closes the overlay without invoking the apply callback.
    /// </summary>
    private void Cancel()
    {
        Close();
    }

    /// <summary>
    ///     Hides the overlay, drops the captured callback, and clears any lingering error message.
    /// </summary>
    private void Close()
    {
        IsVisible = false;
        _onApply = null;
        ErrorMessage = null;
    }
}

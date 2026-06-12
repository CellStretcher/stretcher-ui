using System;
using CommunityToolkit.Mvvm.Input;
using StretcherUI.Models.Protocol;

namespace StretcherUI.ViewModels;

/// <summary>
///     View model wrapping a single <see cref="Protocol" /> as a row in the home tab's
///     protocol selection dialog. Exposes the display name, a tooltip-friendly description,
///     the active-row highlight flag, and the command that selects the protocol.
/// </summary>
public class ProtocolSelectItemViewModel : ViewModelBase
{
    /// <summary>
    ///     Underlying domain protocol this row represents.
    /// </summary>
    private readonly Protocol _protocol;

    /// <summary>
    ///     Initializes a new row for <paramref name="protocol" />.
    /// </summary>
    /// <param name="protocol">The domain protocol this row wraps.</param>
    /// <param name="isActive">Whether this protocol is the currently active one when the dialog opens.</param>
    /// <param name="onSelect">Callback invoked with the wrapped protocol when the row is clicked.</param>
    public ProtocolSelectItemViewModel(Protocol protocol, bool isActive, Action<Protocol> onSelect)
    {
        _protocol = protocol;
        IsActive = isActive;
        SelectCommand = new RelayCommand(() => onSelect(_protocol));
    }

    /// <summary>
    ///     Protocol name shown on the row.
    /// </summary>
    public string Name => _protocol.Name;

    /// <summary>
    ///     Description surfaced in the row's hover tooltip. Falls back to "No description"
    ///     when the protocol has no description so the tooltip always carries useful text.
    /// </summary>
    public string DescriptionOrPlaceholder =>
        string.IsNullOrWhiteSpace(_protocol.Description) ? "No description" : _protocol.Description;

    /// <summary>
    ///     True when this row's protocol was the active protocol at the time the dialog opened.
    ///     Drives the active-row highlight in the selection list.
    /// </summary>
    public bool IsActive { get; }

    /// <summary>
    ///     Selects this row's protocol as the active protocol and closes the dialog.
    /// </summary>
    public RelayCommand SelectCommand { get; }
}

using System;
using CommunityToolkit.Mvvm.Input;

namespace StretcherUI.ViewModels;

/// <summary>
///     Represents one navigation tab item and its visual state flags.
/// </summary>
/// <param name="title">Display text shown for the tab.</param>
/// <param name="onSelect">Action executed when the tab is selected.</param>
public sealed class NavTabItemViewModel(string title, Action onSelect) : ViewModelBase
{
    /// <summary>
    ///     Backing field indicating whether this tab is active.
    /// </summary>
    private bool _isActive;

    /// <summary>
    ///     Backing field indicating whether this tab appears directly after the active tab.
    /// </summary>
    private bool _isAfterActive;

    /// <summary>
    ///     Backing field indicating whether this tab appears directly before the active tab.
    /// </summary>
    private bool _isBeforeActive;

    /// <summary>
    ///     The display title of the tab.
    /// </summary>
    public string Title { get; } = title;

    /// <summary>
    ///     The command that selects this tab.
    /// </summary>
    public IRelayCommand SelectCommand { get; } = new RelayCommand(onSelect);

    /// <summary>
    ///     Indicates whether this tab is currently selected.
    /// </summary>
    public bool IsActive
    {
        get => _isActive;
        private set => SetProperty(ref _isActive, value);
    }

    /// <summary>
    ///     Indicates whether this tab is directly before the active tab.
    /// </summary>
    public bool IsBeforeActive
    {
        get => _isBeforeActive;
        private set => SetProperty(ref _isBeforeActive, value);
    }

    /// <summary>
    ///     Indicates whether this tab is directly after the active tab.
    /// </summary>
    public bool IsAfterActive
    {
        get => _isAfterActive;
        private set => SetProperty(ref _isAfterActive, value);
    }

    /// <summary>
    ///     Updates all visual state flags for this tab in one operation.
    /// </summary>
    /// <param name="isActive">Whether the tab is active.</param>
    /// <param name="isBeforeActive">Whether the tab is immediately before the active tab.</param>
    /// <param name="isAfterActive">Whether the tab is immediately after the active tab.</param>
    public void SetVisualState(bool isActive, bool isBeforeActive, bool isAfterActive)
    {
        IsActive = isActive;
        IsBeforeActive = isBeforeActive;
        IsAfterActive = isAfterActive;
    }
}
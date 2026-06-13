using System.Collections.ObjectModel;
using Avalonia.Input;
using CommunityToolkit.Mvvm.Input;
using StretcherUI.Models;

namespace StretcherUI.ViewModels;

/// <summary>
///     Coordinates tab navigation and the currently displayed content view model.
/// </summary>
public class MainWindowViewModel : ViewModelBase
{
    private readonly SharedContext _appContext;
    
    /// <summary>
    ///     Maps each tab index to its corresponding content view model.
    /// </summary>
    private readonly ViewModelBase[] _tabContents;

    /// <summary>
    ///     Backing collection used to manage mutable tab state.
    /// </summary>
    private readonly ObservableCollection<NavTabItemViewModel> _tabs;

    /// <summary>
    ///     Stores the index of the currently selected tab.
    /// </summary>
    private int _activeTabIndex;

    /// <summary>
    ///     Backing field indicating whether the last tab is currently active.
    /// </summary>
    private bool _isLastTabActive;

    /// <summary>
    ///     Backing field for <see cref="ShowSettingsActions"/>.
    /// </summary>
    private bool _showSettingsActions;

    /// <summary>
    ///     Initializes tab metadata and selects the initial tab.
    /// </summary>
    public MainWindowViewModel(SharedContext appContext)
    {
        _appContext = appContext;
        var settingsViewModel = new SettingsViewModel(appContext);

        _tabContents =
        [
            new HomeViewModel(appContext, () => SelectTab(1)),
            new EditorViewModel(appContext),
            settingsViewModel
        ];

        _tabs =
        [
            new NavTabItemViewModel("Home", () => SelectTab(0)),
            new NavTabItemViewModel("Editor", () => SelectTab(1)),
            new NavTabItemViewModel("Settings", () => SelectTab(2))
        ];

        Tabs = new ReadOnlyObservableCollection<NavTabItemViewModel>(_tabs);
        SaveSettingsCommand = new RelayCommand(
            () => settingsViewModel.SaveCommand.Execute(null),
            () => settingsViewModel.SaveCommand.CanExecute(null));
        RestoreSettingsCommand = new RelayCommand(
            () => settingsViewModel.RestoreCommand.Execute(null));

        settingsViewModel.SaveCommand.CanExecuteChanged += (_, _) =>
            ((RelayCommand)SaveSettingsCommand).NotifyCanExecuteChanged();

        FooterViewModel = new FooterViewModel(appContext);

        _activeTabIndex = 0;
        UpdateTabVisualStates();
        _appContext.InputHandler.IsHomeTabSelected = () => IsHomeTabActive;
    }

    /// <summary>
    ///     The footer view model providing connection status.
    /// </summary>
    public FooterViewModel FooterViewModel { get; }

    /// <summary>
    ///     The read-only list of navigation tabs displayed in the UI.
    /// </summary>
    public ReadOnlyObservableCollection<NavTabItemViewModel> Tabs { get; }

    /// <summary>
    ///     The home tab view model, always instantiated for preloading.
    /// </summary>
    public ViewModelBase HomeTabViewModel => _tabContents[0];

    /// <summary>
    ///     The editor tab view model, always instantiated for preloading.
    /// </summary>
    public ViewModelBase EditorTabViewModel => _tabContents[1];

    /// <summary>
    ///     The settings tab view model, always instantiated for preloading.
    /// </summary>
    public ViewModelBase SettingsTabViewModel => _tabContents[2];

    /// <summary>
    ///     The index of the currently active tab, used for visibility bindings.
    /// </summary>
    public int ActiveTabIndex => _activeTabIndex;

    /// <summary>
    ///     Whether the Home tab (index 0) is the active tab.
    /// </summary>
    public bool IsHomeTabActive => _activeTabIndex == 0;

    /// <summary>
    ///     Whether the Editor tab (index 1) is the active tab.
    /// </summary>
    public bool IsEditorTabActive => _activeTabIndex == 1;

    /// <summary>
    ///     Whether the Settings tab (index 2) is the active tab.
    /// </summary>
    public bool IsSettingsTabActive => _activeTabIndex == 2;

    /// <summary>
    ///     Opacity for the Home tab — 1.0 when active, 0.0 otherwise.
    /// </summary>
    public double HomeTabOpacity => _activeTabIndex == 0 ? 1.0 : 0.0;

    /// <summary>
    ///     Opacity for the Editor tab — 1.0 when active, 0.0 otherwise.
    /// </summary>
    public double EditorTabOpacity => _activeTabIndex == 1 ? 1.0 : 0.0;

    /// <summary>
    ///     Opacity for the Settings tab — 1.0 when active, 0.0 otherwise.
    /// </summary>
    public double SettingsTabOpacity => _activeTabIndex == 2 ? 1.0 : 0.0;

    /// <summary>
    ///     Indicates whether the active tab is the last tab in the list.
    /// </summary>
    public bool IsLastTabActive
    {
        get => _isLastTabActive;
        private set => SetProperty(ref _isLastTabActive, value);
    }

    /// <summary>
    ///     Controls visibility of the Save/Restore buttons in the navbar.
    /// </summary>
    public bool ShowSettingsActions
    {
        get => _showSettingsActions;
        private set => SetProperty(ref _showSettingsActions, value);
    }

    /// <summary>
    ///     Saves settings; disabled when any field is invalid.
    /// </summary>
    public IRelayCommand SaveSettingsCommand { get; }

    /// <summary>
    ///     Restores all settings fields to the last saved values.
    /// </summary>
    public IRelayCommand RestoreSettingsCommand { get; }

    /// <summary>
    ///     Routes a key state change to the Home tab's shortcut dispatch.
    /// </summary>
    /// <param name="key">The key whose state changed.</param>
    /// <param name="isPressed">True on key-down, false on key-up.</param>
    /// <returns>True if the key was handled by a shortcut; otherwise false.</returns>
    public bool TryHandleKey(Key key, bool isPressed)
    {
        return _appContext.InputHandler.TryHandleKey(key, isPressed);
    }

    /// <summary>
    ///     Clears all input held-state. Called when the window loses activation, where key/button
    ///     releases may never arrive.
    /// </summary>
    public void ReleaseAllInputs() => _appContext.InputHandler.ReleaseAll();

    /// <summary>
    ///     Selects a tab by index and updates the current content if the index is valid.
    /// </summary>
    /// <param name="index">Zero-based tab index to activate.</param>
    private void SelectTab(int index)
    {
        if (index < 0 || index >= _tabs.Count)
            return;

        if (_activeTabIndex == index)
            return;

        _activeTabIndex = index;
        UpdateTabVisualStates();
    }

    /// <summary>
    ///     Updates each tab visual state flags to reflect the current selection.
    /// </summary>
    private void UpdateTabVisualStates()
    {
        for (var i = 0; i < _tabs.Count; i++)
        {
            _tabs[i].SetVisualState(
                i == _activeTabIndex,
                i == _activeTabIndex - 1,
                i == _activeTabIndex + 1);
        }

        IsLastTabActive = _tabs.Count > 0 && _activeTabIndex == _tabs.Count - 1;
        ShowSettingsActions = _activeTabIndex == 2;
        OnPropertyChanged(nameof(ActiveTabIndex));
        OnPropertyChanged(nameof(IsHomeTabActive));
        OnPropertyChanged(nameof(IsEditorTabActive));
        OnPropertyChanged(nameof(IsSettingsTabActive));
        OnPropertyChanged(nameof(HomeTabOpacity));
        OnPropertyChanged(nameof(EditorTabOpacity));
        OnPropertyChanged(nameof(SettingsTabOpacity));
    }
}

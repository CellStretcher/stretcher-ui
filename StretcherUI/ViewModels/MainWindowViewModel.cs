using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using StretcherUI.Models;

namespace StretcherUI.ViewModels;

/// <summary>
///     Coordinates tab navigation and the currently displayed content view model.
/// </summary>
public class MainWindowViewModel : ViewModelBase
{
    /// <summary>
    ///     Maps each tab index to its corresponding content view model.
    /// </summary>
    private readonly ViewModelBase[] _tabContents;

    /// <summary>
    ///     Backing collection used to manage mutable tab state.
    /// </summary>
    private readonly ObservableCollection<NavTabItemViewModel> _tabs;

    /// <summary>
    ///     Reference to the settings view model for delegating navbar actions.
    /// </summary>
    private readonly SettingsViewModel _settingsViewModel;

    /// <summary>
    ///     Stores the index of the currently selected tab.
    /// </summary>
    private int _activeTabIndex;

    /// <summary>
    ///     Backing field for the current content view model.
    /// </summary>
    private ViewModelBase _currentViewModel;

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
        _settingsViewModel = new SettingsViewModel(appContext);

        _tabContents =
        [
            new HomeViewModel(appContext),
            new EditorViewModel(appContext),
            _settingsViewModel
        ];

        _tabs =
        [
            new NavTabItemViewModel("Home", () => SelectTab(0)),
            new NavTabItemViewModel("Editor", () => SelectTab(1)),
            new NavTabItemViewModel("Settings", () => SelectTab(2))
        ];

        Tabs = new ReadOnlyObservableCollection<NavTabItemViewModel>(_tabs);
        SaveSettingsCommand = new RelayCommand(
            () => _settingsViewModel.SaveCommand.Execute(null),
            () => _settingsViewModel.SaveCommand.CanExecute(null));
        RestoreSettingsCommand = new RelayCommand(
            () => _settingsViewModel.RestoreCommand.Execute(null));

        _settingsViewModel.SaveCommand.CanExecuteChanged += (_, _) =>
            ((RelayCommand)SaveSettingsCommand).NotifyCanExecuteChanged();

        _activeTabIndex = 0;
        _currentViewModel = _tabContents[_activeTabIndex];
        UpdateTabVisualStates();
    }

    /// <summary>
    ///     The read-only list of navigation tabs displayed in the UI.
    /// </summary>
    public ReadOnlyObservableCollection<NavTabItemViewModel> Tabs { get; }

    /// <summary>
    ///     The currently active content view model.
    /// </summary>
    public ViewModelBase CurrentViewModel
    {
        get => _currentViewModel;
        private set => SetProperty(ref _currentViewModel, value);
    }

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
        CurrentViewModel = _tabContents[_activeTabIndex];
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
    }
}

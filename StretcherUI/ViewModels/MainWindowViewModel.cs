using System.Collections.ObjectModel;

namespace StretcherUI.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly ObservableCollection<NavTabItemViewModel> _tabs;
    private readonly ViewModelBase[] _tabContents;
    private int _activeTabIndex;
    private bool _isLastTabActive;
    private ViewModelBase _currentViewModel;

    public MainWindowViewModel()
    {
        _tabContents =
        [
            new HomeViewModel(),
            new EditorViewModel(),
            new SettingsViewModel(),
        ];

        _tabs =
        [
            new NavTabItemViewModel("Home", () => SelectTab(0)),
            new NavTabItemViewModel("Editor", () => SelectTab(1)),
            new NavTabItemViewModel("Settings", () => SelectTab(2)),
        ];

        Tabs = new ReadOnlyObservableCollection<NavTabItemViewModel>(_tabs);

        _activeTabIndex = 0;
        _currentViewModel = _tabContents[_activeTabIndex];
        UpdateTabVisualStates();
    }

    public ReadOnlyObservableCollection<NavTabItemViewModel> Tabs { get; }

    public ViewModelBase CurrentViewModel
    {
        get => _currentViewModel;
        private set => SetProperty(ref _currentViewModel, value);
    }

    public bool IsLastTabActive
    {
        get => _isLastTabActive;
        private set => SetProperty(ref _isLastTabActive, value);
    }

    private void SelectTab(int index)
    {
        if (index < 0 || index >= _tabs.Count)
        {
            return;
        }

        if (_activeTabIndex == index)
        {
            return;
        }

        _activeTabIndex = index;
        CurrentViewModel = _tabContents[_activeTabIndex];
        UpdateTabVisualStates();
    }

    private void UpdateTabVisualStates()
    {
        for (var i = 0; i < _tabs.Count; i++)
        {
            _tabs[i].SetVisualState(
                isActive: i == _activeTabIndex,
                isBeforeActive: i == _activeTabIndex - 1,
                isAfterActive: i == _activeTabIndex + 1);
        }

        IsLastTabActive = _tabs.Count > 0 && _activeTabIndex == _tabs.Count - 1;
    }
}
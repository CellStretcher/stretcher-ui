using System;
using CommunityToolkit.Mvvm.Input;

namespace StretcherUI.ViewModels;

public sealed class NavTabItemViewModel(string title, Action onSelect) : ViewModelBase
{
    private bool _isActive;
    private bool _isBeforeActive;
    private bool _isAfterActive;

    public string Title { get; } = title;

    public IRelayCommand SelectCommand { get; } = new RelayCommand(onSelect);

    public bool IsActive
    {
        get => _isActive;
        private set => SetProperty(ref _isActive, value);
    }

    public bool IsBeforeActive
    {
        get => _isBeforeActive;
        private set => SetProperty(ref _isBeforeActive, value);
    }

    public bool IsAfterActive
    {
        get => _isAfterActive;
        private set => SetProperty(ref _isAfterActive, value);
    }

    public void SetVisualState(bool isActive, bool isBeforeActive, bool isAfterActive)
    {
        IsActive = isActive;
        IsBeforeActive = isBeforeActive;
        IsAfterActive = isAfterActive;
    }
}


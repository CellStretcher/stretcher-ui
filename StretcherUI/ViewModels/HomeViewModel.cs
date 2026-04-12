using System;
using Avalonia.Threading;
using StretcherUI.Models;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides state and behavior for the home tab content.
/// </summary>
public sealed class HomeViewModel : ViewModelBase
{
    private readonly SharedContext _appContext;
    private readonly DispatcherTimer _pollTimer;

    private bool _isOverlayVisible;
    private string _overlayTitle = string.Empty;
    private string _overlayDescription = string.Empty;

    public HomeViewModel(SharedContext appContext)
    {
        _appContext = appContext;
        AppContext = appContext;

        _appContext.Stretcher.DataUpdateHandler += UpdateStatus;

        _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _pollTimer.Tick += (_, _) => UpdateStatus();
        _pollTimer.Start();
    }

    public SharedContext AppContext { get; }

    /// <summary>
    ///     Whether the blocking overlay should be visible.
    /// </summary>
    public bool IsOverlayVisible
    {
        get => _isOverlayVisible;
        private set => SetProperty(ref _isOverlayVisible, value);
    }

    /// <summary>
    ///     The overlay heading text.
    /// </summary>
    public string OverlayTitle
    {
        get => _overlayTitle;
        private set => SetProperty(ref _overlayTitle, value);
    }

    /// <summary>
    ///     The overlay description text.
    /// </summary>
    public string OverlayDescription
    {
        get => _overlayDescription;
        private set => SetProperty(ref _overlayDescription, value);
    }

    private void UpdateStatus()
    {
        Dispatcher.UIThread.Post(() =>
        {
            var isConnected = _appContext.SerialManager.IsConnected;
            var isInitialized = _appContext.Stretcher.IsInitialized;

            if (!isConnected)
            {
                IsOverlayVisible = true;
                OverlayTitle = "Device not connected";
                OverlayDescription =
                    "The stretcher is currently not connected nor initialized.\nTo use this page the setup must be started.";
            }
            else if (!isInitialized)
            {
                IsOverlayVisible = true;
                OverlayTitle = "Device not initialized";
                OverlayDescription =
                    "The stretcher is currently not initialized.To use this \npage the setup must be started.";
            }
            else
            {
                IsOverlayVisible = false;
            }
        });
    }
}

using System;
using System.ComponentModel;
using Avalonia.Threading;
using StretcherUI.Models;

namespace StretcherUI.ViewModels;

/// <summary>
///     Orchestrates the home tab by composing <see cref="SetupViewModel"/> and
///     <see cref="ControlsViewModel"/>, owning the polling timer, and bridging
///     overlay visibility across both children.
/// </summary>
public sealed class HomeViewModel : ViewModelBase
{
    /// <summary>
    ///     Timer that polls device state every 250 ms to drive automatic step transitions.
    /// </summary>
    private readonly DispatcherTimer _pollTimer;

    /// <summary>
    ///     Initializes child view models, wires up the data-update event, and starts the polling timer.
    /// </summary>
    /// <param name="appContext">Shared context providing access to the stretcher and serial manager.</param>
    public HomeViewModel(SharedContext appContext)
    {
        AppContext = appContext;
        Setup = new SetupViewModel(appContext);
        Controls = new ControlsViewModel(appContext);
        SavedPoints = new SavedPointsViewModel(appContext, Controls);
        Visualizer = new VisualizerViewModel(appContext, SavedPoints);

        Setup.PropertyChanged += OnChildPropertyChanged;
        Controls.PropertyChanged += OnChildPropertyChanged;
        SavedPoints.PropertyChanged += OnChildPropertyChanged;

        appContext.Stretcher.DataUpdateHandler += Setup.UpdateStatus;
        appContext.Stretcher.DataUpdateHandler += Visualizer.UpdateStatus;

        _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _pollTimer.Tick += (_, _) =>
        {
            Setup.UpdateStatus();
            Visualizer.UpdateStatus();
        };
        _pollTimer.Start();
    }

    /// <summary>
    ///     Exposes the shared application context for data binding.
    /// </summary>
    public SharedContext AppContext { get; }

    /// <summary>
    ///     Child view model for the setup wizard overlay.
    /// </summary>
    public SetupViewModel Setup { get; }

    /// <summary>
    ///     Child view model for the controls section.
    /// </summary>
    public ControlsViewModel Controls { get; }

    /// <summary>
    ///     Child view model for the top-left stretcher visualization.
    /// </summary>
    public VisualizerViewModel Visualizer { get; }

    /// <summary>
    ///     Child view model for the bottom-right saved points list.
    /// </summary>
    public SavedPointsViewModel SavedPoints { get; }

    /// <summary>
    ///     True when any overlay is visible. Used to apply the blur effect to main content.
    /// </summary>
    public bool IsAnyOverlayVisible =>
        Setup.IsOverlayVisible
        || Controls.IsHundredPercentConfirmVisible
        || SavedPoints.IsDeleteConfirmVisible
        || SavedPoints.IsMoveConfirmVisible
        || SavedPoints.IsRenameOverlayVisible;

    /// <summary>
    ///     Listens for overlay-related property changes on child view models and
    ///     re-raises <see cref="IsAnyOverlayVisible"/>.
    /// </summary>
    private void OnChildPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SetupViewModel.IsOverlayVisible)
                           or nameof(ControlsViewModel.IsHundredPercentConfirmVisible)
                           or nameof(SavedPointsViewModel.IsDeleteConfirmVisible)
                           or nameof(SavedPointsViewModel.IsMoveConfirmVisible)
                           or nameof(SavedPointsViewModel.IsRenameOverlayVisible))
        {
            OnPropertyChanged(nameof(IsAnyOverlayVisible));
        }
    }
}

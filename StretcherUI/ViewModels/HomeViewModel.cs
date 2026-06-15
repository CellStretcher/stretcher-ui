using System;
using System.ComponentModel;
using Avalonia.Threading;
using StretcherUI.Models;
using StretcherUI.Models.Protocol;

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
    /// <param name="navigateToEditor">
    ///     Callback that switches the app to the Editor tab, optionally loading the given protocol.
    /// </param>
    public HomeViewModel(SharedContext appContext, Action<Protocol?> navigateToEditor)
    {
        AppContext = appContext;
        Setup = new SetupViewModel(appContext);
        Controls = new ControlsViewModel(appContext);
        SavedPoints = new SavedPointsViewModel(appContext, Controls);
        Visualizer = new VisualizerViewModel(appContext, SavedPoints);
        Protocols = new ProtocolsViewModel(appContext, navigateToEditor);

        Setup.PropertyChanged += OnChildPropertyChanged;
        Controls.PropertyChanged += OnChildPropertyChanged;
        SavedPoints.PropertyChanged += OnChildPropertyChanged;
        Protocols.PropertyChanged += OnChildPropertyChanged;

        appContext.Stretcher.DataUpdateHandler += Setup.UpdateStatus;
        appContext.Stretcher.DataUpdateHandler += Visualizer.UpdateStatus;
        appContext.InputHandler.IsAnyHomeOverlayVisible = () => IsAnyOverlayVisible;
        appContext.InputHandler.IsProtocolRunning = () => Protocols.IsRunning;
        appContext.InputHandler.RegisterCommand(InputAction.Stop, appContext.Stretcher.Stop);

        Protocols.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(ProtocolsViewModel.IsRunning))
                return;

            Visualizer.IsProtocolRunning = Protocols.IsRunning;
            SavedPoints.IsProtocolRunning = Protocols.IsRunning;
        };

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
    ///     Child view model for the bottom-left protocols section.
    /// </summary>
    public ProtocolsViewModel Protocols { get; }

    /// <summary>
    ///     True when any overlay is visible. Used to apply the blur effect to main content.
    /// </summary>
    public bool IsAnyOverlayVisible =>
        Setup.IsOverlayVisible
        || Controls.IsHundredPercentConfirmVisible
        || Controls.IsGoToHundredPercentConfirmVisible
        || SavedPoints.IsDeleteConfirmVisible
        || SavedPoints.IsMoveConfirmVisible
        || SavedPoints.IsRenameOverlayVisible
        || Protocols.IsSelectOverlayVisible
        || Protocols.IsValidationResultVisible;

    /// <summary>
    ///     Listens for overlay-related property changes on child view models and
    ///     re-raises <see cref="IsAnyOverlayVisible"/>.
    /// </summary>
    private void OnChildPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SetupViewModel.IsOverlayVisible)
                           or nameof(ControlsViewModel.IsHundredPercentConfirmVisible)
                           or nameof(ControlsViewModel.IsGoToHundredPercentConfirmVisible)
                           or nameof(SavedPointsViewModel.IsDeleteConfirmVisible)
                           or nameof(SavedPointsViewModel.IsMoveConfirmVisible)
                           or nameof(SavedPointsViewModel.IsRenameOverlayVisible)
                           or nameof(ProtocolsViewModel.IsSelectOverlayVisible)
                           or nameof(ProtocolsViewModel.IsValidationResultVisible))
        {
            OnPropertyChanged(nameof(IsAnyOverlayVisible));
        }
    }
}

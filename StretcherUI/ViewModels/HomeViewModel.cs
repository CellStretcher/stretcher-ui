using System;
using System.ComponentModel;
using Avalonia.Input;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using StretcherUI.Models;
using StretcherUI.Services;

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
    ///     Resolves physical keys to logical <see cref="InputAction"/>s against the live configuration.
    /// </summary>
    private readonly KeyBindingResolver _keyBindingResolver;

    /// <summary>
    ///     Initializes child view models, wires up the data-update event, and starts the polling timer.
    /// </summary>
    /// <param name="appContext">Shared context providing access to the stretcher and serial manager.</param>
    /// <param name="navigateToEditor">Callback that switches the app to the Editor tab.</param>
    public HomeViewModel(SharedContext appContext, Action navigateToEditor)
    {
        AppContext = appContext;
        _keyBindingResolver = new KeyBindingResolver(appContext.ConfigManager);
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
        || SavedPoints.IsDeleteConfirmVisible
        || SavedPoints.IsMoveConfirmVisible
        || SavedPoints.IsRenameOverlayVisible
        || Protocols.IsSelectOverlayVisible
        || Protocols.IsValidationResultVisible;

    /// <summary>
    ///     Resolves a key to a logical action and triggers it. Used by the keyboard input source.
    /// </summary>
    /// <param name="key">The key that was pressed.</param>
    /// <returns>True if the key was bound to an action that ran; otherwise false.</returns>
    public bool TryHandleKey(Key key)
    {
        var action = _keyBindingResolver.Resolve(key);
        return action is not null && TryTrigger(action.Value);
    }

    /// <summary>
    ///     Maps a logical <see cref="InputAction"/> to the corresponding control command and
    ///     executes it.
    /// </summary>
    /// <param name="action">The action to trigger.</param>
    /// <returns>True if a command was found and executed; otherwise false.</returns>
    /// <remarks>
    ///     Actions are suppressed while any overlay is visible so shortcuts cannot act behind a dialog.
    /// </remarks>
    private bool TryTrigger(InputAction action)
    {
        if (IsAnyOverlayVisible)
        {
            Log.Debug("Shortcut {Action} suppressed because an overlay is visible.", action);
            return false;
        }

        if (Protocols.IsRunning && action is not InputAction.Stop)
        {
            Log.Debug("Shortcut {Action} suppressed because a protocol is running.", action);
            return false;
        }

        var command = action switch
        {
            InputAction.MoveLeft => Controls.MoveLeftCommand,
            InputAction.MoveRight => Controls.MoveRightCommand,
            InputAction.MoveForward => Controls.MoveForwardCommand,
            InputAction.MoveBackward => Controls.MoveBackwardCommand,
            InputAction.Stretch => Controls.ControlsStretchCommand,
            InputAction.Contract => Controls.ControlsContractCommand,
            InputAction.CreatePoint => SavedPoints.AddCommand,
            InputAction.SetOneHundred => Controls.SetAsHundredPercentCommand,
            InputAction.GoToOneHundred => Controls.GoToHundredPercentCommand,
            InputAction.Stop => new RelayCommand(() =>
            {
                Protocols.RequestStop();
                AppContext.Stretcher.Stop();
            }),
            _ => null
        };

        if (command is null || !command.CanExecute(null))
        {
            Log.Debug("Shortcut {Action} not executed: no command available or it cannot execute.", action);
            return false;
        }

        Log.Debug("Shortcut triggered action {Action}.", action);
        command.Execute(null);
        return true;
    }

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
                           or nameof(SavedPointsViewModel.IsRenameOverlayVisible)
                           or nameof(ProtocolsViewModel.IsSelectOverlayVisible)
                           or nameof(ProtocolsViewModel.IsValidationResultVisible))
        {
            OnPropertyChanged(nameof(IsAnyOverlayVisible));
        }
    }
}

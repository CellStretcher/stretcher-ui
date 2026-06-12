using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using StretcherUI.Models;
using StretcherUI.Models.Protocol;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides state for the protocols section on the home tab, exposing the protocol
///     currently loaded for execution and its flattened timeline for the preview graph.
///     Also drives the protocol selection dialog opened by the section's "Select" button.
/// </summary>
public sealed class ProtocolsViewModel : ViewModelBase
{
    /// <summary>
    ///     Shared application context used to access the config.
    /// </summary>
    private readonly SharedContext _appContext;

    /// <summary>
    ///     Callback supplied by the main window that switches the app to the Editor tab.
    /// </summary>
    private readonly Action _navigateToEditor;

    /// <summary>
    ///     Backing field for <see cref="ActiveProtocol"/>.
    /// </summary>
    private Protocol? _activeProtocol;

    /// <summary>
    ///     Backing field for <see cref="Points"/>.
    /// </summary>
    private IReadOnlyList<TimelinePoint>? _points;

    /// <summary>
    ///     Backing field for <see cref="IsSelectOverlayVisible"/>.
    /// </summary>
    private bool _isSelectOverlayVisible;

    /// <summary>
    ///     Backing field for <see cref="HasProtocols"/>.
    /// </summary>
    private bool _hasProtocols;

    /// <summary>
    ///     Initializes the view model with the shared application context.
    /// </summary>
    /// <param name="appContext">Shared context providing access to the stretcher and its configuration.</param>
    /// <param name="navigateToEditor">Callback that switches the app to the Editor tab.</param>
    public ProtocolsViewModel(SharedContext appContext, Action navigateToEditor)
    {
        _appContext = appContext;
        _navigateToEditor = navigateToEditor;

        OpenSelectOverlayCommand = new RelayCommand(OpenSelectOverlay);
        CancelSelectCommand = new RelayCommand(() => IsSelectOverlayVisible = false);
        GoToEditorCommand = new RelayCommand(GoToEditor);

        appContext.ProtocolManager.ProtocolsChanged += OnProtocolsChanged;
    }

    /// <summary>
    ///     Rows shown in the protocol selection dialog. Rebuilt from the protocol manager's
    ///     current contents every time the dialog opens.
    /// </summary>
    public ObservableCollection<ProtocolSelectItemViewModel> SelectableProtocols { get; } = [];

    /// <summary>
    ///     Whether the protocol selection dialog is currently shown.
    /// </summary>
    public bool IsSelectOverlayVisible
    {
        get => _isSelectOverlayVisible;
        private set => SetProperty(ref _isSelectOverlayVisible, value);
    }

    /// <summary>
    ///     True when at least one protocol is loaded. Drives the dialog's empty-state placeholder.
    /// </summary>
    public bool HasProtocols
    {
        get => _hasProtocols;
        private set => SetProperty(ref _hasProtocols, value);
    }

    /// <summary>
    ///     Opens the protocol selection dialog with a fresh snapshot of the loaded protocols.
    /// </summary>
    public RelayCommand OpenSelectOverlayCommand { get; }

    /// <summary>
    ///     Closes the protocol selection dialog without changing the active protocol.
    /// </summary>
    public RelayCommand CancelSelectCommand { get; }

    /// <summary>
    ///     Closes the protocol selection dialog and switches the app to the Editor tab,
    ///     where protocols can be created and imported.
    /// </summary>
    public RelayCommand GoToEditorCommand { get; }

    /// <summary>
    ///     The protocol currently loaded for execution, or null when none is loaded.
    ///     Setting it rebuilds <see cref="Points"/>.
    /// </summary>
    public Protocol? ActiveProtocol
    {
        get => _activeProtocol;
        set
        {
            if (SetProperty(ref _activeProtocol, value))
                RebuildPoints();
        }
    }

    /// <summary>
    ///     Timeline points rendered by the preview graph. <c>null</c> when no protocol is
    ///     loaded (the graph shows its placeholder); an empty list when the loaded protocol
    ///     has no steps; otherwise the flattened polyline vertices.
    /// </summary>
    public IReadOnlyList<TimelinePoint>? Points
    {
        get => _points;
        private set => SetProperty(ref _points, value);
    }

    /// <summary>
    ///     Rebuilds <see cref="SelectableProtocols"/> from the protocol manager's current
    ///     contents (so edits made in the editor are always reflected) and shows the dialog.
    /// </summary>
    private void OpenSelectOverlay()
    {
        SelectableProtocols.Clear();
        foreach (var protocol in _appContext.ProtocolManager.Protocols)
        {
            SelectableProtocols.Add(new ProtocolSelectItemViewModel(
                protocol,
                ReferenceEquals(protocol, ActiveProtocol),
                SelectProtocol));
        }

        HasProtocols = SelectableProtocols.Count > 0;
        IsSelectOverlayVisible = true;
    }

    /// <summary>
    ///     Sets <paramref name="protocol"/> as the active protocol and closes the dialog.
    /// </summary>
    /// <param name="protocol">The protocol chosen in the selection dialog.</param>
    private void SelectProtocol(Protocol protocol)
    {
        ActiveProtocol = protocol;
        IsSelectOverlayVisible = false;
    }

    /// <summary>
    ///     Closes the dialog and invokes the navigation callback to switch to the Editor tab.
    /// </summary>
    private void GoToEditor()
    {
        IsSelectOverlayVisible = false;
        _navigateToEditor();
    }

    /// <summary>
    ///     Keeps <see cref="ActiveProtocol"/> in sync with persisted protocol changes made
    ///     elsewhere (e.g. the editor). Clears the selection when the active protocol was
    ///     deleted; otherwise refreshes the name binding and the preview graph, since
    ///     <see cref="Protocol"/> instances are shared and do not raise change notifications.
    /// </summary>
    private void OnProtocolsChanged()
    {
        if (_activeProtocol is null)
            return;

        if (!_appContext.ProtocolManager.Protocols.Contains(_activeProtocol))
        {
            ActiveProtocol = null;
            return;
        }

        OnPropertyChanged(nameof(ActiveProtocol));
        RebuildPoints();
    }

    /// <summary>
    ///     Rebuilds <see cref="Points"/> from <see cref="ActiveProtocol"/>. Sets <c>null</c>
    ///     when no protocol is loaded so the graph control renders its placeholder.
    /// </summary>
    private void RebuildPoints()
    {
        if (_activeProtocol is null)
        {
            Points = null;
            return;
        }

        var context = new ProtocolTimeline.SpeedPercentContext(
            _appContext.StretcherConfigManager.StretcherConfig,
            _appContext.Stretcher.StepsInHundredPercent);
        Points = ProtocolTimeline.Build(_activeProtocol, context);
    }
}

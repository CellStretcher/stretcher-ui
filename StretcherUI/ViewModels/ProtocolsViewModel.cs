using System.Collections.Generic;
using StretcherUI.Models;
using StretcherUI.Models.Protocol;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides state for the protocols section on the home tab, exposing the protocol
///     currently loaded for execution and its flattened timeline for the preview graph.
/// </summary>
public sealed class ProtocolsViewModel : ViewModelBase
{
    /// <summary>
    ///     Shared application context used to access the config.
    /// </summary>
    private readonly SharedContext _appContext;

    /// <summary>
    ///     Backing field for <see cref="ActiveProtocol"/>.
    /// </summary>
    private Protocol? _activeProtocol;

    /// <summary>
    ///     Backing field for <see cref="Points"/>.
    /// </summary>
    private IReadOnlyList<TimelinePoint>? _points;

    /// <summary>
    ///     Initializes the view model with the shared application context.
    /// </summary>
    /// <param name="appContext">Shared context providing access to the stretcher and its configuration.</param>
    public ProtocolsViewModel(SharedContext appContext)
    {
        _appContext = appContext;
    }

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

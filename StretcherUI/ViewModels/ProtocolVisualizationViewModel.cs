using System.Collections.Generic;
using StretcherUI.Models.Protocol;

namespace StretcherUI.ViewModels;

/// <summary>
///     Exposes the active protocol as a flat list of <see cref="TimelinePoint" />s for the
///     editor's preview graph. Rebuilds the list whenever
///     <see cref="EditorViewModel.ActiveProtocol" /> changes (including in-place edits that
///     re-raise the notification via <see cref="EditorViewModel.NotifyActiveProtocolChanged" />).
/// </summary>
public sealed class ProtocolVisualizationViewModel : ViewModelBase
{
    /// <summary>
    ///     Source view model whose <see cref="EditorViewModel.ActiveProtocol" /> drives the
    ///     timeline; subscribed to in the constructor to trigger rebuilds on change.
    /// </summary>
    private readonly EditorViewModel _editor;

    /// <summary>
    ///     Backing field for <see cref="Points" />; replaced wholesale on every rebuild.
    ///     <c>null</c> means no protocol is loaded; an empty list means the loaded
    ///     protocol has no steps.
    /// </summary>
    private IReadOnlyList<TimelinePoint>? _points;

    /// <summary>
    ///     Backing field for <see cref="ShowSpeedReferenceWarning" />; recomputed on every
    ///     rebuild from the active protocol and the device's 100 % reference state.
    /// </summary>
    private bool _showSpeedReferenceWarning;

    /// <summary>
    ///     Subscribes to <paramref name="editor" />'s property changes so the timeline
    ///     stays in sync, and performs an initial build so bindings get a populated
    ///     <see cref="Points" /> list immediately.
    /// </summary>
    /// <param name="editor">Editor view model whose active protocol is being visualized.</param>
    public ProtocolVisualizationViewModel(EditorViewModel editor)
    {
        _editor = editor;
        _editor.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(EditorViewModel.ActiveProtocol))
                Rebuild();
        };
        _editor.AppContext.HundredPercentReferenceChanged += Rebuild;
        Rebuild();
    }

    /// <summary>
    ///     Timeline points rendered by the graph control. <c>null</c> when no protocol is
    ///     loaded; an empty list when the loaded protocol has no steps; otherwise the
    ///     flattened polyline vertices. Always reassigned to a fresh instance on rebuild so
    ///     the bound <c>StyledProperty</c> sees a new reference and invalidates visuals —
    ///     equality coalescing would otherwise swallow in-place edits.
    /// </summary>
    public IReadOnlyList<TimelinePoint>? Points
    {
        get => _points;
        private set => SetProperty(ref _points, value);
    }

    /// <summary>
    ///     Whether the active protocol uses speed-percentage durations while the device's
    ///     100 % reference is not set, in which case those steps cannot be resolved to
    ///     wall-clock time.
    /// </summary>
    public bool ShowSpeedReferenceWarning
    {
        get => _showSpeedReferenceWarning;
        private set => SetProperty(ref _showSpeedReferenceWarning, value);
    }

    /// <summary>
    ///     Rebuilds <see cref="Points" /> from the editor's current active protocol. When
    ///     no protocol is loaded, <see cref="Points" /> is set to <c>null</c> so the graph
    ///     control can render the "no protocol" placeholder; otherwise the result of
    ///     <see cref="ProtocolTimeline.Build" /> is assigned — an empty list for a protocol
    ///     with no steps, or a populated polyline otherwise.
    /// </summary>
    private void Rebuild()
    {
        var protocol = _editor.ActiveProtocol;
        if (protocol is null)
        {
            Points = null;
            ShowSpeedReferenceWarning = false;
            return;
        }

        ShowSpeedReferenceWarning =
            ProtocolTimeline.UsesSpeedPercent(protocol)
            && _editor.AppContext.Stretcher.StepsInHundredPercent <= 0;

        var context = new ProtocolTimeline.SpeedPercentContext(
            _editor.AppContext.StretcherConfigManager.StretcherConfig,
            _editor.AppContext.Stretcher.StepsInHundredPercent);
        Points = ProtocolTimeline.Build(protocol, context);
    }
}
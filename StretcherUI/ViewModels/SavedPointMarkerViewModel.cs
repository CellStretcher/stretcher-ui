namespace StretcherUI.ViewModels;

/// <summary>
///     View model for a saved point rendered as a dot on top of the visualizer's membrane.
/// </summary>
public sealed class SavedPointMarkerViewModel(SavedPointItemModel item) : ViewModelBase
{
    /// <summary>
    ///     Backing field for <see cref="CanvasX"/>.
    /// </summary>
    private double _canvasX;
    private double _canvasY;

    /// <summary>
    ///     Backing field for <see cref="CanvasY"/>.
    /// </summary>
    public SavedPointItemModel Item { get; } = item;

    /// <summary>
    ///     Canvas X coordinate of the marker.
    /// </summary>
    public double CanvasX
    {
        get => _canvasX;
        internal set => SetProperty(ref _canvasX, value);
    }

    /// <summary>
    ///     Canvas Y coordinate of the marker.
    /// </summary>
    public double CanvasY
    {
        get => _canvasY;
        internal set => SetProperty(ref _canvasY, value);
    }
}

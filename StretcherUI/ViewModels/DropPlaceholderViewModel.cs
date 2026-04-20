namespace StretcherUI.ViewModels;

/// <summary>
///     Placeholder element with the dimensions of the potential drop target,
///     used to provide visual feedback during drag-and-drop operations.
/// </summary>
public sealed class DropPlaceholderViewModel : StepItemViewModel
{
    /// <summary>
    ///     Initializes a placeholder sized to the given dimensions. The base
    ///     <see cref="StepItemViewModel" /> editor reference is left <c>null</c> because a
    ///     placeholder has no underlying step and never raises mutation notifications.
    /// </summary>
    /// <param name="width">Pixel width of the rendered gap.</param>
    /// <param name="height">Pixel height of the rendered gap.</param>
    public DropPlaceholderViewModel(double width, double height) : base(null)
    {
        Width = width;
        Height = height;
    }

    /// <summary>
    ///     Pixel width of the rendered gap, bound by the placeholder data template.
    /// </summary>
    public double Width { get; }

    /// <summary>
    ///     Pixel height of the rendered gap, bound by the placeholder data template.
    /// </summary>
    public double Height { get; }
}
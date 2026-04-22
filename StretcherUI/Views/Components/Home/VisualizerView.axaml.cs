using Avalonia.Controls;
using Avalonia.Input;
using StretcherUI.ViewModels;

namespace StretcherUI.Views;

/// <summary>
///     User control that renders the stretcher visualization (motor labels and schematic).
/// </summary>
public partial class VisualizerView : UserControl
{
    /// <summary>
    ///     Initializes the visualizer view and loads its XAML components.
    /// </summary>
    public VisualizerView()
    {
        InitializeComponent();
    }

    /// <summary>
    ///     Handles pointer-enter events for a rendered marker and marks the underlying saved point as hovered.
    /// </summary>
    /// <param name="sender">
    ///     The control that raised the event. Expected to have a
    /// <see cref="SavedPointMarkerViewModel"/> as its data context.
    /// </param>
    /// <param name="e">Pointer event data.</param>
    private void OnMarkerPointerEntered(object? sender, PointerEventArgs e)
    {
        if (sender is Control { DataContext: SavedPointMarkerViewModel marker })
            marker.Item.IsHovered = true;
    }

    /// <summary>
    ///     Handles pointer-exit events for a rendered marker and clears the hovered state
    /// of the underlying saved point.
    /// </summary>
    /// <param name="sender">
    ///     The control that raised the event. Expected to have a
    /// <see cref="SavedPointMarkerViewModel"/> as its data context.
    /// </param>
    /// <param name="e">Pointer event data.</param>
    private void OnMarkerPointerExited(object? sender, PointerEventArgs e)
    {
        if (sender is Control { DataContext: SavedPointMarkerViewModel marker })
            marker.Item.IsHovered = false;
    }
}

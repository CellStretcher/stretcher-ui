using Avalonia.Controls;
using Avalonia.Input;
using StretcherUI.ViewModels;

namespace StretcherUI.Views.Components.Home;

/// <summary>
///     User control that renders the saved points list
/// </summary>
public partial class SavedPointsView : UserControl
{
    /// <summary>
    ///     Initializes the saved points view and loads its XAML components.
    /// </summary>
    public SavedPointsView()
    {
        InitializeComponent();
    }

    /// <summary>
    ///     Handles pointer-enter events for a saved-point row and marks the corresponding item as hovered.
    /// </summary>
    /// <param name="sender">
    /// The control that raised the event. Expected to have a <see cref="SavedPointItemModel"/> as its data context.
    /// </param>
    /// <param name="e">Pointer event data.</param>
    private void OnRowPointerEntered(object? sender, PointerEventArgs e)
    {
        if (sender is Control { DataContext: SavedPointItemModel item })
            item.IsHovered = true;
    }

    /// <summary>
    ///     Handles pointer-exit events for a saved-point row and clears the hovered state on the corresponding item.
    /// </summary>
    /// <param name="sender">
    /// The control that raised the event. Expected to have a <see cref="SavedPointItemModel"/> as its data context.
    /// </param>
    /// <param name="e">Pointer event data.</param>
    private void OnRowPointerExited(object? sender, PointerEventArgs e)
    {
        if (sender is Control { DataContext: SavedPointItemModel item })
            item.IsHovered = false;
    }
}

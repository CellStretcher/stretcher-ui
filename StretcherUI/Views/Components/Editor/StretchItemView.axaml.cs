using Avalonia.Controls;

namespace StretcherUI.Views.Components.Editor;

/// <summary>
///     Editor tile that renders a <see cref="ViewModels.StretchItemViewModel"/> as a colored
///     block with fields for the stretch amount and ramp duration.
/// </summary>
public partial class StretchItemView : UserControl
{
    /// <summary>
    ///     Initializes the view and loads its XAML-defined visual tree.
    /// </summary>
    public StretchItemView()
    {
        InitializeComponent();
    }
}

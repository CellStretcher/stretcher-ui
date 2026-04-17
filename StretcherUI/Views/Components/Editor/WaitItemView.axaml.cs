using Avalonia.Controls;

namespace StretcherUI.Views.Components.Editor;

/// <summary>
///     Editor tile that renders a <see cref="ViewModels.WaitItemViewModel"/> as a colored
///     block with a field for the pause duration.
/// </summary>
public partial class WaitItemView : UserControl
{
    /// <summary>
    ///     Initializes the view and loads its XAML-defined visual tree.
    /// </summary>
    public WaitItemView()
    {
        InitializeComponent();
    }
}

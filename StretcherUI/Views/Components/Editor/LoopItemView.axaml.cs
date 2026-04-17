using Avalonia.Controls;

namespace StretcherUI.Views.Components.Editor;

/// <summary>
///     Editor tile that renders a <see cref="ViewModels.LoopItemViewModel"/> as a bracket-shaped
///     container: colored header with the iteration count, a left spine, a drop area for
///     nested child steps, and a bottom arm.
/// </summary>
public partial class LoopItemView : UserControl
{
    /// <summary>
    ///     Initializes the view and loads its XAML-defined visual tree.
    /// </summary>
    public LoopItemView()
    {
        InitializeComponent();
    }
}

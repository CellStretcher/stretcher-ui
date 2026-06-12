using Avalonia.Controls;

namespace StretcherUI.Views.Components.Home;

/// <summary>
///     User control that renders the protocols section on the home tab: the active
///     protocol row with its play button and the timeline preview graph.
/// </summary>
public partial class ProtocolsView : UserControl
{
    /// <summary>
    ///     Initializes the protocols view and loads its XAML components.
    /// </summary>
    public ProtocolsView()
    {
        InitializeComponent();
    }
}

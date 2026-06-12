using Avalonia.Controls;

namespace StretcherUI.Views.Components.Home;

/// <summary>
///     Modal overlay listing all loaded protocols so the user can pick the active protocol
///     for the home tab's protocols section. Bind its <c>DataContext</c> to a
///     <see cref="ViewModels.ProtocolsViewModel"/> instance; the overlay is opened through
///     that view model's <c>OpenSelectOverlayCommand</c>.
/// </summary>
public partial class ProtocolSelectOverlayView : UserControl
{
    /// <summary>
    ///     Initializes the overlay view and loads its XAML components.
    /// </summary>
    public ProtocolSelectOverlayView()
    {
        InitializeComponent();
    }
}

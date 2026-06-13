using Avalonia.Controls;

namespace StretcherUI.Views.Components.Home;

/// <summary>
///     Modal overlay that reports the result of validating the active protocol against the
///     stretcher's current position and settings. Bind its <c>DataContext</c> to a
///     <see cref="ViewModels.ProtocolsViewModel"/> instance; the overlay is opened through that
///     view model's <c>PlayCommand</c> and shows either a success message or the first validation
///     failure with a shortcut to the editor.
/// </summary>
public partial class ProtocolValidationOverlayView : UserControl
{
    /// <summary>
    ///     Initializes the overlay view and loads its XAML components.
    /// </summary>
    public ProtocolValidationOverlayView()
    {
        InitializeComponent();
    }
}

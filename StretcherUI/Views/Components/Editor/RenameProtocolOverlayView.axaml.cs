using Avalonia.Controls;

namespace StretcherUI.Views.Components.Editor;

/// <summary>
///     Modal overlay used to edit a protocol's name and description. Bind its <c>DataContext</c>
///     to a <see cref="ViewModels.RenameProtocolOverlayViewModel" /> instance; visibility and
///     persistence are driven entirely by that view model.
/// </summary>
public partial class RenameProtocolOverlayView : UserControl
{
    /// <summary>
    ///     Initializes the overlay view and loads its XAML components.
    /// </summary>
    public RenameProtocolOverlayView()
    {
        InitializeComponent();
    }
}
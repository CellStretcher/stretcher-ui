using Avalonia.Controls;

namespace StretcherUI.Views.Components.UI;

/// <summary>
///     Modal overlay used to edit a name and a description. Bind its <c>DataContext</c> to an
///     <see cref="ViewModels.EditOverlayViewModel"/> instance; the consumer calls
///     <c>Show(title, name, description, onApply)</c> on that view model to open the dialog and
///     receive the edited values through the supplied callback.
/// </summary>
public partial class EditOverlayView : UserControl
{
    /// <summary>
    ///     Initializes the overlay view and loads its XAML components.
    /// </summary>
    public EditOverlayView()
    {
        InitializeComponent();
    }
}

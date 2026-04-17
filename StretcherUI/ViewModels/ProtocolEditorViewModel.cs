using StretcherUI.Models;

namespace StretcherUI.ViewModels;

/// <summary>
///     Backs the drag-and-drop editor pane, exposing state for the step palette
///     and the editable protocol step sequence.
/// </summary>
public class ProtocolEditorViewModel : ViewModelBase
{
    /// <summary>
    ///     Shared application context retained for access to protocol storage and device state.
    /// </summary>
    private SharedContext _appContext;

    /// <summary>
    ///     Initializes the editor view model with the shared application context.
    /// </summary>
    /// <param name="appContext">Shared application context forwarded from the parent editor view model.</param>
    public ProtocolEditorViewModel(SharedContext appContext)
    {
        _appContext = appContext;
    }
}

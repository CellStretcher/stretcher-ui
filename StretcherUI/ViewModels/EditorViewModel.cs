using StretcherUI.Models;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides state and behavior for the editor tab content.
/// </summary>
public sealed class EditorViewModel(SharedContext appContext) : ViewModelBase
{
    public SharedContext AppContext { get; } = appContext;
}
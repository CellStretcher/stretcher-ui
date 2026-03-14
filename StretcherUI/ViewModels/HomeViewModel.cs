using StretcherUI.Models;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides state and behavior for the home tab content.
/// </summary>
public sealed class HomeViewModel(SharedContext appContext) : ViewModelBase
{
    public SharedContext AppContext { get; } = appContext;
}
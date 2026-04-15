using StretcherUI.Models;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides state and behavior for the editor tab content.
/// </summary>
public sealed class EditorViewModel(SharedContext appContext) : ViewModelBase
{
    /// <summary>
    ///     Exposes the shared application context for data binding.
    /// </summary>
    public SharedContext AppContext { get; } = appContext;
    
    /// <summary>
    ///     True when any overlay is visible. Used to apply the blur effect to main content.
    /// </summary>
    public static bool IsAnyOverlayVisible => false;
}
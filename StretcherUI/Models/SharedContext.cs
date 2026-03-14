namespace StretcherUI.Models;

/// <summary>
///     Holds application-wide shared instances passed to all view models.
/// </summary>
public class SharedContext
{
    /// <summary>
    ///     Initializes the shared context, creating the config manager and stretcher instance.
    /// </summary>
    public SharedContext()
    {
        ConfigManager = new Services.ConfigManager();
        StretcherConfigManager = new Stretcher.Manager.ConfigManager();
        Stretcher = new Stretcher.Stretcher(new Stretcher.Manager.SerialManager(), StretcherConfigManager);
    }

    /// <summary>
    ///     Manages loading and saving the UI configuration.
    /// </summary>
    public Services.ConfigManager ConfigManager { get; }

    /// <summary>
    ///     Manages loading and saving the stretcher device configuration.
    /// </summary>
    public Stretcher.Manager.ConfigManager StretcherConfigManager { get; }

    /// <summary>
    ///     The stretcher device controller instance.
    /// </summary>
    public Stretcher.Stretcher Stretcher { get; }
}

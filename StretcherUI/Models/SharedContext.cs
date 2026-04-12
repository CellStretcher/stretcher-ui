using Stretcher.Manager;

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
        StretcherConfigManager = new ConfigManager();
        SerialManager = new SerialManager();
        Stretcher = new Stretcher.Stretcher(SerialManager, StretcherConfigManager);
        
        Stretcher.Connect("COM1");
    }

    /// <summary>
    ///     Manages loading and saving the UI configuration.
    /// </summary>
    public Services.ConfigManager ConfigManager { get; }

    /// <summary>
    ///     Manages loading and saving the stretcher device configuration.
    /// </summary>
    public ConfigManager StretcherConfigManager { get; }

    /// <summary>
    ///     The serial manager used for device communication.
    /// </summary>
    public ISerialManager SerialManager { get; }

    /// <summary>
    ///     The stretcher device controller instance.
    /// </summary>
    public Stretcher.Stretcher Stretcher { get; }
}

using System;
using System.IO;
using Stretcher.Manager;
using StretcherUI.Services;
using StretcherUI.Util;
using ConfigManager = Stretcher.Manager.ConfigManager;

namespace StretcherUI.Models;

/// <summary>
///     Holds application-wide shared instances passed to all view models.
/// </summary>
public class SharedContext
{
    /// <summary>
    ///     Initializes all shared instances of the application.
    /// </summary>
    public SharedContext()
    {
        ConfigManager = new Services.ConfigManager();
        LogLevelControl.Switch.MinimumLevel = ConfigManager.Config.MinimumLogLevel;
        StretcherConfigManager =
            new ConfigManager(Path.Combine(AppPaths.ConfigsDirectory, "stretcher_api_config.json"));
        SerialManager = ConfigManager.Config.OperatingMode switch
        {
            OperatingMode.Normal => new SerialManager(),
            OperatingMode.Debug => new SimulationSerialManager(),
            OperatingMode.Mock => new SimulationSerialManager(true),
            _ => new SerialManager()
        };
        Stretcher = new Stretcher.Stretcher(SerialManager, StretcherConfigManager);
        ProtocolManager = new ProtocolManager();
        InputHandler = new InputHandler(ConfigManager);
        GamePadManager = new GamePadManager(InputHandler);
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
    ///     The protocol manager instance for managing stretch protocols.
    /// </summary>
    public ProtocolManager ProtocolManager { get; }

    /// <summary>
    ///     The serial manager used for device communication.
    /// </summary>
    private ISerialManager SerialManager { get; }

    /// <summary>
    ///     One-shot latch set by the connect-new-device flow before it intentionally disconnects the
    ///     device, so the footer can suppress the "device disconnected" toast for that one expected
    ///     transition.
    /// </summary>
    public bool SuppressNextDisconnectNotification { get; set; }

    /// <summary>
    ///     The stretcher device controller instance.
    /// </summary>
    public Stretcher.Stretcher Stretcher { get; }

    /// <summary>
    ///     Raised after the 100% stretch reference has been re-set on the device, signalling that
    ///     any view derived from <see cref="Stretcher.Stretcher.StepsInHundredPercent"/> must recompute.
    /// </summary>
    public event Action? HundredPercentReferenceChanged;

    /// <summary>
    ///     Raises <see cref="HundredPercentReferenceChanged"/> to notify subscribers that the 100%
    ///     reference moved and any value derived from it must be rebuilt.
    /// </summary>
    public void NotifyHundredPercentReferenceChanged() => HundredPercentReferenceChanged?.Invoke();
    
    /// <summary>
    ///     Central registry for commands and handler for keyboard/gamepad inputs.
    /// </summary>
    public InputHandler InputHandler { get; }

    /// <summary>
    ///     Provides game-controller input via SDL3, polled on a background thread.
    /// </summary>
    public GamePadManager GamePadManager { get; }
}
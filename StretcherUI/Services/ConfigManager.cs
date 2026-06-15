using System;
using System.IO;
using Newtonsoft.Json;
using NJsonSchema;
using NJsonSchema.NewtonsoftJson.Generation;
using Serilog;
using StretcherUI.Models;
using StretcherUI.Util;

namespace StretcherUI.Services;

/// <summary>
///     Manages the configuration for the Stretcher application.
///     Provides functionality to load, save, and reload the configuration.
/// </summary>
public class ConfigManager
{
    /// <summary>
    ///     Default path to the configuration file, located in <see cref="AppPaths.ConfigsDirectory"/>.
    /// </summary>
    private static readonly string DefaultConfigFilePath =
        Path.Combine(AppPaths.ConfigsDirectory, "stretcher_ui_config.json");

    /// <summary>
    ///     JSON schema generated from <see cref="Config"/>, used to validate persisted config files.
    /// </summary>
    private static readonly JsonSchema ConfigSchema =
        NewtonsoftJsonSchemaGenerator.FromType<Config>(JsonConfig.SchemaGeneratorSettings);

    /// <summary>
    ///     Absolute path to the configuration file used by this instance.
    /// </summary>
    private readonly string _configFilePath;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ConfigManager" /> class.
    ///     Loads the configuration during initialization.
    /// </summary>
    /// <param name="configFilePath">
    ///     Optional path to the configuration file. Defaults to the standard application config path.
    /// </param>
    public ConfigManager(string? configFilePath = null)
    {
        _configFilePath = configFilePath ?? DefaultConfigFilePath;
        Config = LoadConfig();
    }

    /// <summary>
    ///     The current Stretcher configuration.
    /// </summary>
    public Config Config { get; private set; }

    /// <summary>
    ///     True when a config file existed at startup but was invalid; otherwise false.
    /// </summary>
    public bool DiscardedInvalidConfig { get; private set; }

    /// <summary>
    ///     Saves the provided configuration to the configuration file.
    ///     Validates the configuration before saving.
    /// </summary>
    /// <param name="config">The configuration to save.</param>
    /// <exception cref="ArgumentException">Thrown if the configuration is invalid.</exception>
    /// <exception cref="Exception">Thrown if an error occurs during saving.</exception>
    public void SaveConfig(Config config)
    {
        EnsureConfigDirectoryExists();

        var configJson = JsonConvert.SerializeObject(config, JsonConfig.SerializerSettings);

        try
        {
            var validationErrors = ConfigSchema.Validate(configJson);
            if (validationErrors.Count > 0)
            {
                Log.Warning("Tried to save invalid UI config file. Errors: {Errors}", validationErrors);
                throw new ArgumentException("Invalid UI config.");
            }
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception e)
        {
            Log.Error(e, "Error validating UI config before saving.");
            throw;
        }

        try
        {
            File.WriteAllText(_configFilePath, configJson);
        }
        catch (Exception e)
        {
            Log.Error(e, "Error saving UI config file at {Path}.", _configFilePath);
            throw;
        }

        Config = config.Clone();
        Log.Information("UI config successfully saved to {Path}.", _configFilePath);
    }

    /// <summary>
    ///     Loads the configuration from the configuration file.
    ///     If the file does not exist or is invalid, loads the default configuration.
    /// </summary>
    /// <returns>The loaded <see cref="Config" />.</returns>
    private Config LoadConfig()
    {
        EnsureConfigDirectoryExists();

        var defaultConfig = new Config();
        if (!File.Exists(_configFilePath))
        {
            Log.Warning("UI config file not found at {Path}. Loading default configuration.", _configFilePath);

            return defaultConfig;
        }

        try
        {
            var configFile = File.ReadAllText(_configFilePath);

            if (ConfigSchema.Validate(configFile).Count == 0)
            {
                var config = JsonConvert.DeserializeObject<Config>(configFile, JsonConfig.SerializerSettings)
                             ?? defaultConfig;
                Log.Information("UI config successfully loaded from {Path}.", _configFilePath);
                return config;
            }
            Log.Warning("Invalid UI config file found at {Path}. Loading default configuration.",
                _configFilePath);

            DiscardedInvalidConfig = true;
            return defaultConfig;
        }
        catch (Exception e)
        {
            Log.Error(e, "Error loading UI config file at {Path}. Loading default configuration.",
                _configFilePath);
        }

        DiscardedInvalidConfig = true;
        return defaultConfig;
    }

    /// <summary>
    ///     Ensures that the directory for the configuration file exists.
    /// </summary>
    private void EnsureConfigDirectoryExists()
    {
        var configDirectory = Path.GetDirectoryName(_configFilePath);
        if (!string.IsNullOrWhiteSpace(configDirectory)) Directory.CreateDirectory(configDirectory);
    }
}
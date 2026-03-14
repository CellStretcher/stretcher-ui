using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Schema;
using Serilog;
using StretcherUI.Models;
using StretcherUI.Util;
using JsonSchema = StretcherUI.Util.JsonSchema;

namespace StretcherUI.Services;

/// <summary>
///     Manages the configuration for the Stretcher application.
///     Provides functionality to load, save, and reload the configuration.
/// </summary>
public class ConfigManager
{
    /// <summary>
    ///     The file path of the configuration file.
    /// </summary>
    private const string ConfigFilePath = "config/stretcher_ui_config.json";

    /// <summary>
    ///     Initializes a new instance of the <see cref="ConfigManager" /> class.
    ///     Loads the configuration during initialization.
    /// </summary>
    public ConfigManager()
    {
        Config = LoadConfig();
    }

    /// <summary>
    ///     The current Stretcher configuration.
    /// </summary>
    public Config Config { get; private set; }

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
            if (!JObject.Parse(configJson).IsValid(JsonSchema.StretcherConfigSchema))
            {
                Log.Warning("Tried to save invalid UI config file.");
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
            File.WriteAllText(ConfigFilePath, configJson);
        }
        catch (Exception e)
        {
            Log.Error(e, "Error saving UI config file at {Path}.", ConfigFilePath);
            throw;
        }

        Config = config;
        Log.Information("UI config successfully saved to {Path}.", ConfigFilePath);
    }

    /// <summary>
    ///     Loads the configuration from the configuration file.
    ///     If the file does not exist or is invalid, loads the default configuration.
    /// </summary>
    /// <returns>The loaded <see cref="Config" />.</returns>
    private static Config LoadConfig()
    {
        EnsureConfigDirectoryExists();

        var defaultConfig = new Config();
        if (!File.Exists(ConfigFilePath))
        {
            Log.Warning("UI config file not found at {Path}. Loading default configuration.", ConfigFilePath);

            return defaultConfig;
        }

        try
        {
            var configFile = File.ReadAllText(ConfigFilePath);

            if (JObject.Parse(configFile).IsValid(JsonSchema.StretcherConfigSchema))
            {
                var config = JsonConvert.DeserializeObject<Config>(configFile, JsonConfig.SerializerSettings)
                             ?? defaultConfig;
                Log.Information("UI config successfully loaded from {Path}.", ConfigFilePath);
                return config;
            }
            Log.Warning("Invalid UI config file found at {Path}. Loading default configuration.",
                ConfigFilePath);

            return defaultConfig;
        }
        catch (Exception e)
        {
            Log.Error(e, "Error loading UI config file at {Path}. Loading default configuration.",
                ConfigFilePath);
        }

        return defaultConfig;
    }

    /// <summary>
    ///     Ensures that the directory for the configuration file exists.
    /// </summary>
    private static void EnsureConfigDirectoryExists()
    {
        var configDirectory = Path.GetDirectoryName(ConfigFilePath);
        if (!string.IsNullOrWhiteSpace(configDirectory)) Directory.CreateDirectory(configDirectory);
    }
}
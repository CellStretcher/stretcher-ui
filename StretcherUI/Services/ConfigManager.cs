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
    ///     Initializes a new instance of the <see cref="ConfigManager" /> class.
    ///     Loads the configuration during initialization.
    /// </summary>
    public ConfigManager()
    {
        StretcherConfig = LoadConfig();
    }

    /// <summary>
    ///     The file path of the configuration file.
    /// </summary>
    private const string ConfigFilePath = "config/stretcher_ui_config.json";

    /// <summary>
    ///     The current Stretcher configuration.
    /// </summary>
    public StretcherConfig StretcherConfig { get; private set; }

    /// <summary>
    ///     Saves the provided configuration to the configuration file.
    ///     Validates the configuration before saving.
    /// </summary>
    /// <param name="config">The configuration to save.</param>
    /// <exception cref="ArgumentException">Thrown if the configuration is invalid.</exception>
    /// <exception cref="Exception">Thrown if an error occurs during saving.</exception>
    public void SaveConfig(StretcherConfig config)
    {
        EnsureConfigDirectoryExists();

        var configJson = JsonConvert.SerializeObject(config, JsonConfig.SerializerSettings);

        try
        {
            if (!JObject.Parse(configJson).IsValid(JsonSchema.StretcherConfigSchema))
            {
                Log.Warning("Tried to save invalid stretcher config file.");
                throw new ArgumentException("Invalid stretcher config.");
            }
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception e)
        {
            Log.Error(e, "Error validating stretcher config before saving.");
            throw;
        }

        try
        {
            
            File.WriteAllText(ConfigFilePath, configJson);
        }
        catch (Exception e)
        {
            Log.Error(e, "Error saving stretcher config file at {Path}.", ConfigFilePath);
            throw;
        }

        StretcherConfig = config;
    }

    /// <summary>
    ///     Loads the configuration from the configuration file.
    ///     If the file does not exist or is invalid, loads the default configuration.
    /// </summary>
    /// <returns>The loaded <see cref="Models.StretcherConfig"/>.</returns>
    private static StretcherConfig LoadConfig()
    {
        EnsureConfigDirectoryExists();

        var defaultConfig = new StretcherConfig();
        if (!File.Exists(ConfigFilePath))
        {
            Log.Warning("Stretcher config file not found at {Path}. Loading default configuration.", ConfigFilePath);

            return defaultConfig;
        }

        try
        {
            var configFile = File.ReadAllText(ConfigFilePath);
            
            if (JObject.Parse(configFile).IsValid(JsonSchema.StretcherConfigSchema))
                return JsonConvert.DeserializeObject<StretcherConfig>(
                    configFile,
                    JsonConfig.SerializerSettings
                ) ?? defaultConfig;
            Log.Warning("Invalid stretcher config file found at {Path}. Loading default configuration.", ConfigFilePath);

            return defaultConfig;
        }
        catch (Exception e)
        {
            Log.Error(e, "Error loading stretcher config file at {Path}. Loading default configuration.", ConfigFilePath);
        }

        return defaultConfig;
    }

    /// <summary>
    ///     Ensures that the directory for the configuration file exists.
    /// </summary>
    private static void EnsureConfigDirectoryExists()
    {
        var configDirectory = Path.GetDirectoryName(ConfigFilePath);
        if (!string.IsNullOrWhiteSpace(configDirectory))
        {
            Directory.CreateDirectory(configDirectory);
        }
    }
}
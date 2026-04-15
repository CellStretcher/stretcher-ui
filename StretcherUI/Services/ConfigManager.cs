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
    ///     Absolute path to the configuration file, located in <see cref="AppPaths.ConfigsDirectory"/>.
    /// </summary>
    private static readonly string ConfigFilePath =
        Path.Combine(AppPaths.ConfigsDirectory, "stretcher_ui_config.json");

    /// <summary>
    ///     JSON schema generated from <see cref="Config"/>, used to validate persisted config files.
    /// </summary>
    private static readonly JsonSchema ConfigSchema =
        NewtonsoftJsonSchemaGenerator.FromType<Config>(JsonConfig.SchemaGeneratorSettings);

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

            if (ConfigSchema.Validate(configFile).Count == 0)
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
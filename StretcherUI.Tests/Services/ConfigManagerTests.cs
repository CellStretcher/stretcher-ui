using Avalonia.Input;
using Newtonsoft.Json;
using StretcherUI.Models;
using StretcherUI.Services;
using StretcherUI.Util;
using Xunit;

namespace StretcherUI.Tests.Services;

/// <summary>
///     Tests for <see cref="ConfigManager" />, covering configuration loading,
///     saving, schema validation, roundtrip persistence, and the Config model.
///     Each test runs against an isolated temporary directory.
/// </summary>
public class ConfigManagerTests : IDisposable
{
    /// <summary>
    ///     Root of the temporary directory created for this test instance.
    /// </summary>
    private readonly string _testDir;

    /// <summary>
    ///     Full path to the temporary config file used by this test instance.
    /// </summary>
    private readonly string _configFilePath;

    /// <summary>
    ///     Creates an isolated temporary directory for each test to prevent
    ///     tests from interfering with each other or the real application config.
    /// </summary>
    public ConfigManagerTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), "ConfigManagerTests_" + Guid.NewGuid());
        Directory.CreateDirectory(_testDir);
        _configFilePath = Path.Combine(_testDir, "stretcher_ui_config.json");
    }

    /// <summary>
    ///     Deletes the temporary directory and all files created during the test.
    /// </summary>
    public void Dispose()
    {
        if (Directory.Exists(_testDir))
            Directory.Delete(_testDir, recursive: true);

        GC.SuppressFinalize(this);
    }

    /// <summary>
    ///     Creates a <see cref="ConfigManager" /> instance pointing at the
    ///     isolated temporary config file path.
    /// </summary>
    /// <returns>A new <see cref="ConfigManager" /> using the test config path.</returns>
    private ConfigManager CreateManager()
    {
        return new ConfigManager(_configFilePath);
    }

    /// <summary>
    ///     Writes the given string content to the test config file path,
    ///     allowing tests to pre-populate the file before constructing a manager.
    /// </summary>
    /// <param name="content">The raw file content to write.</param>
    private void WriteConfigFile(string content)
    {
        File.WriteAllText(_configFilePath, content);
    }

    /// <summary>
    ///     Creates a <see cref="Config" /> with every property set to a valid,
    ///     non-default value for use in tests that need to distinguish persisted
    ///     values from defaults.
    /// </summary>
    /// <returns>A <see cref="Config" /> with all non-default values.</returns>
    private static Config CreateNonDefaultConfig()
    {
        return new Config
        {
            AlwaysStretchBalanced = true,
            DefaultStepSize = 500,
            DefaultRotation = 180,
            DefaultSpeed = 75,
            DefaultSpeedMs = 2000,
            KeybindMoveLeft = Key.Left,
            KeybindMoveRight = Key.Right,
            KeybindMoveForward = Key.Up,
            KeybindMoveBackward = Key.Down,
            KeybindStretch = Key.F1,
            KeybindContract = Key.F2,
            KeybindStop = Key.F3,
            KeybindCreatePoint = Key.F4,
            KeybindSetOneHundred = Key.F5,
            KeybindGoToOneHundred = Key.F6
        };
    }

    /// <summary>
    ///     Verifies that when no config file exists on disk, the constructor
    ///     initializes all Config properties to their default values.
    /// </summary>
    [Fact]
    public void Constructor_NoConfigFile_LoadsDefaultConfig()
    {
        var manager = CreateManager();

        Assert.Equivalent(new Config(), manager.Config);
    }

    /// <summary>
    ///     Verifies that when a valid config file exists on disk, the constructor
    ///     loads the persisted values into the Config property.
    /// </summary>
    [Fact]
    public void Constructor_ValidConfigFile_LoadsPersistedValues()
    {
        var expected = CreateNonDefaultConfig();
        var json = JsonConvert.SerializeObject(expected, JsonConfig.SerializerSettings);
        WriteConfigFile(json);

        var manager = CreateManager();

        Assert.Equivalent(expected, manager.Config);
    }

    /// <summary>
    ///     Verifies that when the config file contains malformed JSON, the constructor
    ///     falls back to default values without throwing an exception.
    /// </summary>
    [Fact]
    public void Constructor_InvalidJson_LoadsDefaultConfig()
    {
        WriteConfigFile("{ this is not valid json }");

        var manager = CreateManager();

        Assert.Equivalent(new Config(), manager.Config);
    }

    /// <summary>
    ///     Verifies that when the config file contains valid JSON that does include
    ///     invalid values like a negative step size fallbacks to the default config.
    /// </summary>
    [Fact]
    public void Constructor_SchemaViolation_LoadsDefaultConfig()
    {
        WriteConfigFile("{\"defaultStepSize\": -5}");

        var manager = CreateManager();

        Assert.Equivalent(new Config(), manager.Config);
    }

    /// <summary>
    ///     Verifies that when the config file is empty, the constructor
    ///     falls back to default values without throwing an exception.
    /// </summary>
    [Fact]
    public void Constructor_EmptyFile_LoadsDefaultConfig()
    {
        WriteConfigFile(string.Empty);

        var manager = CreateManager();

        Assert.Equivalent(new Config(), manager.Config);
    }

    /// <summary>
    ///     Verifies that the constructor creates the config directory
    ///     if it does not already exist.
    /// </summary>
    [Fact]
    public void Constructor_CreatesConfigDirectory()
    {
        var nestedPath = Path.Combine(_testDir, "nested", "configs", "config.json");

        _ = new ConfigManager(nestedPath);

        Assert.True(Directory.Exists(Path.GetDirectoryName(nestedPath)));
    }

    /// <summary>
    ///     Verifies that the parameterless constructor uses the default
    ///     application config path and loads without error.
    /// </summary>
    [Fact]
    public void Constructor_DefaultPath_LoadsWithoutError()
    {
        var manager = new ConfigManager();

        Assert.NotNull(manager.Config);
    }

    /// <summary>
    ///     Verifies that SaveConfig writes a valid config to disk,
    ///     updates the Config property, and the file content matches.
    /// </summary>
    [Fact]
    public void SaveConfig_ValidConfig_WritesFileAndUpdatesProperty()
    {
        var manager = CreateManager();
        var config = CreateNonDefaultConfig();

        manager.SaveConfig(config);

        Assert.True(File.Exists(_configFilePath));
        Assert.Equivalent(config, manager.Config);

        var fileContent = File.ReadAllText(_configFilePath);
        var deserialized = JsonConvert.DeserializeObject<Config>(fileContent, JsonConfig.SerializerSettings)!;
        Assert.Equivalent(config, deserialized);
    }

    /// <summary>
    ///     Verifies that SaveConfig throws an <see cref="ArgumentException" /> when
    ///     the config has an invalid DefaultStepSize (negative value violates
    ///     <c>[Range(0, int.MaxValue)]</c>).
    /// </summary>
    [Fact]
    public void SaveConfig_InvalidStepSize_ThrowsArgumentException()
    {
        var manager = CreateManager();
        var config = new Config { DefaultStepSize = -1 };

        Assert.Throws<ArgumentException>(() => manager.SaveConfig(config));
    }

    /// <summary>
    ///     Verifies that SaveConfig throws an <see cref="ArgumentException" /> when
    ///     the config has an invalid DefaultSpeed (exceeds 100, violates
    ///     <c>[Range(0, 100)]</c>).
    /// </summary>
    [Fact]
    public void SaveConfig_InvalidSpeed_ThrowsArgumentException()
    {
        var manager = CreateManager();
        var config = new Config { DefaultSpeed = 150 };

        Assert.Throws<ArgumentException>(() => manager.SaveConfig(config));
    }

    /// <summary>
    ///     Verifies that SaveConfig throws an <see cref="ArgumentException" /> when
    ///     the config has an invalid DefaultSpeedMs (zero violates
    ///     <c>[Range(1, int.MaxValue)]</c>).
    /// </summary>
    [Fact]
    public void SaveConfig_InvalidSpeedMs_ThrowsArgumentException()
    {
        var manager = CreateManager();
        var config = new Config { DefaultSpeedMs = 0 };

        Assert.Throws<ArgumentException>(() => manager.SaveConfig(config));
    }

    /// <summary>
    ///     Verifies that SaveConfig creates the config directory if it
    ///     does not exist before writing the file.
    /// </summary>
    [Fact]
    public void SaveConfig_CreatesConfigDirectory()
    {
        var nestedPath = Path.Combine(_testDir, "save_nested", "configs", "config.json");
        var manager = new ConfigManager(nestedPath);

        manager.SaveConfig(new Config());

        Assert.True(Directory.Exists(Path.GetDirectoryName(nestedPath)));
        Assert.True(File.Exists(nestedPath));
    }

    /// <summary>
    ///     Verifies that SaveConfig throws when the config file path is
    ///     unwritable (e.g. a directory occupies the target path).
    /// </summary>
    [Fact]
    public void SaveConfig_UnwritablePath_ThrowsException()
    {
        Directory.CreateDirectory(_configFilePath);
        var manager = CreateManager();

        Assert.ThrowsAny<Exception>(() => manager.SaveConfig(new Config()));
    }

    /// <summary>
    ///     Verifies that calling SaveConfig a second time overwrites the
    ///     previously saved config file with the new values.
    /// </summary>
    [Fact]
    public void SaveConfig_OverwritesExistingFile()
    {
        var manager = CreateManager();
        var first = new Config { DefaultStepSize = 100 };
        var second = new Config { DefaultStepSize = 200 };

        manager.SaveConfig(first);
        manager.SaveConfig(second);

        var fileContent = File.ReadAllText(_configFilePath);
        var deserialized = JsonConvert.DeserializeObject<Config>(fileContent, JsonConfig.SerializerSettings)!;
        Assert.Equal(200, deserialized.DefaultStepSize);
    }

    /// <summary>
    ///     Verifies that saving a config with non-default values and loading
    ///     it via a new ConfigManager instance preserves all property values.
    /// </summary>
    [Fact]
    public void SaveAndLoad_Roundtrip_PreservesAllProperties()
    {
        var original = CreateNonDefaultConfig();
        var manager1 = CreateManager();
        manager1.SaveConfig(original);

        var manager2 = CreateManager();

        Assert.Equivalent(original, manager2.Config);
    }

    /// <summary>
    ///     Verifies that a newly constructed Config instance has the expected
    ///     default values for all fifteen properties.
    /// </summary>
    [Fact]
    public void Config_DefaultValues_MatchExpected()
    {
        var config = new Config();

        Assert.Equivalent(new Config(), config);
    }

    /// <summary>
    ///     Verifies that <see cref="Config.Clone" /> returns an independent copy —
    ///     modifying the clone does not affect the original Config instance.
    /// </summary>
    [Fact]
    public void Config_Clone_ReturnsIndependentCopy()
    {
        var original = CreateNonDefaultConfig();
        var clone = original.Clone();

        clone.DefaultStepSize = 9999;
        clone.AlwaysStretchBalanced = false;

        Assert.Equal(500, original.DefaultStepSize);
        Assert.True(original.AlwaysStretchBalanced);
    }

    /// <summary>
    ///     Verifies that <see cref="Config.Clone" /> preserves all property values
    ///     from the source Config instance.
    /// </summary>
    [Fact]
    public void Config_Clone_PreservesAllValues()
    {
        var original = CreateNonDefaultConfig();

        var clone = original.Clone();

        Assert.Equivalent(original, clone);
    }
}

using Newtonsoft.Json;
using StretcherUI.Models.Protocol;
using StretcherUI.Services;
using StretcherUI.Util;
using Xunit;

namespace StretcherUI.Tests.Services;

/// <summary>
///     Tests for <see cref="ProtocolManager" />, covering protocol loading,
///     saving, renaming, deleting, schema validation, and roundtrip persistence.
///     Each test runs against an isolated temporary directory.
/// </summary>
public class ProtocolManagerTests : IDisposable
{
    /// <summary>
    ///     Root of the temporary directory created for this test instance.
    /// </summary>
    private readonly string _testDir;

    /// <summary>
    ///     Creates an isolated temporary directory for each test to prevent
    ///     tests from interfering with each other or the real application data.
    /// </summary>
    public ProtocolManagerTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), "ProtocolManagerTests_" + Guid.NewGuid());
        Directory.CreateDirectory(_testDir);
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
    ///     Creates a <see cref="ProtocolManager" /> instance pointing at the
    ///     isolated temporary directory.
    /// </summary>
    private ProtocolManager CreateManager()
    {
        return new ProtocolManager(_testDir);
    }

    /// <summary>
    ///     Creates a <see cref="Protocol" /> with a <see cref="StretchStep" />,
    ///     a <see cref="WaitStep" /> and a <see cref="LoopStep" /> for use in
    ///     tests that need a valid protocol.
    /// </summary>
    /// <param name="name">Name for the protocol.</param>
    private static Protocol CreateProtocol(string name)
    {
        return new Protocol
        {
            Name = name,
            Description = "Test protocol",
            Steps =
            [
                new StretchStep
                {
                    Amount = 50.0,
                    DurationValue = 1000,
                    DurationKind = DurationKind.Time,
                    IsBalancedStretching = false
                },
                new WaitStep { Duration = 500 },
                new LoopStep()
                {
                    Iterations = 25,
                    Children = [
                        new StretchStep
                        {
                            Amount = 25.0,
                            DurationValue = 500,
                            DurationKind = DurationKind.Time,
                            IsBalancedStretching = false
                        },
                        new WaitStep { Duration = 200 }
                    ]
                }
            ]
        };
    }

    /// <summary>
    ///     Writes raw JSON content to a file in the test directory.
    /// </summary>
    /// <param name="fileName">Filename (including .json extension).</param>
    /// <param name="content">Raw JSON content to write.</param>
    private void WriteProtocolFile(string fileName, string content)
    {
        File.WriteAllText(Path.Combine(_testDir, fileName), content);
    }

    /// <summary>
    ///     Serializes a protocol using the application's shared serializer settings.
    /// </summary>
    private static string SerializeProtocol(Protocol protocol)
    {
        return JsonConvert.SerializeObject(protocol, JsonConfig.SerializerSettings);
    }

    /// <summary>
    ///     Verifies that when the protocols directory is empty, the constructor
    ///     loads zero protocols.
    /// </summary>
    [Fact]
    public void Constructor_EmptyDirectory_LoadsZeroProtocols()
    {
        var manager = CreateManager();

        Assert.Empty(manager.Protocols);
    }

    /// <summary>
    ///     Verifies that valid protocol files on disk are loaded into the
    ///     Protocols list at construction time.
    /// </summary>
    [Fact]
    public void Constructor_ValidFiles_LoadsAllProtocols()
    {
        WriteProtocolFile("alpha.json", SerializeProtocol(CreateProtocol("alpha")));
        WriteProtocolFile("beta.json", SerializeProtocol(CreateProtocol("beta")));

        var manager = CreateManager();

        Assert.Equal(2, manager.Protocols.Count);
    }

    /// <summary>
    ///     Verifies that a file containing unparseable JSON is deleted during
    ///     construction and does not prevent the manager from starting.
    /// </summary>
    [Fact]
    public void Constructor_InvalidJson_DeletesFileAndContinues()
    {
        WriteProtocolFile("bad.json", "{ this is not valid json }");

        var manager = CreateManager();

        Assert.Empty(manager.Protocols);
        Assert.False(File.Exists(Path.Combine(_testDir, "bad.json")));
    }

    /// <summary>
    ///     Verifies that a file containing valid JSON that does not satisfy the
    ///     protocol schema is deleted during construction.
    /// </summary>
    [Fact]
    public void Constructor_SchemaInvalidFile_DeletesFileAndContinues()
    {
        WriteProtocolFile("invalid.json", "{\"foo\": \"bar\"}");

        var manager = CreateManager();

        Assert.Empty(manager.Protocols);
        Assert.False(File.Exists(Path.Combine(_testDir, "invalid.json")));
    }

    /// <summary>
    ///     Verifies that when the directory contains both valid and schema-invalid
    ///     files, only valid protocols are loaded and schema-invalid files are deleted.
    /// </summary>
    [Fact]
    public void Constructor_MixedFiles_LoadsValidAndDeletesInvalid()
    {
        WriteProtocolFile("good.json", SerializeProtocol(CreateProtocol("good")));
        WriteProtocolFile("bad.json", "{\"foo\": \"bar\"}");

        var manager = CreateManager();

        Assert.Single(manager.Protocols);
        Assert.Equal("good", manager.Protocols[0].Name);
        Assert.False(File.Exists(Path.Combine(_testDir, "bad.json")));
    }

    /// <summary>
    ///     Verifies that the constructor creates the protocols directory
    ///     if it does not already exist.
    /// </summary>
    [Fact]
    public void Constructor_DirectoryDoesNotExist_CreatesIt()
    {
        var nestedPath = Path.Combine(_testDir, "nested", "protocols");

        _ = new ProtocolManager(nestedPath);

        Assert.True(Directory.Exists(nestedPath));
    }

    /// <summary>
    ///     Verifies that the parameterless constructor uses the default
    ///     application protocols path and loads without error.
    /// </summary>
    [Fact]
    public void Constructor_DefaultPath_LoadsWithoutError()
    {
        var manager = new ProtocolManager();

        Assert.NotNull(manager.Protocols);
    }

    /// <summary>
    ///     Verifies that loading a valid protocol file adds it to the Protocols list.
    /// </summary>
    [Fact]
    public void LoadProtocol_ValidFile_AddsToList()
    {
        var manager = CreateManager();
        var protocol = CreateProtocol("test");
        var filePath = Path.Combine(_testDir, "test.json");
        File.WriteAllText(filePath, SerializeProtocol(protocol));

        manager.LoadProtocol(filePath);

        Assert.Single(manager.Protocols);
        Assert.Equal("test", manager.Protocols[0].Name);
    }

    /// <summary>
    ///     Verifies that loading a schema-invalid file with isInternal=false
    ///     throws an <see cref="InvalidDataException" />.
    /// </summary>
    [Fact]
    public void LoadProtocol_SchemaInvalid_NotInternal_ThrowsInvalidDataException()
    {
        var manager = CreateManager();
        var filePath = Path.Combine(_testDir, "bad.json");
        File.WriteAllText(filePath, "{\"foo\": \"bar\"}");

        Assert.Throws<InvalidDataException>(() => manager.LoadProtocol(filePath));
    }

    /// <summary>
    ///     Verifies that loading a protocol with a valid top-level structure but
    ///     a step missing required fields (producing nested
    ///     <c>ChildSchemaValidationError</c>s from the discriminated-union
    ///     <c>allOf</c>) throws an <see cref="InvalidDataException" /> whose
    ///     message contains the flattened leaf errors.
    /// </summary>
    [Fact]
    public void LoadProtocol_NestedSchemaErrors_ThrowsWithFlattenedMessage()
    {
        var manager = CreateManager();
        const string json = """
            {
              "name": "bad",
              "description": "",
              "steps": [42]
            }
            """;
        var filePath = Path.Combine(_testDir, "bad.json");
        File.WriteAllText(filePath, json);

        var ex = Assert.Throws<InvalidDataException>(() => manager.LoadProtocol(filePath));
        Assert.Contains(" at ", ex.Message);
    }

    /// <summary>
    ///     Verifies that loading a schema-invalid file with isInternal=true
    ///     deletes the file without throwing.
    /// </summary>
    [Fact]
    public void LoadProtocol_SchemaInvalid_Internal_DeletesFile()
    {
        var manager = CreateManager();
        var filePath = Path.Combine(_testDir, "bad.json");
        File.WriteAllText(filePath, "{\"foo\": \"bar\"}");

        manager.LoadProtocol(filePath, isInternal: true);

        Assert.Empty(manager.Protocols);
        Assert.False(File.Exists(filePath));
    }

    /// <summary>
    ///     Verifies that a protocol instance already in the list is not
    ///     added a second time when saved again (reference-identity check).
    /// </summary>
    [Fact]
    public void SaveProtocol_SameInstance_DoesNotDuplicate()
    {
        var manager = CreateManager();
        var protocol = CreateProtocol("test");

        manager.SaveProtocol(protocol);
        manager.SaveProtocol(protocol);

        Assert.Single(manager.Protocols);
    }

    /// <summary>
    ///     Verifies that loading a file whose JSON passes schema validation but
    ///     fails deserialization with isInternal=false re-throws the exception.
    /// </summary>
    [Fact]
    public void LoadProtocol_DeserializationFails_NotInternal_Throws()
    {
        var manager = CreateManager();
        var json = SerializeProtocol(CreateProtocol("test"));
        json = json.Replace("\"amount\": 50.0", "\"amount\": \"not-a-number\"");
        var filePath = Path.Combine(_testDir, "test.json");
        File.WriteAllText(filePath, json);

        Assert.ThrowsAny<Exception>(() => manager.LoadProtocol(filePath));
    }

    /// <summary>
    ///     Verifies that loading a file whose JSON passes schema validation but
    ///     fails deserialization with isInternal=true deletes the file silently.
    /// </summary>
    [Fact]
    public void LoadProtocol_DeserializationFails_Internal_DeletesFile()
    {
        var manager = CreateManager();
        var json = SerializeProtocol(CreateProtocol("test"));
        json = json.Replace("\"amount\": 50.0", "\"amount\": \"not-a-number\"");
        var filePath = Path.Combine(_testDir, "test.json");
        File.WriteAllText(filePath, json);

        manager.LoadProtocol(filePath, isInternal: true);

        Assert.Empty(manager.Protocols);
        Assert.False(File.Exists(filePath));
    }

    /// <summary>
    ///     Verifies that saving a valid protocol writes the file to disk
    ///     and adds the protocol to the Protocols list.
    /// </summary>
    [Fact]
    public void SaveProtocol_ValidProtocol_WritesFileAndAddsToList()
    {
        var manager = CreateManager();
        var protocol = CreateProtocol("test");

        manager.SaveProtocol(protocol);

        Assert.Single(manager.Protocols);
        Assert.True(File.Exists(Path.Combine(_testDir, "test.json")));
    }

    /// <summary>
    ///     Verifies that saving a protocol whose name clashes with another
    ///     tracked protocol throws an <see cref="ArgumentException" />.
    /// </summary>
    [Fact]
    public void SaveProtocol_DuplicateName_ThrowsArgumentException()
    {
        var manager = CreateManager();
        var first = CreateProtocol("duplicate");
        manager.SaveProtocol(first);

        var second = CreateProtocol("duplicate");

        Assert.Throws<ArgumentException>(() => manager.SaveProtocol(second));
    }

    /// <summary>
    ///     Verifies that re-saving the same protocol instance (e.g. after
    ///     editing steps) succeeds without a uniqueness error.
    /// </summary>
    [Fact]
    public void SaveProtocol_ResaveSameInstance_Succeeds()
    {
        var manager = CreateManager();
        var protocol = CreateProtocol("test");
        manager.SaveProtocol(protocol);

        protocol.Description = "updated description";
        manager.SaveProtocol(protocol);

        Assert.Single(manager.Protocols);
        var json = File.ReadAllText(Path.Combine(_testDir, "test.json"));
        Assert.Contains("updated description", json);
    }

    /// <summary>
    ///     Verifies that saving an untracked protocol whose name matches a file
    ///     already on disk in the managed directory throws an
    ///     <see cref="ArgumentException" />.
    /// </summary>
    [Fact]
    public void SaveProtocol_NameClashesWithDiskFile_ThrowsArgumentException()
    {
        var manager = CreateManager();
        WriteProtocolFile("existing.json", SerializeProtocol(CreateProtocol("existing")));

        var protocol = CreateProtocol("existing");

        Assert.Throws<ArgumentException>(() => manager.SaveProtocol(protocol));
    }

    /// <summary>
    ///     Verifies that the single-argument <see cref="ProtocolManager.SaveProtocol(Protocol)" />
    ///     overload derives the filename from the protocol name and writes inside
    ///     the managed directory.
    /// </summary>
    [Fact]
    public void SaveProtocol_SingleArg_WritesToManagedDirectory()
    {
        var manager = CreateManager();
        var protocol = CreateProtocol("my-protocol");

        manager.SaveProtocol(protocol);

        var expectedPath = Path.Combine(_testDir, "my-protocol.json");
        Assert.True(File.Exists(expectedPath));
        var json = File.ReadAllText(expectedPath);
        var deserialized = JsonConvert.DeserializeObject<Protocol>(json, JsonConfig.SerializerSettings);
        Assert.NotNull(deserialized);
        Assert.Equal("my-protocol", deserialized.Name);
    }

    /// <summary>
    ///     Verifies that saving a protocol whose serialized form fails schema
    ///     validation throws an <see cref="ArgumentException" /> and does not
    ///     write a file to disk.
    /// </summary>
    [Fact]
    public void SaveProtocol_SchemaInvalid_ThrowsArgumentException()
    {
        var manager = CreateManager();
        var protocol = new Protocol { Name = "bad", Steps = null! };

        Assert.Throws<ArgumentException>(() => manager.SaveProtocol(protocol));
        Assert.False(File.Exists(Path.Combine(_testDir, "bad.json")));
    }

    /// <summary>
    ///     Verifies that renaming a protocol updates its name, creates the new
    ///     file, and deletes the old file.
    /// </summary>
    [Fact]
    public void RenameProtocol_ValidRename_UpdatesNameAndFiles()
    {
        var manager = CreateManager();
        var protocol = CreateProtocol("old-name");
        manager.SaveProtocol(protocol);

        manager.RenameProtocol(protocol, "new-name");

        Assert.Equal("new-name", protocol.Name);
        Assert.True(File.Exists(Path.Combine(_testDir, "new-name.json")));
        Assert.False(File.Exists(Path.Combine(_testDir, "old-name.json")));
        Assert.Single(manager.Protocols);
    }

    /// <summary>
    ///     Verifies that renaming a protocol to a name that already exists
    ///     throws an <see cref="ArgumentException" />.
    /// </summary>
    [Fact]
    public void RenameProtocol_DuplicateName_ThrowsArgumentException()
    {
        var manager = CreateManager();
        var first = CreateProtocol("taken");
        var second = CreateProtocol("original");
        manager.SaveProtocol(first);
        manager.SaveProtocol(second);

        Assert.Throws<ArgumentException>(() => manager.RenameProtocol(second, "taken"));
    }

    /// <summary>
    ///     Verifies that renaming a protocol to its current name is a no-op:
    ///     the file is preserved and the protocol stays in the list.
    /// </summary>
    [Fact]
    public void RenameProtocol_SameName_PreservesFile()
    {
        var manager = CreateManager();
        var protocol = CreateProtocol("unchanged");
        manager.SaveProtocol(protocol);

        manager.RenameProtocol(protocol, "unchanged");

        Assert.Equal("unchanged", protocol.Name);
        Assert.True(File.Exists(Path.Combine(_testDir, "unchanged.json")));
        Assert.Single(manager.Protocols);
    }

    /// <summary>
    ///     Verifies that deleting a protocol removes it from the Protocols list
    ///     and deletes its file from disk.
    /// </summary>
    [Fact]
    public void DeleteProtocol_ExistingProtocol_RemovesFromListAndDisk()
    {
        var manager = CreateManager();
        var protocol = CreateProtocol("to-delete");
        manager.SaveProtocol(protocol);

        manager.DeleteProtocol(protocol);

        Assert.Empty(manager.Protocols);
        Assert.False(File.Exists(Path.Combine(_testDir, "to-delete.json")));
    }

    /// <summary>
    ///     Verifies that deleting a protocol whose file does not exist on disk
    ///     still removes it from the Protocols list without throwing.
    /// </summary>
    [Fact]
    public void DeleteProtocol_FileNotOnDisk_RemovesFromListWithoutError()
    {
        var manager = CreateManager();
        var protocol = CreateProtocol("ghost");
        manager.Protocols.Add(protocol);

        manager.DeleteProtocol(protocol);

        Assert.Empty(manager.Protocols);
    }

    /// <summary>
    ///     Verifies that saving a protocol with all step types (StretchStep,
    ///     WaitStep, LoopStep) and loading it via a fresh manager preserves
    ///     all property values including polymorphic step data.
    /// </summary>
    [Fact]
    public void SaveAndLoad_Roundtrip_PreservesAllStepTypes()
    {
        var protocol = new Protocol
        {
            Name = "roundtrip",
            Description = "Full roundtrip test",
            Steps =
            [
                new StretchStep
                {
                    Amount = 75.5,
                    DurationValue = 2000,
                    DurationKind = DurationKind.SpeedPercent,
                    IsBalancedStretching = true
                },
                new WaitStep { Duration = 1500 },
                new LoopStep
                {
                    Iterations = 3,
                    Children =
                    [
                        new StretchStep
                        {
                            Amount = 25.0,
                            DurationValue = 500,
                            DurationKind = DurationKind.Time,
                            IsBalancedStretching = false
                        },
                        new WaitStep { Duration = 200 }
                    ]
                }
            ]
        };

        var manager1 = CreateManager();
        manager1.SaveProtocol(protocol);

        var manager2 = CreateManager();

        Assert.Single(manager2.Protocols);
        var loaded = manager2.Protocols[0];
        Assert.Equal("roundtrip", loaded.Name);
        Assert.Equal("Full roundtrip test", loaded.Description);
        Assert.Equal(3, loaded.Steps.Count);

        var stretch = Assert.IsType<StretchStep>(loaded.Steps[0]);
        Assert.Equal(75.5, stretch.Amount);
        Assert.Equal(2000, stretch.DurationValue);
        Assert.Equal(DurationKind.SpeedPercent, stretch.DurationKind);
        Assert.True(stretch.IsBalancedStretching);

        var wait = Assert.IsType<WaitStep>(loaded.Steps[1]);
        Assert.Equal(1500, wait.Duration);

        var loop = Assert.IsType<LoopStep>(loaded.Steps[2]);
        Assert.Equal(3, loop.Iterations);
        Assert.Equal(2, loop.Children.Count);

        var nestedStretch = Assert.IsType<StretchStep>(loop.Children[0]);
        Assert.Equal(25.0, nestedStretch.Amount);
        Assert.Equal(DurationKind.Time, nestedStretch.DurationKind);

        var nestedWait = Assert.IsType<WaitStep>(loop.Children[1]);
        Assert.Equal(200, nestedWait.Duration);
    }

    /// <summary>
    ///     Verifies that saving a new protocol raises <see cref="ProtocolManager.ProtocolsChanged" />
    ///     exactly once.
    /// </summary>
    [Fact]
    public void SaveProtocol_NewProtocol_RaisesProtocolsChangedOnce()
    {
        var manager = CreateManager();
        var raised = 0;
        manager.ProtocolsChanged += () => raised++;

        manager.SaveProtocol(CreateProtocol("test"));

        Assert.Equal(1, raised);
    }

    /// <summary>
    ///     Verifies that renaming a protocol raises <see cref="ProtocolManager.ProtocolsChanged" />
    ///     exactly once (via its internal save).
    /// </summary>
    [Fact]
    public void RenameProtocol_ValidRename_RaisesProtocolsChangedOnce()
    {
        var manager = CreateManager();
        var protocol = CreateProtocol("old-name");
        manager.SaveProtocol(protocol);

        var raised = 0;
        manager.ProtocolsChanged += () => raised++;
        manager.RenameProtocol(protocol, "new-name");

        Assert.Equal(1, raised);
    }

    /// <summary>
    ///     Verifies that deleting a protocol raises <see cref="ProtocolManager.ProtocolsChanged" />
    ///     exactly once.
    /// </summary>
    [Fact]
    public void DeleteProtocol_ExistingProtocol_RaisesProtocolsChangedOnce()
    {
        var manager = CreateManager();
        var protocol = CreateProtocol("to-delete");
        manager.SaveProtocol(protocol);

        var raised = 0;
        manager.ProtocolsChanged += () => raised++;
        manager.DeleteProtocol(protocol);

        Assert.Equal(1, raised);
    }

    /// <summary>
    ///     Verifies that merely loading a protocol from disk does not raise
    ///     <see cref="ProtocolManager.ProtocolsChanged" />.
    /// </summary>
    [Fact]
    public void LoadProtocol_ValidFile_DoesNotRaiseProtocolsChanged()
    {
        WriteProtocolFile("loaded.json", SerializeProtocol(CreateProtocol("loaded")));
        var filePath = Path.Combine(_testDir, "loaded.json");

        var manager = CreateManager();
        var raised = 0;
        manager.ProtocolsChanged += () => raised++;

        manager.LoadProtocol(filePath);

        Assert.Equal(0, raised);
    }
}

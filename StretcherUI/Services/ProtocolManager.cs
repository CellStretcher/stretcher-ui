using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using NJsonSchema;
using NJsonSchema.NewtonsoftJson.Generation;
using NJsonSchema.Validation;
using Serilog;
using StretcherUI.Models.Protocol;
using StretcherUI.Util;

namespace StretcherUI.Services;

/// <summary>
///     Manages user-authored <see cref="Protocol" />s persisted as JSON files under the application's
///     per-user data directory (<c>%APPDATA%/Stretcher</c> on Windows, platform-equivalent elsewhere).
///     Provides loading, saving, renaming, and deleting, and keeps an in-memory mirror of the
///     protocols found on disk at construction time.
/// </summary>
public class ProtocolManager
{
    /// <summary>
    ///     JSON schema generated from <see cref="Protocol" />, used to validate persisted protocol files
    ///     on both load and save. Generated once per process.
    /// </summary>
    private static readonly JsonSchema ProtocolSchema = BuildProtocolSchema();

    /// <summary>
    ///     Generates the protocol schema and relaxes <c>additionalProperties</c> on any abstract,
    ///     discriminated base (e.g. <see cref="ProtocolStep"/>). This works around the JSON Schema
    ///     <c>allOf</c> + <c>additionalProperties: false</c> pitfall: NJsonSchema emits strict
    ///     base schemas for discriminated unions, which then reject fields contributed by the
    ///     concrete subtype via <c>allOf</c>. The concrete subtype schemas remain strict, so
    ///     unknown fields on a real step are still rejected.
    /// </summary>
    private static JsonSchema BuildProtocolSchema()
    {
        var schema = NewtonsoftJsonSchemaGenerator.FromType<Protocol>(JsonConfig.SchemaGeneratorSettings);
        foreach (var definition in schema.Definitions.Values)
        {
            if (definition.DiscriminatorObject != null)
                definition.AllowAdditionalProperties = true;
        }
        return schema;
    }

    /// <summary>
    ///     Absolute path to the directory protocols are persisted to. See <see cref="AppPaths.ProtocolsDirectory" />.
    /// </summary>
    private readonly string _path;

    /// <summary>
    ///     File names of protocols deleted during the constructor's bulk load because they failed to
    ///     parse or validate. Backs <see cref="DiscardedFiles" />.
    /// </summary>
    private readonly List<string> _discardedFiles = [];

    /// <summary>
    ///     File names of invalid protocol files removed during startup. Surfaced to the user as a
    ///     warning once the UI is ready so a silent deletion is not missed.
    /// </summary>
    public IReadOnlyList<string> DiscardedFiles => _discardedFiles;

    /// <summary>
    ///     Initializes a new <see cref="ProtocolManager" /> and eagerly loads every <c>*.json</c> file
    ///     in the protocols directory into <see cref="Protocols" />. Files that fail schema validation
    ///     are deleted; files that fail to load for any other reason are logged and skipped so that one
    ///     corrupt file cannot prevent the application from starting.
    /// </summary>
    /// <param name="path">
    ///     Optional path to the protocols' directory. Defaults to the standard application protocols path.
    /// </param>
    public ProtocolManager(string? path = null)
    {
        _path = path ?? AppPaths.ProtocolsDirectory;
        Directory.CreateDirectory(_path);

        foreach (var file in Directory.EnumerateFiles(_path, "*.json"))
        {
            try
            {
                LoadProtocol(file, true);
            }
            catch (Exception e)
            {
                Log.Error(e, "Failed to load protocol at {Path}.", file);
            }
        }
        
        Log.Information("Protocol-Manager loaded {Count} protocols.", Protocols.Count);
    }

    /// <summary>
    ///     In-memory list of protocols currently known to this manager. Populated from disk in the
    ///     constructor and mutated by <see cref="SaveProtocol" />, <see cref="RenameProtocol" />, and
    ///     <see cref="DeleteProtocol" />.
    /// </summary>
    public List<Protocol> Protocols { get; } = [];

    /// <summary>
    ///     Raised after a protocol has been persisted (saved, renamed, duplicated, imported) or
    ///     deleted, i.e. whenever <see cref="Protocols" /> or the persisted state of one of its
    ///     entries has changed.
    /// </summary>
    public event Action? ProtocolsChanged;

    /// <summary>
    ///     Loads and deserializes a protocol from the given JSON file, validating it against
    ///     <see cref="ProtocolSchema" /> first, and adds it to <see cref="Protocols" /> if not already tracked.
    /// </summary>
    /// <param name="path">Absolute path to the protocol JSON file.</param>
    /// <param name="isInternal">
    ///     When <c>true</c>, schema-invalid files are logged and deleted rather than throwing.
    ///     Intended for the constructor's bulk-load path, where a single bad file should not
    ///     abort startup. Defaults to <c>false</c>.
    /// </param>
    /// <exception cref="InvalidDataException">
    ///     Thrown when <paramref name="isInternal" /> is <c>false</c> and the file fails schema validation.
    /// </exception>
    public void LoadProtocol(string path, bool isInternal = false)
    {
        var json = File.ReadAllText(path);

        ICollection<ValidationError> errors;
        try
        {
            errors = ProtocolSchema.Validate(json);
        }
        catch (Exception e)
        {
            if (!isInternal) throw;
            Log.Warning(e, "Protocol at '{Path}' could not be parsed. Deleting.", path);
            _discardedFiles.Add(Path.GetFileName(path));
            File.Delete(path);
            return;
        }

        if (errors.Count > 0)
        {
            var message = FormatValidationErrors(errors);
            if (!isInternal)
                throw new InvalidDataException(
                    $"Protocol at '{path}' failed schema validation: {message}");

            Log.Warning(
                "Protocol at '{Path}' failed schema validation: {Errors}. Deleting.", path, message);
            _discardedFiles.Add(Path.GetFileName(path));
            File.Delete(path);
            return;
        }

        Protocol? protocol;
        try
        {
            protocol = JsonConvert.DeserializeObject<Protocol>(json, JsonConfig.SerializerSettings);
        }
        catch (JsonException e)
        {
            if (!isInternal) throw;
            Log.Warning(e, "Protocol at '{Path}' failed to deserialize. Deleting.", path);
            _discardedFiles.Add(Path.GetFileName(path));
            File.Delete(path);
            return;
        }

        if (protocol != null && !Protocols.Contains(protocol))
            Protocols.Add(protocol);
    }

    /// <summary>
    ///     Saves <paramref name="protocol" /> to the managed protocols directory, deriving the
    ///     filename from its <see cref="Protocol.Name" />. Use this overload for protocols that
    ///     live entirely under this manager (e.g. newly created or duplicated protocols);
    ///     callers that need to write to an arbitrary location should use
    ///     <see cref="SaveProtocol(Protocol, string)" />.
    /// </summary>
    /// <param name="protocol">The protocol to persist.</param>
    /// <exception cref="ArgumentException">
    ///     Propagated from <see cref="SaveProtocol(Protocol, string)" /> — see its docs for the conditions.
    /// </exception>
    public void SaveProtocol(Protocol protocol)
    {
        var path = Path.Combine(_path, protocol.Name + ".json");
        SaveProtocol(protocol, path);
    }

    /// <summary>
    ///     Serializes the given <paramref name="protocol" />, validates it against
    ///     <see cref="ProtocolSchema" />, writes it to <paramref name="path" />, and ensures the
    ///     protocol is tracked in <see cref="Protocols" />.
    /// </summary>
    /// <param name="protocol">The protocol to persist.</param>
    /// <param name="path">Absolute destination path for the JSON file. Overwritten if it already exists.</param>
    /// <exception cref="ArgumentException">
    ///     Thrown when the protocol's name clashes with another tracked protocol or an existing file
    ///     in the protocols directory, or when the serialized protocol does not satisfy
    ///     <see cref="ProtocolSchema" /> (the latter indicates a programmer error — model and schema out of sync).
    /// </exception>
    public void SaveProtocol(Protocol protocol, string path)
    {
        EnsureNameIsUnique(protocol, protocol.Name);

        var json = JsonConvert.SerializeObject(protocol, JsonConfig.SerializerSettings);

        var errors = ProtocolSchema.Validate(json);
        if (errors.Count > 0)
        {
            Log.Warning("Tried to save invalid protocol '{Name}'. Errors: {Errors}",
                protocol.Name, FormatValidationErrors(errors));
            throw new ArgumentException("Invalid protocol.");
        }

        File.WriteAllText(path, json);

        if (!Protocols.Contains(protocol))
            Protocols.Add(protocol);

        Log.Information("Protocol '{Name}' saved to {Path}.", protocol.Name, path);

        ProtocolsChanged?.Invoke();
    }

    /// <summary>
    ///     Renames a protocol by assigning <paramref name="newName" />, saving it under the new name,
    ///     and deleting the file that previously held its old name. The old file is only removed after
    ///     the new save succeeds, so a failure mid-rename leaves the original file intact.
    /// </summary>
    /// <param name="protocol">The protocol to rename. Its <see cref="Protocol.Name" /> is mutated.</param>
    /// <param name="newName">The new name. Used as the new filename (without extension).</param>
    /// <exception cref="ArgumentException">
    ///     Thrown if <paramref name="newName"/> clashes with another tracked protocol or an existing file
    ///     in the protocols directory, or if the renamed protocol fails schema validation
    ///     (propagated from <see cref="SaveProtocol" />).
    /// </exception>
    public void RenameProtocol(Protocol protocol, string newName)
    {
        EnsureNameIsUnique(protocol, newName);

        var oldPath = Path.Combine(_path, protocol.Name + ".json");
        var newPath = Path.Combine(_path, newName + ".json");

        var oldName = protocol.Name;
        protocol.Name = newName;
        SaveProtocol(protocol, newPath);

        if (oldPath != newPath && File.Exists(oldPath))
            File.Delete(oldPath);

        Log.Information("Protocol renamed to '{Name}' from '{oldName}'.", newName, oldName);
    }

    /// <summary>
    ///     Removes <paramref name="protocol" /> from <see cref="Protocols" /> and deletes its
    ///     corresponding file from the protocols' directory. No-op on the file system if the
    ///     expected file does not exist.
    /// </summary>
    /// <param name="protocol">The protocol to delete. Its <see cref="Protocol.Name" /> determines the target filename.</param>
    public void DeleteProtocol(Protocol protocol)
    {
        var path = Path.Combine(_path, protocol.Name + ".json");
        if (File.Exists(path))
            File.Delete(path);

        Protocols.Remove(protocol);

        Log.Information("Protocol '{Name}' deleted.", protocol.Name);

        ProtocolsChanged?.Invoke();
    }

    /// <summary>
    ///     Flattens a collection of <see cref="ValidationError"/>s (including nested children of
    ///     <see cref="ChildSchemaValidationError"/>) into a compact <c>"Kind at Path; ..."</c>
    ///     string suitable for single-line log output. Each leaf error's default <c>ToString</c>
    ///     renders on multiple lines, which mangles log formatting when joined naively.
    /// </summary>
    private static string FormatValidationErrors(ICollection<ValidationError> errors)
    {
        var parts = new List<string>();
        foreach (var error in errors)
            Flatten(error, parts);
        return string.Join("; ", parts);

        static void Flatten(ValidationError error, List<string> sink)
        {
            if (error is ChildSchemaValidationError child)
            {
                foreach (var nested in child.Errors.Values)
                    foreach (var sub in nested)
                        Flatten(sub, sink);
                return;
            }
            sink.Add($"{error.Kind} at {error.Path}");
        }
    }

    /// <summary>
    ///     Throws if <paramref name="name"/> clashes with another protocol's name in <see cref="Protocols"/>
    ///     or, for protocols not yet tracked, with an existing file on disk in the protocols directory.
    /// </summary>
    /// <param name="protocol">The protocol the name will belong to. Excluded from the in-memory check so re-saves of the same instance are allowed.</param>
    /// <param name="name">The name to validate.</param>
    /// <exception cref="ArgumentException">Thrown when a duplicate name is detected.</exception>
    private void EnsureNameIsUnique(Protocol protocol, string name)
    {
        if (Protocols.Any(other => other != protocol && other.Name == name))
            throw new ArgumentException($"A protocol named '{name}' already exists.");

        var internalPath = Path.Combine(_path, name + ".json");
        if (!Protocols.Contains(protocol) && File.Exists(internalPath))
            throw new ArgumentException($"A protocol file '{name}.json' already exists on disk.");
    }
}
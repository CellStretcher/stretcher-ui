using Avalonia.Input;
using StretcherUI.Models;
using StretcherUI.Services;
using Xunit;

namespace StretcherUI.Tests.Services;

/// <summary>
///     Tests for <see cref="InputHandler" />, covering default bindings,
///     unmapped keys, and live configuration updates. Each test runs against an
///     isolated temporary config directory.
/// </summary>
public class InputHandlerTests : IDisposable
{
    /// <summary>
    ///     Root of the temporary directory created for this test instance.
    /// </summary>
    private readonly string _testDir;

    /// <summary>
    ///     Config manager backing the resolver, pointing at the isolated temp config file.
    /// </summary>
    private readonly ConfigManager _configManager;

    /// <summary>
    ///     Creates an isolated temporary directory and a manager so tests do not
    ///     interfere with each other or the real application config.
    /// </summary>
    public InputHandlerTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), "KeyBindingResolverTests_" + Guid.NewGuid());
        Directory.CreateDirectory(_testDir);
        _configManager = new ConfigManager(Path.Combine(_testDir, "stretcher_ui_config.json"));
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
    ///     Each default keybinding resolves to its expected logical action.
    /// </summary>
    [Theory]
    [InlineData(Key.A, InputAction.MoveLeft)]
    [InlineData(Key.D, InputAction.MoveRight)]
    [InlineData(Key.W, InputAction.MoveForward)]
    [InlineData(Key.S, InputAction.MoveBackward)]
    [InlineData(Key.Q, InputAction.Stretch)]
    [InlineData(Key.E, InputAction.Contract)]
    [InlineData(Key.Space, InputAction.Stop)]
    [InlineData(Key.U, InputAction.CreatePoint)]
    [InlineData(Key.P, InputAction.PauseResumeProtocol)]
    [InlineData(Key.C, InputAction.CancelProtocol)]
    [InlineData(Key.T, InputAction.SetOneHundred)]
    [InlineData(Key.Z, InputAction.GoToOneHundred)]
    public void Resolve_DefaultBinding_ReturnsExpectedAction(Key key, InputAction expected)
    {
        var resolver = new InputHandler(_configManager);

        Assert.Equal(expected, resolver.Resolve(key));
    }

    /// <summary>
    ///     A key that is not bound to anything resolves to null.
    /// </summary>
    [Fact]
    public void Resolve_UnboundKey_ReturnsNull()
    {
        var resolver = new InputHandler(_configManager);

        Assert.Null(resolver.Resolve(Key.F12));
    }

    /// <summary>
    ///     The resolver reads the manager's configuration live, so saving a new binding
    ///     takes effect immediately without recreating the resolver. Saving replaces the
    ///     <see cref="ConfigManager.Config"/> instance, so this also covers instance replacement.
    /// </summary>
    [Fact]
    public void Resolve_AfterConfigSaved_ReflectsNewBinding()
    {
        var resolver = new InputHandler(_configManager);

        Assert.Equal(InputAction.MoveLeft, resolver.Resolve(Key.A));
        Assert.Null(resolver.Resolve(Key.J));

        var updated = _configManager.Config.Clone();
        updated.KeybindMoveLeft = Key.J;
        _configManager.SaveConfig(updated);

        Assert.Equal(InputAction.MoveLeft, resolver.Resolve(Key.J));
        Assert.Null(resolver.Resolve(Key.A));
    }
}

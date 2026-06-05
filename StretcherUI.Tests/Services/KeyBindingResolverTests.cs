using Avalonia.Input;
using StretcherUI.Models;
using StretcherUI.Services;
using Xunit;

namespace StretcherUI.Tests.Services;

/// <summary>
///     Tests for <see cref="KeyBindingResolver" />, covering default bindings,
///     unmapped keys, and live configuration updates.
/// </summary>
public class KeyBindingResolverTests
{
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
    [InlineData(Key.T, InputAction.SetOneHundred)]
    [InlineData(Key.Z, InputAction.GoToOneHundred)]
    public void Resolve_DefaultBinding_ReturnsExpectedAction(Key key, InputAction expected)
    {
        var resolver = new KeyBindingResolver(() => new Config());

        Assert.Equal(expected, resolver.Resolve(key));
    }

    /// <summary>
    ///     A key that is not bound to anything resolves to null.
    /// </summary>
    [Fact]
    public void Resolve_UnboundKey_ReturnsNull()
    {
        var resolver = new KeyBindingResolver(() => new Config());

        Assert.Null(resolver.Resolve(Key.F12));
    }

    /// <summary>
    ///     The resolver reads the configuration live, so rebinding a key takes effect
    ///     immediately without recreating the resolver.
    /// </summary>
    [Fact]
    public void Resolve_AfterConfigChange_ReflectsNewBinding()
    {
        var config = new Config();
        var resolver = new KeyBindingResolver(() => config);

        Assert.Equal(InputAction.MoveLeft, resolver.Resolve(Key.A));
        Assert.Null(resolver.Resolve(Key.J));

        config.KeybindMoveLeft = Key.J;

        Assert.Equal(InputAction.MoveLeft, resolver.Resolve(Key.J));
        Assert.Null(resolver.Resolve(Key.A));
    }

    /// <summary>
    ///     When the provider returns a new Config instance (as ConfigManager does on save),
    ///     the resolver picks up the replacement.
    /// </summary>
    [Fact]
    public void Resolve_WhenProviderReturnsNewInstance_UsesLatest()
    {
        var config = new Config();
        var resolver = new KeyBindingResolver(() => config);

        config = new Config { KeybindStretch = Key.X };

        Assert.Equal(InputAction.Stretch, resolver.Resolve(Key.X));
    }
}

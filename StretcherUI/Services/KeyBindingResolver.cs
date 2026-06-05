using System;
using Avalonia.Input;
using StretcherUI.Models;

namespace StretcherUI.Services;

/// <summary>
///     Translates a physical key press into a logical <see cref="InputAction"/> by
///     checking it against the keybindings configured in <see cref="Config"/>.
/// </summary>
/// <remarks>
///     The configuration is read live through a provider on every call rather than
///     captured once, because <see cref="ConfigManager.SaveConfig"/> reassigns
///     <see cref="ConfigManager.Config"/>. This makes rebinds in Settings take effect
///     immediately without re-subscription.
/// </remarks>
public sealed class KeyBindingResolver
{
    /// <summary>
    ///     Supplies the current configuration each time a key is resolved.
    /// </summary>
    private readonly Func<Config> _configProvider;

    /// <summary>
    ///     Initializes a new instance of the <see cref="KeyBindingResolver"/> class.
    /// </summary>
    /// <param name="configProvider">
    ///     Returns the configuration to resolve against. Invoked on every
    ///     <see cref="Resolve"/> call so the latest keybindings are always used.
    /// </param>
    public KeyBindingResolver(Func<Config> configProvider)
    {
        _configProvider = configProvider;
    }

    /// <summary>
    ///     Resolves a key to its configured <see cref="InputAction"/>.
    /// </summary>
    /// <param name="key">The key that was pressed.</param>
    /// <returns>
    ///     The matching action, or <c>null</c> if the key is not bound.
    /// </returns>
    public InputAction? Resolve(Key key)
    {
        var config = _configProvider();

        if (key == config.KeybindMoveLeft) return InputAction.MoveLeft;
        if (key == config.KeybindMoveRight) return InputAction.MoveRight;
        if (key == config.KeybindMoveForward) return InputAction.MoveForward;
        if (key == config.KeybindMoveBackward) return InputAction.MoveBackward;
        if (key == config.KeybindStretch) return InputAction.Stretch;
        if (key == config.KeybindContract) return InputAction.Contract;
        if (key == config.KeybindStop) return InputAction.Stop;
        if (key == config.KeybindCreatePoint) return InputAction.CreatePoint;
        if (key == config.KeybindSetOneHundred) return InputAction.SetOneHundred;
        if (key == config.KeybindGoToOneHundred) return InputAction.GoToOneHundred;

        return null;
    }
}

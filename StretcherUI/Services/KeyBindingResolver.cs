using Avalonia.Input;
using StretcherUI.Models;

namespace StretcherUI.Services;

/// <summary>
///     Translates a physical key press into a logical <see cref="InputAction"/> by
///     checking it against the keybindings configured in <see cref="Config"/>.
/// </summary>
/// <remarks>
///     The configuration is read live from the <see cref="ConfigManager"/> on every call
///     rather than captured once, because <see cref="ConfigManager.SaveConfig"/> reassigns
///     <see cref="ConfigManager.Config"/>. This makes rebinds in Settings take effect
///     immediately without re-subscription.
/// </remarks>
public sealed class KeyBindingResolver
{
    /// <summary>
    ///     Provides the current configuration to resolve keys against.
    /// </summary>
    private readonly ConfigManager _configManager;

    /// <summary>
    ///     Initializes a new instance of the <see cref="KeyBindingResolver"/> class.
    /// </summary>
    /// <param name="configManager">
    ///     The configuration manager whose live <see cref="ConfigManager.Config"/> supplies
    ///     the keybindings used on every <see cref="Resolve"/> call.
    /// </param>
    public KeyBindingResolver(ConfigManager configManager)
    {
        _configManager = configManager;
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
        var config = _configManager.Config;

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

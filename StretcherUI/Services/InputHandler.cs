using System;
using System.Collections.Generic;
using Avalonia.Input;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using StretcherUI.Models;
using StretcherUI.Models.GamePad;

namespace StretcherUI.Services;

/// <summary>
///     Keyboard and gamepad inputs are resolved to the corresponding logical <see cref="InputAction"/>. If
///     a command is registered fo that action it will be executed, passing along any payload from the input source.
/// </summary>
public sealed class InputHandler
{
    /// <summary>
    ///     Provides the current configuration to resolve keys against.
    /// </summary>
    private readonly ConfigManager _configManager;

    /// <summary>
    ///     Initializes a new instance of the <see cref="InputHandler" /> class.
    /// </summary>
    /// <param name="configManager">
    ///     The configuration manager whose live <see cref="ConfigManager.Config" /> supplies the
    ///     keybindings used to resolve keys.
    /// </param>
    public InputHandler(ConfigManager configManager)
    {
        _configManager = configManager;
    }

    /// <summary>
    ///     Gate returning whether the Home tab is currently active. Set by the view layer; shortcuts
    ///     are triggered only while it returns <c>true</c>. Defaults to never allowing.
    /// </summary>
    public Func<bool> IsHomeTabSelected { get; set; } = () => false;

    /// <summary>
    ///     Gate returning whether any Home-tab overlay is currently visible. Set by the view layer;
    ///     shortcuts are suppressed while it returns <c>true</c>. Defaults to no overlay.
    /// </summary>
    public Func<bool> IsAnyHomeOverlayVisible { get; set; } = () => false;

    /// <summary>
    ///     Gate returning whether a protocol is currently executing. Set by the view layer; while it
    ///     returns <c>true</c> every shortcut except <see cref="InputAction.Stop" />,
    ///     <see cref="InputAction.CreatePoint" />, <see cref="InputAction.PauseResumeProtocol" /> and
    ///     <see cref="InputAction.CancelProtocol" /> is suppressed, so a running protocol cannot be
    ///     disturbed by other inputs while the user can still halt it, capture points, or
    ///     pause/resume/cancel it. Defaults to never blocking.
    /// </summary>
    public Func<bool> IsProtocolRunning { get; set; } = () => false;

    /// <summary>
    ///     Maps each logical <see cref="InputAction" /> to the command registered to handle it.
    /// </summary>
    private Dictionary<InputAction, IRelayCommand> InputHandlers { get; } = new();

    /// <summary>
    ///     Logical actions that must fire only once per physical press.
    /// </summary>
    private static readonly HashSet<InputAction> FireOnceActions =
    [
        InputAction.CreatePoint,
        InputAction.PauseResumeProtocol,
        InputAction.CancelProtocol,
        InputAction.SetOneHundred,
        InputAction.GoToOneHundred,
        InputAction.Stop
    ];

    /// <summary>
    ///     Fire-once actions currently held down.
    /// </summary>
    private readonly HashSet<InputAction> _heldActions = [];

    /// <summary>
    ///     Registers a command for <paramref name="action" /> that takes a typed parameter.
    /// </summary>
    /// <typeparam name="T">The expected type of the command parameter.</typeparam>
    /// <param name="action">The logical action the command handles.</param>
    /// <param name="execute">The operation to run with the validated parameter.</param>
    /// <param name="canExecute">Optional additional guard.</param>
    /// <returns>The created command, also stored in the registry under <paramref name="action" />.</returns>
    public IRelayCommand RegisterCommand<T>(InputAction action, Action<T> execute, Func<bool>? canExecute = null)
    {
        var command = new RelayCommand<object>(
            parameter =>
            {
                if (parameter is T value)
                    execute(value);
            },
            parameter => parameter is T && (canExecute?.Invoke() ?? true));

        InputHandlers[action] = command;
        return command;
    }

    /// <summary>
    ///     Registers a parameterless command for <paramref name="action" />.
    /// </summary>
    /// <param name="action">The logical action the command handles.</param>
    /// <param name="execute">The operation to run.</param>
    /// <param name="canExecute">Optional guard determining whether the command may run.</param>
    /// <returns>The created command, also stored in the registry under <paramref name="action" />.</returns>
    public IRelayCommand RegisterCommand(InputAction action, Action execute, Func<bool>? canExecute = null)
    {
        var command = canExecute is null
            ? new RelayCommand(execute)
            : new RelayCommand(execute, canExecute);

        InputHandlers[action] = command;
        return command;
    }

    /// <summary>
    ///     Registers a command for <paramref name="action" /> that receives the raw payload, which may
    ///     be <c>null</c>. Unlike <see cref="RegisterCommand{T}" />, the command runs for every payload —
    ///     including <c>null</c> — so the handler can branch on it (e.g. a keyboard/button press passes
    ///     <c>null</c> while an analog source passes a magnitude).
    /// </summary>
    /// <param name="action">The logical action the command handles.</param>
    /// <param name="execute">The operation to run with the payload (possibly <c>null</c>).</param>
    /// <param name="canExecute">Optional guard determining whether the command may run.</param>
    /// <returns>The created command, also stored in the registry under <paramref name="action" />.</returns>
    public IRelayCommand RegisterCommand(InputAction action, Action<object?> execute, Func<bool>? canExecute = null)
    {
        var command = new RelayCommand<object?>(execute, _ => canExecute?.Invoke() ?? true);
        InputHandlers[action] = command;
        return command;
    }

    /// <summary>
    ///     Resolves a key to its configured <see cref="InputAction" />.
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
        if (key == config.KeybindPauseResume) return InputAction.PauseResumeProtocol;
        if (key == config.KeybindCancelProtocol) return InputAction.CancelProtocol;
        if (key == config.KeybindSetOneHundred) return InputAction.SetOneHundred;
        if (key == config.KeybindGoToOneHundred) return InputAction.GoToOneHundred;

        return null;
    }

    /// <summary>
    ///     Resolves a controller button to its configured <see cref="InputAction" />.
    /// </summary>
    /// <param name="button">The button that was pressed.</param>
    /// <returns>
    ///     The matching action, or <c>null</c> if the button is unbound.
    /// </returns>
    public InputAction? ResolveButton(ControllerButton button)
    {
        if (button == ControllerButton.None)
            return null;

        var config = _configManager.Config;

        if (button == config.ControllerMoveLeft) return InputAction.MoveLeft;
        if (button == config.ControllerMoveRight) return InputAction.MoveRight;
        if (button == config.ControllerMoveForward) return InputAction.MoveForward;
        if (button == config.ControllerMoveBackward) return InputAction.MoveBackward;
        if (button == config.ControllerStretch) return InputAction.Stretch;
        if (button == config.ControllerContract) return InputAction.Contract;
        if (button == config.ControllerCreatePoint) return InputAction.CreatePoint;
        if (button == config.ControllerPauseResume) return InputAction.PauseResumeProtocol;
        if (button == config.ControllerCancelProtocol) return InputAction.CancelProtocol;
        if (button == config.ControllerSetOneHundred) return InputAction.SetOneHundred;
        if (button == config.ControllerGoToOneHundred) return InputAction.GoToOneHundred;
        if (button == config.ControllerStop) return InputAction.Stop;

        return null;
    }

    /// <summary>
    ///     Resolves a controller stick to its configured <see cref="InputAction" />.
    /// </summary>
    /// <param name="stick">The stick that was deflected.</param>
    /// <returns>
    ///     The matching action, or <c>null</c> if the stick is unbound.
    /// </returns>
    public InputAction? ResolveStick(ControllerStick stick)
    {
        if (stick == ControllerStick.None)
            return null;

        return stick == _configManager.Config.ControllerMoveStick ? InputAction.Move : null;
    }

    /// <summary>
    ///     Resolves a controller trigger to its configured <see cref="InputAction" />.
    /// </summary>
    /// <param name="trigger">The trigger that was pulled.</param>
    /// <returns>
    ///     The matching action, or <c>null</c> if the trigger is unbound.
    /// </returns>
    public InputAction? ResolveTrigger(ControllerTrigger trigger)
    {
        if (trigger == ControllerTrigger.None)
            return null;

        var config = _configManager.Config;

        if (trigger == config.ControllerStretchTrigger) 
            return InputAction.Stretch;
        if (trigger == config.ControllerContractTrigger) 
            return InputAction.Contract;

        return null;
    }

    /// <summary>
    ///     Resolves a key to a logical action and reports its press/release.
    /// </summary>
    /// <param name="key">The key whose state changed.</param>
    /// <param name="isPressed">True on key-down, false on key-up.</param>
    /// <returns>True if the key was bound to an action that ran; otherwise false.</returns>
    public bool TryHandleKey(Key key, bool isPressed)
    {
        var action = Resolve(key);
        return action is not null && TryTrigger(action.Value, isPressed);
    }

    /// <summary>
    ///     Reports a press or release of a logical <see cref="InputAction" />. On a press, the command
    ///     registered for the action is executed with <paramref name="data" /> as its parameter, unless
    ///     the press is gated: it is dropped when the Home tab is inactive or an overlay is visible, and
    ///     while a protocol is running every action except <see cref="InputAction.Stop" />,
    ///     <see cref="InputAction.CreatePoint" />, <see cref="InputAction.PauseResumeProtocol" /> and
    ///     <see cref="InputAction.CancelProtocol" /> is suppressed. A fire-once action already held is
    ///     also suppressed. A release runs no command.
    /// </summary>
    /// <param name="action">The action whose state changed.</param>
    /// <param name="isPressed">True for a press (may execute), false for a release (clears held-state only).</param>
    /// <param name="data">Optional payload forwarded to the command on a press.</param>
    /// <returns>True if a command was found and executed; otherwise false.</returns>
    public bool TryTrigger(InputAction action, bool isPressed, object? data = null)
    {
        // A release never runs a command; it only clears the fire-once held-state.
        if (!isPressed)
        {
            _heldActions.Remove(action);
            return false;
        }

        if (!IsHomeTabSelected() || IsAnyHomeOverlayVisible())
        {
            Log.Verbose("Shortcut for {Action} not executed: Home tab is not active or an overlay is visible.", action);
            return false;
        }
    
        if (action is not (InputAction.Stop or InputAction.CreatePoint or InputAction.PauseResumeProtocol
                or InputAction.CancelProtocol)
            && IsProtocolRunning())
        {
            Log.Verbose("Shortcut {Action} not executed: a protocol is running.", action);
            return false;
        }

        // Fire-once actions fire once per press and stay latched until released.
        var isFireOnce = FireOnceActions.Contains(action);
        if (isFireOnce && _heldActions.Contains(action))
        {
            Log.Verbose("Shortcut {Action} suppressed: already held.", action);
            return false;
        }

        if (!InputHandlers.TryGetValue(action, out var command))
        {
            Log.Debug("Shortcut {Action} not executed: no command registered.", action);
            return false;
        }

        if (!command.CanExecute(data))
        {
            Log.Verbose("Shortcut {Action} not executed: command cannot execute.", action);
            return false;
        }

        if (isFireOnce) 
            _heldActions.Add(action);
        
        command.Execute(data);
        return true;
    }

    /// <summary>
    ///     Clears all held-state, re-arming every fire-once action. Called when the window loses
    ///     activation, where the matching key/button release may never arrive.
    /// </summary>
    public void ReleaseAll() => _heldActions.Clear();
}
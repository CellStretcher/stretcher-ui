using System;
using System.Collections.Generic;
using System.Threading;
using Avalonia.Threading;
using SDL3;
using Serilog;
using StretcherUI.Models;

namespace StretcherUI.Services;

/// <summary>
///     Wraps SDL3 game-controller input. Detects controller connect/disconnect
///     via SDL events and polls the sticks, triggers and buttons each tick,
///     forwarding them to the <see cref="InputHandler" /> as logical actions.
/// </summary>
public sealed class GamePadManager : IDisposable
{
    /// <summary>
    ///     Handle to the currently-open controller, or <see cref="IntPtr.Zero" /> if none.
    /// </summary>
    private IntPtr _gamepad = IntPtr.Zero;

    /// <summary>
    ///     SDL joystick instance id of the open controller, used to match removal events.
    /// </summary>
    private uint _gamepadId;

    /// <summary>
    ///     Polling frequency of the background loop, in hertz.
    /// </summary>
    private const int PollHz = 50;

    /// <summary>
    ///     Delay after a button's initial press before auto-repeat begins, in milliseconds.
    /// </summary>
    private const int ButtonRepeatDelayMs = 500;

    /// <summary>
    ///     Interval between auto-repeat triggers while a button is held, in milliseconds.
    /// </summary>
    private const int ButtonRepeatIntervalMs = 100;

    /// <summary>
    ///     Maps gamepad buttons to the logical action they trigger.
    /// </summary>
    private static readonly Dictionary<SDL.GamepadButton, InputAction> Bindings =
        new()
        {
            [SDL.GamepadButton.DPadLeft] = InputAction.MoveLeft,
            [SDL.GamepadButton.DPadRight] = InputAction.MoveRight,
            [SDL.GamepadButton.DPadUp] = InputAction.MoveForward,
            [SDL.GamepadButton.DPadDown] = InputAction.MoveBackward,
            [SDL.GamepadButton.LeftShoulder] = InputAction.Contract,
            [SDL.GamepadButton.RightShoulder] = InputAction.Stretch,
            [SDL.GamepadButton.South] = InputAction.CreatePoint,
            [SDL.GamepadButton.North] = InputAction.SetOneHundred,
            [SDL.GamepadButton.West] = InputAction.GoToOneHundred,
            [SDL.GamepadButton.East] = InputAction.Stop
        };

    /// <summary>
    ///     Per-button auto-repeat state for currently-held bound buttons: when the button went down and
    ///     when it last triggered, both as <see cref="Environment.TickCount64" /> timestamps.
    /// </summary>
    private readonly Dictionary<SDL.GamepadButton, (long downAt, long lastFired)> _pressedButtons = new();

    /// <summary>
    ///     Minimum left-stick deflection (fraction of full range) before the corresponding action
    ///     is triggered. Filters out resting jitter around the center.
    /// </summary>
    private const float StickDeadzone = 0.001f;

    /// <summary>
    ///     Minimum trigger deflection (fraction of full range) before a stretch/contract is triggered.
    ///     Filters out a resting trigger that does not sit exactly at zero.
    /// </summary>
    private const float TriggerDeadzone = 0.001f;

    /// <summary>
    ///     Input handler to which button, stick and trigger actions are forwarded.
    /// </summary>
    private readonly InputHandler _inputTarget;

    /// <summary>Background thread that initializes SDL and runs the polling loop.</summary>
    private readonly Thread _thread;

    /// <summary>Signals the polling loop to stop; set by <see cref="Dispose" />.</summary>
    private volatile bool _running = true;

    /// <summary>
    ///     Starts the background polling thread, which initializes SDL and then polls
    ///     at <see cref="PollHz" /> Hz.
    /// </summary>
    /// <param name="inputTarget">The input handler to which button, stick and trigger actions are forwarded. </param>
    public GamePadManager(InputHandler inputTarget)
    {
        _inputTarget = inputTarget;
        _thread = new Thread(Run) { IsBackground = true, Name = "GamePadPoll" };
        _thread.Start();
    }

    /// <summary>
    ///     Human-readable name of the connected controller, or <c>null</c> if none.
    /// </summary>
    private string? Name { get; set; }

    /// <summary>
    ///     Raised when a controller is connected, carrying its name. Raised on the background
    ///     polling thread — marshal to the UI thread before touching the UI.
    /// </summary>
    public event EventHandler<string?>? Connected;

    /// <summary>
    ///     Raised when the active controller is disconnected. Raised on the background
    ///     polling thread — marshal to the UI thread before touching the UI.
    /// </summary>
    public event EventHandler? Disconnected;

    /// <summary>
    ///     Background polling loop. SDL requires its event pump/polling to run on the same
    ///     thread that initialized it.
    /// </summary>
    private void Run()
    {
        if (!SDL.Init(SDL.InitFlags.Gamepad))
        {
            Log.Error("Failed to initialize SDL gamepad subsystem: {Error}", SDL.GetError());
            return;
        }

        Log.Information("SDL gamepad subsystem initialized; polling at {Hz} Hz.", PollHz);

        const int interval = 1000 / PollHz;
        while (_running)
        {
            Update();
            Thread.Sleep(interval);
        }

        if (_gamepad != IntPtr.Zero) 
            SDL.CloseGamepad(_gamepad);
        
        SDL.Quit();
    }

    /// <summary>
    ///     Pumps the SDL event queue — applying controller connect/disconnect and
    ///     button down/up events — then refreshes the polled stick and trigger state.
    ///     Called only by the background <see cref="Run" /> loop.
    /// </summary>
    private void Update()
    {
        // Draining the queue also pumps SDL, which refreshes controller state.
        while (SDL.PollEvent(out var e))
        {
            switch ((SDL.EventType)e.Type)
            {
                case SDL.EventType.GamepadAdded when _gamepad == IntPtr.Zero:
                    Open(e.GDevice.Which);
                    break;

                case SDL.EventType.GamepadRemoved when e.GDevice.Which == _gamepadId:
                    Close();
                    break;
            }
        }

        if (_gamepad == IntPtr.Zero)
            return;

        var leftX = SDL.GetGamepadAxis(_gamepad, SDL.GamepadAxis.LeftX);
        var leftY = SDL.GetGamepadAxis(_gamepad, SDL.GamepadAxis.LeftY);
        var leftTrigger = SDL.GetGamepadAxis(_gamepad, SDL.GamepadAxis.LeftTrigger);
        var rightTrigger = SDL.GetGamepadAxis(_gamepad, SDL.GamepadAxis.RightTrigger);

        ForwardStick(leftX, leftY, InputAction.Move);
        ForwardTrigger(leftTrigger, InputAction.Stretch);
        ForwardTrigger(rightTrigger, InputAction.Contract);
        PollButtons();
    }

    /// <summary>
    ///     Forwards a single trigger as <paramref name="action" /> if it is deflected past the deadzone,
    ///     rescaling [deadzone, max] onto a [0, 1] magnitude so the action starts cleanly from zero.
    /// </summary>
    private void ForwardTrigger(float raw, InputAction action)
    {
        const float deadzone = SDL.JoystickAxisMax * TriggerDeadzone;
        if (raw < deadzone)
            return;

        var magnitude = (raw - deadzone) / (SDL.JoystickAxisMax - deadzone);
        _inputTarget.TryTrigger(action, true, magnitude);
    }

    /// <summary>
    ///     Polls every bound button and reports edges and auto-repeat to the input handler. A button
    ///     fires once on press, then repeats after <see cref="ButtonRepeatDelayMs" /> every
    ///     <see cref="ButtonRepeatIntervalMs" /> while pressed.
    /// </summary>
    private void PollButtons()
    {
        var now = Environment.TickCount64;
        foreach (var (button, action) in Bindings)
        {
            var pressed = SDL.GetGamepadButton(_gamepad, button);
            var wasPressed = _pressedButtons.TryGetValue(button, out var state);
            
            // rising edge: fire and start the repeat clock
            if (pressed && !wasPressed)
            {
                Trigger(action, true);
                _pressedButtons[button] = (now, now);
            }
            // still held: fire on the auto-repeat interval
            else if (pressed)
            {
                if (now - state.downAt < ButtonRepeatDelayMs ||
                    now - state.lastFired < ButtonRepeatIntervalMs) 
                    continue;
                
                Trigger(action, true);
                _pressedButtons[button] = (state.downAt, now);
            }
            // falling edge: report release and remove held state
            else if (wasPressed)
            {
                Trigger(action, false);
                _pressedButtons.Remove(button);
            }
        }
    }

    /// <summary>
    ///     Forwards an input edge to the handler on the UI thread. Button-driven commands may touch
    ///     bound UI state (e.g. showing the 100% overlay), therefore they are marshaled rather than run on the
    ///     polling thread.
    /// </summary>
    private void Trigger(InputAction action, bool isPressed)
        => Dispatcher.UIThread.Post(() => _inputTarget.TryTrigger(action, isPressed));

    /// <summary>
    ///     Forwards a stick as <paramref name="action" /> if it is deflected past the deadzone, carrying
    ///     the (rescaled) x, y axes as the payload.
    /// </summary>
    private void ForwardStick(float x, float y, InputAction action)
    {
        const float deadzone = SDL.JoystickAxisMax * StickDeadzone;

        // Per-axis deadzone: snap a near-center axis to exactly zero so that single-axis movements stay clean
        if (Math.Abs(x) < deadzone) 
            x = 0;
        if (Math.Abs(y) < deadzone) 
            y = 0;
        if (x == 0 && y == 0)
            return;

        // Radial rescale: mapping of the magnitude from [deadzone, max] onto [0, 1] and applying
        // the same factor to both axes to preserve direction.
        var magnitude = MathF.Sqrt(x * x + y * y);
        var scale = (magnitude - deadzone) / (SDL.JoystickAxisMax - deadzone) / magnitude;
        x *= scale;
        y *= scale;

        _inputTarget.TryTrigger(action, true, (x, y));
    }

    /// <summary>
    ///     Opens the controller with the given instance id.
    /// </summary>
    private void Open(uint instanceId)
    {
        var handle = SDL.OpenGamepad(instanceId);
        if (handle == IntPtr.Zero)
        {
            Log.Warning("Failed to open gamepad {Id}: {Error}", instanceId, SDL.GetError());
            return;
        }

        _gamepad = handle;
        _gamepadId = instanceId;
        Name = SDL.GetGamepadName(handle);
        Log.Information("Controller connected: {Name} (id {Id}).", Name, instanceId);
        Connected?.Invoke(this, Name);
    }

    /// <summary>
    ///     Closes the active controller and resets state.
    /// </summary>
    private void Close()
    {
        Log.Information("Controller disconnected: {Name} (id {Id}).", Name, _gamepadId);

        // Report a release for any button still held at disconnect so the
        // handler does not keep a fire-once action latched
        foreach (var button in _pressedButtons.Keys)
            Trigger(Bindings[button], false);
        _pressedButtons.Clear();

        SDL.CloseGamepad(_gamepad);
        _gamepad = IntPtr.Zero;
        _gamepadId = 0;
        Name = null;
        Disconnected?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Stops the polling loop and waits for the background thread to close the controller and shut down SDL.
    /// </summary>
    public void Dispose()
    {
        _running = false;
        _thread.Join();
    }
}

using System;
using System.Collections.Generic;
using System.Threading;
using Avalonia.Threading;
using SDL3;
using Serilog;
using StretcherUI.Models;
using StretcherUI.Models.GamePad;

namespace StretcherUI.Services;

/// <summary>
///     Wraps SDL3 game-controller input. Detects controller connect/disconnect
///     via SDL events and polls the sticks, triggers and buttons each tick,
///     resolving them against the live configuration and forwarding the resulting
///     logical actions to the <see cref="InputHandler" />.
/// </summary>
public class GamePadManager : IDisposable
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
    ///     Maps each SDL gamepad button to the project-local <see cref="ControllerButton" /> it
    ///     represents. Polled buttons are resolved against the configuration via these tokens, keeping
    ///     SDL types contained to this class.
    /// </summary>
    private static readonly (SDL.GamepadButton Sdl, ControllerButton Mapped)[] ButtonMap =
    [
        (SDL.GamepadButton.DPadLeft, ControllerButton.Left),
        (SDL.GamepadButton.DPadRight, ControllerButton.Right),
        (SDL.GamepadButton.DPadUp, ControllerButton.Up),
        (SDL.GamepadButton.DPadDown, ControllerButton.Down),
        (SDL.GamepadButton.LeftShoulder, ControllerButton.LB),
        (SDL.GamepadButton.RightShoulder, ControllerButton.RB),
        (SDL.GamepadButton.South, ControllerButton.A),
        (SDL.GamepadButton.East, ControllerButton.B),
        (SDL.GamepadButton.West, ControllerButton.X),
        (SDL.GamepadButton.North, ControllerButton.Y),
        (SDL.GamepadButton.Back, ControllerButton.Back),
        (SDL.GamepadButton.Guide, ControllerButton.Guide),
        (SDL.GamepadButton.Start, ControllerButton.Start),
        (SDL.GamepadButton.LeftStick, ControllerButton.LSB),
        (SDL.GamepadButton.RightStick, ControllerButton.RSB)
    ];

    /// <summary>
    ///     Maps each project-local <see cref="ControllerStick" /> to its SDL x/y axis pair.
    /// </summary>
    private static readonly (ControllerStick Stick, SDL.GamepadAxis X, SDL.GamepadAxis Y)[] StickMap =
    [
        (ControllerStick.LS, SDL.GamepadAxis.LeftX, SDL.GamepadAxis.LeftY),
        (ControllerStick.RS, SDL.GamepadAxis.RightX, SDL.GamepadAxis.RightY)
    ];

    /// <summary>
    ///     Maps each project-local <see cref="ControllerTrigger" /> to its SDL axis.
    /// </summary>
    private static readonly (ControllerTrigger Trigger, SDL.GamepadAxis Axis)[] TriggerMap =
    [
        (ControllerTrigger.LT, SDL.GamepadAxis.LeftTrigger),
        (ControllerTrigger.RT, SDL.GamepadAxis.RightTrigger)
    ];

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
    ///     Input handler that resolves controls to actions and to which button, stick and trigger
    ///     actions are forwarded.
    /// </summary>
    private readonly InputHandler _inputTarget;

    /// <summary>
    ///     Background thread that initializes SDL and runs the polling loop.
    /// </summary>
    private readonly Thread _thread;

    /// <summary>
    ///     Signals the polling loop to stop; set by <see cref="Dispose" />.
    /// </summary>
    private bool _running = true;

    /// <summary>
    ///     The control kind currently being captured for a binding, or <see cref="ControllerInputType.None" />
    ///     when inputs should drive their bound actions normally.
    /// </summary>
    private ControllerInputType _controllerInputType = ControllerInputType.None;

    /// <summary>
    ///     Starts the background polling thread, which initializes SDL and then polls
    ///     at <see cref="PollHz" /> Hz.
    /// </summary>
    /// <param name="inputTarget">The input handler used to resolve and forward controller actions. </param>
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
    ///     Whether a controller is currently connected.
    /// </summary>
    public bool IsConnected => _gamepad != IntPtr.Zero;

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
    ///     Raised on the UI thread with the next pressed button while capturing a button binding.
    /// </summary>
    public event Action<ControllerButton>? ButtonCaptured;

    /// <summary>
    ///     Raised on the UI thread with the next deflected stick while capturing a stick binding.
    /// </summary>
    public event Action<ControllerStick>? StickCaptured;

    /// <summary>
    ///     Raised on the UI thread with the next pulled trigger while capturing a trigger binding.
    /// </summary>
    public event Action<ControllerTrigger>? TriggerCaptured;

    /// <summary>
    ///     Begins capturing the next physical control of the given <paramref name="kind" />.
    /// </summary>
    /// <param name="kind">The control kind to capture.</param>
    public void BeginCapture(ControllerInputType kind) => _controllerInputType = kind;

    /// <summary>
    ///     Ends any in-progress capture, restoring normal action forwarding.
    /// </summary>
    public void EndCapture() => _controllerInputType = ControllerInputType.None;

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

        // While capturing a binding, swallow inputs and report the raw control instead.
        if (_controllerInputType != ControllerInputType.None)
        {
            PollCapture();
            return;
        }

        foreach (var (stick, x, y) in StickMap)
            ForwardStick(stick, x, y);
        foreach (var (trigger, axis) in TriggerMap)
            ForwardTrigger(trigger, axis);
        PollButtons();
    }

    /// <summary>
    ///     Reports the first matching physical control to the corresponding capture event
    ///     (on the UI thread) and ends the capture.
    /// </summary>
    private void PollCapture()
    {
        switch (_controllerInputType)
        {
            case ControllerInputType.Button:
                foreach (var (sdl, mapped) in ButtonMap)
                {
                    if (!SDL.GetGamepadButton(_gamepad, sdl))
                        continue;
                    EndCapture();
                    Dispatcher.UIThread.Post(() => ButtonCaptured?.Invoke(mapped));
                    return;
                }

                break;

            case ControllerInputType.Stick:
                const float stickDeadzone = SDL.JoystickAxisMax * StickDeadzone;
                foreach (var (stick, x, y) in StickMap)
                {
                    float dx = SDL.GetGamepadAxis(_gamepad, x);
                    float dy = SDL.GetGamepadAxis(_gamepad, y);
                    if (MathF.Sqrt(dx * dx + dy * dy) < stickDeadzone)
                        continue;
                    EndCapture();
                    Dispatcher.UIThread.Post(() => StickCaptured?.Invoke(stick));
                    return;
                }

                break;

            case ControllerInputType.Trigger:
                const float triggerDeadzone = SDL.JoystickAxisMax * TriggerDeadzone;
                foreach (var (trigger, axis) in TriggerMap)
                {
                    if (SDL.GetGamepadAxis(_gamepad, axis) < triggerDeadzone)
                        continue;
                    EndCapture();
                    Dispatcher.UIThread.Post(() => TriggerCaptured?.Invoke(trigger));
                    return;
                }

                break;
        }
    }

    /// <summary>
    ///     Forwards a single trigger as its configured action if it is deflected past the deadzone,
    ///     rescaling [deadzone, max] onto a [0, 1] magnitude so the action starts cleanly from zero.
    /// </summary>
    private void ForwardTrigger(ControllerTrigger trigger, SDL.GamepadAxis axis)
    {
        var action = _inputTarget.ResolveTrigger(trigger);
        if (action is null)
            return;

        float raw = SDL.GetGamepadAxis(_gamepad, axis);
        const float deadzone = SDL.JoystickAxisMax * TriggerDeadzone;
        if (raw < deadzone)
            return;

        var magnitude = (raw - deadzone) / (SDL.JoystickAxisMax - deadzone);
        _inputTarget.TryTrigger(action.Value, true, magnitude);
    }

    /// <summary>
    ///     Polls every bound button and reports edges and auto-repeat to the input handler. A button
    ///     fires once on press, then repeats after <see cref="ButtonRepeatDelayMs" /> every
    ///     <see cref="ButtonRepeatIntervalMs" /> while pressed.
    /// </summary>
    private void PollButtons()
    {
        var now = Environment.TickCount64;
        foreach (var (sdlButton, mapped) in ButtonMap)
        {
            var pressed = SDL.GetGamepadButton(_gamepad, sdlButton);
            var wasPressed = _pressedButtons.TryGetValue(sdlButton, out var state);

            // rising edge: fire and start the repeat clock
            if (pressed && !wasPressed)
            {
                TriggerButton(mapped, true);
                _pressedButtons[sdlButton] = (now, now);
            }
            // still held: fire on the auto-repeat interval
            else if (pressed)
            {
                if (now - state.downAt < ButtonRepeatDelayMs ||
                    now - state.lastFired < ButtonRepeatIntervalMs)
                    continue;

                TriggerButton(mapped, true);
                _pressedButtons[sdlButton] = (state.downAt, now);
            }
            // falling edge: report release and remove held state
            else if (wasPressed)
            {
                TriggerButton(mapped, false);
                _pressedButtons.Remove(sdlButton);
            }
        }
    }

    /// <summary>
    ///     Resolves a button to its configured action and forwards the edge to the handler on the UI
    ///     thread. Button-driven commands may touch bound UI state (e.g. showing the 100% overlay),
    ///     therefore they are marshaled rather than run on the polling thread. Unbound buttons are
    ///     ignored.
    /// </summary>
    private void TriggerButton(ControllerButton button, bool isPressed)
    {
        var action = _inputTarget.ResolveButton(button);
        if (action is null)
            return;

        Dispatcher.UIThread.Post(() => _inputTarget.TryTrigger(action.Value, isPressed));
    }

    /// <summary>
    ///     Forwards a stick as its configured action if it is deflected past the deadzone, carrying
    ///     the (rescaled) x, y axes as the payload.
    /// </summary>
    private void ForwardStick(ControllerStick stick, SDL.GamepadAxis xAxis, SDL.GamepadAxis yAxis)
    {
        var action = _inputTarget.ResolveStick(stick);
        if (action is null)
            return;

        float x = SDL.GetGamepadAxis(_gamepad, xAxis);
        float y = SDL.GetGamepadAxis(_gamepad, yAxis);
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

        _inputTarget.TryTrigger(action.Value, true, (x, y));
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
            TriggerButton(MapButton(button), false);
        _pressedButtons.Clear();

        SDL.CloseGamepad(_gamepad);
        _gamepad = IntPtr.Zero;
        _gamepadId = 0;
        Name = null;
        Disconnected?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Maps an SDL button back to its project-local <see cref="ControllerButton" />, or
    ///     <see cref="ControllerButton.None" /> if it is not a tracked button.
    /// </summary>
    private static ControllerButton MapButton(SDL.GamepadButton button)
    {
        foreach (var (sdl, mapped) in ButtonMap)
            if (sdl == button)
                return mapped;

        return ControllerButton.None;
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

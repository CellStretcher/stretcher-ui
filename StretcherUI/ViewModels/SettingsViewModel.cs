using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using Avalonia.Input;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using Serilog.Events;
using Stretcher.Manager;
using Stretcher.Models;
using StretcherUI.Models;
using StretcherUI.Models.GamePad;
using StretcherUI.Services;
using StretcherUI.Util;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides state and behavior for the settings tab content.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    /// <summary>
    ///     Application-wide shared context used for saving config to disk.
    /// </summary>
    private readonly SharedContext _appContext;

    /// <summary>
    ///     Actions that reset each settings item to the current <c>_tmp*</c> values.
    /// </summary>
    private readonly List<Action> _resetActions = [];

    /// <summary>
    ///     Holds the shortcut currently targeted by the keybind capture overlay.
    /// </summary>
    private ShortcutItemViewModel? _activeShortcut;

    /// <summary>
    ///     Backing field for <see cref="HasInvalidFields"/>.
    /// </summary>
    private bool _hasInvalidFields;

    /// <summary>
    ///     Tracks whether any field has been changed since the last save or restore.
    /// </summary>
    private bool _hasUnsavedChanges;

    /// <summary>
    ///     Tracks whether any danger-zone field has been changed since the last save or restore.
    /// </summary>
    private bool _hasDangerUnsavedChanges;

    /// <summary>
    ///     Backing field for <see cref="IsDangerConfirmInProgress"/>.
    /// </summary>
    private bool _isDangerConfirmInProgress;

    /// <summary>
    ///     Tracks whether keybind capture mode is active.
    /// </summary>
    private bool _isBindingInProgress;

    /// <summary>
    ///     The input source the capture overlay is currently listening to.
    /// </summary>
    private BindingMode _bindingMode = BindingMode.None;

    /// <summary>
    ///     Provides controller capture for binding controller shortcuts.
    /// </summary>
    private readonly GamePadManager _gamePadManager;

    /// <summary>
    ///     Working copy of the UI config that accumulates unsaved edits.
    /// </summary>
    private Config _tmpConfig;

    /// <summary>
    ///     Working copy of the stretcher config that accumulates unsaved edits.
    /// </summary>
    private StretcherConfig _tmpStretcherConfig;

    /// <summary>
    ///     Initializes settings collections and wires each item to its backing config value.
    /// </summary>
    public SettingsViewModel(SharedContext appContext)
    {
        _appContext = appContext;
        _tmpConfig = CopyConfig(appContext.ConfigManager.Config);
        _tmpStretcherConfig = CopyStretcherConfig(appContext.StretcherConfigManager.StretcherConfig);

        StretcherSafeSettings =
        [
            MakeToggle(
                "Always Keep POI Centered",
                "Default to the keeps POI centered setting during stretching.",
                () => _tmpConfig.AlwaysStretchBalanced,
                v => _tmpConfig.AlwaysStretchBalanced = v),
            MakeToggle(
                "Allow Asymmetric Completion",
                "Allows left and right arm movements to finish at different times.",
                () => _tmpStretcherConfig.AllowAsymmetricCompletion,
                v => _tmpStretcherConfig.AllowAsymmetricCompletion = v),
            MakeToggle(
                "Auto Correct Invalid Movements",
                "Automatically corrects movements outside valid ranges.",
                () => _tmpStretcherConfig.AutoCorrectInvalidMovements,
                v => _tmpStretcherConfig.AutoCorrectInvalidMovements = v),
            MakeText(
                "Default Rotation",
                "Default rotation of the stretcher.",
                () => _tmpConfig.DefaultRotation.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed is >= 0 and <= 360, parsed => _tmpConfig.DefaultRotation = parsed),
                "°"),
            MakeText(
                "Default Step Size",
                "Default movement and stretch step size.",
                () => _tmpConfig.DefaultStepSize.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed > 0, parsed => _tmpConfig.DefaultStepSize = parsed)),
            MakeText(
                "Default Speed",
                "Default operation speed in percentage.",
                () => _tmpConfig.DefaultSpeed.ToString(CultureInfo.InvariantCulture),
                value => TryApplyFloat(value, parsed => parsed is >= 0 and <= 100, parsed => _tmpConfig.DefaultSpeed = parsed),
            "%"),
            MakeText(
                "Default Speed",
                "Default operation speed in milliseconds.",
                () => _tmpConfig.DefaultSpeedMs.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0, parsed => _tmpConfig.DefaultSpeedMs = parsed),
                "ms"),
        ];

        StretcherDangerSettings =
        [
            MakeDangerText(
                "Left Arm X Max",
                "Maximum X position limit for the left arm.",
                () => _tmpStretcherConfig.LeftArmXMax.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.LeftArmXMax = parsed)),
            MakeDangerText(
                "Left Arm X Min",
                "Minimum X position limit for the left arm.",
                () => _tmpStretcherConfig.LeftArmXMin.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.LeftArmXMin = parsed)),
            MakeDangerText(
                "Right Arm X Max",
                "Maximum X position limit for the right arm.",
                () => _tmpStretcherConfig.RightArmXMax.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.RightArmXMax = parsed)),
            MakeDangerText(
                "Right Arm X Min",
                "Minimum X position limit for the right arm.",
                () => _tmpStretcherConfig.RightArmXMin.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.RightArmXMin = parsed)),
            MakeDangerText(
                "Y Max",
                "Upper limit for the Y axis.",
                () => _tmpStretcherConfig.YMax.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.YMax = parsed)),
            MakeDangerText(
                "Y Min",
                "Lower limit for the Y axis.",
                () => _tmpStretcherConfig.YMin.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.YMin = parsed)),
            MakeDangerText(
                "Y Axis Max Speed",
                "Percentage of the maximum speed allowed for Y axis movements.",
                () => ToInvariantFloat(_tmpStretcherConfig.YAxisMaxSpeedPercentage),
                value => TryApplyFloat(value, parsed => parsed is >= 0.01f and <= 100f,
                    parsed => _tmpStretcherConfig.YAxisMaxSpeedPercentage = parsed),
                "%"),
            MakeDangerText(
                "Min Distance Between Arm Mounts",
                "Minimum allowed distance between both arm mounts.",
                () => _tmpStretcherConfig.MinDistanceBetweenArmMounts.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.MinDistanceBetweenArmMounts = parsed)),
            MakeDangerText(
                "Micrometers Per Step",
                "Number of micrometers per step.",
                () => ToInvariantFloat(_tmpStretcherConfig.MicrometersPerStep),
                value => TryApplyFloat(value, parsed => parsed > 0,
                    parsed => _tmpStretcherConfig.MicrometersPerStep = parsed),
                "µm"),
            MakeDangerText(
                "Gap Between Arms Range",
                "Distance between both arm ranges in micrometers.",
                () => ToInvariantFloat(_tmpStretcherConfig.GapBetweenArmsRange),
                value => TryApplyFloat(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.GapBetweenArmsRange = parsed),
                "µm"),
            MakeDangerText(
                "Gap Threshold",
                "Threshold for the arm gap in micrometers.",
                () => ToInvariantFloat(_tmpStretcherConfig.GapThreshold),
                value => TryApplyFloat(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.GapThreshold = parsed),
                "µm"),
            MakeDangerText(
                "Left Membrane Bracket Size",
                "Left membrane bracket size in micrometers.",
                () => ToInvariantFloat(_tmpStretcherConfig.LeftMembraneBracketSize),
                value => TryApplyFloat(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.LeftMembraneBracketSize = parsed),
                "µm"),
            MakeDangerText(
                "Right Membrane Bracket Size",
                "Right membrane bracket size in micrometers.",
                () => ToInvariantFloat(_tmpStretcherConfig.RightMembraneBracketSize),
                value => TryApplyFloat(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.RightMembraneBracketSize = parsed),
                "µm"),
            MakeDangerText(
                "Firmware Linear Mode Speed Offset",
                "Linear-mode speed offset used by firmware.",
                () => _tmpStretcherConfig.FirmwareLinearModeSpeedOffset.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.FirmwareLinearModeSpeedOffset = parsed)),
            MakeDangerText(
                "Firmware Sinusoidal Mode Speed Offset",
                "Sinusoidal-mode max speed offset used by firmware.",
                () => _tmpStretcherConfig.FirmwareSinusoidalModeSpeedOffset.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.FirmwareSinusoidalModeSpeedOffset = parsed)),
            MakeDangerText(
                "Firmware Overflow Value",
                "Critical firmware overflow value.",
                () => _tmpStretcherConfig.FirmwareOverflowValue.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed > 0,
                    parsed => _tmpStretcherConfig.FirmwareOverflowValue = parsed)),
            MakeDangerText(
                "Firmware Min Step Time",
                "Minimum firmware time per movement step.",
                () => ToInvariantFloat(_tmpStretcherConfig.FirmwareMinStepTime),
                value => TryApplyFloat(value, parsed => parsed > 0,
                    parsed => _tmpStretcherConfig.FirmwareMinStepTime = parsed)),
            MakeDangerText(
                "Firmware Time Base",
                "Firmware motion profile time base constant.",
                () => ToInvariantFloat(_tmpStretcherConfig.FirmwareTimeBase),
                value => TryApplyFloat(value, parsed => parsed > 0,
                    parsed => _tmpStretcherConfig.FirmwareTimeBase = parsed)),
            MakeDangerDropdown(
                "Operating Mode",
                string.Join(Environment.NewLine, new List<string>
                {
                    "The operating mode determines how the application interacts",
                    "with the stretcher device. If Normal mode is selected, the",
                    "application will attempt to connect to the physical device.",
                    "Debug mode allows using the application without a physical",
                    "device, with all operations executed immediately. Mock mode",
                    "is similar to Debug but simulates all operations as closely ",
                    "as possible to the real behavior."
                }),
                [nameof(OperatingMode.Normal), nameof(OperatingMode.Debug), nameof(OperatingMode.Mock)],
                () => _tmpConfig.OperatingMode.ToString(),
                value => _tmpConfig.OperatingMode = Enum.Parse<OperatingMode>(value)),
            MakeDangerDropdown(
                "Minimum Log Level",
                "Controls how much detail is written to the log files.",
                [nameof(LogEventLevel.Verbose), nameof(LogEventLevel.Debug), nameof(LogEventLevel.Information),
                 nameof(LogEventLevel.Warning), nameof(LogEventLevel.Error), nameof(LogEventLevel.Fatal)],
                () => _tmpConfig.MinimumLogLevel.ToString(),
                value => _tmpConfig.MinimumLogLevel = Enum.Parse<LogEventLevel>(value))
        ];

        Shortcuts =
        [
            MakeShortcut("Move Left", "Moves the stretcher to the left.",
                () => _tmpConfig.KeybindMoveLeft, v => _tmpConfig.KeybindMoveLeft = v,
                () => _tmpConfig.ControllerMoveLeft, v => _tmpConfig.ControllerMoveLeft = v),
            MakeShortcut("Move Right", "Moves the stretcher to the right.",
                () => _tmpConfig.KeybindMoveRight, v => _tmpConfig.KeybindMoveRight = v,
                () => _tmpConfig.ControllerMoveRight, v => _tmpConfig.ControllerMoveRight = v),
            MakeShortcut("Move Forward", "Moves the stretcher forward.",
                () => _tmpConfig.KeybindMoveForward, v => _tmpConfig.KeybindMoveForward = v,
                () => _tmpConfig.ControllerMoveForward, v => _tmpConfig.ControllerMoveForward = v),
            MakeShortcut("Move Backward", "Moves the stretcher backward.",
                () => _tmpConfig.KeybindMoveBackward, v => _tmpConfig.KeybindMoveBackward = v,
                () => _tmpConfig.ControllerMoveBackward, v => _tmpConfig.ControllerMoveBackward = v),
            MakeStickShortcut("Move (Stick)", "Move the stretcher freely using the stick.",
                () => _tmpConfig.ControllerMoveStick, v => _tmpConfig.ControllerMoveStick = v),
            MakeShortcut("Stretch", "Starts the stretching process.",
                () => _tmpConfig.KeybindStretch, v => _tmpConfig.KeybindStretch = v,
                () => _tmpConfig.ControllerStretch, v => _tmpConfig.ControllerStretch = v),
            MakeShortcut("Contract", "Starts the contraction process.",
                () => _tmpConfig.KeybindContract, v => _tmpConfig.KeybindContract = v,
                () => _tmpConfig.ControllerContract, v => _tmpConfig.ControllerContract = v),
            MakeTriggerShortcut("Stretch (Trigger)", "Stretch while the trigger is pulled.",
                () => _tmpConfig.ControllerStretchTrigger, v => _tmpConfig.ControllerStretchTrigger = v),
            MakeTriggerShortcut("Contract (Trigger)", "Contract while the trigger is pulled.",
                () => _tmpConfig.ControllerContractTrigger, v => _tmpConfig.ControllerContractTrigger = v),
            MakeShortcut("Create Point", "Create a new point at the current position.",
                () => _tmpConfig.KeybindCreatePoint, v => _tmpConfig.KeybindCreatePoint = v,
                () => _tmpConfig.ControllerCreatePoint, v => _tmpConfig.ControllerCreatePoint = v),
            MakeShortcut("Pause/Resume the active Protocol", "Pause or resume the running protocol.",
                () => _tmpConfig.KeybindPauseResume, v => _tmpConfig.KeybindPauseResume = v,
                () => _tmpConfig.ControllerPauseResume, v => _tmpConfig.ControllerPauseResume = v),
            MakeShortcut("Cancel the active Protocol", "Cancel the running protocol after the current step.",
                () => _tmpConfig.KeybindCancelProtocol, v => _tmpConfig.KeybindCancelProtocol = v,
                () => _tmpConfig.ControllerCancelProtocol, v => _tmpConfig.ControllerCancelProtocol = v),
            MakeShortcut("Set 100%", "Set the current gap as 100%.",
                () => _tmpConfig.KeybindSetOneHundred, v => _tmpConfig.KeybindSetOneHundred = v,
                () => _tmpConfig.ControllerSetOneHundred, v => _tmpConfig.ControllerSetOneHundred = v),
            MakeShortcut("Go to 100%", "Go to the set gap of 100%",
                () => _tmpConfig.KeybindGoToOneHundred, v => _tmpConfig.KeybindGoToOneHundred = v,
                () => _tmpConfig.ControllerGoToOneHundred, v => _tmpConfig.ControllerGoToOneHundred = v),
            MakeShortcut("Stop", "Stops the stretcher instantly.\nReinitialization may be required afterwards.",
                () => _tmpConfig.KeybindStop, v => _tmpConfig.KeybindStop = v,
                () => _tmpConfig.ControllerStop, v => _tmpConfig.ControllerStop = v),
        ];

        _gamePadManager = appContext.GamePadManager;
        _gamePadManager.ButtonCaptured += OnControllerButtonCaptured;
        _gamePadManager.StickCaptured += OnControllerStickCaptured;
        _gamePadManager.TriggerCaptured += OnControllerTriggerCaptured;

        foreach (var item in StretcherSafeSettings.Concat(StretcherDangerSettings))
            item.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(ConfigItemViewModel.IsInvalid))
                    UpdateHasInvalidFields();
            };

        SaveCommand = new RelayCommand(ExecuteSave, () => !HasInvalidFields && _hasUnsavedChanges);
        RestoreCommand = new RelayCommand(ExecuteRestore);
        ConfirmDangerSaveCommand = new RelayCommand(ExecuteConfirmedSave);
        CancelDangerSaveCommand = new RelayCommand(() => IsDangerConfirmInProgress = false);
    }

    /// <summary>
    ///     The toggle-based device settings shown in the Stretcher section.
    /// </summary>
    public ObservableCollection<ConfigItemViewModel> StretcherSafeSettings { get; }

    /// <summary>
    ///     All non-toggle device settings shown in the danger zone.
    /// </summary>
    public ObservableCollection<ConfigItemViewModel> StretcherDangerSettings { get; }

    /// <summary>
    ///     The configurable shortcut entries shown in the Shortcuts column.
    /// </summary>
    public ObservableCollection<ShortcutItemViewModel> Shortcuts { get; }

    /// <summary>
    ///     Indicates whether any settings field currently contains an invalid value.
    /// </summary>
    public bool HasInvalidFields
    {
        get => _hasInvalidFields;
        private set => SetProperty(ref _hasInvalidFields, value);
    }

    /// <summary>
    ///     Saves the working config copies to disk.
    /// </summary>
    public IRelayCommand SaveCommand { get; }

    /// <summary>
    ///     Resets all fields to the last saved values and clears any invalid state.
    /// </summary>
    public IRelayCommand RestoreCommand { get; }

    /// <summary>
    ///     Confirms and executes the save after the danger-zone confirmation overlay is accepted.
    /// </summary>
    public IRelayCommand ConfirmDangerSaveCommand { get; }

    /// <summary>
    ///     Dismisses the danger-zone confirmation overlay without saving.
    /// </summary>
    public IRelayCommand CancelDangerSaveCommand { get; }

    /// <summary>
    ///     Indicates whether the danger-zone save confirmation overlay is currently shown.
    /// </summary>
    public bool IsDangerConfirmInProgress
    {
        get => _isDangerConfirmInProgress;
        private set
        {
            if (SetProperty(ref _isDangerConfirmInProgress, value))
                OnPropertyChanged(nameof(IsAnyOverlayVisible));
        }
    }

    /// <summary>
    ///     Indicates whether the shortcut capture overlay is currently active.
    /// </summary>
    public bool IsBindingInProgress
    {
        get => _isBindingInProgress;
        private set
        {
            if (SetProperty(ref _isBindingInProgress, value))
                OnPropertyChanged(nameof(IsAnyOverlayVisible));
        }
    }

    /// <summary>
    ///     True when any overlay is visible. Used to apply the blur effect to main content.
    /// </summary>
    public bool IsAnyOverlayVisible => IsBindingInProgress || IsDangerConfirmInProgress;

    /// <summary>
    ///     The shortcut entry that is currently waiting for the next key press.
    /// </summary>
    private ShortcutItemViewModel? ActiveShortcut
    {
        get => _activeShortcut;
        set => SetProperty(ref _activeShortcut, value);
    }

    /// <summary>
    ///     Title shown on the capture overlay, reflecting the current capture source.
    /// </summary>
    public string BindingPromptTitle => _bindingMode switch
    {
        BindingMode.Keyboard => "Press any Key",
        BindingMode.Controller => ActiveShortcut?.Controller switch
        {
            ControllerInputType.Stick => "Move a Stick",
            ControllerInputType.Trigger => "Pull a Trigger",
            _ => "Press a Button"
        },
        _ => string.Empty
    };

    /// <summary>
    ///     Hint shown on the capture overlay, reflecting the current capture source.
    /// </summary>
    public string BindingPromptHint => _bindingMode switch
    {
        BindingMode.Keyboard => "Press any key to select it for the shortcut (ESC to exit)",
        BindingMode.Controller => "Use your controller to select it for the shortcut (ESC to exit)",
        _ => string.Empty
    };

    /// <summary>
    ///     Starts keyboard shortcut capture for the selected entry.
    /// </summary>
    /// <param name="shortcut">The shortcut entry that should receive the next key press.</param>
    public void BeginShortcutBinding(ShortcutItemViewModel shortcut)
    {
        ArgumentNullException.ThrowIfNull(shortcut);

        ActiveShortcut = shortcut;
        _bindingMode = BindingMode.Keyboard;
        IsBindingInProgress = true;
        RaiseBindingPrompt();
    }

    /// <summary>
    ///     Starts controller shortcut capture for the selected entry. Does nothing and warns when no
    ///     controller is connected.
    /// </summary>
    /// <param name="shortcut">The shortcut entry that should receive the next controller input.</param>
    public void BeginControllerBinding(ShortcutItemViewModel shortcut)
    {
        ArgumentNullException.ThrowIfNull(shortcut);

        if (!shortcut.SupportsController)
            return;

        if (!_gamePadManager.IsConnected)
        {
            Toast.Warning("Connect a controller to bind this shortcut.");
            return;
        }

        ActiveShortcut = shortcut;
        _bindingMode = BindingMode.Controller;
        IsBindingInProgress = true;
        _gamePadManager.BeginCapture(shortcut.Controller);
        RaiseBindingPrompt();
    }

    /// <summary>
    ///     Cancels the current shortcut capture session.
    /// </summary>
    public void CancelShortcutBinding()
    {
        _gamePadManager.EndCapture();
        ActiveShortcut = null;
        _bindingMode = BindingMode.None;
        IsBindingInProgress = false;
    }

    /// <summary>
    ///     Applies the next captured key to the active shortcut entry, when capturing the keyboard.
    /// </summary>
    /// <param name="key">The key captured from the keyboard.</param>
    /// <returns><c>true</c> if the binding was applied; otherwise, <c>false</c>.</returns>
    public bool ApplyShortcutBinding(Key key)
    {
        if (!IsBindingInProgress || _bindingMode != BindingMode.Keyboard || ActiveShortcut is null)
            return false;

        if (!ActiveShortcut.TrySetCapturedKey(key))
            return false;

        CancelShortcutBinding();
        return true;
    }

    /// <summary>
    ///     Applies a captured controller button to the active entry while capturing the controller.
    /// </summary>
    private void OnControllerButtonCaptured(ControllerButton button)
    {
        if (!IsBindingInProgress || _bindingMode != BindingMode.Controller || ActiveShortcut is null)
            return;

        if (ActiveShortcut.TrySetCapturedButton(button))
            CancelShortcutBinding();
    }

    /// <summary>
    ///     Applies a captured controller stick to the active entry while capturing the controller.
    /// </summary>
    private void OnControllerStickCaptured(ControllerStick stick)
    {
        if (!IsBindingInProgress || _bindingMode != BindingMode.Controller || ActiveShortcut is null)
            return;

        if (ActiveShortcut.TrySetCapturedStick(stick))
            CancelShortcutBinding();
    }

    /// <summary>
    ///     Applies a captured controller trigger to the active entry while capturing the controller.
    /// </summary>
    private void OnControllerTriggerCaptured(ControllerTrigger trigger)
    {
        if (!IsBindingInProgress || _bindingMode != BindingMode.Controller || ActiveShortcut is null)
            return;

        if (ActiveShortcut.TrySetCapturedTrigger(trigger))
            CancelShortcutBinding();
    }

    /// <summary>
    ///     Notifies the capture overlay prompt text bindings to refresh.
    /// </summary>
    private void RaiseBindingPrompt()
    {
        OnPropertyChanged(nameof(BindingPromptTitle));
        OnPropertyChanged(nameof(BindingPromptHint));
    }

    /// <summary>
    ///     Creates a text-input settings item and registers a reset action for it.
    /// </summary>
    /// <param name="name">Display name shown in the settings list.</param>
    /// <param name="description">Short description shown below the name.</param>
    /// <param name="getValue">Returns the current value from the working config copy.</param>
    /// <param name="tryApply">Parses, validates, and applies a new string value; returns <c>false</c> on failure.</param>
    /// <param name="unit">Optional unit label rendered inside the text box.</param>
    private ConfigItemViewModel MakeText(string name, string description, Func<string> getValue,
        Func<string, bool> tryApply, string? unit = null)
    {
        var item = new ConfigItemViewModel(name, description, getValue(), s =>
        {
            if (!tryApply(s)) return false;
            MarkDirty();
            return true;
        }, unit);
        _resetActions.Add(() => item.Reset(getValue()));
        return item;
    }

    /// <summary>
    ///     Creates a toggle-switch settings item and registers a reset action for it.
    /// </summary>
    /// <param name="name">Display name shown in the settings list.</param>
    /// <param name="description">Short description shown below the name.</param>
    /// <param name="getValue">Returns the current boolean value from the working config copy.</param>
    /// <param name="apply">Applies a new boolean value to the working config copy.</param>
    private ConfigItemViewModel MakeToggle(string name, string description, Func<bool> getValue, Action<bool> apply)
    {
        var item = new ConfigItemViewModel(name, description, getValue(), v =>
        {
            apply(v);
            MarkDirty();
        });
        _resetActions.Add(() => item.Reset(getValue()));
        return item;
    }

    /// <summary>
    ///     Creates a text-input settings item for the danger zone and registers a reset action for it.
    ///     Any successful edit also sets <see cref="_hasDangerUnsavedChanges"/> so that saving
    ///     triggers the confirmation overlay.
    /// </summary>
    /// <param name="name">Display name shown in the settings list.</param>
    /// <param name="description">Short description shown below the name.</param>
    /// <param name="getValue">Returns the current value from the working config copy.</param>
    /// <param name="tryApply">Parses, validates, and applies a new string value; returns <c>false</c> on failure.</param>
    /// <param name="unit">Optional unit label rendered inside the text box.</param>
    private ConfigItemViewModel MakeDangerText(string name, string description, Func<string> getValue,
        Func<string, bool> tryApply, string? unit = null)
    {
        var item = new ConfigItemViewModel(name, description, getValue(), s =>
        {
            if (!tryApply(s)) return false;
            _hasDangerUnsavedChanges = true;
            MarkDirty();
            return true;
        }, unit);
        _resetActions.Add(() => item.Reset(getValue()));
        return item;
    }

    /// <summary>
    ///     Creates a dropdown settings item for the danger zone and registers a reset action for it.
    ///     Any successful change also sets <see cref="_hasDangerUnsavedChanges"/> so that saving
    ///     triggers the confirmation overlay.
    /// </summary>
    /// <param name="name">Display name shown in the settings list.</param>
    /// <param name="description">Short description shown below the name.</param>
    /// <param name="options">The selectable options shown in the dropdown.</param>
    /// <param name="getValue">Returns the currently selected option from the working config copy.</param>
    /// <param name="apply">Applies a newly selected option to the working config copy.</param>
    private ConfigItemViewModel MakeDangerDropdown(string name, string description, IReadOnlyList<string> options,
        Func<string> getValue, Action<string> apply)
    {
        var item = new ConfigItemViewModel(name, description, options, getValue(), v =>
        {
            apply(v);
            _hasDangerUnsavedChanges = true;
            MarkDirty();
        });
        _resetActions.Add(() => item.Reset(getValue()));
        return item;
    }

    /// <summary>
    ///     Creates a shortcut row bound to a keyboard key and a controller button, registering reset
    ///     actions for both sides.
    /// </summary>
    /// <param name="name">Display name shown in the shortcuts list.</param>
    /// <param name="description">Short description shown below the name.</param>
    /// <param name="getKey">Returns the current key binding from the working config copy.</param>
    /// <param name="applyKey">Applies a new key binding to the working config copy.</param>
    /// <param name="getButton">Returns the current controller button binding from the working config copy.</param>
    /// <param name="applyButton">Applies a new controller button binding to the working config copy.</param>
    private ShortcutItemViewModel MakeShortcut(string name, string description,
        Func<Key> getKey, Action<Key> applyKey,
        Func<ControllerButton> getButton, Action<ControllerButton> applyButton)
    {
        var item = new ShortcutItemViewModel(name, description,
            controller: ControllerInputType.Button,
            key: getKey(),
            applyKey: v =>
            {
                applyKey(v);
                MarkDirty();
            },
            button: getButton(),
            applyButton: v =>
            {
                applyButton(v);
                MarkDirty();
            });
        _resetActions.Add(() =>
        {
            item.ResetKey(getKey());
            item.ResetButton(getButton());
        });
        return item;
    }

    /// <summary>
    ///     Creates a controller-only shortcut row bound to a stick, registering a reset action.
    /// </summary>
    /// <param name="name">Display name shown in the shortcuts list.</param>
    /// <param name="description">Short description shown below the name.</param>
    /// <param name="getStick">Returns the current stick binding from the working config copy.</param>
    /// <param name="applyStick">Applies a new stick binding to the working config copy.</param>
    private ShortcutItemViewModel MakeStickShortcut(string name, string description,
        Func<ControllerStick> getStick, Action<ControllerStick> applyStick)
    {
        var item = new ShortcutItemViewModel(name, description,
            controller: ControllerInputType.Stick,
            stick: getStick(),
            applyStick: v =>
            {
                applyStick(v);
                MarkDirty();
            });
        _resetActions.Add(() => item.ResetStick(getStick()));
        return item;
    }

    /// <summary>
    ///     Creates a controller-only shortcut row bound to a trigger, registering a reset action.
    /// </summary>
    /// <param name="name">Display name shown in the shortcuts list.</param>
    /// <param name="description">Short description shown below the name.</param>
    /// <param name="getTrigger">Returns the current trigger binding from the working config copy.</param>
    /// <param name="applyTrigger">Applies a new trigger binding to the working config copy.</param>
    private ShortcutItemViewModel MakeTriggerShortcut(string name, string description,
        Func<ControllerTrigger> getTrigger, Action<ControllerTrigger> applyTrigger)
    {
        var item = new ShortcutItemViewModel(name, description,
            controller: ControllerInputType.Trigger,
            trigger: getTrigger(),
            applyTrigger: v =>
            {
                applyTrigger(v);
                MarkDirty();
            });
        _resetActions.Add(() => item.ResetTrigger(getTrigger()));
        return item;
    }

    /// <summary>
    ///     Marks the settings as having unsaved changes and notifies the save command to re-evaluate.
    /// </summary>
    private void MarkDirty()
    {
        _hasUnsavedChanges = true;
        SaveCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    ///     Recomputes <see cref="HasInvalidFields"/> from all settings items and notifies the save command.
    /// </summary>
    private void UpdateHasInvalidFields()
    {
        HasInvalidFields = StretcherSafeSettings.Any(i => i.IsInvalid)
                           || StretcherDangerSettings.Any(i => i.IsInvalid);
        SaveCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    ///     Initiates the save flow. Shows the danger-zone confirmation overlay when any
    ///     danger setting has changed; otherwise commits immediately.
    /// </summary>
    private void ExecuteSave()
    {
        if (_hasDangerUnsavedChanges)
        {
            IsDangerConfirmInProgress = true;
            return;
        }

        CommitSave();
    }

    /// <summary>
    ///     Called when the user confirms saving danger-zone settings. Dismisses the overlay and commits.
    /// </summary>
    private void ExecuteConfirmedSave()
    {
        IsDangerConfirmInProgress = false;
        CommitSave();
    }

    /// <summary>
    ///     Persists both working config copies to disk and clears all unsaved-change flags.
    /// </summary>
    private void CommitSave()
    {
        if (_tmpConfig.OperatingMode != _appContext.ConfigManager.Config.OperatingMode)
            HandleOperatingModeChange(_tmpConfig.OperatingMode);

        if (_tmpConfig.MinimumLogLevel != _appContext.ConfigManager.Config.MinimumLogLevel)
            LogLevelControl.Switch.MinimumLevel = _tmpConfig.MinimumLogLevel;

        try
        {
            _appContext.ConfigManager.SaveConfig(_tmpConfig);
            _appContext.StretcherConfigManager.SaveConfig(_tmpStretcherConfig);
        }
        catch (Exception e)
        {
            Log.Warning(e, "Failed to save settings.");
            Toast.Error("Could not save settings. Please review your values and try again.");
            return;
        }

        _hasUnsavedChanges = false;
        _hasDangerUnsavedChanges = false;
        SaveCommand.NotifyCanExecuteChanged();
        Toast.Success("Settings saved.");
    }

    /// <summary>
    ///     Reloads both working config copies from the last saved values and clears all unsaved-change flags.
    /// </summary>
    private void ExecuteRestore()
    {
        _tmpConfig = CopyConfig(_appContext.ConfigManager.Config);
        _tmpStretcherConfig = CopyStretcherConfig(_appContext.StretcherConfigManager.StretcherConfig);
        foreach (var reset in _resetActions)
            reset();
        _hasUnsavedChanges = false;
        _hasDangerUnsavedChanges = false;
        SaveCommand.NotifyCanExecuteChanged();
    }
    
    /// <summary>
    ///     Handles changes to the operating mode by setting a new ISerialManager instance
    ///     in the stretcher with the appropriate behavior for the selected mode.
    /// </summary>
    /// <param name="newMode">The new Operating mode that should be used.</param>
    private void HandleOperatingModeChange(OperatingMode newMode)
    {
        ISerialManager newSerialManager = newMode switch
        {
            OperatingMode.Normal => new SerialManager(),
            OperatingMode.Debug => new SimulationSerialManager(),
            OperatingMode.Mock => new SimulationSerialManager(true),
            _ => new SerialManager()
        };
        _appContext.Stretcher.SetSerialManager(newSerialManager);
    }

    /// <summary>
    ///     Parses and applies an integer value if parsing and validation succeed.
    /// </summary>
    private static bool TryApplyInt(string value, Predicate<int> validate, Action<int> apply)
    {
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            return false;

        if (!validate(parsed))
            return false;

        apply(parsed);
        return true;
    }

    /// <summary>
    ///     Parses and applies a floating-point value if parsing and validation succeed.
    /// </summary>
    private static bool TryApplyFloat(string value, Predicate<float> validate, Action<float> apply)
    {
        var parsedWithInvariant =
            float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed);
        var parsedWithCurrent = parsedWithInvariant ||
                                float.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out parsed);

        if (!parsedWithCurrent)
            return false;

        if (!validate(parsed))
            return false;

        apply(parsed);
        return true;
    }

    /// <summary>
    ///     Formats a floating-point value in invariant culture with compact precision.
    /// </summary>
    private static string ToInvariantFloat(float value)
    {
        return value.ToString("0.#####", CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     Returns a deep copy of the given <see cref="Config"/> instance.
    /// </summary>
    /// <param name="source">The instance to copy.</param>
    private static Config CopyConfig(Config source) => source.Clone();

    /// <summary>
    ///     Returns a deep copy of the given <see cref="StretcherConfig"/> instance.
    /// </summary>
    /// <param name="source">The instance to copy.</param>
    private static StretcherConfig CopyStretcherConfig(StretcherConfig source)
    {
        return source with {};
    }
}

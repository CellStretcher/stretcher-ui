using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using Avalonia.Input;
using CommunityToolkit.Mvvm.Input;
using Stretcher.Models;
using StretcherUI.Models;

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
    ///     Tracks whether keybind capture mode is active.
    /// </summary>
    private bool _isBindingInProgress;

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
                "Always Stretch Balanced",
                "Keeps both sides balanced during stretching.",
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
                "Default Step Size",
                "Default movement and stretch step size.",
                () => _tmpConfig.DefaultStepSize.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed > 0, parsed => _tmpConfig.DefaultStepSize = parsed)),
            MakeText(
                "Default Speed",
                "Default operation speed in percentage.",
                () => _tmpConfig.DefaultSpeed.ToString(CultureInfo.InvariantCulture),
                value => TryApplyFloat(value, parsed => parsed >= 0, parsed => _tmpConfig.DefaultSpeed = parsed),
            "%"),
            MakeText(
                "Default Speed",
                "Default operation speed in milliseconds.",
                () => _tmpConfig.DefaultSpeedMs.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0, parsed => _tmpConfig.DefaultSpeed = parsed),
                "ms"),
        ];

        StretcherDangerSettings =
        [
            MakeText(
                "Left Arm X Max",
                "Maximum X position limit for the left arm.",
                () => _tmpStretcherConfig.LeftArmXMax.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.LeftArmXMax = parsed)),
            MakeText(
                "Left Arm X Min",
                "Minimum X position limit for the left arm.",
                () => _tmpStretcherConfig.LeftArmXMin.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.LeftArmXMin = parsed)),
            MakeText(
                "Right Arm X Max",
                "Maximum X position limit for the right arm.",
                () => _tmpStretcherConfig.RightArmXMax.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.RightArmXMax = parsed)),
            MakeText(
                "Right Arm X Min",
                "Minimum X position limit for the right arm.",
                () => _tmpStretcherConfig.RightArmXMin.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.RightArmXMin = parsed)),
            MakeText(
                "Y Max",
                "Upper limit for the Y axis.",
                () => _tmpStretcherConfig.YMax.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.YMax = parsed)),
            MakeText(
                "Y Min",
                "Lower limit for the Y axis.",
                () => _tmpStretcherConfig.YMin.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.YMin = parsed)),
            MakeText(
                "Min Distance Between Arm Mounts",
                "Minimum allowed distance between both arm mounts.",
                () => _tmpStretcherConfig.MinDistanceBetweenArmMounts.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.MinDistanceBetweenArmMounts = parsed)),
            MakeText(
                "Micrometers Per Step",
                "Number of micrometers per step.",
                () => ToInvariantFloat(_tmpStretcherConfig.MicrometersPerStep),
                value => TryApplyFloat(value, parsed => parsed > 0,
                    parsed => _tmpStretcherConfig.MicrometersPerStep = parsed),
                "µm"),
            MakeText(
                "Gap Between Arms Range",
                "Distance between both arm ranges in micrometers.",
                () => ToInvariantFloat(_tmpStretcherConfig.GapBetweenArmsRange),
                value => TryApplyFloat(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.GapBetweenArmsRange = parsed),
                "µm"),
            MakeText(
                "Gap Threshold",
                "Threshold for the arm gap in micrometers.",
                () => ToInvariantFloat(_tmpStretcherConfig.GapThreshold),
                value => TryApplyFloat(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.GapThreshold = parsed),
                "µm"),
            MakeText(
                "Left Membrane Bracket Size",
                "Left membrane bracket size in micrometers.",
                () => ToInvariantFloat(_tmpStretcherConfig.LeftMembraneBracketSize),
                value => TryApplyFloat(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.LeftMembraneBracketSize = parsed),
                "µm"),
            MakeText(
                "Right Membrane Bracket Size",
                "Right membrane bracket size in micrometers.",
                () => ToInvariantFloat(_tmpStretcherConfig.RightMembraneBracketSize),
                value => TryApplyFloat(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.RightMembraneBracketSize = parsed),
                "µm"),
            MakeText(
                "Firmware Linear Mode Speed Offset",
                "Linear-mode speed offset used by firmware.",
                () => _tmpStretcherConfig.FirmwareLinearModeSpeedOffset.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.FirmwareLinearModeSpeedOffset = parsed)),
            MakeText(
                "Firmware Sinusoidal Mode Speed Offset",
                "Sinusoidal-mode max speed offset used by firmware.",
                () => _tmpStretcherConfig.FirmwareSinusoidalModeSpeedOffset.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => _tmpStretcherConfig.FirmwareSinusoidalModeSpeedOffset = parsed)),
            MakeText(
                "Firmware Overflow Value",
                "Critical firmware overflow value.",
                () => _tmpStretcherConfig.FirmwareOverflowValue.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed > 0,
                    parsed => _tmpStretcherConfig.FirmwareOverflowValue = parsed)),
            MakeText(
                "Firmware Min Step Time",
                "Minimum firmware time per movement step.",
                () => ToInvariantFloat(_tmpStretcherConfig.FirmwareMinStepTime),
                value => TryApplyFloat(value, parsed => parsed > 0,
                    parsed => _tmpStretcherConfig.FirmwareMinStepTime = parsed)),
            MakeText(
                "Firmware Time Base",
                "Firmware motion profile time base constant.",
                () => ToInvariantFloat(_tmpStretcherConfig.FirmwareTimeBase),
                value => TryApplyFloat(value, parsed => parsed > 0,
                    parsed => _tmpStretcherConfig.FirmwareTimeBase = parsed))
        ];

        Shortcuts =
        [
            MakeShortcut("Move Left", "Moves the stretcher to the left.",
                () => _tmpConfig.KeybindMoveLeft, v => _tmpConfig.KeybindMoveLeft = v),
            MakeShortcut("Move Right", "Moves the stretcher to the right.",
                () => _tmpConfig.KeybindMoveRight, v => _tmpConfig.KeybindMoveRight = v),
            MakeShortcut("Move Forward", "Moves the stretcher forward.",
                () => _tmpConfig.KeybindMoveForward, v => _tmpConfig.KeybindMoveForward = v),
            MakeShortcut("Move Backward", "Moves the stretcher backward.",
                () => _tmpConfig.KeybindMoveBackward, v => _tmpConfig.KeybindMoveBackward = v),
            MakeShortcut("Stretch", "Starts the stretching process.",
                () => _tmpConfig.KeybindStretch, v => _tmpConfig.KeybindStretch = v),
            MakeShortcut("Contract", "Starts the contraction process.",
                () => _tmpConfig.KeybindContract, v => _tmpConfig.KeybindContract = v),
            MakeShortcut("Stop", "Stops the current action.",
                () => _tmpConfig.KeybindStop, v => _tmpConfig.KeybindStop = v)
        ];

        foreach (var item in StretcherSafeSettings.Concat(StretcherDangerSettings))
            item.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(ConfigItemViewModel.IsInvalid))
                    UpdateHasInvalidFields();
            };

        SaveCommand = new RelayCommand(ExecuteSave, () => !HasInvalidFields && _hasUnsavedChanges);
        RestoreCommand = new RelayCommand(ExecuteRestore);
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
    ///     Indicates whether the shortcut capture overlay is currently active.
    /// </summary>
    public bool IsBindingInProgress
    {
        get => _isBindingInProgress;
        private set => SetProperty(ref _isBindingInProgress, value);
    }

    /// <summary>
    ///     The shortcut entry that is currently waiting for the next key press.
    /// </summary>
    private ShortcutItemViewModel? ActiveShortcut
    {
        get => _activeShortcut;
        set => SetProperty(ref _activeShortcut, value);
    }

    /// <summary>
    ///     Starts shortcut capture for the selected entry.
    /// </summary>
    /// <param name="shortcut">The shortcut entry that should receive the next key press.</param>
    public void BeginShortcutBinding(ShortcutItemViewModel shortcut)
    {
        ArgumentNullException.ThrowIfNull(shortcut);

        ActiveShortcut = shortcut;
        IsBindingInProgress = true;
    }

    /// <summary>
    ///     Cancels the current shortcut capture session.
    /// </summary>
    public void CancelShortcutBinding()
    {
        ActiveShortcut = null;
        IsBindingInProgress = false;
    }

    /// <summary>
    ///     Applies the next captured key to the active shortcut entry.
    /// </summary>
    /// <param name="key">The key captured from the keyboard.</param>
    /// <returns><c>true</c> if the binding was applied; otherwise, <c>false</c>.</returns>
    public bool ApplyShortcutBinding(Key key)
    {
        if (!IsBindingInProgress || ActiveShortcut is null)
            return false;

        if (!ActiveShortcut.TrySetCapturedKey(key))
            return false;

        CancelShortcutBinding();
        return true;
    }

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

    private ShortcutItemViewModel MakeShortcut(string name, string description, Func<Key> getKey, Action<Key> applyKey)
    {
        var item = new ShortcutItemViewModel(name, description, getKey(), v =>
        {
            applyKey(v);
            MarkDirty();
        });
        _resetActions.Add(() => item.Reset(getKey()));
        return item;
    }

    private void MarkDirty()
    {
        _hasUnsavedChanges = true;
        SaveCommand.NotifyCanExecuteChanged();
    }

    private void UpdateHasInvalidFields()
    {
        HasInvalidFields = StretcherSafeSettings.Any(i => i.IsInvalid)
                           || StretcherDangerSettings.Any(i => i.IsInvalid);
        SaveCommand.NotifyCanExecuteChanged();
    }

    private void ExecuteSave()
    {
        _appContext.ConfigManager.SaveConfig(_tmpConfig);
        _appContext.StretcherConfigManager.SaveConfig(_tmpStretcherConfig);
        _hasUnsavedChanges = false;
        SaveCommand.NotifyCanExecuteChanged();
    }

    private void ExecuteRestore()
    {
        _tmpConfig = CopyConfig(_appContext.ConfigManager.Config);
        _tmpStretcherConfig = CopyStretcherConfig(_appContext.StretcherConfigManager.StretcherConfig);
        foreach (var reset in _resetActions)
            reset();
        _hasUnsavedChanges = false;
        SaveCommand.NotifyCanExecuteChanged();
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

    private static Config CopyConfig(Config source) => new()
    {
        AlwaysStretchBalanced = source.AlwaysStretchBalanced,
        DefaultStepSize = source.DefaultStepSize,
        DefaultSpeed = source.DefaultSpeed,
        DefaultSpeedMs = source.DefaultSpeedMs,
        KeybindMoveLeft = source.KeybindMoveLeft,
        KeybindMoveRight = source.KeybindMoveRight,
        KeybindMoveForward = source.KeybindMoveForward,
        KeybindMoveBackward = source.KeybindMoveBackward,
        KeybindStretch = source.KeybindStretch,
        KeybindContract = source.KeybindContract,
        KeybindStop = source.KeybindStop
    };

    private static StretcherConfig CopyStretcherConfig(StretcherConfig source) => new()
    {
        LeftArmXMax = source.LeftArmXMax,
        LeftArmXMin = source.LeftArmXMin,
        RightArmXMax = source.RightArmXMax,
        RightArmXMin = source.RightArmXMin,
        YMax = source.YMax,
        YMin = source.YMin,
        MinDistanceBetweenArmMounts = source.MinDistanceBetweenArmMounts,
        MicrometersPerStep = source.MicrometersPerStep,
        StepsPerMicrometer = source.StepsPerMicrometer,
        GapBetweenArmsRange = source.GapBetweenArmsRange,
        GapThreshold = source.GapThreshold,
        LeftMembraneBracketSize = source.LeftMembraneBracketSize,
        RightMembraneBracketSize = source.RightMembraneBracketSize,
        AllowAsymmetricCompletion = source.AllowAsymmetricCompletion,
        AutoCorrectInvalidMovements = source.AutoCorrectInvalidMovements,
        FirmwareOverflowValue = source.FirmwareOverflowValue,
        FirmwareMinStepTime = source.FirmwareMinStepTime,
        FirmwareTimeBase = source.FirmwareTimeBase,
        FirmwareLinearModeSpeedOffset = source.FirmwareLinearModeSpeedOffset,
        FirmwareSinusoidalModeSpeedOffset = source.FirmwareSinusoidalModeSpeedOffset
    };
}

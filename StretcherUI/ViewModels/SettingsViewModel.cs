using System;
using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia.Input;
using Stretcher.Models;
using StretcherUI.Models;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides state and behavior for the settings tab content.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    /// <summary>
    ///     Holds the shortcut currently targeted by the keybind capture overlay.
    /// </summary>
    private ShortcutItemViewModel? _activeShortcut;

    /// <summary>
    ///     Tracks whether keybind capture mode is active.
    /// </summary>
    private bool _isBindingInProgress;

    /// <summary>
    ///     Initializes settings collections and wires each item to its backing config value.
    /// </summary>
    public SettingsViewModel(SharedContext appContext)
    {
        // TODO: Remove placeholder objects and replace with app-context
        var config = new Config();
        var stretcherConfig = new StretcherConfig();

        StretcherSafeSettings =
        [
            new ConfigItemViewModel(
                "Always Stretch Balanced",
                "Keeps both sides balanced during stretching.",
                config.AlwaysStretchBalanced,
                value => config.AlwaysStretchBalanced = value),
            new ConfigItemViewModel(
                "Allow Asymmetric Completion",
                "Allows left and right arm movements to finish at different times.",
                stretcherConfig.AllowAsymmetricCompletion,
                value => stretcherConfig.AllowAsymmetricCompletion = value),
            new ConfigItemViewModel(
                "Auto Correct Invalid Movements",
                "Automatically corrects movements outside valid ranges.",
                stretcherConfig.AutoCorrectInvalidMovements,
                value => stretcherConfig.AutoCorrectInvalidMovements = value),
            new ConfigItemViewModel(
                "Default Step Size",
                "Default movement and stretch step size.",
                config.DefaultStepSize.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed > 0, parsed => config.DefaultStepSize = parsed)),
            new ConfigItemViewModel(
                "Default Speed",
                "Default operation speed.",
                config.DefaultSpeed.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0, parsed => config.DefaultSpeed = parsed))
        ];
        

        StretcherDangerSettings =
        [
            new ConfigItemViewModel(
                "Left Arm X Max",
                "Maximum X position limit for the left arm.",
                stretcherConfig.LeftArmXMax.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0, parsed => stretcherConfig.LeftArmXMax = parsed)),
            new ConfigItemViewModel(
                "Left Arm X Min",
                "Minimum X position limit for the left arm.",
                stretcherConfig.LeftArmXMin.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0, parsed => stretcherConfig.LeftArmXMin = parsed)),
            new ConfigItemViewModel(
                "Right Arm X Max",
                "Maximum X position limit for the right arm.",
                stretcherConfig.RightArmXMax.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0, parsed => stretcherConfig.RightArmXMax = parsed)),
            new ConfigItemViewModel(
                "Right Arm X Min",
                "Minimum X position limit for the right arm.",
                stretcherConfig.RightArmXMin.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0, parsed => stretcherConfig.RightArmXMin = parsed)),
            new ConfigItemViewModel(
                "Y Max",
                "Upper limit for the Y axis.",
                stretcherConfig.YMax.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0, parsed => stretcherConfig.YMax = parsed)),
            new ConfigItemViewModel(
                "Y Min",
                "Lower limit for the Y axis.",
                stretcherConfig.YMin.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0, parsed => stretcherConfig.YMin = parsed)),
            new ConfigItemViewModel(
                "Min Distance Between Arm Mounts",
                "Minimum allowed distance between both arm mounts in micrometers.",
                stretcherConfig.MinDistanceBetweenArmMounts.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => stretcherConfig.MinDistanceBetweenArmMounts = parsed)),
            new ConfigItemViewModel(
                "Micrometers Per Step",
                "Number of micrometers per step.",
                ToInvariantFloat(stretcherConfig.MicrometersPerStep),
                value => TryApplyFloat(value, parsed => parsed > 0,
                    parsed => stretcherConfig.MicrometersPerStep = parsed)),
            new ConfigItemViewModel(
                "Gap Between Arms Range",
                "Distance between both arm ranges in micrometers.",
                ToInvariantFloat(stretcherConfig.GapBetweenArmsRange),
                value => TryApplyFloat(value, parsed => parsed >= 0,
                    parsed => stretcherConfig.GapBetweenArmsRange = parsed)),
            new ConfigItemViewModel(
                "Gap Threshold",
                "Threshold for the arm gap in micrometers.",
                ToInvariantFloat(stretcherConfig.GapThreshold),
                value => TryApplyFloat(value, parsed => parsed >= 0,
                    parsed => stretcherConfig.GapThreshold = parsed)),
            new ConfigItemViewModel(
                "Left Membrane Bracket Size",
                "Left membrane bracket size in micrometers.",
                ToInvariantFloat(stretcherConfig.LeftMembraneBracketSize),
                value => TryApplyFloat(value, parsed => parsed >= 0,
                    parsed => stretcherConfig.LeftMembraneBracketSize = parsed)),
            new ConfigItemViewModel(
                "Right Membrane Bracket Size",
                "Right membrane bracket size in micrometers.",
                ToInvariantFloat(stretcherConfig.RightMembraneBracketSize),
                value => TryApplyFloat(value, parsed => parsed >= 0,
                    parsed => stretcherConfig.RightMembraneBracketSize = parsed)),
            new ConfigItemViewModel(
                "Firmware Linear Mode Speed Offset",
                "Linear-mode speed offset used by firmware.",
                stretcherConfig.FirmwareLinearModeSpeedOffset.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => stretcherConfig.FirmwareLinearModeSpeedOffset = parsed)),
            new ConfigItemViewModel(
                "Firmware Sinusoidal Mode Speed Offset",
                "Sinusoidal-mode max speed offset used by firmware.",
                stretcherConfig.FirmwareSinusoidalModeSpeedOffset.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed >= 0,
                    parsed => stretcherConfig.FirmwareSinusoidalModeSpeedOffset = parsed)),
            new ConfigItemViewModel(
                "Firmware Overflow Value",
                "Critical firmware overflow value.",
                stretcherConfig.FirmwareOverflowValue.ToString(CultureInfo.InvariantCulture),
                value => TryApplyInt(value, parsed => parsed > 0,
                    parsed => stretcherConfig.FirmwareOverflowValue = parsed)),
            new ConfigItemViewModel(
                "Firmware Min Step Time",
                "Minimum firmware time per movement step.",
                ToInvariantFloat(stretcherConfig.FirmwareMinStepTime),
                value => TryApplyFloat(value, parsed => parsed > 0,
                    parsed => stretcherConfig.FirmwareMinStepTime = parsed)),
            new ConfigItemViewModel(
                "Firmware Time Base",
                "Firmware motion profile time base constant.",
                ToInvariantFloat(stretcherConfig.FirmwareTimeBase),
                value => TryApplyFloat(value, parsed => parsed > 0,
                    parsed => stretcherConfig.FirmwareTimeBase = parsed))
        ];

        Shortcuts =
        [
            new ShortcutItemViewModel("Move Left", "Moves the stretcher to the left.", config.KeybindMoveLeft,
                value => config.KeybindMoveLeft = value),
            new ShortcutItemViewModel("Move Right", "Moves the stretcher to the right.", config.KeybindMoveRight,
                value => config.KeybindMoveRight = value),
            new ShortcutItemViewModel("Move Forward", "Moves the stretcher forward.", config.KeybindMoveForward,
                value => config.KeybindMoveForward = value),
            new ShortcutItemViewModel("Move Backward", "Moves the stretcher backward.", config.KeybindMoveBackward,
                value => config.KeybindMoveBackward = value),
            new ShortcutItemViewModel("Stretch", "Starts the stretching process.", config.KeybindStretch,
                value => config.KeybindStretch = value),
            new ShortcutItemViewModel("Contract", "Starts the contraction process.", config.KeybindContract,
                value => config.KeybindContract = value),
            new ShortcutItemViewModel("Stop", "Stops the current action.", config.KeybindStop,
                value => config.KeybindStop = value)
        ];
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

    /// <summary>
    ///     Parses and applies an integer value if parsing and validation succeed.
    /// </summary>
    /// <param name="value">Raw text input.</param>
    /// <param name="validate">Validation predicate for parsed values.</param>
    /// <param name="apply">Action that writes the validated value.</param>
    /// <returns><c>true</c> when a valid value was applied; otherwise, <c>false</c>.</returns>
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
    /// <param name="value">Raw text input.</param>
    /// <param name="validate">Validation predicate for parsed values.</param>
    /// <param name="apply">Action that writes the validated value.</param>
    /// <returns><c>true</c> when a valid value was applied; otherwise, <c>false</c>.</returns>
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
    /// <param name="value">Value to format.</param>
    /// <returns>Invariant string representation used by the text inputs.</returns>
    private static string ToInvariantFloat(float value)
    {
        return value.ToString("0.#####", CultureInfo.InvariantCulture);
    }
}
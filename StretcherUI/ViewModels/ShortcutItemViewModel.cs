using System;
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StretcherUI.Models;
using StretcherUI.Models.GamePad;

namespace StretcherUI.ViewModels;

/// <summary>
///     Represents a single configurable shortcut entry in the settings view. A row may carry an
///     optional keyboard binding and an optional controller binding (a button, stick or trigger).
/// </summary>
public sealed class ShortcutItemViewModel : ObservableObject
{
    /// <summary>
    ///     Applies changed keyboard keys to the backing configuration, when this row has a keyboard column.
    /// </summary>
    private readonly Action<Key>? _applyKey;

    /// <summary>
    ///     Applies changed controller buttons to the backing configuration.
    /// </summary>
    private readonly Action<ControllerButton>? _applyButton;

    /// <summary>
    ///     Applies changed controller sticks to the backing configuration.
    /// </summary>
    private readonly Action<ControllerStick>? _applyStick;

    /// <summary>
    ///     Applies changed controller triggers to the backing configuration.
    /// </summary>
    private readonly Action<ControllerTrigger>? _applyTrigger;

    /// <summary>Backing field for the keyboard key.</summary>
    private Key _key;

    /// <summary>Backing field for the controller button.</summary>
    private ControllerButton _button;

    /// <summary>Backing field for the controller stick.</summary>
    private ControllerStick _stick;

    /// <summary>Backing field for the controller trigger.</summary>
    private ControllerTrigger _trigger;

    /// <summary>
    ///     Initializes a new shortcut entry with its display metadata and current bindings.
    /// </summary>
    /// <param name="name">The display name of this shortcut.</param>
    /// <param name="description">A human-readable description of what this shortcut does.</param>
    /// <param name="controller">The controller binding kind this row exposes, if any.</param>
    /// <param name="key">The currently assigned keyboard key, or <c>null</c> when the row has no keyboard column.</param>
    /// <param name="applyKey">Delegate that applies keyboard key changes to the backing configuration.</param>
    /// <param name="button">The currently assigned controller button.</param>
    /// <param name="applyButton">Delegate that applies controller button changes to the backing configuration.</param>
    /// <param name="stick">The currently assigned controller stick.</param>
    /// <param name="applyStick">Delegate that applies controller stick changes to the backing configuration.</param>
    /// <param name="trigger">The currently assigned controller trigger.</param>
    /// <param name="applyTrigger">Delegate that applies controller trigger changes to the backing configuration.</param>
    public ShortcutItemViewModel(
        string name,
        string description,
        ControllerInputType controller = ControllerInputType.None,
        Key? key = null,
        Action<Key>? applyKey = null,
        ControllerButton button = ControllerButton.None,
        Action<ControllerButton>? applyButton = null,
        ControllerStick stick = ControllerStick.None,
        Action<ControllerStick>? applyStick = null,
        ControllerTrigger trigger = ControllerTrigger.None,
        Action<ControllerTrigger>? applyTrigger = null)
    {
        Name = name;
        Description = description;
        Controller = controller;

        SupportsKeyboard = key.HasValue;
        _key = key ?? Key.None;
        _applyKey = applyKey;

        _button = button;
        _applyButton = applyButton;
        _stick = stick;
        _applyStick = applyStick;
        _trigger = trigger;
        _applyTrigger = applyTrigger;

        ClearKeyCommand = new RelayCommand(() => Key = Key.None, () => HasKey);
        ClearControllerCommand = new RelayCommand(ClearController, () => HasController);
    }

    /// <summary>
    ///     The display name of this shortcut.
    /// </summary>
    public string Name { get; }

    /// <summary>
    ///     A human-readable description of what this shortcut does.
    /// </summary>
    public string Description { get; }

    /// <summary>
    ///     The controller binding kind this row exposes, if any.
    /// </summary>
    public ControllerInputType Controller { get; }

    /// <summary>
    ///     Whether this row exposes a keyboard binding column.
    /// </summary>
    public bool SupportsKeyboard { get; }

    /// <summary>
    ///     Whether this row exposes a controller binding column.
    /// </summary>
    public bool SupportsController => Controller != ControllerInputType.None;

    /// <summary>
    ///     Clears the assigned keyboard key, leaving the shortcut unbound. Disabled when no key is assigned.
    /// </summary>
    public IRelayCommand ClearKeyCommand { get; }

    /// <summary>
    ///     Clears the assigned controller binding, leaving it unbound. Disabled when nothing is assigned.
    /// </summary>
    public IRelayCommand ClearControllerCommand { get; }

    /// <summary>
    ///     The currently assigned keyboard key for this shortcut.
    /// </summary>
    public Key Key
    {
        get => _key;
        set
        {
            if (!SetProperty(ref _key, value))
                return;

            _applyKey?.Invoke(value);
            OnPropertyChanged(nameof(KeyName));
            OnPropertyChanged(nameof(HasKey));
            ClearKeyCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>
    ///     Indicates whether a keyboard key is currently assigned to this shortcut.
    /// </summary>
    public bool HasKey => _key != Key.None;

    /// <summary>
    ///     String representation of the assigned keyboard key.
    /// </summary>
    public string KeyName => HasKey ? _key.ToString() : string.Empty;

    /// <summary>
    ///     Indicates whether a controller control is currently assigned to this shortcut.
    /// </summary>
    public bool HasController => Controller switch
    {
        ControllerInputType.Button => _button != ControllerButton.None,
        ControllerInputType.Stick => _stick != ControllerStick.None,
        ControllerInputType.Trigger => _trigger != ControllerTrigger.None,
        _ => false
    };

    /// <summary>
    ///     String representation of the assigned controller control, or empty when unbound.
    /// </summary>
    public string ControllerDisplay => Controller switch
    {
        ControllerInputType.Button when _button != ControllerButton.None => _button.ToString(),
        ControllerInputType.Stick when _stick != ControllerStick.None => _stick.ToString(),
        ControllerInputType.Trigger when _trigger != ControllerTrigger.None => _trigger.ToString(),
        _ => string.Empty
    };

    /// <summary>
    ///     Applies a newly captured key if it is valid for a shortcut binding.
    /// </summary>
    /// <param name="key">The key that was captured from the keyboard.</param>
    /// <returns><c>true</c> if the key was accepted; otherwise, <c>false</c>.</returns>
    public bool TrySetCapturedKey(Key key)
    {
        if (!SupportsKeyboard || key == Key.None)
            return false;

        Key = key;
        return true;
    }

    /// <summary>
    ///     Applies a newly captured controller button, if this row binds a button.
    /// </summary>
    /// <param name="button">The button captured from the controller.</param>
    /// <returns><c>true</c> if the button was accepted; otherwise, <c>false</c>.</returns>
    public bool TrySetCapturedButton(ControllerButton button)
    {
        if (Controller != ControllerInputType.Button || button == ControllerButton.None)
            return false;

        _button = button;
        _applyButton?.Invoke(button);
        RaiseControllerChanged();
        return true;
    }

    /// <summary>
    ///     Applies a newly captured controller stick, if this row binds a stick.
    /// </summary>
    /// <param name="stick">The stick captured from the controller.</param>
    /// <returns><c>true</c> if the stick was accepted; otherwise, <c>false</c>.</returns>
    public bool TrySetCapturedStick(ControllerStick stick)
    {
        if (Controller != ControllerInputType.Stick || stick == ControllerStick.None)
            return false;

        _stick = stick;
        _applyStick?.Invoke(stick);
        RaiseControllerChanged();
        return true;
    }

    /// <summary>
    ///     Applies a newly captured controller trigger, if this row binds a trigger.
    /// </summary>
    /// <param name="trigger">The trigger captured from the controller.</param>
    /// <returns><c>true</c> if the trigger was accepted; otherwise, <c>false</c>.</returns>
    public bool TrySetCapturedTrigger(ControllerTrigger trigger)
    {
        if (Controller != ControllerInputType.Trigger || trigger == ControllerTrigger.None)
            return false;

        _trigger = trigger;
        _applyTrigger?.Invoke(trigger);
        RaiseControllerChanged();
        return true;
    }

    /// <summary>
    ///     Resets the keyboard key without invoking the apply delegate.
    /// </summary>
    /// <param name="key">The key to restore.</param>
    public void ResetKey(Key key)
    {
        _key = key;
        OnPropertyChanged(nameof(Key));
        OnPropertyChanged(nameof(KeyName));
        OnPropertyChanged(nameof(HasKey));
        ClearKeyCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    ///     Resets the controller button without invoking the apply delegate.
    /// </summary>
    public void ResetButton(ControllerButton button)
    {
        _button = button;
        RaiseControllerChanged();
    }

    /// <summary>
    ///     Resets the controller stick without invoking the apply delegate.
    /// </summary>
    public void ResetStick(ControllerStick stick)
    {
        _stick = stick;
        RaiseControllerChanged();
    }

    /// <summary>
    ///     Resets the controller trigger without invoking the apply delegate.
    /// </summary>
    public void ResetTrigger(ControllerTrigger trigger)
    {
        _trigger = trigger;
        RaiseControllerChanged();
    }

    /// <summary>
    ///     Clears the active controller binding to its unbound value and applies the change.
    /// </summary>
    private void ClearController()
    {
        switch (Controller)
        {
            case ControllerInputType.Button:
                _button = ControllerButton.None;
                _applyButton?.Invoke(ControllerButton.None);
                break;
            case ControllerInputType.Stick:
                _stick = ControllerStick.None;
                _applyStick?.Invoke(ControllerStick.None);
                break;
            case ControllerInputType.Trigger:
                _trigger = ControllerTrigger.None;
                _applyTrigger?.Invoke(ControllerTrigger.None);
                break;
        }

        RaiseControllerChanged();
    }

    /// <summary>
    ///     Notifies that the controller binding (display and bound-state) changed.
    /// </summary>
    private void RaiseControllerChanged()
    {
        OnPropertyChanged(nameof(ControllerDisplay));
        OnPropertyChanged(nameof(HasController));
        ClearControllerCommand.NotifyCanExecuteChanged();
    }
}

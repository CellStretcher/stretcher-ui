using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace StretcherUI.ViewModels;

/// <summary>
///     Represents a single configurable settings entry, rendered either as text input or toggle.
/// </summary>
public sealed class ConfigItemViewModel : ObservableObject
{
    /// <summary>
    ///     Applies a new boolean value to the backing configuration field.
    /// </summary>
    private readonly Action<bool>? _applyToggleValue;

    /// <summary>
    ///     Tries to parse and apply a new text value to the backing configuration field.
    /// </summary>
    private readonly Func<string, bool>? _tryApplyTextValue;

    /// <summary>
    ///     Backing field for <see cref="ToggleValue"/>.
    /// </summary>
    private bool _toggleValue;

    /// <summary>
    ///     Backing field for <see cref="ValueText"/>.
    /// </summary>
    private string _valueText;

    /// <summary>
    ///     Initializes a text-input based settings entry.
    /// </summary>
    /// <param name="name">Display name of the setting.</param>
    /// <param name="description">Description shown below the setting name.</param>
    /// <param name="initialValue">Initial text value shown in the input field.</param>
    /// <param name="tryApplyValue">Delegate that validates and applies a new text value.</param>
    public ConfigItemViewModel(string name, string description, string initialValue, Func<string, bool> tryApplyValue)
    {
        ArgumentNullException.ThrowIfNull(tryApplyValue);

        Name = name;
        Description = description;
        _valueText = initialValue;
        _tryApplyTextValue = tryApplyValue;
        IsToggle = false;
    }

    /// <summary>
    ///     Initializes a toggle-based settings entry.
    /// </summary>
    /// <param name="name">Display name of the setting.</param>
    /// <param name="description">Description shown below the setting name.</param>
    /// <param name="initialValue">Initial state of the toggle.</param>
    /// <param name="applyValue">Delegate that applies a changed toggle value.</param>
    public ConfigItemViewModel(string name, string description, bool initialValue, Action<bool> applyValue)
    {
        ArgumentNullException.ThrowIfNull(applyValue);

        Name = name;
        Description = description;
        _toggleValue = initialValue;
        _valueText = string.Empty;
        _applyToggleValue = applyValue;
        IsToggle = true;
    }

    /// <summary>
    ///     The display name of this setting.
    /// </summary>
    public string Name { get; }

    /// <summary>
    ///     A human-readable description of what this setting controls.
    /// </summary>
    public string Description { get; }

    /// <summary>
    ///     Indicates whether this entry should be rendered as a toggle.
    /// </summary>
    public bool IsToggle { get; }

    /// <summary>
    ///     Indicates whether this entry should be rendered as a text input.
    /// </summary>
    public bool IsTextInput => !IsToggle;

    /// <summary>
    ///     Text representation of the setting value. New values are only accepted
    ///     when they can be parsed and applied to the backing config field.
    /// </summary>
    public string ValueText
    {
        get => _valueText;
        set
        {
            if (IsToggle)
                return;

            if (_valueText == value)
                return;

            if (_tryApplyTextValue is not null && _tryApplyTextValue(value) && SetProperty(ref _valueText, value))
                return;

            OnPropertyChanged();
        }
    }

    /// <summary>
    ///     Current boolean value for toggle-based settings.
    /// </summary>
    public bool ToggleValue
    {
        get => _toggleValue;
        set
        {
            if (!IsToggle)
                return;

            if (!SetProperty(ref _toggleValue, value))
                return;

            _applyToggleValue?.Invoke(value);
        }
    }
}
using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace StretcherUI.ViewModels;

/// <summary>
///     Represents a single configurable settings entry, rendered as text input, toggle, or dropdown.
/// </summary>
public sealed class ConfigItemViewModel : ObservableObject
{
    /// <summary>
    ///     Applies a new boolean value to the backing configuration field.
    /// </summary>
    private readonly Action<bool>? _applyToggleValue;

    /// <summary>
    ///     Applies a newly selected dropdown option to the backing configuration field.
    /// </summary>
    private readonly Action<string>? _applyDropdownValue;

    /// <summary>
    ///     Tries to parse and apply a new text value to the backing configuration field.
    /// </summary>
    private readonly Func<string, bool>? _tryApplyTextValue;

    /// <summary>
    ///     Backing field for <see cref="IsInvalid"/>.
    /// </summary>
    private bool _isInvalid;

    /// <summary>
    ///     Backing field for <see cref="ToggleValue"/>.
    /// </summary>
    private bool _toggleValue;

    /// <summary>
    ///     Backing field for <see cref="SelectedOption"/>.
    /// </summary>
    private string _selectedOption = string.Empty;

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
    /// <param name="unit">Optional unit label shown inside the input field on the right.</param>
    public ConfigItemViewModel(string name, string description, string initialValue, Func<string, bool> tryApplyValue,
        string? unit = null)
    {
        ArgumentNullException.ThrowIfNull(tryApplyValue);

        Name = name;
        Description = description;
        _valueText = initialValue;
        _tryApplyTextValue = tryApplyValue;
        Unit = unit;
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
    ///     Initializes a dropdown-based settings entry.
    /// </summary>
    /// <param name="name">Display name of the setting.</param>
    /// <param name="description">Description shown below the setting name.</param>
    /// <param name="options">The selectable options shown in the dropdown.</param>
    /// <param name="initialValue">Initially selected option.</param>
    /// <param name="applyValue">Delegate that applies a newly selected option.</param>
    public ConfigItemViewModel(string name, string description, IReadOnlyList<string> options, string initialValue,
        Action<string> applyValue)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(applyValue);

        Name = name;
        Description = description;
        Options = options;
        _selectedOption = initialValue;
        _valueText = string.Empty;
        _applyDropdownValue = applyValue;
        IsDropdown = true;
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
    ///     Indicates whether this entry should be rendered as a dropdown.
    /// </summary>
    public bool IsDropdown { get; }

    /// <summary>
    ///     Indicates whether this entry should be rendered as a text input.
    /// </summary>
    public bool IsTextInput => !IsToggle && !IsDropdown;

    /// <summary>
    ///     The selectable options for dropdown entries; <c>null</c> for other entry types.
    /// </summary>
    public IReadOnlyList<string>? Options { get; }

    /// <summary>
    ///     Optional unit label rendered inside the input field on the right (e.g. "µm", "steps").
    ///     <c>null</c> for toggle entries or fields without a unit.
    /// </summary>
    public string? Unit { get; }

    /// <summary>
    ///     Indicates whether a unit label should be rendered inside the input field.
    /// </summary>
    public bool HasUnit => Unit is not null;

    /// <summary>
    ///     Indicates whether the current text value failed validation.
    /// </summary>
    public bool IsInvalid
    {
        get => _isInvalid;
        private set => SetProperty(ref _isInvalid, value);
    }

    /// <summary>
    ///     Text representation of the setting value. Invalid input is kept visible and
    ///     <see cref="IsInvalid"/> is set to <c>true</c> rather than reverting the field.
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

            _valueText = value;
            IsInvalid = _tryApplyTextValue is not null && !_tryApplyTextValue(value);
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

    /// <summary>
    ///     Currently selected option for dropdown-based settings.
    /// </summary>
    public string SelectedOption
    {
        get => _selectedOption;
        set
        {
            if (!IsDropdown)
                return;

            if (!SetProperty(ref _selectedOption, value))
                return;

            _applyDropdownValue?.Invoke(value);
        }
    }

    /// <summary>
    ///     Resets the displayed text or selected option and clears any invalid state without invoking the apply delegate.
    /// </summary>
    /// <param name="value">The value to restore.</param>
    public void Reset(string value)
    {
        if (IsDropdown)
        {
            _selectedOption = value;
            OnPropertyChanged(nameof(SelectedOption));
            return;
        }

        _valueText = value;
        IsInvalid = false;
        OnPropertyChanged(nameof(ValueText));
    }

    /// <summary>
    ///     Resets the toggle value without invoking the apply delegate.
    /// </summary>
    /// <param name="value">The value to restore.</param>
    public void Reset(bool value)
    {
        _toggleValue = value;
        OnPropertyChanged(nameof(ToggleValue));
    }
}

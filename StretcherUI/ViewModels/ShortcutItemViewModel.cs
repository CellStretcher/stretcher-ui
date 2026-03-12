using System;
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace StretcherUI.ViewModels;

/// <summary>
///     Represents a single configurable shortcut entry in the settings view.
/// </summary>
public sealed class ShortcutItemViewModel(string name, string description, Key key) : ObservableObject
{
    private Key _key = key;

    /// <summary>
    ///     The display name of this shortcut.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    ///     A human-readable description of what this shortcut does.
    /// </summary>
    public string Description { get; } = description;

    /// <summary>
    ///     The currently assigned key for this shortcut.
    /// </summary>
    public Key Key
    {
        get => _key;
        set
        {
            if (SetProperty(ref _key, value))
                OnPropertyChanged(nameof(KeyName));
        }
    }

    /// <summary>
    ///     String representation of the assigned key, used for two-way TextBox binding.
    ///     Accepts the enum name (e.g. "A", "Space") when set.
    /// </summary>
    public string KeyName
    {
        get => _key.ToString();
        set
        {
            if (Enum.TryParse<Key>(value, ignoreCase: true, out var parsed))
                Key = parsed;
        }
    }
}

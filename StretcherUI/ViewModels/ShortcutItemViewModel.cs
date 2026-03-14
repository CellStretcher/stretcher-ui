using System;
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace StretcherUI.ViewModels;

/// <summary>
///     Represents a single configurable shortcut entry in the settings view.
/// </summary>
public sealed class ShortcutItemViewModel(string name, string description, Key key, Action<Key>? applyKey = null)
    : ObservableObject
{
    /// <summary>
    ///     Applies changed shortcut keys to the backing configuration when available.
    /// </summary>
    private readonly Action<Key>? _applyKey = applyKey;

    /// <summary>
    ///     Backing field for <see cref="Key"/>.
    /// </summary>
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
            if (!SetProperty(ref _key, value))
                return;

            _applyKey?.Invoke(value);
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
            if (Enum.TryParse<Key>(value, true, out var parsed))
                Key = parsed;
        }
    }

    /// <summary>
    ///     Applies a newly captured key if it is valid for a shortcut binding.
    /// </summary>
    /// <param name="key">The key that was captured from the keyboard.</param>
    /// <returns><c>true</c> if the key was accepted; otherwise, <c>false</c>.</returns>
    public bool TrySetCapturedKey(Key key)
    {
        if (key == Key.None)
            return false;

        Key = key;
        return true;
    }

    /// <summary>
    ///     Resets the assigned key without invoking the apply delegate.
    /// </summary>
    /// <param name="key">The key to restore.</param>
    public void Reset(Key key)
    {
        _key = key;
        OnPropertyChanged(nameof(Key));
        OnPropertyChanged(nameof(KeyName));
    }
}
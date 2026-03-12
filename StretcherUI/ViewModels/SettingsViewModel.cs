using System.Collections.ObjectModel;
using StretcherUI.Models;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides state and behavior for the settings tab content.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    public SettingsViewModel()
    {
        var config = new StretcherConfig();
        Shortcuts =
        [
            new ShortcutItemViewModel("Move Left", "Moves the stretcher to the left.", config.KeybindMoveLeft),
            new ShortcutItemViewModel("Move Right", "Moves the stretcher to the right.", config.KeybindMoveRight),
            new ShortcutItemViewModel("Move Forward", "Moves the stretcher forward.", config.KeybindMoveForward),
            new ShortcutItemViewModel("Move Backward", "Moves the stretcher backward.", config.KeybindMoveBackward),
            new ShortcutItemViewModel("Stretch", "Starts the stretching process.", config.KeybindStretch),
            new ShortcutItemViewModel("Compress", "Starts the compression process.", config.KeybindCompress),
            new ShortcutItemViewModel("Stop", "Stops the current action.", config.KeybindStop)
        ];
    }

    /// <summary>
    ///     The configurable shortcut entries shown in the Shortcuts column.
    /// </summary>
    public ObservableCollection<ShortcutItemViewModel> Shortcuts { get; }
}

using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using StretcherUI.Models;
using StretcherUI.Models.Protocol;
using StretcherUI.Util;

namespace StretcherUI.ViewModels;

/// <summary>
///     View model wrapping a single <see cref="Protocol" /> for display in the protocol list.
///     Exposes bindable name/description accessors and the per-row commands (preview, rename,
///     duplicate, export, delete) that the UI wires into the protocol list's flyout menu.
/// </summary>
public class ProtocolItemModel : ViewModelBase
{
    /// <summary>
    ///     Application-wide shared context used for saving config to disk.
    /// </summary>
    private readonly SharedContext _appContext;

    /// <summary>
    ///     Parent editor view model. Owns the protocol list and the overlays (rename/delete)
    ///     that this item opens in response to user actions.
    /// </summary>
    private readonly EditorViewModel _editorViewModel;

    /// <summary>
    ///     Underlying domain protocol this item wraps. Mutations go through the
    ///     <see cref="Services.ProtocolManager" /> to keep the on-disk copy in sync.
    /// </summary>
    private readonly Protocol _protocol;

    /// <summary>
    ///     Initializes a new item for <paramref name="protocol" /> and wires up the per-row commands.
    /// </summary>
    /// <param name="appContext">Shared application context; used to reach the protocol manager.</param>
    /// <param name="editorViewModel">
    ///     Parent editor view model; used to mutate the active protocol, refresh the list, and open
    ///     overlays.
    /// </param>
    /// <param name="protocol">The domain protocol this item wraps.</param>
    public ProtocolItemModel(SharedContext appContext, EditorViewModel editorViewModel, Protocol protocol)
    {
        _appContext = appContext;
        _editorViewModel = editorViewModel;
        _protocol = protocol;
        PreviewCommand = new RelayCommand(PreviewProtocol);
        DeleteCommand = new RelayCommand(() => _editorViewModel.RequestDelete(this));
        DuplicateCommand = new RelayCommand(DuplicateProtocol);
        ExportCommand = new AsyncRelayCommand(ExportProtocol);
        RenameCommand = new RelayCommand(() =>
            _editorViewModel.RenameOverlay.Show("Rename Protocol", Name, Description, ApplyRename));

        _editorViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(EditorViewModel.ActiveProtocol))
                OnPropertyChanged(nameof(IsActive));
        };
    }

    /// <summary>
    ///     Bindable protocol name. Reads pass through to <see cref="Protocol.Name" />;
    ///     the setter short-circuits when the value is unchanged and raises
    ///     <see cref="ViewModelBase.PropertyChanged" /> otherwise.
    /// </summary>
    /// <remarks>
    ///     This setter only mutates in memory. Renames that need to persist to disk and update
    ///     the backing filename must go through <see cref="ApplyRename" />.
    /// </remarks>
    public string Name
    {
        get => _protocol.Name;
        set
        {
            if (_protocol.Name == value) return;
            _protocol.Name = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    ///     Bindable protocol description. Reads pass through to <see cref="Protocol.Description" />;
    ///     the setter short-circuits when the value is unchanged and raises
    ///     <see cref="ViewModelBase.PropertyChanged" /> otherwise.
    /// </summary>
    /// <remarks>
    ///     This setter only mutates in memory. To persist description edits, use <see cref="ApplyRename" />.
    /// </remarks>
    public string Description
    {
        get => _protocol.Description;
        set
        {
            if (_protocol.Description == value) return;
            _protocol.Description = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DescriptionOrPlaceholder));
        }
    }

    /// <summary>
    ///     Description surfaced in the row's hover tooltip. Falls back to "No description"
    ///     when <see cref="Description"/> is null or whitespace so the tooltip always carries
    ///     useful text.
    /// </summary>
    public string DescriptionOrPlaceholder =>
        string.IsNullOrWhiteSpace(_protocol.Description) ? "No description" : _protocol.Description;

    /// <summary>
    ///     True when this item's protocol is the editor's active protocol. Drives the
    ///     active-row highlight in the protocol list.
    /// </summary>
    public bool IsActive => ReferenceEquals(_editorViewModel.ActiveProtocol, _protocol);

    /// <summary>
    ///     Selects this protocol as the editor's active protocol so it is shown in the preview pane.
    /// </summary>
    public RelayCommand PreviewCommand { get; }

    /// <summary>
    ///     Opens the delete confirmation overlay targeting this item. The actual deletion runs only
    ///     once the user confirms; see <see cref="ConfirmDelete" />.
    /// </summary>
    public RelayCommand DeleteCommand { get; }

    /// <summary>
    ///     Creates a deep clone of the underlying protocol, saves it under a unique name, and selects
    ///     the new copy in the editor.
    /// </summary>
    public RelayCommand DuplicateCommand { get; }

    /// <summary>
    ///     Prompts the user for a destination and writes the protocol JSON there. No-ops if the user
    ///     cancels the file picker.
    /// </summary>
    public AsyncRelayCommand ExportCommand { get; }

    /// <summary>
    ///     Opens the rename overlay targeting this item. The actual rename runs only once the user
    ///     applies; see <see cref="ApplyRename" />.
    /// </summary>
    public RelayCommand RenameCommand { get; }

    /// <summary>
    ///     Persists a new name and description for this protocol through the protocol manager.
    ///     Renames the backing file if the name changed and rewrites the file when the description
    ///     changed. Also re-raises <see cref="EditorViewModel.ActiveProtocol" /> so bindings to nested
    ///     properties (e.g. the editor header) refresh.
    /// </summary>
    /// <param name="newName">The new name. Must be unique within the protocol manager.</param>
    /// <param name="newDescription">The new description (can be empty).</param>
    /// <exception cref="ArgumentException">Propagated from the protocol manager when <paramref name="newName" /> clashes.</exception>
    private void ApplyRename(string newName, string newDescription)
    {
        var changed = false;

        if (_protocol.Name != newName)
        {
            _appContext.ProtocolManager.RenameProtocol(_protocol, newName);
            OnPropertyChanged(nameof(Name));
            changed = true;
        }

        if (_protocol.Description != newDescription)
        {
            _protocol.Description = newDescription;
            _appContext.ProtocolManager.SaveProtocol(_protocol);
            OnPropertyChanged(nameof(Description));
            OnPropertyChanged(nameof(DescriptionOrPlaceholder));
            changed = true;
        }

        _editorViewModel.NotifyActiveProtocolChanged();

        if (changed)
            Toast.Success($"Protocol '{_protocol.Name}' updated.");
    }

    /// <summary>
    ///     Routes selection through <see cref="EditorViewModel.RequestActivate"/> so the
    ///     switch-guard overlay can prompt for confirmation when the current protocol has
    ///     unsaved step edits.
    /// </summary>
    private void PreviewProtocol()
    {
        _editorViewModel.RequestActivate(_protocol);
    }

    /// <summary>
    ///     Performs the actual deletion after the user confirms in the delete overlay: removes the
    ///     protocol from the manager (and disk), clears the editor's active protocol if it pointed
    ///     here, and refreshes the protocol list.
    /// </summary>
    public void ConfirmDelete()
    {
        _appContext.ProtocolManager.DeleteProtocol(_protocol);

        if (_editorViewModel.ActiveProtocol == _protocol)
            _editorViewModel.ActiveProtocol = null;

        _editorViewModel.ProtocolList.UpdateProtocols();
    }

    /// <summary>
    ///     Deep-clones the underlying protocol, names it "&lt;source&gt; - Copy N" where N is the
    ///     lowest unused positive integer for that source, persists it through the protocol
    ///     manager, selects the new copy as active, and refreshes the list.
    /// </summary>
    private void DuplicateProtocol()
    {
        var pattern = new Regex(
            "^" + Regex.Escape(_protocol.Name) + @" - Copy (\d+)$",
            RegexOptions.Compiled);
        var number = NameCounter.NextFreeNumber(
            pattern,
            _appContext.ProtocolManager.Protocols.Select(p => p.Name));

        var newProtocol = _protocol.Clone();
        newProtocol.Name = $"{_protocol.Name} - Copy {number}";
        _appContext.ProtocolManager.SaveProtocol(newProtocol);
        _editorViewModel.ActiveProtocol = newProtocol;
        _editorViewModel.ProtocolList.UpdateProtocols();
        Toast.Success($"Protocol duplicated as '{newProtocol.Name}'.");
    }

    /// <summary>
    ///     Shows a native save-file picker and writes the protocol JSON to the chosen path via the
    ///     protocol manager. Returns silently if the main window is unavailable or the user cancels.
    /// </summary>
    private async Task ExportProtocol()
    {
        var mainWindow = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)
            ?.MainWindow;
        if (mainWindow is null) return;

        var file = await mainWindow.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export Protocol",
            SuggestedFileName = _protocol.Name,
            DefaultExtension = "json",
            FileTypeChoices =
            [
                new FilePickerFileType("Protocol (*.json)") { Patterns = ["*.json"] }
            ]
        });

        if (file is null) return;

        try
        {
            _appContext.ProtocolManager.SaveProtocol(_protocol, file.Path.LocalPath);
        }
        catch (Exception e)
        {
            Log.Warning(e, "Failed to export protocol '{Name}' to {Path}.", _protocol.Name, file.Path.LocalPath);
            Toast.Error($"Could not export '{_protocol.Name}'. Please choose a different location and try again.");
            return;
        }

        Toast.Success($"Protocol '{_protocol.Name}' exported.");
    }
}

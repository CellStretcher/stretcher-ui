using System.Collections.ObjectModel;
using System.IO;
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
///     Provides state and behavior for the protocol list shown in the editor's left pane.
///     Mirrors the protocols owned by <see cref="Services.ProtocolManager"/> into a bindable
///     observable collection and exposes commands for creating and importing protocols.
/// </summary>
public partial class ProtocolListViewModel : ViewModelBase
{
    /// <summary>
    ///     Matches the auto-generated "New Protocol N" name so <see cref="NameCounter.NextFreeNumber"/>
    ///     can pick the lowest unused integer across currently tracked protocols.
    /// </summary>
    private static readonly Regex DefaultNamePattern = NewProtocolRegex();

    /// <summary>
    ///     Application-wide shared context used for saving config to disk.
    /// </summary>
    private readonly SharedContext _appContext;

    /// <summary>
    ///     Parent editor view model; forwarded to each <see cref="ProtocolItemModel"/> so per-row
    ///     commands can mutate the active protocol and open overlays.
    /// </summary>
    private readonly EditorViewModel _editorViewModel;

    /// <summary>
    ///     Bindable collection of protocol rows displayed in the list. Kept in sync with the
    ///     protocol manager via <see cref="UpdateProtocols"/>.
    /// </summary>
    public ObservableCollection<ProtocolItemModel> Protocols { get;  }

    /// <summary>
    ///     Creates a new empty protocol, persists it, and selects it as the active protocol.
    /// </summary>
    public RelayCommand NewCommand { get; }

    /// <summary>
    ///     Prompts the user for a protocol JSON file, loads it through the protocol manager,
    ///     persists it, and selects it as the active protocol.
    /// </summary>
    public AsyncRelayCommand ImportCommand { get; }

    /// <summary>
    ///     Initializes the list from the protocol manager's current contents and wires up the
    ///     new/import commands.
    /// </summary>
    /// <param name="appContext">Shared application context; used to reach the protocol manager.</param>
    /// <param name="editorViewModel">Parent editor view model; forwarded to each item.</param>
    public ProtocolListViewModel(SharedContext appContext, EditorViewModel editorViewModel)
    {
        _appContext = appContext;
        _editorViewModel = editorViewModel;
        Protocols = new ObservableCollection<ProtocolItemModel>(
            appContext.ProtocolManager.Protocols.Select(p => new ProtocolItemModel(appContext, editorViewModel, p))
        );
        Protocols.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IsEmpty));

        NewCommand = new RelayCommand(NewProtocol);
        ImportCommand = new AsyncRelayCommand(ImportProtocol);
    }

    /// <summary>
    ///     True when <see cref="Protocols"/> is empty. Drives the "No protocols loaded" placeholder.
    /// </summary>
    public bool IsEmpty => Protocols.Count == 0;

    /// <summary>
    ///     Reconciles <see cref="Protocols"/> with the protocol manager: removes rows whose names no
    ///     longer exist in the manager and appends items for any newly added protocols. Matching is
    ///     performed by name.
    /// </summary>
    public void UpdateProtocols()
    {
        var managerNames = _appContext.ProtocolManager.Protocols.Select(p => p.Name).ToHashSet();

        for (var i = Protocols.Count - 1; i >= 0; i--)
        {
            if (!managerNames.Contains(Protocols[i].Name))
                Protocols.RemoveAt(i);
        }

        var existingNames = Protocols.Select(p => p.Name).ToHashSet();
        foreach (var protocol in _appContext.ProtocolManager.Protocols.Where(protocol => !existingNames.Contains(protocol.Name)))
        {
            Protocols.Add(new ProtocolItemModel(_appContext, _editorViewModel, protocol));
        }
    }

    /// <summary>
    ///     Creates a new empty protocol named "New Protocol N" where N is the lowest unused
    ///     positive integer across currently tracked protocols, persists it through the
    ///     protocol manager, selects it as active, and refreshes the list.
    /// </summary>
    private void NewProtocol()
    {
        var number = NameCounter.NextFreeNumber(
            DefaultNamePattern,
            _appContext.ProtocolManager.Protocols.Select(p => p.Name));
        var protocol = new Protocol
        {
            Name = $"New Protocol {number}"
        };

        _appContext.ProtocolManager.SaveProtocol(protocol);
        _editorViewModel.ActiveProtocol = protocol;
        UpdateProtocols();
    }

    [GeneratedRegex(@"^New Protocol (\d+)$", RegexOptions.Compiled)]
    private static partial Regex NewProtocolRegex();

    /// <summary>
    ///     Shows a native open-file picker, loads the selected protocol JSON through the protocol
    ///     manager, persists the imported copy into the managed directory, selects it as active,
    ///     and refreshes the list. No-ops if the main window is unavailable or the user cancels.
    /// </summary>
    private async Task ImportProtocol()
    {
        var mainWindow = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if (mainWindow is null) return;

        var files = await mainWindow.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Import Protocol",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Protocol (*.json)") { Patterns = ["*.json"] }
            ]
        });

        if (files.Count == 0) return;

        var countBefore = _appContext.ProtocolManager.Protocols.Count;
        try
        {
            _appContext.ProtocolManager.LoadProtocol(files[0].Path.LocalPath);
        }
        catch (InvalidDataException e)
        {
            Log.Warning(e, "Failed to import protocol from {Path}.", files[0].Path.LocalPath);
            return;
        }

        if (_appContext.ProtocolManager.Protocols.Count > countBefore)
        {
            var imported = _appContext.ProtocolManager.Protocols[countBefore];
            _appContext.ProtocolManager.SaveProtocol(imported);
            _editorViewModel.ActiveProtocol = imported;
        }

        UpdateProtocols();
    }
}

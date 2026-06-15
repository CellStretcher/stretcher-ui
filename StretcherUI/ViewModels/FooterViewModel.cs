using System;
using System.Reflection;
using Avalonia.Threading;
using Stretcher.Models;
using StretcherUI.Models;
using StretcherUI.Util;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides dynamic connection status and version information for the footer.
/// </summary>
public class FooterViewModel : ViewModelBase
{
    private readonly SharedContext _appContext;
    private readonly DispatcherTimer _pollTimer;

    private string _statusText = "Disconnected";
    private OperationalState _operationalState = OperationalState.Disconnected;

    /// <summary>
    ///     Initializes the footer view model with polling for connection state.
    /// </summary>
    public FooterViewModel(SharedContext appContext)
    {
        _appContext = appContext;
        AppVersion = $"CellStretcher v{GetApplicationVersion()}";

        _appContext.Stretcher.DataUpdateHandler += UpdateStatus;

        _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _pollTimer.Tick += (_, _) => UpdateStatus();
        _pollTimer.Start();
    }

    /// <summary>
    ///     The application name and version string.
    /// </summary>
    public string AppVersion { get; }

    /// <summary>
    ///     The current connection status text.
    /// </summary>
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    /// <summary>
    ///     True when the device is currently disconnected — drives the <c>disconnected</c> indicator style class.
    /// </summary>
    public bool IsDisconnected => _operationalState is OperationalState.Disconnected;

    /// <summary>
    ///     True when the device is connected but not yet initialized — drives the <c>connected</c> indicator style class.
    /// </summary>
    public bool IsConnected => _operationalState is OperationalState.Connected;

    /// <summary>
    ///     True when the device has been initialized (or is actively moving) — drives the <c>initialized</c> indicator style class.
    /// </summary>
    public bool IsInitialized => _operationalState >= OperationalState.Initialized;

    /// <summary>
    ///     Updates the operational state backing the indicator style classes and raises
    ///     change notifications for all derived <c>Is*</c> flags when the value changes.
    /// </summary>
    private void SetOperationalState(OperationalState value)
    {
        if (_operationalState == value) return;

        var wasConnected = _operationalState >= OperationalState.Connected;

        _operationalState = value;
        OnPropertyChanged(nameof(IsDisconnected));
        OnPropertyChanged(nameof(IsConnected));
        OnPropertyChanged(nameof(IsInitialized));

        if (!wasConnected || value is not OperationalState.Disconnected) 
            return;
        
        // The connect-new-device flow disconnects on purpose; consume its latch and stay quiet.
        if (_appContext.SuppressNextDisconnectNotification)
            _appContext.SuppressNextDisconnectNotification = false;
        else
            Toast.Error("Device disconnected.");
    }

    /// <summary>
    ///     Reads current stretcher state and updates status properties.
    /// </summary>
    private void UpdateStatus()
    {
        Dispatcher.UIThread.Post(() =>
        {
            var version = _appContext.Stretcher.Version;
            var versionText = version != "Unknown" ? $" v{version}" : "";
            
            var state = _appContext.Stretcher.State.OperationalState;

            switch (state)
            {
                case OperationalState.Disconnected:
                    StatusText = "Disconnected";
                    break;
                case OperationalState.Connected:
                    StatusText = "Connected" + versionText;
                    break;
                case OperationalState.Initialized:
                    StatusText = "Initialized" + versionText;
                    break;
                case OperationalState.Moving:
                default:
                    return;
            }

            SetOperationalState(state);
        });
    }

    /// <summary>
    ///     Resolves the best available application version string from assembly metadata.
    /// </summary>
    private static string GetApplicationVersion()
    {
        var assembly = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
        var informationalVersion = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        if (!string.IsNullOrWhiteSpace(informationalVersion))
            return informationalVersion.Split('+')[0];

        return assembly.GetName().Version?.ToString(3)
               ?? "1.0.0";
    }
}

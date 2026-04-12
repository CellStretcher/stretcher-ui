using System;
using System.Reflection;
using Avalonia.Media;
using Avalonia.Threading;
using StretcherUI.Models;

namespace StretcherUI.ViewModels;

/// <summary>
///     Provides dynamic connection status and version information for the footer.
/// </summary>
public class FooterViewModel : ViewModelBase
{
    private readonly SharedContext _appContext;
    private readonly DispatcherTimer _pollTimer;

    private string _statusText = "Disconnected";
    private IBrush _indicatorColor = new SolidColorBrush(Color.Parse("#FF2D2D"));
    private BoxShadows _indicatorGlow = BoxShadows.Parse("0 0 12 3 #AAFF2D2D");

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
    ///     The indicator circle background brush.
    /// </summary>
    public IBrush IndicatorColor
    {
        get => _indicatorColor;
        private set => SetProperty(ref _indicatorColor, value);
    }

    /// <summary>
    ///     The indicator circle glow shadow.
    /// </summary>
    public BoxShadows IndicatorGlow
    {
        get => _indicatorGlow;
        private set => SetProperty(ref _indicatorGlow, value);
    }

    /// <summary>
    ///     Reads current stretcher state and updates status properties.
    /// </summary>
    private void UpdateStatus()
    {
        Dispatcher.UIThread.Post(() =>
        {
            var isConnected = _appContext.SerialManager.IsConnected;
            var isInitialized = _appContext.Stretcher.IsInitialized;
            var version = _appContext.Stretcher.Version;

            switch (isConnected)
            {
                case true when isInitialized:
                    StatusText = version != "Unknown" ? $"Initialized v{version}" : "Initialized";
                    IndicatorColor = new SolidColorBrush(Color.Parse("#2DFF2D"));
                    IndicatorGlow = BoxShadows.Parse("0 0 12 3 #AA2DFF2D");
                    break;
                case true:
                    StatusText = "Connected";
                    IndicatorColor = new SolidColorBrush(Color.Parse("#FFA500"));
                    IndicatorGlow = BoxShadows.Parse("0 0 12 3 #AAFFA500");
                    break;
                default:
                    StatusText = "Disconnected";
                    IndicatorColor = new SolidColorBrush(Color.Parse("#FF2D2D"));
                    IndicatorGlow = BoxShadows.Parse("0 0 12 3 #AAFF2D2D");
                    break;
            }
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

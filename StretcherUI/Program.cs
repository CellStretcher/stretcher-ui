using Avalonia;
using System;
using System.Globalization;
using System.IO;
using Serilog;
using Serilog.Events;
using Stretcher.Utils;
using StretcherUI.Util;

namespace StretcherUI;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        ConfigureLogging();
        ConfigureApiLogging();

        try
        {
            Log.Information("Starting Stretcher UI");
            AppPaths.EnsureDirectoriesExist();
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
            Log.Information("Shutting down Stretcher UI");
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Stretcher UI terminated unexpectedly");
            throw;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    private static void ConfigureLogging()
    {
        var logFilePath = Path.Combine(AppPaths.LogsDirectory, "stretcher-ui-.log");

        const string outputTemplate =
            "[{Timestamp:yyyy-MM-dd HH:mm:ss}] [{Level:u3}] {Tag}{Message:lj}{NewLine}{Exception}";

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.ControlledBy(LogLevelControl.Switch)
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Avalonia", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Tag", "")
            .WriteTo.Console(outputTemplate: outputTemplate, formatProvider: CultureInfo.InvariantCulture)
            .WriteTo.File(logFilePath, outputTemplate: outputTemplate, rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14, shared: true, formatProvider: CultureInfo.InvariantCulture)
            .CreateLogger();
    }

    private static void ConfigureApiLogging()
    {
        var apiLoggerConfig = new LoggerConfiguration()
            .MinimumLevel.ControlledBy(LogLevelControl.Switch)
            .Enrich.WithProperty("Tag", "[API] ")
            .WriteTo.Logger(Log.Logger);
        ApiLog.SetLogger(apiLoggerConfig);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
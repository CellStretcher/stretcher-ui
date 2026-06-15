using Serilog.Core;
using Serilog.Events;

namespace StretcherUI.Util;

/// <summary>
///     Holds the shared <see cref="LoggingLevelSwitch"/> used to control the minimum
///     Serilog level at runtime across the application and API loggers.
/// </summary>
public static class LogLevelControl
{
    /// <summary>
    ///     The level switch wired into both logger configurations. Changing
    ///     <see cref="LoggingLevelSwitch.MinimumLevel"/> takes effect immediately,
    ///     without restarting the application.
    /// </summary>
    public static readonly LoggingLevelSwitch Switch = new(LogEventLevel.Verbose);
}

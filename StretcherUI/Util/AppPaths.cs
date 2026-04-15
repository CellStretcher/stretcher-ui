using System;
using System.IO;

namespace StretcherUI.Util;

/// <summary>
///     Centralized absolute paths for application data directories and files.
///     Paths are rooted under the platform's per-user application data folder
///     (<c>%APPDATA%/Stretcher</c> on Windows, <c>~/.config/Stretcher</c> on Linux/macOS).
/// </summary>
public static class AppPaths
{
    /// <summary>
    ///     Root directory for all Stretcher application data.
    /// </summary>
    private static readonly string Root = Path.Combine(
        Environment.GetFolderPath(
            Environment.SpecialFolder.ApplicationData,
            Environment.SpecialFolderOption.Create),
        "Stretcher");

    /// <summary>
    ///     Directory containing user-authored protocol JSON files.
    /// </summary>
    public static readonly string ProtocolsDirectory = Path.Combine(Root, "protocols");

    /// <summary>
    ///     Directory containing application configuration files.
    /// </summary>
    public static readonly string ConfigsDirectory = Path.Combine(Root, "configs");

    /// <summary>
    ///     Directory containing rolling log files written by Serilog.
    /// </summary>
    public static readonly string LogsDirectory = Path.Combine(Root, "logs");

    /// <summary>
    ///     Creates all application data directories if they do not already exist.
    ///     Safe to call multiple times; existing directories are left untouched.
    /// </summary>
    public static void EnsureDirectoriesExist()
    {
        Directory.CreateDirectory(ProtocolsDirectory);
        Directory.CreateDirectory(ConfigsDirectory);
        Directory.CreateDirectory(LogsDirectory);
    }
}

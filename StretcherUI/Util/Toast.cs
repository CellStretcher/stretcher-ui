using System;
using Message.Avalonia;

namespace StretcherUI.Util;

/// <summary>
///     Wrapper around Message.Avalonia's <see cref="MessageManager"/> that shows a
///     toast with a standard 5-second auto-dismiss and no additional configuration.
/// </summary>
public static class Toast
{
    /// <summary>
    ///     Default time a toast stays visible before it auto-dismisses.
    /// </summary>
    private static readonly TimeSpan DefaultDuration = TimeSpan.FromSeconds(5);

    /// <summary>
    ///     Shows an informational toast.
    /// </summary>
    /// <param name="message">Body text to display.</param>
    public static void Info(string message)
    {
        MessageManager.Default.CreateMessage()
            .WithMessage(message)
            .WithDuration(DefaultDuration)
            .ShowInfo();
    }

    /// <summary>
    ///     Shows a success toast.
    /// </summary>
    /// <param name="message">Body text to display.</param>
    public static void Success(string message)
    {
        MessageManager.Default.CreateMessage()
            .WithMessage(message)
            .WithDuration(DefaultDuration)
            .ShowSuccess();
    }

    /// <summary>
    ///     Shows a warning toast.
    /// </summary>
    /// <param name="message">Body text to display.</param>
    public static void Warning(string message)
    {
        MessageManager.Default.CreateMessage()
            .WithMessage(message)
            .WithDuration(DefaultDuration)
            .ShowWarning();
    }

    /// <summary>
    ///     Shows an error toast.
    /// </summary>
    /// <param name="message">Body text to display.</param>
    public static void Error(string message)
    {
        MessageManager.Default.CreateMessage()
            .WithMessage(message)
            .WithDuration(DefaultDuration)
            .ShowError();
    }
}

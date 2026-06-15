using System;
using System.Collections.Generic;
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
    ///     How long an identical toast is suppressed after being shown. 
    /// </summary>
    private static readonly TimeSpan DedupeWindow = DefaultDuration;

    /// <summary>
    ///     Last time each distinct level/message toast was shown, used to drop duplicates within
    ///     <see cref="DedupeWindow"/>. Guarded by <see cref="Gate"/>.
    /// </summary>
    private static readonly Dictionary<string, DateTime> LastShown = new();

    /// <summary>
    ///     Synchronizes access to <see cref="LastShown"/> across threads.
    /// </summary>
    private static readonly object Gate = new();

    /// <summary>
    ///     Shows an informational toast.
    /// </summary>
    /// <param name="message">Body text to display.</param>
    public static void Info(string message)
    {
        if (!Allow(nameof(Info), message)) return;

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
        if (!Allow(nameof(Success), message)) return;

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
        if (!Allow(nameof(Warning), message)) return;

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
        if (!Allow(nameof(Error), message)) return;

        MessageManager.Default.CreateMessage()
            .WithMessage(message)
            .WithDuration(DefaultDuration)
            .ShowError();
    }

    /// <summary>
    ///     Returns whether a toast with the given <paramref name="level"/> and <paramref name="message"/>
    ///     may be shown now, suppressing it when an identical toast was shown within
    ///     <see cref="DedupeWindow"/>. Records the time when it allows the toast and prunes stale entries.
    /// </summary>
    /// <param name="level">The toast level, so the same text at different levels is tracked separately.</param>
    /// <param name="message">The toast body text.</param>
    /// <returns><c>true</c> when the toast should be shown; otherwise <c>false</c>.</returns>
    private static bool Allow(string level, string message)
    {
        var key = level + "-" + message;
        var now = DateTime.UtcNow;

        lock (Gate)
        {
            if (LastShown.TryGetValue(key, out var last) && now - last < DedupeWindow)
                return false;

            LastShown[key] = now;
            Prune(now);
            return true;
        }
    }

    /// <summary>
    ///     Removes tracked entries older than <see cref="DedupeWindow"/> so <see cref="LastShown"/>
    ///     stays bounded. Must be called while holding <see cref="Gate"/>.
    /// </summary>
    /// <param name="now">The current time used to evaluate staleness.</param>
    private static void Prune(DateTime now)
    {
        if (LastShown.Count < 32) return;

        var stale = new List<string>();
        foreach (var (key, shownAt) in LastShown)
            if (now - shownAt >= DedupeWindow)
                stale.Add(key);

        foreach (var key in stale)
            LastShown.Remove(key);
    }
}

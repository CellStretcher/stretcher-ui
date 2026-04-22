using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace StretcherUI.Util;

/// <summary>
///     Helpers for generating auto-numbered default names (e.g. "Point N", "New Protocol N").
/// </summary>
public static class NameCounter
{
    /// <summary>
    ///     Returns the lowest positive integer N such that no element of <paramref name="names"/>
    ///     matches <paramref name="pattern"/> with N captured by the first group. Names that do
    ///     not match the pattern (e.g. user-renamed items) are ignored. The pattern must expose
    ///     the integer to consider in group 1.
    /// </summary>
    /// <param name="pattern">Regex with a capturing group 1 producing the integer to consider.</param>
    /// <param name="names">Names to scan for already-used numbers.</param>
    public static int NextFreeNumber(Regex pattern, IEnumerable<string> names)
    {
        var used = new HashSet<int>();
        foreach (var name in names)
        {
            var match = pattern.Match(name);
            if (match.Success && int.TryParse(match.Groups[1].Value, out var n))
                used.Add(n);
        }

        var next = 1;
        while (used.Contains(next))
            next++;
        return next;
    }
}

using System.Globalization;
using StretcherUI.Models.Units;

namespace StretcherUI.Util;

/// <summary>
///     Display formatting, parsing, and conversion helpers shared by the Controls section
///     and the protocol editor.
/// </summary>
public static class UnitFormatter
{
    /// <summary>
    ///     Returns the short suffix shown next to a distance value (e.g. "mm").
    /// </summary>
    public static string Label(DistanceUnit unit) => unit switch
    {
        DistanceUnit.Steps => "steps",
        DistanceUnit.Micrometer => "µm",
        DistanceUnit.Millimeter => "mm",
        DistanceUnit.Percent => "%",
        _ => string.Empty
    };

    /// <summary>
    ///     Returns the short suffix shown next to a time-or-speed value (e.g. "s").
    /// </summary>
    public static string Label(TimeUnit unit) => unit switch
    {
        TimeUnit.Milliseconds => "ms",
        TimeUnit.Seconds => "s",
        TimeUnit.SpeedPercent => "%",
        _ => string.Empty
    };

    /// <summary>
    ///     Formats a millisecond duration for display in <paramref name="unit"/>. Only
    ///     <see cref="TimeUnit.Milliseconds"/> and <see cref="TimeUnit.Seconds"/> are accepted;
    ///     callers with <see cref="TimeUnit.SpeedPercent"/> values must format the
    ///     speed-percent number directly via <see cref="FormatSpeedPercent"/>.
    /// </summary>
    public static string FormatMilliseconds(double milliseconds, TimeUnit unit) => unit switch
    {
        TimeUnit.Seconds => (milliseconds / 1000.0).ToString("F2", CultureInfo.InvariantCulture),
        _ => ((int)milliseconds).ToString(CultureInfo.InvariantCulture)
    };

    /// <summary>
    ///     Converts a display value in <paramref name="unit"/> back to milliseconds.
    ///     <see cref="TimeUnit.SpeedPercent"/> is not a time unit and is returned unchanged.
    /// </summary>
    public static double DisplayToMilliseconds(double displayValue, TimeUnit unit) => unit switch
    {
        TimeUnit.Seconds => displayValue * 1000.0,
        _ => displayValue
    };

    /// <summary>
    ///     Formats a speed-percent value (0..100) for display.
    /// </summary>
    public static string FormatSpeedPercent(double value) =>
        value.ToString("F1", CultureInfo.InvariantCulture);

    /// <summary>
    ///     Parses <paramref name="text"/> as a decimal number, accepting both the current
    ///     culture and the invariant culture.
    /// </summary>
    public static bool TryParseDouble(string? text, out double value)
    {
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value))
            return true;
        
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>
    ///     Formats a canonical percent value for display in the selected distance
    ///     <paramref name="unit"/>. When the device is not homed yet
    ///     (<paramref name="stepsInHundredPercent"/> ≤ 0), returns "0" for absolute units.
    /// </summary>
    public static string FormatPercent(
        double percent,
        DistanceUnit unit,
        double micrometersPerStep,
        int stepsInHundredPercent)
    {
        return unit switch
        {
            DistanceUnit.Percent => percent.ToString("F1", CultureInfo.InvariantCulture),
            DistanceUnit.Millimeter => PercentToMillimeter(percent, micrometersPerStep, stepsInHundredPercent)
                is { } mm
                ? mm.ToString("F2", CultureInfo.InvariantCulture)
                : "0",
            DistanceUnit.Micrometer => PercentToMicrometer(percent, micrometersPerStep, stepsInHundredPercent)
                is { } um
                ? um.ToString("F1", CultureInfo.InvariantCulture)
                : "0",
            _ => percent.ToString("F1", CultureInfo.InvariantCulture)
        };
    }

    /// <summary>
    ///     Converts a display value in the selected distance <paramref name="unit"/> back
    ///     to canonical percent. Returns <c>false</c> when the device hasn't been homed
    ///     (<paramref name="stepsInHundredPercent"/> ≤ 0) and an absolute unit was chosen.
    /// </summary>
    public static bool TryDisplayToPercent(
        double displayValue,
        DistanceUnit unit,
        double micrometersPerStep,
        int stepsInHundredPercent,
        out double percent)
    {
        switch (unit)
        {
            case DistanceUnit.Percent:
                percent = displayValue;
                return true;
            case DistanceUnit.Millimeter:
            {
                var result = MillimeterToPercent(displayValue, micrometersPerStep, stepsInHundredPercent);
                percent = result ?? 0;
                return result.HasValue;
            }
            case DistanceUnit.Micrometer:
            {
                var result = MicrometerToPercent(displayValue, micrometersPerStep, stepsInHundredPercent);
                percent = result ?? 0;
                return result.HasValue;
            }
            default:
                percent = displayValue;
                return true;
        }
    }

    /// <summary>
    ///     100 % in µm equals <c>stepsInHundredPercent × micrometersPerStep</c>. Returns
    ///     <c>null</c> when the conversion factor is not available.
    /// </summary>
    private static double? PercentToMicrometer(
        double percent, double micrometersPerStep, int stepsInHundredPercent)
    {
        if (stepsInHundredPercent <= 0 || micrometersPerStep <= 0) return null;
        return percent / 100.0 * stepsInHundredPercent * micrometersPerStep;
    }

    private static double? PercentToMillimeter(
        double percent, double micrometersPerStep, int stepsInHundredPercent)
    {
        var um = PercentToMicrometer(percent, micrometersPerStep, stepsInHundredPercent);
        return um / 1000.0;
    }

    private static double? MicrometerToPercent(
        double micrometers, double micrometersPerStep, int stepsInHundredPercent)
    {
        if (stepsInHundredPercent <= 0 || micrometersPerStep <= 0) return null;
        return micrometers * 100.0 / (stepsInHundredPercent * micrometersPerStep);
    }

    private static double? MillimeterToPercent(
        double millimeters, double micrometersPerStep, int stepsInHundredPercent) =>
        MicrometerToPercent(millimeters * 1000.0, micrometersPerStep, stepsInHundredPercent);
}

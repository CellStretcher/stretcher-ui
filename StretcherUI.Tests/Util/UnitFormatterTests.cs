using StretcherUI.Models.Units;
using StretcherUI.Util;
using Xunit;

namespace StretcherUI.Tests.Util;

/// <summary>
///     Tests for <see cref="UnitFormatter" />, covering label resolution, time
///     formatting and conversion, speed-percent formatting, double parsing, and
///     percent-to-display-unit conversion for all <see cref="DistanceUnit" /> and
///     <see cref="TimeUnit" /> variants.
/// </summary>
public class UnitFormatterTests
{
    /// <summary>
    ///     Micrometers per motor step used throughout the distance-conversion tests.
    /// </summary>
    private const double MicrometersPerStep = 1.25;

    /// <summary>
    ///     Number of steps in 100 % used throughout the distance-conversion tests.
    ///     With <see cref="MicrometersPerStep" /> = 1.25 this gives 100 % = 1250 µm = 1.25 mm.
    /// </summary>
    private const int StepsInHundredPercent = 1000;

    /// <summary>
    ///     Verifies that every defined <see cref="DistanceUnit" /> maps to its
    ///     expected short suffix string.
    /// </summary>
    [Theory]
    [InlineData(DistanceUnit.Steps, "steps")]
    [InlineData(DistanceUnit.Micrometer, "µm")]
    [InlineData(DistanceUnit.Millimeter, "mm")]
    [InlineData(DistanceUnit.Percent, "%")]
    public void LabelDistance_ReturnsExpectedSuffix(DistanceUnit unit, string expected)
    {
        Assert.Equal(expected, UnitFormatter.Label(unit));
    }

    /// <summary>
    ///     Verifies that every defined <see cref="TimeUnit" /> maps to its
    ///     expected short suffix string.
    /// </summary>
    [Theory]
    [InlineData(TimeUnit.Milliseconds, "ms")]
    [InlineData(TimeUnit.Seconds, "s")]
    [InlineData(TimeUnit.SpeedPercent, "%")]
    public void LabelTime_ReturnsExpectedSuffix(TimeUnit unit, string expected)
    {
        Assert.Equal(expected, UnitFormatter.Label(unit));
    }

    /// <summary>
    ///     Verifies that <see cref="TimeUnit.Milliseconds" /> returns the
    ///     integer-truncated value as a string (cast to int, not rounded).
    /// </summary>
    [Theory]
    [InlineData(1500.0, "1500")]
    [InlineData(0.0, "0")]
    [InlineData(999.9, "999")]
    public void FormatMilliseconds_Milliseconds_ReturnsIntegerString(double ms, string expected)
    {
        Assert.Equal(expected, UnitFormatter.FormatMilliseconds(ms, TimeUnit.Milliseconds));
    }

    /// <summary>
    ///     Verifies that <see cref="TimeUnit.Seconds" /> divides by 1000 and
    ///     formats with two decimal places using invariant culture.
    /// </summary>
    [Theory]
    [InlineData(1500.0, "1.50")]
    [InlineData(0.0, "0.00")]
    [InlineData(500.0, "0.50")]
    [InlineData(1234.5, "1.23")]
    public void FormatMilliseconds_Seconds_ReturnsDividedF2(double ms, string expected)
    {
        Assert.Equal(expected, UnitFormatter.FormatMilliseconds(ms, TimeUnit.Seconds));
    }

    /// <summary>
    ///     Verifies that negative millisecond values format correctly for both
    ///     <see cref="TimeUnit.Milliseconds" /> (integer truncation toward zero)
    ///     and <see cref="TimeUnit.Seconds" /> (negative decimal).
    /// </summary>
    [Theory]
    [InlineData(-500.7, TimeUnit.Milliseconds, "-500")]
    [InlineData(-1500.0, TimeUnit.Seconds, "-1.50")]
    public void FormatMilliseconds_NegativeValue_FormatsCorrectly(
        double ms, TimeUnit unit, string expected)
    {
        Assert.Equal(expected, UnitFormatter.FormatMilliseconds(ms, unit));
    }

    /// <summary>
    ///     Verifies that <see cref="TimeUnit.Seconds" /> display values are
    ///     multiplied by 1000 to convert to milliseconds.
    /// </summary>
    [Theory]
    [InlineData(1.5, 1500.0)]
    [InlineData(0.0, 0.0)]
    [InlineData(0.001, 1.0)]
    public void DisplayToMilliseconds_Seconds_MultipliesByThousand(double display, double expected)
    {
        Assert.Equal(expected, UnitFormatter.DisplayToMilliseconds(display, TimeUnit.Seconds));
    }

    /// <summary>
    ///     Verifies that <see cref="TimeUnit.Milliseconds" /> display values pass
    ///     through unchanged.
    /// </summary>
    [Theory]
    [InlineData(1500.0)]
    [InlineData(0.0)]
    public void DisplayToMilliseconds_Milliseconds_ReturnsUnchanged(double display)
    {
        Assert.Equal(display, UnitFormatter.DisplayToMilliseconds(display, TimeUnit.Milliseconds));
    }

    /// <summary>
    ///     Verifies that <see cref="TimeUnit.SpeedPercent" /> display values pass
    ///     through unchanged (default arm).
    /// </summary>
    [Fact]
    public void DisplayToMilliseconds_SpeedPercent_ReturnsUnchanged()
    {
        Assert.Equal(75.0, UnitFormatter.DisplayToMilliseconds(75.0, TimeUnit.SpeedPercent));
    }

    /// <summary>
    ///     Verifies that speed-percent values are formatted with one decimal place
    ///     using invariant culture.
    /// </summary>
    [Theory]
    [InlineData(50.0, "50.0")]
    [InlineData(0.0, "0.0")]
    [InlineData(100.0, "100.0")]
    [InlineData(33.333, "33.3")]
    [InlineData(-5.5, "-5.5")]
    [InlineData(0.04, "0.0")]
    public void FormatSpeedPercent_ReturnsF1Format(double value, string expected)
    {
        Assert.Equal(expected, UnitFormatter.FormatSpeedPercent(value));
    }

    /// <summary>
    ///     Verifies that valid numeric strings parse successfully and produce the
    ///     correct value.
    /// </summary>
    [Theory]
    [InlineData("3.14", 3.14)]
    [InlineData("0", 0.0)]
    [InlineData("-1.5", -1.5)]
    [InlineData("1e2", 100.0)]
    public void TryParseDouble_ValidInput_ReturnsTrueWithValue(string text, double expected)
    {
        var success = UnitFormatter.TryParseDouble(text, out var value);

        Assert.True(success);
        Assert.Equal(expected, value, 5);
    }

    /// <summary>
    ///     Verifies that null, empty, whitespace-only, and non-numeric strings
    ///     return false.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("12.34.56")]
    [InlineData("--5")]
    public void TryParseDouble_InvalidInput_ReturnsFalse(string? text)
    {
        Assert.False(UnitFormatter.TryParseDouble(text, out _));
    }

    /// <summary>
    ///     Verifies that <see cref="DistanceUnit.Percent" /> returns the percent
    ///     value formatted with one decimal place.
    /// </summary>
    [Theory]
    [InlineData(50.0, "50.0")]
    [InlineData(0.0, "0.0")]
    [InlineData(100.0, "100.0")]
    public void FormatPercent_PercentUnit_ReturnsF1(double percent, string expected)
    {
        var result = UnitFormatter.FormatPercent(
            percent, DistanceUnit.Percent, MicrometersPerStep, StepsInHundredPercent);

        Assert.Equal(expected, result);
    }

    /// <summary>
    ///     Verifies that <see cref="DistanceUnit.Millimeter" /> converts the percent
    ///     value to millimeters and formats with two decimal places.
    ///     100 % = 1000 steps * 1.25 µm/step = 1250 µm = 1.25 mm.
    /// </summary>
    [Fact]
    public void FormatPercent_Millimeter_ReturnsConvertedF2()
    {
        var result100 = UnitFormatter.FormatPercent(
            100.0, DistanceUnit.Millimeter, MicrometersPerStep, StepsInHundredPercent);
        var result50 = UnitFormatter.FormatPercent(
            50.0, DistanceUnit.Millimeter, MicrometersPerStep, StepsInHundredPercent);

        Assert.Equal("1.25", result100);
        Assert.Equal("0.62", result50);
    }

    /// <summary>
    ///     Verifies that <see cref="DistanceUnit.Micrometer" /> converts the percent
    ///     value to micrometers and formats with one decimal place.
    ///     100 % = 1250.0 µm.
    /// </summary>
    [Fact]
    public void FormatPercent_Micrometer_ReturnsConvertedF1()
    {
        var result100 = UnitFormatter.FormatPercent(
            100.0, DistanceUnit.Micrometer, MicrometersPerStep, StepsInHundredPercent);
        var result50 = UnitFormatter.FormatPercent(
            50.0, DistanceUnit.Micrometer, MicrometersPerStep, StepsInHundredPercent);

        Assert.Equal("1250.0", result100);
        Assert.Equal("625.0", result50);
    }

    /// <summary>
    ///     Verifies that when the device is not homed (stepsInHundredPercent &lt;= 0),
    ///     absolute units return "0" because the conversion factor is unavailable.
    /// </summary>
    [Theory]
    [InlineData(DistanceUnit.Millimeter)]
    [InlineData(DistanceUnit.Micrometer)]
    public void FormatPercent_NotHomed_ReturnsZero(DistanceUnit unit)
    {
        var result = UnitFormatter.FormatPercent(50.0, unit, MicrometersPerStep, 0);

        Assert.Equal("0", result);
    }

    /// <summary>
    ///     Verifies that when micrometersPerStep is zero, absolute units return "0"
    ///     because the conversion factor is unavailable.
    /// </summary>
    [Theory]
    [InlineData(DistanceUnit.Millimeter)]
    [InlineData(DistanceUnit.Micrometer)]
    public void FormatPercent_ZeroMicrometersPerStep_ReturnsZero(DistanceUnit unit)
    {
        var result = UnitFormatter.FormatPercent(50.0, unit, 0.0, StepsInHundredPercent);

        Assert.Equal("0", result);
    }

    /// <summary>
    ///     Verifies that <see cref="DistanceUnit.Percent" /> returns the display
    ///     value directly as the percent value.
    /// </summary>
    [Theory]
    [InlineData(50.0)]
    [InlineData(0.0)]
    [InlineData(100.0)]
    public void TryDisplayToPercent_PercentUnit_ReturnsDirectly(double display)
    {
        var success = UnitFormatter.TryDisplayToPercent(
            display, DistanceUnit.Percent, MicrometersPerStep, StepsInHundredPercent,
            out var percent);

        Assert.True(success);
        Assert.Equal(display, percent);
    }

    /// <summary>
    ///     Verifies that <see cref="DistanceUnit.Millimeter" /> converts the display
    ///     value back to percent. 1.25 mm = 100 %, 0.625 mm = 50 %.
    /// </summary>
    [Fact]
    public void TryDisplayToPercent_Millimeter_ReturnsConverted()
    {
        UnitFormatter.TryDisplayToPercent(
            1.25, DistanceUnit.Millimeter, MicrometersPerStep, StepsInHundredPercent,
            out var percent100);
        UnitFormatter.TryDisplayToPercent(
            0.625, DistanceUnit.Millimeter, MicrometersPerStep, StepsInHundredPercent,
            out var percent50);

        Assert.Equal(100.0, percent100, 5);
        Assert.Equal(50.0, percent50, 5);
    }

    /// <summary>
    ///     Verifies that <see cref="DistanceUnit.Micrometer" /> converts the display
    ///     value back to percent. 1250 µm = 100 %, 625 µm = 50 %.
    /// </summary>
    [Fact]
    public void TryDisplayToPercent_Micrometer_ReturnsConverted()
    {
        UnitFormatter.TryDisplayToPercent(
            1250.0, DistanceUnit.Micrometer, MicrometersPerStep, StepsInHundredPercent,
            out var percent100);
        UnitFormatter.TryDisplayToPercent(
            625.0, DistanceUnit.Micrometer, MicrometersPerStep, StepsInHundredPercent,
            out var percent50);

        Assert.Equal(100.0, percent100, 5);
        Assert.Equal(50.0, percent50, 5);
    }

    /// <summary>
    ///     Verifies that when the device is not homed (stepsInHundredPercent &lt;= 0),
    ///     absolute units return false and set percent to 0.
    /// </summary>
    [Theory]
    [InlineData(DistanceUnit.Millimeter)]
    [InlineData(DistanceUnit.Micrometer)]
    public void TryDisplayToPercent_NotHomed_ReturnsFalse(DistanceUnit unit)
    {
        var success = UnitFormatter.TryDisplayToPercent(
            50.0, unit, MicrometersPerStep, 0, out var percent);

        Assert.False(success);
        Assert.Equal(0.0, percent);
    }

    /// <summary>
    ///     Verifies that when micrometersPerStep is zero, absolute units return false
    ///     because the conversion factor is unavailable.
    /// </summary>
    [Theory]
    [InlineData(DistanceUnit.Millimeter)]
    [InlineData(DistanceUnit.Micrometer)]
    public void TryDisplayToPercent_ZeroMicrometersPerStep_ReturnsFalse(DistanceUnit unit)
    {
        var success = UnitFormatter.TryDisplayToPercent(
            50.0, unit, 0.0, StepsInHundredPercent, out var percent);

        Assert.False(success);
        Assert.Equal(0.0, percent);
    }

    /// <summary>
    ///     Verifies roundtrip consistency for <see cref="DistanceUnit.Millimeter" />:
    ///     format 40 % to mm, parse the string, convert back to percent.
    ///     40 % = 0.50 mm which survives F2 formatting without rounding loss.
    /// </summary>
    [Fact]
    public void TryDisplayToPercent_Roundtrip_Millimeter()
    {
        var formatted = UnitFormatter.FormatPercent(
            40.0, DistanceUnit.Millimeter, MicrometersPerStep, StepsInHundredPercent);
        Assert.True(UnitFormatter.TryParseDouble(formatted, out var parsed));

        var success = UnitFormatter.TryDisplayToPercent(
            parsed, DistanceUnit.Millimeter, MicrometersPerStep, StepsInHundredPercent,
            out var percent);

        Assert.True(success);
        Assert.Equal(40.0, percent, 1);
    }

    /// <summary>
    ///     Verifies roundtrip consistency for <see cref="DistanceUnit.Micrometer" />:
    ///     format 50 % to µm, parse the string, convert back to percent.
    /// </summary>
    [Fact]
    public void TryDisplayToPercent_Roundtrip_Micrometer()
    {
        var formatted = UnitFormatter.FormatPercent(
            50.0, DistanceUnit.Micrometer, MicrometersPerStep, StepsInHundredPercent);
        Assert.True(UnitFormatter.TryParseDouble(formatted, out var parsed));

        var success = UnitFormatter.TryDisplayToPercent(
            parsed, DistanceUnit.Micrometer, MicrometersPerStep, StepsInHundredPercent,
            out var percent);

        Assert.True(success);
        Assert.Equal(50.0, percent, 1);
    }
}

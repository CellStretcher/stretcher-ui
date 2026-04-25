using System.Text.RegularExpressions;
using StretcherUI.Util;
using Xunit;

namespace StretcherUI.Tests.Util;

/// <summary>
///     Tests for the <see cref="NameCounter" /> util.
/// </summary>
public partial class NameCounterTests
{
    /// <summary>
    ///     Pattern matching "Point N" where N is a positive integer.
    /// </summary>
    private static readonly Regex PointPattern = PointRegex();

    /// <summary>
    ///     Verifies that an empty names collection yields 1, the lowest positive integer.
    /// </summary>
    [Fact]
    public void NextFreeNumber_EmptyNames_ReturnsOne()
    {
        var result = NameCounter.NextFreeNumber(PointPattern, []);

        Assert.Equal(1, result);
    }

    /// <summary>
    ///     Verifies that when no names match the pattern (e.g. user-renamed items),
    ///     the method returns 1.
    /// </summary>
    [Fact]
    public void NextFreeNumber_NoMatches_ReturnsOne()
    {
        var names = new[] { "Custom Name", "Renamed", "Something Else" };

        var result = NameCounter.NextFreeNumber(PointPattern, names);

        Assert.Equal(1, result);
    }

    /// <summary>
    ///     Verifies that when names contain consecutive numbers starting from 1,
    ///     the method returns the next integer in the sequence.
    /// </summary>
    [Theory]
    [InlineData(1, 2)]
    [InlineData(3, 4)]
    [InlineData(5, 6)]
    public void NextFreeNumber_ConsecutiveFromOne_ReturnsNext(int count, int expected)
    {
        var names = Enumerable.Range(1, count).Select(i => $"Point {i}");

        var result = NameCounter.NextFreeNumber(PointPattern, names);

        Assert.Equal(expected, result);
    }

    /// <summary>
    ///     Verifies that when there is a gap in the sequence, the method returns
    ///     the lowest missing number rather than appending after the highest.
    /// </summary>
    [Fact]
    public void NextFreeNumber_GapInSequence_FillsGap()
    {
        var names = new[] { "Point 1", "Point 3", "Point 4" };

        var result = NameCounter.NextFreeNumber(PointPattern, names);

        Assert.Equal(2, result);
    }

    /// <summary>
    ///     Verifies that when the first number is missing, the method returns 1
    ///     even though higher numbers are present.
    /// </summary>
    [Fact]
    public void NextFreeNumber_FirstNumberMissing_ReturnsOne()
    {
        var names = new[] { "Point 2", "Point 3" };

        var result = NameCounter.NextFreeNumber(PointPattern, names);

        Assert.Equal(1, result);
    }

    /// <summary>
    ///     Verifies that non-matching names are ignored and only pattern-matching
    ///     entries contribute to the used-number set.
    /// </summary>
    [Fact]
    public void NextFreeNumber_MixedMatchingAndNonMatching_IgnoresNonMatching()
    {
        var names = new[] { "Point 1", "Custom Name", "Point 2", "Renamed" };

        var result = NameCounter.NextFreeNumber(PointPattern, names);

        Assert.Equal(3, result);
    }

    /// <summary>
    ///     Verifies that duplicate numbers in the input do not affect the result.
    /// </summary>
    [Fact]
    public void NextFreeNumber_DuplicateNumbers_IgnoresDuplicates()
    {
        var names = new[] { "Point 1", "Point 1", "Point 2" };

        var result = NameCounter.NextFreeNumber(PointPattern, names);

        Assert.Equal(3, result);
    }

    /// <summary>
    ///     Verifies that when only very large numbers are used, the method returns 1
    ///     because it starts searching from the lowest positive integer.
    /// </summary>
    [Fact]
    public void NextFreeNumber_LargeGap_ReturnsOne()
    {
        var names = new[] { "Point 100", "Point 200" };

        var result = NameCounter.NextFreeNumber(PointPattern, names);

        Assert.Equal(1, result);
    }

    /// <summary>
    ///     Verifies that the method works with a different regex pattern
    ///     (protocol naming convention).
    /// </summary>
    [Fact]
    public void NextFreeNumber_DifferentPattern_WorksWithProtocolRegex()
    {
        var pattern = ProtocolRegex();
        var names = new[] { "New Protocol 1", "New Protocol 2" };

        var result = NameCounter.NextFreeNumber(pattern, names);

        Assert.Equal(3, result);
    }

    /// <summary>
    ///     Verifies the correct return value when only a single matching name exists:
    ///     returns 2 when "Point 1" is taken, or 1 when a higher number is taken.
    /// </summary>
    [Theory]
    [InlineData("Point 1", 2)]
    [InlineData("Point 5", 1)]
    public void NextFreeNumber_SingleElement_ReturnsExpected(string name, int expected)
    {
        var result = NameCounter.NextFreeNumber(PointPattern, [name]);

        Assert.Equal(expected, result);
    }

    [GeneratedRegex(@"^Point (\d+)$")]
    private static partial Regex PointRegex();
    [GeneratedRegex(@"^New Protocol (\d+)$")]
    private static partial Regex ProtocolRegex();
}

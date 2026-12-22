using System.Globalization;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class DecibelsTests
{
    [Theory]
    [InlineData("-6.50 dB", -6.5)]
    [InlineData("+2.1 dB", 2.1)]
    [InlineData("-6.5", -6.5)]
    [InlineData("  -6.50   DB  ", -6.5)]
    [InlineData("0.00 db", 0)]
    [InlineData("1e1 dB", 10)]
    public void TryParse_ReadsTagText(string text, double expected)
    {
        Assert.True(Decibels.TryParse(text, out Decibels gain));
        Assert.Equal(expected, gain.Value, 9);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("dB")]
    [InlineData("loud")]
    [InlineData("-6,50 dB")]
    [InlineData("NaN")]
    [InlineData("Infinity dB")]
    [InlineData("1e400")]
    [InlineData("-6.50 dB dB")]
    public void TryParse_RejectsAnythingElse(string? text)
    {
        Assert.False(Decibels.TryParse(text, out Decibels gain));
        Assert.Equal(default, gain);
    }

    [Fact]
    public void TryParse_IgnoresTheCultureOfTheThread()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("sl-SI");
        try
        {
            Assert.True(Decibels.TryParse("-6.20 dB", out Decibels gain));
            Assert.Equal(-6.2, gain.Value, 9);
            Assert.Equal("-6.20 dB", gain.ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}

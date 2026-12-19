using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class SdtsAudioRangeTests
{
    [Fact]
    public void Range_HoldsItsBounds_AndItsLength()
    {
        var range = new SdtsAudioRange(10, 25);

        Assert.Equal((10L, 25L, 15L), (range.Start, range.End, range.Length));
        Assert.Equal(new SdtsAudioRange(10, 25), range);
    }

    [Theory]
    [InlineData(-1, 5)]
    [InlineData(5, 5)]
    [InlineData(6, 5)]
    public void InvalidRange_Throws(long start, long end) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new SdtsAudioRange(start, end));
}

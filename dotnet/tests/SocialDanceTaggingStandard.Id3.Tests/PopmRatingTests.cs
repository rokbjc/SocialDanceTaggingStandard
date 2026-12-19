using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class PopmRatingTests
{
    private const int FiveStars = 10;

    [Fact]
    public void EveryHalfStarStep_RoundTrips() =>
        Assert.All(Enumerable.Range(0, FiveStars + 1), step => Assert.Equal(step, PopmRating.ToHalfStars(PopmRating.FromHalfStars(step))));

    [Theory]
    [InlineData(196, 8)]
    [InlineData(255, 10)]
    [InlineData(32, 3)]
    [InlineData(-5, 0)]
    [InlineData(300, 10)]
    public void ToHalfStars_TakesTheNearestStep(int popmByte, int halfStars) => Assert.Equal(halfStars, PopmRating.ToHalfStars(popmByte));

    [Theory]
    [InlineData(-1)]
    [InlineData(11)]
    public void FromHalfStars_RejectsAStepOutsideTheScale(int halfStars) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => PopmRating.FromHalfStars(halfStars));
}

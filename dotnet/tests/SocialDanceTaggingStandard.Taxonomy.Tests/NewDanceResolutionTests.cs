using SocialDanceTaggingStandard.Taxonomy;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class NewDanceResolutionTests
{
    private static readonly SocialDanceVocabulary Vocab = SocialDanceVocabulary.LoadDefault();

    [Theory]
    [InlineData("swing", "Slow Bal", "Slow Balboa")]
    [InlineData("swing", "SBL", "Slow Balboa")]
    [InlineData("swing", "BLB", "Balboa")]
    [InlineData("swing", "Laminoo", "Laminu")]
    [InlineData("country", "Texas Two-Step", "Country Two-Step")]
    [InlineData("country", "Western Waltz", "Country Waltz")]
    [InlineData("country", "NC2S", "Nightclub Two-Step")]
    [InlineData("country", "Line Dancing", "Line Dance")]
    [InlineData("early", "Country Polka", "Polka")]
    public void Resolve_FindsTheDance(string pack, string token, string canonical) =>
        Assert.Equal(canonical, Vocab.Packs[new PackId(pack)].Dances.Resolve(token)?.Canonical);

    [Theory]
    [InlineData("Two-Step")]
    [InlineData("Two Step")]
    public void Resolve_BareTwoStep_IsOneDanceAcrossAllPacks_AndStaysARhythm(string token)
    {
        var dances = Vocab.Packs.Values.Select(pack => pack.Dances.Resolve(token)?.Canonical).OfType<string>();

        Assert.Equal(["Country Two-Step"], dances);
        Assert.Equal("Two-step", Vocab.Core[new DimensionId("rhythmic_feel")].Resolve(token)?.Canonical);
    }

    [Fact]
    public void LineDance_HasNoTempoBand_AndCountryDancesSitUnderTheGroup()
    {
        Assert.Null(Dances.Country.LineDance.Tempo);
        Assert.Equal("country-western", Dances.Country.CountrySwing.Parent);
    }
}

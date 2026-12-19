using SocialDanceTaggingStandard.Taxonomy;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

/// <summary>A value written before spec 0.3.0, when vocality also held who sings, resolves in both dimensions.</summary>
public sealed class VocalitySplitTests
{
    private static readonly SocialDanceVocabulary Vocab = SocialDanceVocabulary.LoadDefault();

    [Theory]
    [InlineData("Male", "Vocal", "Male")]
    [InlineData("Duet", "Vocal", "Duet")]
    [InlineData("Vocal Male", "Vocal", "Male")]
    [InlineData("VF", "Vocal", "Female")]
    [InlineData("Vocal Female (featured)", "Feature", "Female")]
    [InlineData("VXM", "Feature", "Male")]
    [InlineData("Vocal Male (featured as Scat)", "Scat", "Male")]
    [InlineData("Vocal Trio (Female)", "Vocal", "Group")]
    public void LegacyValue_ResolvesInVocalityAndInLeadVocal(string legacy, string vocality, string leadVocal)
    {
        Assert.Equal(vocality, Vocab.Vocality().Resolve(legacy).Canonical);
        Assert.Equal(leadVocal, Vocab.LeadVocal().Resolve(legacy).Canonical);
    }

    [Theory]
    [InlineData("Instrumental")]
    [InlineData("Vocal")]
    [InlineData("Feature")]
    public void VocalityOnlyValue_IsNoLeadVocal(string value) => Assert.False(Vocab.LeadVocal().Resolve(value).IsKnown);
}

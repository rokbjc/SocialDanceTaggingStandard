using SocialDanceTaggingStandard.Taxonomy;
using SocialDanceTaggingStandard.Taxonomy.Selection;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

/// <summary>What <see cref="SongSelector"/> adds to the conformance vectors: dances without a rule and customized vocabularies.</summary>
public sealed class SongSelectorTests
{
    private static readonly SocialDanceVocabulary Baseline = SocialDanceVocabulary.LoadDefault();

    [Fact]
    public void DanceWithoutARule_HasNoResult()
    {
        var selector = new SongSelector(Baseline);
        var lineDance = Baseline.Packs[PackIds.Country].Dances.Resolve("Line Dance")!;

        Assert.DoesNotContain(lineDance, selector.Dances);
        Assert.Null(selector.Evaluate(lineDance, new SongTags { Bpm = 120 }));
    }

    [Fact]
    public void AliasOfACustomizedVocabulary_Counts()
    {
        var overlay = new VocabularyOverlay().AddAlias(DimensionIds.Genre, "Big Band", "My big bands");

        Assert.Equal(SelectionGroup.TooFewTags, Balboa(Baseline, "My big bands"));
        Assert.Equal(SelectionGroup.Fits, Balboa(Baseline.With(overlay), "My big bands"));
    }

    [Theory]
    [InlineData("jazz")]
    [InlineData("Jazz")]
    public void AddedGenre_IsRelatedThroughItsParent(string parent)
        => Assert.Equal(SelectionGroup.Check, Balboa(Baseline.With(WithGenres(("user-jazz", "User Jazz", parent))), "User Jazz"));

    [Fact]
    public void AddedGenresThatNameEachOtherAsParent_DoNotHang()
    {
        var overlay = WithGenres(("user-a", "User A", "user-b"), ("user-b", "User B", "user-a"));

        Assert.Equal(SelectionGroup.DoesNotFit, Balboa(Baseline.With(overlay), "User A"));
    }

    [Fact]
    public void RemovedDance_HasNoRule()
    {
        var overlay = new VocabularyOverlay().RemoveTerm(SocialDanceVocabulary.DancesDimension, "balboa");

        Assert.DoesNotContain(new SongSelector(Baseline.With(overlay)).Dances, dance => dance.Id == "balboa");
    }

    private static SelectionGroup Balboa(SocialDanceVocabulary vocabulary, string genre)
    {
        var selector = new SongSelector(vocabulary);
        var balboa = selector.Dances.Single(dance => dance.Id == "balboa");
        return selector.Evaluate(balboa, new SongTags { Bpm = 200, Genres = [genre] })!.Group;
    }

    private static VocabularyOverlay WithGenres(params (string Id, string Name, string Parent)[] genres)
    {
        var overlay = new VocabularyOverlay();
        foreach (var (id, name, parent) in genres)
        {
            overlay.AddTerm(DimensionIds.Genre, new VocabularyTerm(id, name, [], false, new Dictionary<string, object?> { ["parent"] = parent }));
        }
        return overlay;
    }
}

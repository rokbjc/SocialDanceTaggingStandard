using SocialDanceTaggingStandard.Taxonomy;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

/// <summary>Which dances are values of their own, which pack holds them, and which names stay out.</summary>
public sealed class DanceVocabularyGapsTests
{
    private static readonly SocialDanceVocabulary Vocab = SocialDanceVocabulary.LoadDefault();

    [Theory]
    [InlineData("Struttin'")]
    [InlineData("Savoy Walk")]
    [InlineData("Texas Shuffle")]
    [InlineData("Chicago Triple")]
    [InlineData("Piedmont Triple")]
    [InlineData("Funky Butt")]
    public void BluesIdiom_IsABluesPackValue_WithNoInventedTempo(string idiom)
    {
        var term = Vocab.Packs[PackIds.Blues].Dances.Resolve(idiom);

        Assert.NotNull(term);
        Assert.Equal("blues-idiom", term!.Family);
        // No blues-dance source gives an idiom a BPM range, so none is stored.
        var typed = Dances.Blues.All.Single(d => d.Canonical == idiom);
        Assert.Null(typed.Tempo);
    }

    [Theory]
    [InlineData("Grind")]
    [InlineData("Fishtail")]
    public void JookinMovement_IsNotADanceValue(string movement)
        // Sources treat these as movement vocabulary inside jookin', with no music profile of their own.
        => Assert.Null(Vocab.Dances([.. Vocab.Packs.Keys]).Resolve(movement));

    [Fact]
    public void Struttin_DoesNotClaimTheNewOrleansStrut()
        => Assert.Null(Vocab.Packs[PackIds.Blues].Dances.Resolve("Strut"));

    [Fact]
    public void BluesBand_IsTheComfortableSocialRange()
        => Assert.Equal(new BpmRange(60, 120), Dances.Blues.BluesDancing.Tempo);

    [Fact]
    public void WestCoastSwingAndCarolinaShag_AreOptInPacks_ResolvableByCode()
    {
        Assert.Equal("West Coast Swing", Vocab.Packs[PackIds.WestCoastSwing].Dances.Resolve("WCS")!.Canonical);
        Assert.Equal("Carolina Shag", Vocab.Packs[PackIds.CarolinaShag].Dances.Resolve("CAS")!.Canonical);

        // Not in the swing pack: a swing+blues library that never enables these packs never sees them.
        Assert.Null(Vocab.Packs[PackIds.Swing].Dances.Resolve("West Coast Swing"));
        Assert.Null(Vocab.Packs[PackIds.Swing].Dances.Resolve("Carolina Shag"));
    }

    [Fact]
    public void CarolinaShag_IsDistinctFromTheSwingEraShags()
    {
        var dances = Vocab.Dances([.. Vocab.Packs.Keys]);

        var carolina = dances.Resolve("Carolina Shag")!;
        Assert.NotEqual(dances.Resolve("Collegiate Shag")!.Id, carolina.Id);
        Assert.NotEqual(dances.Resolve("St. Louis Shag")!.Id, carolina.Id);
    }

    [Theory]
    [InlineData("HUS")]
    [InlineData("New York Hustle")]
    [InlineData("Latin Hustle")]
    public void Hustle_IsAnOptInPack_ResolvableByCodeAndAlias(string token)
    {
        Assert.Equal("Hustle", Vocab.Packs[PackIds.Disco].Dances.Resolve(token)!.Canonical);
        Assert.Null(Vocab.Packs[PackIds.Swing].Dances.Resolve(token));
    }

    [Theory]
    [InlineData("DFX")]
    [InlineData("Disco Fox")]
    public void Discofox_IsItsOwnDance_InTheOptInDiscoPack(string token)
    {
        Assert.Equal("Discofox", Vocab.Packs[PackIds.Disco].Dances.Resolve(token)!.Canonical);
        Assert.Null(Vocab.Packs[PackIds.Swing].Dances.Resolve(token));
    }

    [Fact]
    public void LineHustle_IsNotResolvedToThePartnerDance()
        => Assert.Null(Vocab.Dances([.. Vocab.Packs.Keys]).Resolve("Line Hustle"));

    [Theory]
    [InlineData("Cha-Cha-Cha (Ballroom)", "Cha-Cha (Intl)")]
    [InlineData("Samba (Ballroom)", "Samba (Intl)")]
    [InlineData("Rumba (Ballroom)", "Rumba (Intl)")]
    [InlineData("Jive (Ballroom)", "Jive (Intl)")]
    [InlineData("Tango (International)", "Tango (Intl)")]
    public void OldNameOfAnInternationalDance_ResolvesToTheNewName(string token, string canonical)
        => Assert.Equal(canonical, Vocab.Dances([.. Vocab.Packs.Keys]).Resolve(token)!.Canonical);

    [Theory]
    [InlineData("Cha-Cha-Cha", "cha-cha")]
    [InlineData("Cha Cha", "cha-cha")]
    [InlineData("Cha-Cha (Intl)", "cha-cha-ballroom")]
    [InlineData("International Cha Cha", "cha-cha-ballroom")]
    public void EachChaCha_IsItsOwnDance(string token, string id)
        => Assert.Equal(id, Vocab.Dances([.. Vocab.Packs.Keys]).Resolve(token)!.Id);

    [Theory]
    [InlineData("Jive", "jive")]
    [InlineData("Rockabilly Jive", "rockabilly-jive")]
    [InlineData("Jive (Intl)", "jive-ballroom")]
    public void EachJive_IsItsOwnDance(string token, string id)
        => Assert.Equal(id, Vocab.Dances([.. Vocab.Packs.Keys]).Resolve(token)!.Id);

    [Fact]
    public void WestCoastBlues_IsABluesChildGenre()
    {
        var genre = Vocab.Dimension(DimensionIds.Genre)!.Resolve("West Coast Blues");

        Assert.NotNull(genre);
        Assert.Equal("blues", Genres.WestCoastBlues.Parent);
    }

    [Fact]
    public void Routine_HasNoBaselineValues_AndKeepsAnyStoredName()
    {
        Assert.Empty(Routines.All);

        RoutineField read = Vocab.Routine().Read("Shim Sham:original; Our Own Line Dance");

        Assert.Equal(["Shim Sham:original", "Our Own Line Dance"], read.Values.Select(value => value.StoredValue));
        Assert.All(read.Values, value => Assert.False(value.IsKnown));
    }

    [Fact]
    public void RoutineField_IsBackedByTheRoutineDimension()
        => Assert.Equal(DimensionIds.Routine.Value, SocialDanceTaggingStandard.FieldCatalog.For(FieldIds.Routine)!.BackingDimension);
}

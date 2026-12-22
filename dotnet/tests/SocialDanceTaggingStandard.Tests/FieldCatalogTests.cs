using SocialDanceTaggingStandard;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

/// <summary>The runtime field-metadata catalog (generated from data/fields.yaml): every field is
/// reachable through its <see cref="FieldId"/>, and the backing-dimension mapping matches the two
/// deliberate splits the spec documents.</summary>
public sealed class FieldCatalogTests
{
    [Fact]
    public void EveryFieldId_HasMetadata_ReachableAtRuntime()
    {
        // FieldIds.ByValue also carries the standard-library ids (title/artist/…), which are NOT SDTS
        // fields and are deliberately absent from the catalog; the taxonomy fields must all be present.
        foreach (var meta in FieldCatalog.All.Values)
        {
            Assert.False(string.IsNullOrWhiteSpace(meta.DisplayName));
            Assert.False(string.IsNullOrWhiteSpace(meta.Description));
            Assert.Same(meta, FieldCatalog.For(meta.Id));
        }
    }

    [Fact]
    public void For_KnownField_ReturnsItsDisplayNameAndDescription()
    {
        var feel = FieldCatalog.For(FieldIds.RhythmicFeel);

        Assert.NotNull(feel);
        Assert.Equal("Rhythmic Feel", feel!.DisplayName);
        Assert.Contains("feel", feel.Description, System.StringComparison.OrdinalIgnoreCase);
        Assert.Equal("taxonomy", feel.Layer);
    }

    [Fact]
    public void For_StandardLibraryFieldId_IsNull()
    {
        // A title/artist FieldId exists for keying a taxonomy-agnostic map, but it is not an SDTS field
        // and carries no spec metadata: the catalog says so by returning null rather than a blank record.
        Assert.Null(FieldCatalog.For(FieldIds.Title));
        Assert.Null(FieldCatalog.For(FieldIds.Artist));
    }

    [Theory]
    [InlineData("dance", "dances")]                 // the field is singular; its dimension is the plural union
    [InlineData("instrument_led", "instrument")]    // bound to the unified instrument dimension
    [InlineData("genre", "genre")]                  // the identity case
    public void BackingDimension_TracksTheDeliberateSplits(string fieldId, string expectedDimension)
        => Assert.Equal(expectedDimension, FieldCatalog.For(new FieldId(fieldId))!.BackingDimension);

    [Theory]
    [InlineData("bpm")]      // a number
    [InlineData("meter")]    // an intrinsic enum, not a vocabulary dimension
    [InlineData("regions")]  // a composite
    public void BackingDimension_IsNull_ForFieldsWithNoVocabulary(string fieldId)
        => Assert.Null(FieldCatalog.For(new FieldId(fieldId))!.BackingDimension);

    [Theory]
    [InlineData("energy", ScaleKind.Unipolar, new[] { 2, 4, 6, 8, 10 })]
    [InlineData("danceability", ScaleKind.Unipolar, new[] { 2, 4, 6, 8, 10 })]
    [InlineData("valence", ScaleKind.Bipolar, new[] { 1, 3, 5, 7, 9 })]
    public void Scale_DescribesFiveDistinctAnchorsOfItsKind(string fieldId, ScaleKind kind, int[] anchors)
    {
        var field = FieldCatalog.For(new FieldId(fieldId))!;

        Assert.Equal(kind, field.ScaleKind);
        Assert.Equal(anchors, field.Scale.Select(step => step.Value));
        Assert.Equal(5, field.Scale.Select(step => step.Description).Distinct().Count());
        Assert.False(string.IsNullOrWhiteSpace(field.ScaleNote));
    }

    [Theory]
    [InlineData("bpm")]     // a number, not a judgement
    [InlineData("rating")]  // stars, but stored in its standard frames (POPM, rate, RATING), not as 1 to 10
    public void Scale_IsEmpty_ForAFieldWithoutAnSdtsScale(string fieldId)
    {
        var field = FieldCatalog.For(new FieldId(fieldId))!;

        Assert.Null(field.ScaleKind);
        Assert.Empty(field.Scale);
        Assert.Null(field.ScaleNote);
    }

    [Theory]
    [InlineData(ScaleKind.Unipolar, 1, 0.5)]
    [InlineData(ScaleKind.Unipolar, 7, 3.5)]
    [InlineData(ScaleKind.Unipolar, 10, 5.0)]
    [InlineData(ScaleKind.Bipolar, 1, -2.0)]
    [InlineData(ScaleKind.Bipolar, 4, -0.5)]
    [InlineData(ScaleKind.Bipolar, 5, 0.0)]
    [InlineData(ScaleKind.Bipolar, 9, 2.0)]
    public void Position_FollowsTheFixedRuleOfItsKind(ScaleKind kind, int value, double expected)
        => Assert.Equal(expected, kind.Position(value));

    [Theory]
    [InlineData(ScaleKind.Unipolar, 0)]
    [InlineData(ScaleKind.Unipolar, 11)]
    [InlineData(ScaleKind.Bipolar, 0)]
    [InlineData(ScaleKind.Bipolar, 10)]
    public void Position_RejectsAValueOutsideTheStoredRange(ScaleKind kind, int value)
        => Assert.Throws<ArgumentOutOfRangeException>(() => kind.Position(value));
}

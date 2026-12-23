using SocialDanceTaggingStandard.Containers;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class FieldSourcesTests
{
    [Fact]
    public void MusicBrainzWorkId_IsStoredUnderTheNamesOfPicard()
    {
        var picardName = new TagKey("MusicBrainz Work Id");

        Assert.Equal(SourceKey.ForUserText(picardName, TagFormat.Id3v2), FieldSources.Of(FieldIds.MusicbrainzWorkId, TagFormat.Id3v2));
        Assert.Equal(SourceKey.ForUserText(picardName, TagFormat.Mp4), FieldSources.Of(FieldIds.MusicbrainzWorkId, TagFormat.Mp4));
        Assert.Equal(SourceKey.VorbisField("MUSICBRAINZ_WORKID"), FieldSources.Of(FieldIds.MusicbrainzWorkId, TagFormat.VorbisComment));
    }
}

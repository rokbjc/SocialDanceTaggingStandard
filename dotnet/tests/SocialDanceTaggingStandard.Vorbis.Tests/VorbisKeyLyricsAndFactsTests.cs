using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Sync;
using SocialDanceTaggingStandard.TestKit;
using SocialDanceTaggingStandard.Vorbis;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class VorbisKeyLyricsAndFactsTests : IDisposable
{
    private static readonly byte[] Picture = [0, 0, 0, 3, 0, 0, 0, 9, .. "image/png"u8, .. new byte[20], 0, 0, 0, 2, 7, 8];

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-vorbis-key-");
    private readonly FileInfo _flac;

    public VorbisKeyLyricsAndFactsTests() => _flac = new FileInfo(Path.Join(_directory.FullName, "song.flac"));

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void UserTextKeys_ListTheFields_InTheOrderOfTheirFirstOccurrence()
    {
        SyntheticFlac.Write(_flac, "ZETA=1", "ALPHA=2", "ZETA=3", "EMPTY=", "MID=4");

        using var flac = new FlacFile(_flac);
        var keyed = Assert.IsAssignableFrom<ISdtsKeyedSource>(flac.UserText);

        Assert.Equal(["ZETA", "ALPHA", "MID"], keyed.Keys.Select(key => key.Value));
    }

    [Fact]
    public void UserTextKeys_KeepTheFileOrderAfterARemoval_AndPutANewKeyLast()
    {
        SyntheticFlac.Write(_flac, "ZETA=1", "ALPHA=2", "MID=3");
        using var flac = new FlacFile(_flac);
        var keyed = (ISdtsKeyedSource)flac.UserText;

        keyed.Remove(new TagKey("ZETA"));
        keyed.Set(new TagKey("NEW"), "4");
        keyed.Set(new TagKey("ZETA"), "5");

        Assert.Equal(["ZETA", "ALPHA", "MID", "NEW"], keyed.Keys.Select(key => key.Value));
    }

    [Fact]
    public void UserTextKeys_OfALowerCaseField_ReadBack()
    {
        SyntheticFlac.Write(_flac, "custom8=Live");

        using var flac = new FlacFile(_flac);
        var keyed = (ISdtsKeyedSource)flac.UserText;

        TagKey key = Assert.Single(keyed.Keys);
        Assert.Equal("Live", keyed.Get(key));
    }

    [Fact]
    public void InitialKeyAndLyrics_AreWrittenAsOneFieldEach_AndReadBack()
    {
        SyntheticFlac.Write(_flac, "INITIALKEY=Am", "INITIALKEY=Cm", "LYRICS=old");

        using (var flac = new FlacFile(_flac))
        {
            flac.InitialKey = "Abm";
            flac.Lyrics = "Shiny stockings\nč";
            flac.Save();
        }

        Assert.Equal(["INITIALKEY=Abm", "LYRICS=Shiny stockings\nč"], SyntheticFlac.ReadComments(_flac).Order(StringComparer.Ordinal));
        using var read = new FlacFile(_flac);
        Assert.Equal("Abm", read.InitialKey);
        Assert.Equal("Shiny stockings\nč", read.Lyrics);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void ABlankInitialKeyOrLyrics_RemovesTheField(string? blank)
    {
        SyntheticFlac.Write(_flac, "INITIALKEY=Am", "LYRICS=old", "TITLE=T");

        using (var flac = new FlacFile(_flac))
        {
            flac.InitialKey = blank;
            flac.Lyrics = blank;
            flac.Save();
        }

        Assert.Equal(["TITLE=T"], SyntheticFlac.ReadComments(_flac));
    }

    [Theory]
    [InlineData(new[] { "REPLAYGAIN_TRACK_GAIN= ", "replaygain_track_gain=-6.50 dB", "REPLAYGAIN_TRACK_GAIN=+1.00 dB" }, -6.5)]
    [InlineData(new[] { "REPLAYGAIN_TRACK_GAIN=+1.5" }, 1.5)]
    [InlineData(new[] { "REPLAYGAIN_TRACK_GAIN=loud", "REPLAYGAIN_TRACK_GAIN=-1.00 dB" }, null)]
    [InlineData(new[] { "REPLAYGAIN_TRACK_GAIN= " }, null)]
    [InlineData(new[] { "TITLE=T" }, null)]
    public void ReplayGainTrackGain_IsTheFirstValueWithText(string[] comments, double? expected)
    {
        SyntheticFlac.Write(_flac, comments);

        using var flac = new FlacFile(_flac);
        Assert.Equal(expected, flac.ReplayGainTrackGain?.Value);
    }

    [Fact]
    public void AnId3OnlyFlac_GivesKeyLyricsAndReplayGain_AndASaveCopiesKeyAndLyrics()
    {
        SyntheticFlac.WriteWithoutComments(_flac, Picture);
        File.WriteAllBytes(_flac.FullName, [.. SyntheticId3v23.Build(
            ("TKEY", "F#m"), ("USLT", "eng\0Shiny stockings"), ("TXXX", "REPLAYGAIN_TRACK_GAIN\0-3.20 dB")),
            .. File.ReadAllBytes(_flac.FullName)]);

        using (var flac = new FlacFile(_flac))
        {
            Assert.Equal(-3.2, flac.ReplayGainTrackGain?.Value);
            flac.Save();
        }

        using var read = new FlacFile(_flac);
        Assert.Equal("F#m", read.InitialKey);
        Assert.Equal("Shiny stockings", read.Lyrics);
        Assert.Equal(-3.2, read.ReplayGainTrackGain?.Value);
        using var tagLib = new TagLib.Flac.File(_flac.FullName);
        Assert.Empty(((TagLib.Ogg.XiphComment)tagLib.GetTag(TagLib.TagTypes.Xiph)).GetField("REPLAYGAIN_TRACK_GAIN"));
    }

    [Fact]
    public void AnId3OnlyFlac_GivesTheOriginalReleaseAndEveryRating_AndASaveCopiesThem()
    {
        var bob = new PopmOwner("bob");
        SyntheticFlac.WriteWithoutComments(_flac, Picture);
        File.WriteAllBytes(_flac.FullName, [.. SyntheticId3v24.Build(
            ("TIT2", SyntheticId3v24.Text(SyntheticId3v24.Utf8, "T")),
            ("TOPE", SyntheticId3v24.Text(SyntheticId3v24.Utf8, "OA")),
            ("TOAL", SyntheticId3v24.Text(SyntheticId3v24.Utf8, "OT")),
            ("TDOR", SyntheticId3v24.Text(SyntheticId3v24.Utf8, "1955")),
            ("POPM", [.. "bob\0"u8, 64, 0, 0, 0, 0]),
            ("POPM", [.. "no@email\0"u8, 255, 0, 0, 0, 0])),
            .. File.ReadAllBytes(_flac.FullName)]);

        using (var flac = new FlacFile(_flac))
        {
            AssertOriginalsAndRatings(flac);
            flac.Save();
        }

        using var read = new FlacFile(_flac);
        AssertOriginalsAndRatings(read);
        using var tagLib = new TagLib.Flac.File(_flac.FullName);
        Assert.NotEmpty(((TagLib.Ogg.XiphComment)tagLib.GetTag(TagLib.TagTypes.Xiph)).GetField("RATING:bob"));
        Assert.NotEmpty(((TagLib.Ogg.XiphComment)tagLib.GetTag(TagLib.TagTypes.Xiph)).GetField("ORIGINALDATE"));

        void AssertOriginalsAndRatings(FlacFile flac)
        {
            Assert.Equal("T", flac.Title);
            Assert.Equal(["OA"], flac.OriginalArtists);
            Assert.Equal("OT", flac.OriginalAlbum);
            Assert.Equal("1955", flac.OriginalReleaseDate);
            Assert.Equal(2, flac.Ratings.Count);
            Assert.Contains((PopmOwner.Default, 255), flac.Ratings.Select(rating => (rating.Owner, rating.PopmByte)));
            Assert.Contains((bob, 64), flac.Ratings.Select(rating => (rating.Owner, rating.PopmByte)));
        }
    }

    [Theory]
    [InlineData(new[] { "TITLE=T" }, "F#m", "Shiny stockings")]
    [InlineData(new[] { "TITLE=T", "INITIALKEY=8A", "LYRICS=Vorbis words" }, "8A", "Vorbis words")]
    public void AFlacWithVorbisComments_ReadsTheKeyAndLyrics_FieldByField_FromItsId3Tag(
        string[] comments, string expectedKey, string expectedLyrics)
    {
        SyntheticFlac.Write(_flac, comments);
        File.WriteAllBytes(_flac.FullName, [.. SyntheticId3v23.Build(("TKEY", "F#m"), ("USLT", "eng\0Shiny stockings")),
            .. File.ReadAllBytes(_flac.FullName)]);

        using var flac = new FlacFile(_flac);

        Assert.Equal("T", flac.Title);
        Assert.Equal(expectedKey, flac.InitialKey);
        Assert.Equal(expectedLyrics, flac.Lyrics);
    }

    [Theory]
    [InlineData(new[] { "DESCRIPTION=from ffmpeg" }, "from ffmpeg")]
    [InlineData(new[] { "COMMENT=a comment" }, "a comment")]
    [InlineData(new[] { "DESCRIPTION=from ffmpeg", "COMMENT=a comment" }, "a comment")]
    [InlineData(new[] { "COMMENT= ", "DESCRIPTION= ", "DESCRIPTION=from ffmpeg" }, "from ffmpeg")]
    [InlineData(new[] { "TITLE=T" }, null)]
    public void CommentOrDescription_FallsBackToDescription(string[] comments, string? expected)
    {
        SyntheticFlac.Write(_flac, comments);

        using var flac = new FlacFile(_flac);
        Assert.Equal(expected, flac.CommentOrDescription);
    }

    [Fact]
    public void AFlac_IsFlacInFlac_WithItsChannelsAndSampleSize()
    {
        SyntheticFlac.Write(_flac);

        using var flac = new FlacFile(_flac);

        Assert.Equal(new SdtsStreamFacts(SdtsAudioCodec.Flac, SdtsAudioContainer.Flac, 2, 16, "Flac Audio"), flac.StreamFacts);
    }

    [Fact]
    public void AnOggVorbis_IsVorbisInOgg()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.ogg"));
        SyntheticVorbis.Write(file);

        using var ogg = new OggFile(file);

        Assert.Equal(SdtsAudioCodec.Vorbis, ogg.StreamFacts.Codec);
        Assert.Equal(SdtsAudioContainer.Ogg, ogg.StreamFacts.Container);
        Assert.Equal(2, ogg.StreamFacts.Channels);
        Assert.Null(ogg.StreamFacts.BitsPerSample);
    }

    [Fact]
    public void AnOpus_IsOpusInOgg()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.opus"));
        SyntheticOpus.Write(file);

        using var ogg = new OggFile(file);

        Assert.Equal(SdtsAudioCodec.Opus, ogg.StreamFacts.Codec);
        Assert.Equal(SdtsAudioContainer.Ogg, ogg.StreamFacts.Container);
        Assert.Equal(2, ogg.StreamFacts.Channels);
        Assert.Null(ogg.StreamFacts.BitsPerSample);
    }

    [Fact]
    public void StreamFacts_ThrowAfterDispose()
    {
        SyntheticFlac.Write(_flac);

        var flac = new FlacFile(_flac);
        flac.Dispose();

        Assert.Throws<ObjectDisposedException>(() => flac.StreamFacts);
    }
}

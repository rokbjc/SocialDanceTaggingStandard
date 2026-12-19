using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using TagLib.Id3v2;
using Xunit;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Tests;

public sealed class Id3ContainerFramesTests
{
    [Fact]
    public void Bpm_RoundTrips_ViaTbpm()
    {
        var tag = new Id3v2Tag();
        tag.SetBpm(250);
        Assert.Equal(250, tag.GetBpm());
        Assert.Equal((uint)250, tag.BeatsPerMinute);

        tag.SetBpm(null);
        Assert.Null(tag.GetBpm());
    }

    [Fact]
    public void LyricLanguages_AreOneTextStringEach()
    {
        var tag = new Id3v2Tag();

        tag.SetLyricLanguages(["eng", "fra"]);

        Assert.Equal(["eng", "fra"], TextInformationFrame.Get(tag, "TLAN", create: false).Text);
    }

    [Fact]
    public void Rating_RoundTrips_ViaPopmByte()
    {
        var tag = new Id3v2Tag();
        Assert.Null(tag.GetRating());

        tag.SetRating(196);
        Assert.Equal(196, tag.GetRating());

        tag.SetRating(null);
        Assert.Null(tag.GetRating());
    }

    [Fact]
    public void MusicianCredits_RoundTrip_AsAlternatingPairs()
    {
        var tag = new Id3v2Tag();
        tag.SetMusicianCredits([new("Piano", "Count Basie"), new("Tenor Sax", "Lester Young")]);

        var read = tag.GetMusicianCredits();
        Assert.Equal(2, read.Count);
        Assert.Equal(new MusicianCredit("Piano", "Count Basie"), read[0]);
        Assert.Equal(new MusicianCredit("Tenor Sax", "Lester Young"), read[1]);
    }

    [Fact]
    public void InvolvedPeople_RoundTrip_AsAlternatingPairs()
    {
        var tag = new Id3v2Tag();
        tag.SetInvolvedPeople([new("producer", "John Hammond"), new("arranger", "Eddie Durham")]);

        var read = tag.GetInvolvedPeople();
        Assert.Equal(2, read.Count);
        Assert.Equal(new InvolvedPerson("producer", "John Hammond"), read[0]);
    }

    [Fact]
    public void InvolvedPeople_SurviveRenderReparse_UnderV24()
    {
        var tag = new Id3v2Tag { Version = 4 };
        tag.SetInvolvedPeople([new("producer", "John Hammond")]);

        var reparsed = new Id3v2Tag(tag.Render());   // round-trip through bytes

        var read = reparsed.GetInvolvedPeople();
        Assert.Single(read);
        Assert.Equal(new InvolvedPerson("producer", "John Hammond"), read[0]);
    }

    [Theory]
    [InlineData("TPE1")]
    [InlineData("TPE2")]
    [InlineData("TCOM")]
    [InlineData("TEXT")]
    [InlineData("TCON")]
    [InlineData("TMOO")]
    [InlineData("TPUB")]
    public void SeparateAndJoinedValues_ReadAlike(string frameId)
    {
        Assert.Equal(["A", "B", "C"], Read(frameId, "A", "B", "C"));
        Assert.Equal(["A", "B", "C"], Read(frameId, "A; B", "C"));
    }

    [Fact]
    public void MultiValueText_IsOneValuePerString_ExceptTheLabel()
    {
        var tag = new Id3v2Tag { Version = 4 };
        tag.SetArtists(["A", "B"]);
        tag.SetGenres(["Swing", "Blues", "Swing"]);
        tag.SetMoods(["Happy", "Playful"]);
        tag.SetLabels(["Decca", "Columbia"]);

        var reparsed = new Id3v2Tag(tag.Render());

        Assert.Equal(["A", "B"], TextOf(reparsed, "TPE1"));
        Assert.Equal(["Swing", "Blues"], TextOf(reparsed, "TCON"));
        Assert.Equal(["Happy", "Playful"], TextOf(reparsed, "TMOO"));
        Assert.Equal(["Decca; Columbia"], TextOf(reparsed, "TPUB"));
    }

    [Fact]
    public void SetMoods_SplitsAJoinedValue_AndAnEmptyListRemovesTheFrame()
    {
        var tag = new Id3v2Tag();
        TextInformationFrame.Get(tag, "TMOO", TagLib.StringType.UTF8, true).Text = ["Happy; Playful"];

        tag.SetMoods(["Happy", "Playful"]);
        Assert.Equal(["Happy", "Playful"], TextOf(tag, "TMOO"));

        tag.SetMoods([]);
        Assert.Empty(tag.GetFrames("TMOO"));
    }

    [Fact]
    public void ALatin1Frame_TakesLettersLatin1Lacks()
    {
        var tag = new Id3v2Tag { Version = 4 };
        tag.AddFrame(new TextInformationFrame("TPE1", TagLib.StringType.Latin1) { Text = ["Old"] });
        tag.AddFrame(new UserTextInformationFrame("NOTE", TagLib.StringType.Latin1) { Text = ["Old"] });
        tag.AddFrame(new CommentsFrame("Songs-DB_Custom1", "eng", TagLib.StringType.Latin1) { Text = "Old" });

        tag.SetArtists(["Dvořák"]);
        new Id3UserTextSource(tag).Set(new("NOTE"), "Dvořák");
        new Id3CommentSource(tag, new Id3Language("eng")).Set(new("Songs-DB_Custom1"), "Dvořák");

        var reparsed = new Id3v2Tag(tag.Render());
        Assert.Equal(["Dvořák"], reparsed.GetArtists());
        Assert.Equal("Dvořák", new Id3UserTextSource(reparsed).Get(new("NOTE")));
        Assert.Equal("Dvořák", new Id3CommentSource(reparsed, new Id3Language("eng")).Get(new("Songs-DB_Custom1")));
    }

    [Fact]
    public void AnEmptyArtist_RemovesTheFrame()
    {
        var tag = new Id3v2Tag();
        tag.SetArtists(["A"]);

        tag.SetArtists([""]);

        Assert.Empty(tag.GetFrames("TPE1"));
    }

    [Fact]
    public void InvolvedPeople_UseTheNamedRoles_AndKeepOthers()
    {
        var tag = new Id3v2Tag();

        tag.SetInvolvedPeople([new("Mixer", "A"), new("DJMIXER", "B"), new("Mastering Engineer", "C")]);

        Assert.Equal(["mix", "A", "DJ-mix", "B", "Mastering Engineer", "C"], TextOf(tag, "TIPL"));
        Assert.Equal([new("mix", "A"), new("DJ-mix", "B"), new("Mastering Engineer", "C")], tag.GetInvolvedPeople());
    }

    private static IReadOnlyList<string> Read(string frameId, params string[] text)
    {
        var tag = new Id3v2Tag();
        TextInformationFrame.Get(tag, frameId, TagLib.StringType.UTF8, true).Text = text;
        return frameId switch
        {
            "TPE1" => tag.GetArtists(),
            "TPE2" => tag.GetAlbumArtists(),
            "TCOM" => tag.GetComposers(),
            "TEXT" => tag.GetLyricists(),
            "TCON" => [.. tag.GetGenres()],
            "TMOO" => [.. tag.GetMoods()],
            "TPUB" => tag.GetLabels(),
            _ => throw new ArgumentOutOfRangeException(nameof(frameId), frameId, "No accessor for this frame."),
        };
    }

    private static string[] TextOf(Id3v2Tag tag, string frameId) =>
        TextInformationFrame.Get(tag, frameId, TagLib.StringType.UTF8, false).Text;
}

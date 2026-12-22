using System.Reflection;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.TestKit;
using SocialDanceTaggingStandard.Vorbis;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class OggFileTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-ogg-");
    private readonly FileInfo _file;

    public OggFileTests() => _file = new FileInfo(Path.Join(_directory.FullName, "song.opus"));

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void EverySdtsField_RoundTrips_InOneField()
    {
        SyntheticOpus.Write(_file);
        string[] names = [.. typeof(SdtsFrames).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field => ((Id3UserTextDescription)field.GetValue(null)!).Value)];

        SdtsFile.EditOgg(_file, sdts =>
        {
            foreach (string name in names)
            {
                sdts.Container.UserText.Set(new TagKey(name), $"{name} č; drugi");
            }
        });

        Assert.NotEmpty(names);
        Assert.Equal(names.Select(name => $"{name}={name} č; drugi"), SyntheticOpus.ReadComments(_file));
        Assert.Equal(SyntheticOpus.Audio, SyntheticOpus.ReadAudio(_file));
    }

    [Fact]
    public void LyricLanguages_AreRepeatedFields()
    {
        SyntheticOpus.Write(_file);

        SdtsFile.EditOgg(_file, sdts => sdts.LyricLanguage = ["eng", "fra"]);

        Assert.Equal(["LANGUAGE=eng", "LANGUAGE=fra"], SyntheticOpus.ReadComments(_file));
    }

    [Fact]
    public void GatewayFields_RoundTrip_InTheirStandardFields()
    {
        SyntheticOpus.Write(_file);

        SdtsFile.EditOgg(_file, sdts =>
        {
            sdts.Dances = ["Lindy Hop", "Balboa"];
            sdts.Genre = ["Swing", "Hot Jazz", "Swing"];
            sdts.Mood = ["Happy", "Playful"];
            sdts.Bpm = 232;
            sdts.Rating = 196;
            sdts.Container.Title = "Title";
            sdts.Container.Artists = ["A", "B"];
            sdts.Container.Album = "Album";
            sdts.Container.AlbumArtists = ["C"];
            sdts.Container.Grouping = "Grouping";
            sdts.Container.Comment = "Comment";
            sdts.Container.Year = 1938;
        });

        Assert.Equal(
            [
                "SDTS_DANCES=Lindy Hop; Balboa", "GENRE=Swing", "GENRE=Hot Jazz", "MOOD=Happy", "MOOD=Playful", "BPM=232", "RATING=80",
                "TITLE=Title", "ARTIST=A", "ARTIST=B", "ALBUM=Album", "ALBUMARTIST=C", "GROUPING=Grouping", "COMMENT=Comment", "DATE=1938",
            ],
            SyntheticOpus.ReadComments(_file));
        using SdtsFile read = SdtsFile.OpenOgg(_file);
        Assert.Equal(["Lindy Hop", "Balboa"], read.Dances);
        Assert.Equal(["Swing", "Hot Jazz"], read.Genre);
        Assert.Equal(["Happy", "Playful"], read.Mood);
        Assert.Equal(232, read.Bpm);
        Assert.Equal(192, read.Rating);
        Assert.Equal(["A", "B"], read.Container.Artists);
        Assert.Equal(["C"], read.Container.AlbumArtists);
        Assert.Equal("Comment", read.Container.Comments.Get(new TagKey("")));
        Assert.Equal(1938, read.Container.Year);
    }

    [Fact]
    public void RepeatedOrJoinedFields_ReadAsTheSameValues()
    {
        SyntheticOpus.Write(_file, "sdts_dances=Lindy Hop", "SDTS_DANCES=Balboa", "GENRE=Swing; Hot Jazz", "GENRE=Blues", "BPM=127.6");
        using SdtsFile sdts = SdtsFile.OpenOgg(_file);

        Assert.Equal(["Lindy Hop", "Balboa"], sdts.Dances);
        Assert.Equal(["Swing", "Hot Jazz", "Blues"], sdts.Genre);
        Assert.Equal(128, sdts.Bpm);
    }

    [Fact]
    public void Save_KeepsForeignFieldsAndAFullDate()
    {
        string[] foreign = ["ENCODER=x", "PERFORMER=B", "PERFORMER=A", "DATE=1938-05-01"];
        string large = new('A', 200_000);
        SyntheticOpus.Write(_file, foreign);
        using (var file = new OggFile(_file))
        {
            file.UserText.Set(new TagKey("X_LARGE"), large);
            file.Year = file.Year;
            file.Save();
        }

        Assert.Equal([.. foreign, $"X_LARGE={large}"], SyntheticOpus.ReadComments(_file));
        Assert.Equal(SyntheticOpus.Audio, SyntheticOpus.ReadAudio(_file));
    }

    [Fact]
    public void RepeatedSave_OnOneInstance_KeepsTagsAndAudio()
    {
        SyntheticOpus.Write(_file, "ENCODER=x");
        using SdtsFile sdts = SdtsFile.OpenOgg(_file);

        foreach (int length in (int[])[10, 100_000, 1])
        {
            sdts.OriginalTitle = new string('x', length);
            sdts.Save();

            Assert.Equal(["ENCODER=x", $"SDTS_ORIGINAL_TITLE={new string('x', length)}"], SyntheticOpus.ReadComments(_file));
            Assert.Equal(SyntheticOpus.Audio, SyntheticOpus.ReadAudio(_file));
        }
    }

    [Fact]
    public void Save_KeepsEveryPictureFieldAsText_EvenAMalformedOne()
    {
        string[] pictures = ["METADATA_BLOCK_PICTURE=not base64!", "COVERART=AAAA"];
        SyntheticOpus.Write(_file, pictures);

        SdtsFile.EditOgg(_file, sdts => sdts.Dances = ["Balboa"]);

        Assert.Equal([.. pictures, "SDTS_DANCES=Balboa"], SyntheticOpus.ReadComments(_file));
    }

    [Fact]
    public void Save_KeepsTheSpellingOfNames_AndFieldsWithoutAValue_AndWritesANewNameInUpperCase()
    {
        SyntheticOpus.Write(_file, "mixedCase=x", "EMPTY=");

        SdtsFile.EditOgg(_file, sdts => sdts.Container.UserText.Set(new TagKey("sdts_dances"), "Balboa"));

        Assert.Equal(["mixedCase=x", "EMPTY=", "SDTS_DANCES=Balboa"], SyntheticOpus.ReadComments(_file));
    }

    [Theory]
    [InlineData("5", 255)]
    [InlineData("3", 128)]
    [InlineData("10", 13)]
    [InlineData("100", 255)]
    [InlineData("0", 0)]
    [InlineData("101", null)]
    public void Rating_ReadsStarsAndPercent(string stored, int? popmByte)
    {
        SyntheticOpus.Write(_file, $"RATING={stored}");
        using SdtsFile sdts = SdtsFile.OpenOgg(_file);

        Assert.Equal(popmByte, sdts.Rating);
    }

    [Fact]
    public void ClearedValue_RemovesTheField()
    {
        SyntheticOpus.Write(_file, "SDTS_DANCES=Balboa", "RATING=80", "DATE=1938", "GENRE=Swing", "BPM=120");

        SdtsFile.EditOgg(_file, sdts =>
        {
            sdts.Dances = [];
            sdts.Rating = 0;
            sdts.Genre = [];
            sdts.Bpm = null;
            sdts.Container.Year = null;
        });

        Assert.Empty(SyntheticOpus.ReadComments(_file));
    }

    [Fact]
    public void AudioProperties_AreReadFromTheOpusStream()
    {
        SyntheticOpus.Write(_file);
        using var file = new OggFile(_file);

        Assert.Equal(SyntheticOpus.Duration, file.Duration);
        Assert.Equal(48_000, file.SampleRate);
        Assert.Equal(16, file.AudioBitrate);
    }

    [Fact]
    public void Credits_AreRepeatedFields()
    {
        SyntheticOpus.Write(_file, "PERFORMER=Old Name");

        SdtsFile.EditOgg(_file, sdts =>
        {
            sdts.Container.InvolvedPeople =
                [new("producer", "A"), new("mixer", "B"), new("DJ-mix", "C"), new("mastering engineer", "D"), new("producer", " ")];
            sdts.Container.MusicianCredits = [new("piano", "E"), new("bass", "F")];
        });

        Assert.Equal(
            ["DJMIXER=C", "INVOLVEDPEOPLE=D (mastering engineer)", "MIXER=B", "PERFORMER=E (piano)", "PERFORMER=F (bass)", "PRODUCER=A"],
            SyntheticOpus.ReadComments(_file).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void ARepeatedComment_IsReadWhole()
    {
        SyntheticOpus.Write(_file, "COMMENT=one", "COMMENT=two", "COMMENT=one");

        SdtsFile.EditOgg(_file, sdts => sdts.Container.Comment += "; new");

        using var file = new OggFile(_file);
        Assert.Equal("one; two; new", file.Comment);
    }

    [Fact]
    public void ADelimiterInACredit_DoesNotBreakIt()
    {
        SyntheticOpus.Write(_file, "PERFORMER=A (piano; organ); B (bass)", "INVOLVEDPEOPLE=C (x; D");

        using (var file = new OggFile(_file))
        {
            Assert.Equal([new("piano; organ", "A"), new("bass", "B")], file.MusicianCredits);
            Assert.Equal([new("", "C (x"), new("", "D")], file.InvolvedPeople);
        }

        SdtsFile.EditOgg(_file, sdts => sdts.Container.MusicianCredits = [new("vocal", "E; F")]);

        Assert.Equal(["PERFORMER=E (vocal)", "PERFORMER=F (vocal)"],
            SyntheticOpus.ReadComments(_file).Where(comment => comment.StartsWith("PERFORMER", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("Count Basie (piano)", "Count Basie", "piano")]
    [InlineData("Count Basie", "Count Basie", "")]
    [InlineData("A (B) (piano (left hand))", "A (B)", "piano (left hand)")]
    [InlineData("(piano)", "(piano)", "")]
    [InlineData("A(piano)", "A(piano)", "")]
    [InlineData("A piano)", "A piano)", "")]
    public void APerformerField_SplitsIntoPersonAndInstrument(string text, string person, string instrument)
    {
        SyntheticOpus.Write(_file, $"PERFORMER={text}");
        using var file = new OggFile(_file);

        Assert.Equal([new MusicianCredit(instrument, person)], file.MusicianCredits);
    }

    [Fact]
    public void ValuesWithoutAHome_AreRefused()
    {
        SyntheticOpus.Write(_file);
        using var file = new OggFile(_file);

        var refusal = Assert.Throws<SdtsFieldNotSupportedException>(() => file.Comments.Set(new TagKey("Songs-DB_Custom3"), "x"));
        Assert.Equal(RefusalReason.KeyNotRepresentable, refusal.Reason);
        var badName = Assert.Throws<SdtsFieldNotSupportedException>(() => file.UserText.Set(new TagKey("A=B"), "x"));
        Assert.Equal((TagFormat.VorbisComment, "A=B", RefusalReason.KeyNotRepresentable), (badName.Format, badName.Field, badName.Reason));
    }
}

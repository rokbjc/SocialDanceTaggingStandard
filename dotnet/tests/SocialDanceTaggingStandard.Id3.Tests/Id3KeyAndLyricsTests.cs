using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.TestKit;
using TagLib;
using TagLib.Id3v2;
using Xunit;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Tests;

public sealed class Id3KeyAndLyricsTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-id3-key-");
    private readonly FileInfo _file;

    public Id3KeyAndLyricsTests()
    {
        _file = new FileInfo(Path.Join(_directory.FullName, "song.mp3"));
        SyntheticMp3.Write(_file);
    }

    public void Dispose() => _directory.Delete(recursive: true);

    [Theory]
    [InlineData("Abm")]
    [InlineData("8A")]
    [InlineData("Gm; Cm")]
    public void InitialKey_RoundTrips_AsOneText(string key)
    {
        using (var mp3 = new Id3File(_file))
        {
            mp3.InitialKey = key;
            mp3.Save();
        }

        using var read = new Id3File(_file);
        Assert.Equal(key, read.InitialKey);
        Assert.Equal([key], KeyFrames().Single().Text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void ABlankInitialKey_RemovesEveryKeyFrame(string? blank)
    {
        EditTag(tag =>
        {
            tag.AddFrame(new TextInformationFrame("TKEY") { Text = ["Am"] });
            tag.AddFrame(new TextInformationFrame("TKEY") { Text = ["Cm"] });
        });

        using (var mp3 = new Id3File(_file))
        {
            mp3.InitialKey = blank;
            mp3.Save();
        }

        Assert.Empty(KeyFrames());
    }

    [Fact]
    public void InitialKey_ReadsAsTagLib_ForAKeyFrameOfSeveralStrings()
    {
        EditTag(tag =>
        {
            tag.Version = 4;
            tag.AddFrame(new TextInformationFrame("TKEY") { Text = ["Am", "C"] });
        });

        using var mp3 = new Id3File(_file);
        using TagLib.File tagLib = TagLib.File.Create(_file.FullName);
        Assert.Equal(tagLib.Tag.InitialKey, mp3.InitialKey);
        Assert.Equal("Am; C", mp3.InitialKey);
    }

    [Theory]
    [InlineData("120")]
    [InlineData("120.5")]
    [InlineData(" 120 ")]
    public void Bpm_ReadsAsTagLib(string text)
    {
        EditTag(tag => tag.AddFrame(new TextInformationFrame("TBPM") { Text = [text] }));

        using var mp3 = new Id3File(_file);
        using TagLib.File tagLib = TagLib.File.Create(_file.FullName);
        uint expected = tagLib.Tag.BeatsPerMinute;
        Assert.Equal(expected == 0 ? null : (int)expected, mp3.Bpm);
    }

    [Theory]
    [InlineData("Am", StringType.Latin1)]
    [InlineData("A♭m", StringType.UTF8)]
    public void ALatin1KeyFrame_KeepsLatin1_WhenTheTextFits(string key, StringType expected)
    {
        EditTag(tag => tag.AddFrame(new TextInformationFrame("TKEY", StringType.Latin1) { Text = ["C"] }));

        using (var mp3 = new Id3File(_file))
        {
            mp3.InitialKey = key;
            mp3.Save();
        }

        TextInformationFrame frame = KeyFrames().Single();
        Assert.Equal(expected, frame.TextEncoding);
        Assert.Equal([key], frame.Text);
    }

    [Fact]
    public void Lyrics_RoundTrip_AndReplaceEveryLyricsFrame()
    {
        EditTag(tag =>
        {
            tag.AddFrame(new UnsynchronisedLyricsFrame("verse", "eng") { Text = "old verse" });
            tag.AddFrame(new UnsynchronisedLyricsFrame("", "eng") { Text = "old" });
        });

        using (var mp3 = new Id3File(_file))
        {
            mp3.Lyrics = "Shiny stockings\nč";
            mp3.Save();
        }

        using var read = new Id3File(_file);
        Assert.Equal("Shiny stockings\nč", read.Lyrics);
        UnsynchronisedLyricsFrame frame = Assert.Single(LyricsFrames());
        Assert.Equal("", frame.Description);
        Assert.Equal("eng", frame.Language);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void ABlankLyrics_RemovesEveryLyricsFrame(string? blank)
    {
        EditTag(tag => tag.AddFrame(new UnsynchronisedLyricsFrame("", "eng") { Text = "old" }));

        using (var mp3 = new Id3File(_file))
        {
            mp3.Lyrics = blank;
            mp3.Save();
        }

        Assert.Empty(LyricsFrames());
        using var read = new Id3File(_file);
        Assert.Null(read.Lyrics);
    }

    [Theory]
    [InlineData("REPLAYGAIN_TRACK_GAIN")]
    [InlineData("replaygain_track_gain")]
    public void ReplayGainTrackGain_IsReadFromUserText_InAnyCase(string description)
    {
        EditTag(tag =>
        {
            tag.AddFrame(new UserTextInformationFrame(description) { Text = [" "] });
            tag.AddFrame(new UserTextInformationFrame(description.ToUpperInvariant() + "_") { Text = ["+9.00 dB"] });
            tag.AddFrame(new UserTextInformationFrame(description) { Text = ["-6.50 dB"] });
        });

        using var mp3 = new Id3File(_file);
        Assert.Equal(-6.5, mp3.ReplayGainTrackGain?.Value);
    }

    [Fact]
    public void AWaveId3Chunk_GivesKeyLyricsAndReplayGain()
    {
        var wavFile = new FileInfo(Path.Join(_directory.FullName, "song.wav"));
        SyntheticRiff.Write(wavFile, SyntheticRiff.Wave(
            SyntheticRiff.WaveFormat(),
            SyntheticRiff.WaveChunk("data", SyntheticRiff.Samples(64)),
            SyntheticRiff.WaveChunk("id3 ", SyntheticId3v23.Build(("TKEY", "F#m"), ("TXXX", "REPLAYGAIN_TRACK_GAIN\0-3.20 dB")))));

        using var wav = new WavFile(wavFile);
        Assert.Equal("F#m", wav.InitialKey);
        Assert.Equal(-3.2, wav.ReplayGainTrackGain?.Value);
        Assert.Null(wav.Lyrics);
    }

    private void EditTag(Action<Id3v2Tag> edit)
    {
        using TagLib.File tagLib = TagLib.File.Create(_file.FullName);
        edit((Id3v2Tag)tagLib.GetTag(TagTypes.Id3v2, create: true));
        tagLib.Save();
    }

    private List<TextInformationFrame> KeyFrames()
    {
        using TagLib.File tagLib = TagLib.File.Create(_file.FullName);
        return tagLib.GetTag(TagTypes.Id3v2, create: false) is Id3v2Tag tag
            ? [.. tag.GetFrames<TextInformationFrame>("TKEY")]
            : [];
    }

    private List<UnsynchronisedLyricsFrame> LyricsFrames()
    {
        using TagLib.File tagLib = TagLib.File.Create(_file.FullName);
        return tagLib.GetTag(TagTypes.Id3v2, create: false) is Id3v2Tag tag
            ? [.. tag.GetFrames<UnsynchronisedLyricsFrame>("USLT")]
            : [];
    }
}

using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Mp4;
using SocialDanceTaggingStandard.TestKit;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class Mp4KeyLyricsAndFactsTests : IDisposable
{
    private const string Mean = Mp4FreeformName.Mean;
    private const byte Mpeg4AudioObjectType = 0x40;
    private const byte Mpeg1AudioObjectType = 0x6B;
    private const byte UnknownObjectType = 0xA5;

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-mp4-key-");
    private readonly FileInfo _file;

    public Mp4KeyLyricsAndFactsTests() => _file = new FileInfo(Path.Join(_directory.FullName, "song.m4a"));

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void InitialKeyAndLyrics_AreWrittenAsOneAtomEach_AndReadBack()
    {
        SyntheticMp4.Write(_file);

        using (var mp4 = new Mp4File(_file))
        {
            mp4.InitialKey = "Abm";
            mp4.Lyrics = "Shiny stockings\nč";
            mp4.Save();
        }

        using var read = new Mp4File(_file);
        Assert.Equal("Abm", read.InitialKey);
        Assert.Equal("Shiny stockings\nč", read.Lyrics);
        Assert.Equal([["Abm"]], SyntheticMp4.ReadFreeform(_file, "initialkey"));
        Assert.Equal([["Shiny stockings\nč"]], SyntheticMp4.ReadText(_file, "©lyr"));
    }

    [Fact]
    public void AnUpperCaseInitialKeyAtom_IsReadAndReplacedByOneLowerCaseAtom()
    {
        SyntheticMp4.Write(_file, SyntheticMp4.Freeform(Mean, "INITIALKEY", "Am"), SyntheticMp4.Freeform(Mean, "initialkey", "Am"));

        using (var mp4 = new Mp4File(_file))
        {
            Assert.Equal("Am", mp4.InitialKey);
            mp4.InitialKey = "8A";
            mp4.Save();
        }

        Assert.Empty(SyntheticMp4.ReadFreeform(_file, "INITIALKEY"));
        Assert.Equal([["8A"]], SyntheticMp4.ReadFreeform(_file, "initialkey"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void ABlankInitialKeyOrLyrics_RemovesTheAtom(string? blank)
    {
        SyntheticMp4.Write(_file, SyntheticMp4.Freeform(Mean, "initialkey", "Am"), SyntheticMp4.Text("©lyr", "old"));

        using (var mp4 = new Mp4File(_file))
        {
            mp4.InitialKey = blank;
            mp4.Lyrics = blank;
            mp4.Save();
        }

        Assert.Empty(SyntheticMp4.ReadFreeform(_file, "initialkey"));
        Assert.Empty(SyntheticMp4.ReadText(_file, "©lyr"));
    }

    [Fact]
    public void ReplayGainTrackGain_IsTheFirstValueWithText_InAnyCase()
    {
        SyntheticMp4.Write(_file,
            SyntheticMp4.Freeform(Mean, "replaygain_track_gain", " "),
            SyntheticMp4.Freeform(Mean, "REPLAYGAIN_TRACK_GAIN", "-6.50 dB"));

        using var mp4 = new Mp4File(_file);
        Assert.Equal(-6.5, mp4.ReplayGainTrackGain?.Value);
    }

    [Fact]
    public void ReplayGainTrackGain_IsNull_WithoutTheAtom()
    {
        SyntheticMp4.Write(_file);

        using var mp4 = new Mp4File(_file);
        Assert.Null(mp4.ReplayGainTrackGain);
    }

    [Theory]
    [InlineData(Mpeg4AudioObjectType, SdtsAudioCodec.Aac)]
    [InlineData(Mpeg1AudioObjectType, SdtsAudioCodec.Mp3)]
    [InlineData(UnknownObjectType, SdtsAudioCodec.Unknown)]
    public void AnMp4aEntry_IsTheCodecOfItsObjectType(byte objectType, SdtsAudioCodec codec)
    {
        SyntheticMp4.WriteSound(_file, SyntheticMp4.SoundSampleEntry("mp4a", 2, 16, SyntheticMp4.ElementaryStreamDescriptor(objectType)));

        using var mp4 = new Mp4File(_file);

        Assert.Equal(new SdtsStreamFacts(codec, SdtsAudioContainer.Mp4, 2, null, "MPEG-4 Audio (mp4a)"), mp4.StreamFacts);
    }

    [Fact]
    public void AnMp4aEntryWithoutADescriptor_IsAac()
    {
        SyntheticMp4.WriteSound(_file, SyntheticMp4.SoundSampleEntry("mp4a", 1, 16));

        using var mp4 = new Mp4File(_file);

        Assert.Equal(SdtsAudioCodec.Aac, mp4.StreamFacts.Codec);
        Assert.Equal(1, mp4.StreamFacts.Channels);
    }

    [Fact]
    public void AnAlacEntry_IsAlac_WithItsSampleSize()
    {
        SyntheticMp4.WriteSound(_file, SyntheticMp4.SoundSampleEntry("alac", 2, 24));

        using var mp4 = new Mp4File(_file);

        Assert.Equal(SdtsAudioCodec.Alac, mp4.StreamFacts.Codec);
        Assert.Equal(SdtsAudioContainer.Mp4, mp4.StreamFacts.Container);
        Assert.Equal(2, mp4.StreamFacts.Channels);
        Assert.Equal(24, mp4.StreamFacts.BitsPerSample);
    }

    [Fact]
    public void AMovieWithoutASoundEntry_KnowsOnlyItsContainer()
    {
        SyntheticMp4.Write(_file);

        using var mp4 = new Mp4File(_file);

        Assert.Equal(SdtsAudioCodec.Unknown, mp4.StreamFacts.Codec);
        Assert.Equal(SdtsAudioContainer.Mp4, mp4.StreamFacts.Container);
        Assert.Null(mp4.StreamFacts.BitsPerSample);
    }

    [Fact]
    public void StreamFacts_ThrowAfterDispose()
    {
        SyntheticMp4.Write(_file);

        var mp4 = new Mp4File(_file);
        mp4.Dispose();

        Assert.Throws<ObjectDisposedException>(() => mp4.StreamFacts);
    }
}

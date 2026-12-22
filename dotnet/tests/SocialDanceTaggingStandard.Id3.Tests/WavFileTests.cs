using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Sync;
using SocialDanceTaggingStandard.TestKit;
using Xunit;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Tests;

public sealed class WavFileTests : IDisposable
{
    private static readonly byte[] Payload = SyntheticRiff.Samples(SyntheticRiff.SampleRate * 2);

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-wav-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void TagsOnlyInRiffInfo_GiveArtistAlbumAndTheOtherFields()
    {
        FileInfo file = Write(SyntheticRiff.Wave(
            SyntheticRiff.WaveFormat(),
            SyntheticRiff.WaveInfo(
                ("IART", "Probe Band"), ("ICMT", "probe comment"), ("ICRD", "1957"), ("IGNR", "Swing"),
                ("INAM", "Lossless Probe"), ("IPRD", "Probe Album")),
            SyntheticRiff.WaveChunk("data", Payload)));

        using var wav = new WavFile(file);

        Assert.Equal("Lossless Probe", wav.Title);
        Assert.Equal(["Probe Band"], wav.Artists);
        Assert.Equal(["Probe Band"], wav.AlbumArtists);
        Assert.Equal("Probe Album", wav.Album);
        Assert.Equal(1957, wav.Year);
        Assert.Equal(["Swing"], wav.Genres);
        Assert.Equal("probe comment", wav.Comment);
        Assert.Equal(["Probe Band"], wav.Info.Values(RiffInfoId.Artist));
        Assert.Equal("Probe Album", wav.Info.First(RiffInfoId.Product));
    }

    [Theory]
    [InlineData("id3 ")]
    [InlineData("ID3 ")]
    [InlineData("ID32")]
    public void TheId3Chunk_WinsOverInfo_AndAnEmptyId3FieldFallsBackToInfo(string chunkId)
    {
        var tag = new Id3v2Tag { Title = "From ID3" };
        new Id3UserTextSource(tag).Set(new TagKey("FS_COLOR"), "red");
        FileInfo file = Write(SyntheticRiff.Wave(
            SyntheticRiff.WaveFormat(),
            SyntheticRiff.WaveInfo(("INAM", "From INFO"), ("IART", "Info Artist")),
            SyntheticRiff.WaveChunk("data", Payload),
            SyntheticRiff.WaveChunk(chunkId, tag.Render().Data)));

        using var wav = new WavFile(file);

        Assert.Equal("From ID3", wav.Title);
        Assert.Equal(["Info Artist"], wav.Artists);
        Assert.Equal("red", wav.UserText.Get(new TagKey("FS_COLOR")));
    }

    [Fact]
    public void InfoAlbum_ReadsDircBeforeIprd_AndArtistsReadIstrBeforeIart()
    {
        FileInfo file = Write(SyntheticRiff.Wave(
            SyntheticRiff.WaveInfo(("IPRD", "Product"), ("DIRC", "Director"), ("IART", "Artist"), ("ISTR", "Starring"))));

        using var wav = new WavFile(file);

        Assert.Equal("Director", wav.Album);
        Assert.Equal(["Starring"], wav.Artists);
        Assert.Equal(["Artist"], wav.AlbumArtists);
    }

    [Fact]
    public void InfoValues_AreNotSplit_AndARepeatedItemGivesTwoValues()
    {
        FileInfo file = Write(SyntheticRiff.Wave(
            SyntheticRiff.WaveInfo(("IART", "A; B"), ("IART", "C"), ("INAM", "Café"), ("ICRD", "1957-05-01"))));

        using var wav = new WavFile(file);

        Assert.Equal(["A; B", "C"], wav.Artists);
        Assert.Equal("Café", wav.Title);
        Assert.Null(wav.Year);
    }

    [Fact]
    public void AnId3v23Chunk_IsReadWithItsLegacyTextRestored()
    {
        FileInfo file = Write(SyntheticRiff.Wave(
            SyntheticRiff.WaveChunk("id3 ", SyntheticId3v23.Build(("TPE1", "AC/DC"), ("TIT2", "Shiny Stockings")))));

        using var wav = new WavFile(file);

        Assert.Equal(["AC/DC"], wav.Artists);
        Assert.Equal("Shiny Stockings", wav.Title);
    }

    [Fact]
    public void Properties_ComeFromTheFormatAndDataChunks()
    {
        FileInfo file = Write(SyntheticRiff.Wave(SyntheticRiff.WaveFormat(), SyntheticRiff.WaveChunk("data", Payload)));

        using var wav = new WavFile(file);

        Assert.Equal(TimeSpan.FromSeconds(1), wav.Duration);
        Assert.Equal(SyntheticRiff.SampleRate, wav.SampleRate);
        Assert.Equal(706, wav.AudioBitrate);
    }

    [Fact]
    public void TheAudio_IsThePayloadOfTheDataChunk_AfterAnOddChunk()
    {
        byte[] odd = SyntheticRiff.Samples(301);
        byte[] content = SyntheticRiff.Wave(
            SyntheticRiff.WaveFormat(), SyntheticRiff.WaveChunk("JUNK", odd), SyntheticRiff.WaveChunk("data", Payload));
        FileInfo file = Write(content);
        long payloadStart = content.Length - Payload.Length;

        using var wav = new WavFile(file);
        using Stream audio = wav.OpenAudio() ?? throw new InvalidOperationException("The audio is unknown.");
        using var copy = new MemoryStream();
        audio.CopyTo(copy);

        Assert.Equal(new SdtsAudioRange(payloadStart, content.Length), wav.FindAudioRange());
        Assert.Equal(Payload, copy.ToArray());
    }

    [Fact]
    public void ADataChunkThatIsMissingEmptyOrLongerThanTheFile_LeavesTheAudioUnknown_ButTheFileOpens()
    {
        byte[] longer = SyntheticRiff.Wave(SyntheticRiff.WaveChunk("data", Payload));
        FileInfo[] files =
        [
            Write(SyntheticRiff.Wave(SyntheticRiff.WaveInfo(("INAM", "No data"))), "missing.wav"),
            Write(SyntheticRiff.Wave(SyntheticRiff.WaveChunk("data", [])), "empty.wav"),
            Write(longer[..^1], "cut.wav"),
        ];

        foreach (FileInfo file in files)
        {
            using var wav = new WavFile(file);
            Assert.Null(wav.FindAudioRange());
            Assert.Null(wav.OpenAudio());
        }
    }

    [Theory]
    [InlineData("RIFX")]
    [InlineData("RF64")]
    public void AFileThatIsNotRiffWave_IsUnreadable(string form)
    {
        byte[] content = SyntheticRiff.Wave(SyntheticRiff.WaveChunk("data", Payload));
        System.Text.Encoding.ASCII.GetBytes(form).CopyTo(content, 0);
        FileInfo file = Write(content);

        var error = Assert.Throws<SdtsUnreadableFileException>(() => new WavFile(file));
        Assert.Equal(file.FullName, error.File.FullName);
    }

    [Fact]
    public void AnId3ChunkThatIsNotATag_IsUnreadable()
    {
        FileInfo file = Write(SyntheticRiff.Wave(SyntheticRiff.WaveChunk("id3 ", "not a tag"u8.ToArray())));

        Assert.Throws<SdtsUnreadableFileException>(() => new WavFile(file));
    }

    [Fact]
    public void ASet_ChangesOnlyMemory_AnEmptySetHidesTheInfoValue_AndSaveWritesNothing()
    {
        FileInfo file = Write(SyntheticRiff.Wave(SyntheticRiff.WaveInfo(("INAM", "On disk"), ("IART", "Artist"))));
        byte[] before = File.ReadAllBytes(file.FullName);

        using var wav = new WavFile(file);
        wav.Title = "In memory";
        wav.Artists = [];

        Assert.Equal("In memory", wav.Title);
        Assert.Empty(wav.Artists);
        Assert.Equal(["Artist"], wav.AlbumArtists);
        Assert.Equal(RefusalReason.ReadOnlyFormat, Assert.Throws<SdtsFieldNotSupportedException>(wav.Save).Reason);
        Assert.Equal(before, File.ReadAllBytes(file.FullName));
    }

    [Fact]
    public void ALockedFile_ThrowsIOException()
    {
        FileInfo file = Write(SyntheticRiff.Wave(SyntheticRiff.WaveChunk("data", Payload)));
        using var writer = new FileStream(file.FullName, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        Assert.ThrowsAny<IOException>(() => new WavFile(file));
    }

    [Fact]
    public void TheAudio_OfADisposedFile_Throws()
    {
        FileInfo file = Write(SyntheticRiff.Wave(SyntheticRiff.WaveChunk("data", Payload)));
        var wav = new WavFile(file);
        wav.Dispose();

        Assert.Throws<ObjectDisposedException>(() => wav.FindAudioRange());
        Assert.Throws<ObjectDisposedException>(() => wav.OpenAudio());
    }

    private FileInfo Write(byte[] content, string name = "song.wav")
    {
        var file = new FileInfo(Path.Join(_directory.FullName, name));
        SyntheticRiff.Write(file, content);
        return file;
    }
}

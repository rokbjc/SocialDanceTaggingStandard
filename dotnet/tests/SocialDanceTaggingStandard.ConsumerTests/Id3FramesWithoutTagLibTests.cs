using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Files;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.TestKit;
using Xunit;
using static SocialDanceTaggingStandard.TestKit.SyntheticId3v24;

namespace SocialDanceTaggingStandard.ConsumerTests;

public sealed class Id3FramesWithoutTagLibTests : IDisposable
{
    private static readonly Id3FrameId Key = Id3Frames.TKEY;
    private static readonly Id3PrivateOwner Cache = new("consumer-cache");

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-consumer-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void AnMp3_ReadsAndWritesTit1TkeyUsltPrivAndPopm()
    {
        FileInfo file = File("song.mp3");
        WriteMp3(file, Build(
            ("TIT1", Text(Latin1, "Canonical\0#FC")),
            ("TKEY", Text(Latin1, "Am")),
            ("USLT", Text(Utf8, "eng\0words")),
            ("PRIV", [.. "consumer-cache\0"u8, 1, 2]),
            ("POPM", [.. "no@email\0"u8, 196, 0, 0, 0, 3])));

        using (ISdtsContainer container = AudioFileFormats.Default.Open(file))
        {
            Id3Tag tag = Assert.IsAssignableFrom<ISdtsId3Tagged>(container).Id3Tag ?? throw new InvalidOperationException("An MP3 has a tag.");
            Assert.Equal(["Canonical", "#FC"], tag.GetText(Id3Frames.TIT1));
            Assert.Equal(["Am"], tag.GetText(Key));
            Assert.Equal("words", tag.Lyrics);
            Assert.Equal(new byte[] { 1, 2 }, tag.GetPrivate(Cache)?.ToArray());
            Assert.Equal((byte)196, tag.FindPopularimeter(PopmOwner.Default)?.Rating);

            tag.SetText(Id3Frames.TIT1, ["Group"]);
            tag.SetText(Key, ["F#m"]);
            tag.Lyrics = "new words";
            tag.SetPrivate(Cache, [3]);
            tag.SetPopularimeter(PopmOwner.Default, 255);
            container.Save();
        }

        using ISdtsContainer read = AudioFileFormats.Default.Open(file);
        Id3Tag saved = ((ISdtsId3Tagged)read).Id3Tag ?? throw new InvalidOperationException("An MP3 has a tag.");
        Assert.Equal(["Group"], saved.GetText(Id3Frames.TIT1));
        Assert.Equal(["F#m"], saved.GetText(Key));
        Assert.Equal("new words", saved.Lyrics);
        Assert.Equal(new byte[] { 3 }, saved.GetPrivate(Cache)?.ToArray());
        Assert.Equal((byte)255, saved.FindPopularimeter(PopmOwner.Default)?.Rating);
        Assert.Equal(3UL, saved.FindPopularimeter(PopmOwner.Default)?.PlayCount);
    }

    [Fact]
    public void TheTaxonomyMembers_OnAnId3Tag_ReadAndWriteAsOnTheTagLibTag()
    {
        FileInfo file = File("song.mp3");
        WriteMp3(file, SyntheticId3v23.Build(
            ("TCON", "(17)"),
            ("COMM", "fra\0first"),
            ("COMM", "XXX\0kept"),
            ("TIPL", "producer\0John Hammond")));

        using (var mp3 = new Id3File(file))
        {
            Id3Tag tag = mp3.Id3Tag;
            Assert.Equal(["Rock"], tag.GetGenres());
            Assert.Equal("first; kept", tag.GetCanonicalComment());
            Assert.Equal([new InvolvedPerson("producer", "John Hammond")], tag.GetInvolvedPeople());

            tag.SetCanonicalComment("one comment");
            tag.SetMoods("Happy", "Bright");
            mp3.Save();
        }

        using var read = new Id3File(file);
        Assert.Equal("one comment", read.Id3Tag.GetCanonicalComment());
        Assert.Equal(["XXX"], read.Id3Tag.CommentFrames.Select(frame => frame.Language.Value));
        Assert.Equal(["Happy", "Bright"], read.Id3Tag.GetMoods());
    }

    [Theory]
    [InlineData("song.wav")]
    [InlineData("song.aiff")]
    public void AWavOrAiffFile_ShowsTheTagOfItsId3Chunk(string name)
    {
        FileInfo file = File(name);
        byte[] tag = Build(("TIT1", Text(Utf8, "Group")));
        SyntheticRiff.Write(file, name.EndsWith(".wav", StringComparison.Ordinal)
            ? SyntheticRiff.Wave(SyntheticRiff.WaveFormat(), SyntheticRiff.WaveChunk("id3 ", tag))
            : SyntheticRiff.Aiff(SyntheticRiff.AiffCommon(0), SyntheticRiff.AiffChunk("ID3 ", tag)));

        using ISdtsContainer container = AudioFileFormats.Default.Open(file);

        Assert.Equal(["Group"], ((ISdtsId3Tagged)container).Id3Tag?.GetText(Id3Frames.TIT1));
    }

    [Theory]
    [InlineData("song.wav")]
    [InlineData("song.aiff")]
    public void AWavOrAiffFileWithoutAnId3Chunk_HasNoTag(string name)
    {
        FileInfo file = File(name);
        SyntheticRiff.Write(file, name.EndsWith(".wav", StringComparison.Ordinal)
            ? SyntheticRiff.Wave(SyntheticRiff.WaveFormat())
            : SyntheticRiff.Aiff(SyntheticRiff.AiffCommon(0)));

        using ISdtsContainer container = AudioFileFormats.Default.Open(file);

        Assert.Null(((ISdtsId3Tagged)container).Id3Tag);
    }

    [Fact]
    public void AFlacFile_ShowsItsId3Tag_OrNone()
    {
        FileInfo tagged = File("tagged.flac");
        SyntheticFlac.Write(tagged);
        System.IO.File.WriteAllBytes(tagged.FullName, [.. Build(("TIT1", Text(Utf8, "Group"))), .. System.IO.File.ReadAllBytes(tagged.FullName)]);
        FileInfo plain = File("plain.flac");
        SyntheticFlac.Write(plain);

        using ISdtsContainer withTag = AudioFileFormats.Default.Open(tagged);
        using ISdtsContainer withoutTag = AudioFileFormats.Default.Open(plain);

        Assert.Equal(["Group"], ((ISdtsId3Tagged)withTag).Id3Tag?.GetText(Id3Frames.TIT1));
        Assert.Null(((ISdtsId3Tagged)withoutTag).Id3Tag);
    }

    private FileInfo File(string name) => new(Path.Join(_directory.FullName, name));
}

using System.Buffers.Binary;
using System.Numerics;
using System.Security.Cryptography;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Files;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.TestKit;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class SdtsAudioDigestTests : IDisposable
{
    private const int LargeTagLength = 100_000;

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-digest-");

    public enum FlacWrapping
    {
        None,
        Id3v2InFront,
        ApeInFront,
        ApeAndId3v1AtTheEnd,
        Id3v1AndApeAtTheEnd,
        TwoApeAtTheEnd,
        ApeAndTwoId3v1AtTheEnd,
        Id3v2AtTheEnd,
        Id3v2AndId3v1AtTheEnd,
        All,
    }

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void Mp3_UntaggedFile_IsKnown_AndKeepsItsDigestThroughTagEdits()
    {
        FileInfo file = Fixture("song.mp3");
        string expected = Whole(File.ReadAllBytes(file.FullName));
        // The reference implementation leaves a file without tags unknown; the library knows it, with the digest that
        // both give once a save has added tags.
        Assert.Null(ConsumerAudioDigest.Read(file));

        using (ISdtsContainer container = AudioFileFormats.Default.Open(file))
        {
            var audio = (ISdtsAudioData)container;
            Assert.Equal(new SdtsAudioRange(0, file.Length), audio.FindAudioRange());
            Assert.Equal(expected, SdtsAudioDigest.Compute(container));

            container.Title = "First save adds ID3v2 and ID3v1";
            container.Save();
            long firstStart = RangeOf(container).Start;
            Assert.Equal(expected, SdtsAudioDigest.Compute(container));

            container.Comment = new string('c', LargeTagLength);
            container.Save();
            Assert.True(RangeOf(container).Start > firstStart);
            Assert.Equal(expected, SdtsAudioDigest.Compute(container));
        }

        Assert.Equal(expected, Digest(file));
        Assert.Equal(expected, ConsumerAudioDigest.Read(file));
    }

    [Theory]
    [InlineData(FlacWrapping.None)]
    [InlineData(FlacWrapping.Id3v2InFront)]
    [InlineData(FlacWrapping.ApeInFront)]
    [InlineData(FlacWrapping.ApeAndId3v1AtTheEnd)]
    [InlineData(FlacWrapping.Id3v1AndApeAtTheEnd)]
    [InlineData(FlacWrapping.TwoApeAtTheEnd)]
    [InlineData(FlacWrapping.ApeAndTwoId3v1AtTheEnd)]
    [InlineData(FlacWrapping.Id3v2AtTheEnd)]
    [InlineData(FlacWrapping.Id3v2AndId3v1AtTheEnd)]
    [InlineData(FlacWrapping.All)]
    public void Flac_DigestIsTheBareAudio_BeforeAndAfterTagEdits_AndMatchesTheConsumer(FlacWrapping wrapping)
    {
        FileInfo file = Fixture("song.flac");
        Wrap(file, wrapping);
        string expected = Whole(SyntheticFlac.Audio);
        Assert.Equal(expected, ConsumerAudioDigest.Read(file));

        using (ISdtsContainer container = AudioFileFormats.Default.Open(file))
        {
            Assert.Equal(expected, SdtsAudioDigest.Compute(container));
            long before = RangeOf(container).Start;

            container.Comment = new string('c', LargeTagLength);
            container.Save();

            Assert.True(RangeOf(container).Start > before);
            Assert.Equal(expected, SdtsAudioDigest.Compute(container));
        }

        Assert.Equal(expected, Digest(file));
        Assert.Equal(expected, ConsumerAudioDigest.Read(file));
    }

    [Fact]
    public void Flac_WhoseAudioEndsInAnApeHeader_MatchesTheConsumer()
    {
        FileInfo file = Fixture("song.flac");
        Append(file, SyntheticTrailers.ApeV2("Title", "In the audio")[..32]);

        Assert.NotNull(Digest(file));
        Assert.NotEqual(Whole(SyntheticFlac.Audio), Digest(file));
        Assert.Equal(ConsumerAudioDigest.Read(file), Digest(file));
    }

    [Fact]
    public void Flac_WrappedInTags_HasTheDigestOfTheBareFile()
    {
        FileInfo bare = Fixture("bare.flac");
        FileInfo wrapped = Fixture("wrapped.flac");
        Wrap(wrapped, FlacWrapping.All);

        Assert.NotNull(Digest(bare));
        Assert.Equal(Digest(bare), Digest(wrapped));
    }

    [Fact]
    public void Mp3_Tagged_MatchesTheConsumer()
    {
        FileInfo file = Fixture("song.mp3");
        SdtsFile.Edit(file, sdts => sdts.Dances = ["Lindy Hop"]);

        Assert.NotNull(Digest(file));
        Assert.Equal(ConsumerAudioDigest.Read(file), Digest(file));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Mp4_DigestIsTheMediaDataBox_BeforeAndAfterTagEdits(bool isMovieLast)
    {
        FileInfo file = PathOf(isMovieLast ? "last.m4a" : "first.m4a");
        if (isMovieLast)
        {
            SyntheticMp4.WriteMovieLast(file);
        }
        else
        {
            SyntheticMp4.Write(file);
        }

        string expected = Whole(SyntheticMp4.Box("mdat", SyntheticMp4.Audio));
        using (ISdtsContainer container = AudioFileFormats.Default.Open(file))
        {
            Assert.Equal(expected, SdtsAudioDigest.Compute(container));

            container.Comment = new string('c', LargeTagLength);
            container.Save();

            Assert.Equal(expected, SdtsAudioDigest.Compute(container));
        }

        Assert.Equal(expected, Digest(file));
        Assert.Equal(SyntheticMp4.Audio, SyntheticMp4.ReadAudio(file));
    }

    [Theory]
    [InlineData("song.opus")]
    [InlineData("song.ogg")]
    public void Ogg_DigestIsThePackets_WhenACommentGrowsByAPage(string name)
    {
        FileInfo file = Fixture(name);
        string expected = Packets(name == "song.opus" ? SyntheticOpus.AudioPackets : SyntheticVorbis.AudioPackets);
        byte[] pagesBefore;
        using (ISdtsContainer container = AudioFileFormats.Default.Open(file))
        {
            Assert.Equal(expected, SdtsAudioDigest.Compute(container));
            SdtsAudioRange before = RangeOf(container);
            pagesBefore = File.ReadAllBytes(file.FullName)[(int)before.Start..(int)before.End];

            container.Comment = new string('c', LargeTagLength);
            container.Save();

            SdtsAudioRange after = RangeOf(container);
            Assert.True(after.Start > before.Start);
            Assert.NotEqual(pagesBefore, File.ReadAllBytes(file.FullName)[(int)after.Start..(int)after.End]);
            Assert.Equal(expected, SdtsAudioDigest.Compute(container));
        }

        Assert.Equal(expected, Digest(file));
    }

    [Fact]
    public void Ogg_WithManyEmptyPackets_IsDigestedWithoutHoldingThePackets()
    {
        const int pages = 4000;
        FileInfo file = PathOf("empty-packets.opus");
        SyntheticOpus.WriteWithEmptyPackets(file, pages);
        using ISdtsContainer container = AudioFileFormats.Default.Open(file);
        string expected = Packets(Enumerable.Repeat(Array.Empty<byte>(), pages * byte.MaxValue));
        Assert.Equal(expected, SdtsAudioDigest.Compute(container));

        long before = GC.GetAllocatedBytesForCurrentThread();
        string? digest = SdtsAudioDigest.Compute(container);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(expected, digest);
        Assert.True(allocated < file.Length / 8, $"Computing the digest of {file.Length} bytes allocated {allocated} bytes.");
    }

    [Theory]
    [InlineData("song.opus")]
    [InlineData("song.ogg")]
    public void Ogg_Range_IsTagLibsInvariantRange(string name)
    {
        FileInfo file = Fixture(name);
        using ISdtsContainer container = AudioFileFormats.Default.Open(file);
        using TagLib.File tagLibFile = TagLib.File.Create(file.FullName);

        Assert.Equal(new SdtsAudioRange(tagLibFile.InvariantStartPosition, tagLibFile.InvariantEndPosition), RangeOf(container));
    }

    [Theory]
    [InlineData("song.mp3")]
    [InlineData("song.m4a")]
    [InlineData("song.flac")]
    [InlineData("song.opus")]
    [InlineData("song.ogg")]
    public void OpenAudio_OfMp3Mp4AndFlac_IsTheRange_AndEveryStreamIsReadOnly(string name)
    {
        FileInfo file = Fixture(name);
        SdtsFile.Edit(file, sdts => sdts.Dances = ["Balboa"]);
        using ISdtsContainer container = AudioFileFormats.Default.Open(file);
        var audio = (ISdtsAudioData)container;
        SdtsAudioRange range = RangeOf(container);

        using Stream stream = audio.OpenAudio() ?? throw new InvalidOperationException("The audio is unknown.");
        using var copy = new MemoryStream();
        stream.CopyTo(copy);

        Assert.False(stream.CanWrite);
        if (Path.GetExtension(name) is not (".opus" or ".ogg"))
        {
            Assert.Equal(File.ReadAllBytes(file.FullName)[(int)range.Start..(int)range.End], copy.ToArray());
        }
    }

    [Theory]
    [InlineData("song.mp3")]
    [InlineData("song.m4a")]
    [InlineData("song.flac")]
    [InlineData("song.opus")]
    [InlineData("song.ogg")]
    public void FileCutWhereTheAudioBegins_IsUnknown(string name) => AssertUnknownAfterCut(name, range => range.Start);

    [Theory]
    [InlineData("song.mp3")]
    [InlineData("song.m4a")]
    [InlineData("song.flac")]
    [InlineData("song.opus")]
    [InlineData("song.ogg")]
    public void FileCutInsideTheMetadata_IsUnknown(string name) => AssertUnknownAfterCut(name, range => range.Start / 2);

    [Theory]
    [InlineData("song.opus")]
    [InlineData("song.ogg")]
    public void Ogg_WithATruncatedLastPage_IsUnknown(string name) => AssertUnknownAfterCut(name, range => range.End - 10);

    [Fact]
    public void Mp4_WithTwoMediaDataBoxes_IsUnknown()
    {
        FileInfo file = Fixture("song.m4a");
        Append(file, SyntheticMp4.Box("mdat", [1, 2, 3]));

        AssertUnknown(file);
    }

    [Fact]
    public void Mp4_WithAMovieFragment_IsUnknown()
    {
        FileInfo file = Fixture("song.m4a");
        Append(file, SyntheticMp4.Box("moof", SyntheticMp4.Box("mfhd", new byte[8])));

        AssertUnknown(file);
    }

    [Fact]
    public void Mp4_WithMovieExtends_IsUnknown()
    {
        FileInfo file = PathOf("song.m4a");
        SyntheticMp4.Write(file, [SyntheticMp4.Box("mvex", SyntheticMp4.Box("trex", new byte[24]))], [], []);

        AssertUnknown(file);
    }

    [Theory]
    [InlineData("song.mp3")]
    [InlineData("song.m4a")]
    [InlineData("song.flac")]
    [InlineData("song.opus")]
    public void DisposedContainer_Throws(string name)
    {
        ISdtsContainer container = AudioFileFormats.Default.Open(Fixture(name));
        container.Dispose();
        var audio = (ISdtsAudioData)container;

        Assert.Throws<ObjectDisposedException>(() => audio.FindAudioRange());
        Assert.Throws<ObjectDisposedException>(() => audio.OpenAudio());
        Assert.Throws<ObjectDisposedException>(() => SdtsAudioDigest.Compute(container));
    }

    [Theory]
    [InlineData("song.mp3")]
    [InlineData("song.flac")]
    public void FileOpenForWriting_ThrowsIOException(string name)
    {
        FileInfo file = Fixture(name);
        using ISdtsContainer container = AudioFileFormats.Default.Open(file);
        using var writer = new FileStream(file.FullName, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        Assert.Throws<IOException>(() => SdtsAudioDigest.Compute(container));
    }

    [Fact]
    public void ContainerWithoutAudioData_HasNoDigest()
    {
        using var container = new ContainerDouble();

        Assert.Null(SdtsAudioDigest.Compute(container));
    }

    [Fact]
    public void ComputeWhole_HashesTheRestOfTheStream()
    {
        byte[] bytes = [.. Enumerable.Range(0, 100_000).Select(i => (byte)(i * 3))];

        Assert.Equal(Whole(bytes), SdtsAudioDigest.ComputeWhole(new MemoryStream(bytes)));
    }

    [Fact]
    public void ComputeSampled_HashesTheLengthAndThirtyTwoBlocks()
    {
        const long start = 123;
        long end = start + SdtsAudioDigest.SampleThresholdBytes + 777;
        byte[] bytes = [.. Enumerable.Range(0, (int)end + 50).Select(i => (byte)((i * 31) ^ (i >> 9)))];

        string? digest = SdtsAudioDigest.ComputeSampled(new MemoryStream(bytes), start, end);

        Assert.Equal("sha256-sampled:" + Hex(SHA256.HashData(SampledInput(bytes, start, end))), digest);
    }

    [Fact]
    public void ComputeSampled_OfARangePastTheStream_IsUnknown()
    {
        byte[] bytes = new byte[SdtsAudioDigest.SampleThresholdBytes];

        Assert.Null(SdtsAudioDigest.ComputeSampled(new MemoryStream(bytes), 0, SdtsAudioDigest.SampleThresholdBytes + 1));
    }

    [Fact]
    public void ComputeSampled_OfARangeUpToTheThreshold_Throws()
    {
        byte[] bytes = new byte[SdtsAudioDigest.SampleThresholdBytes + 1];

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SdtsAudioDigest.ComputeSampled(new MemoryStream(bytes), 1, SdtsAudioDigest.SampleThresholdBytes + 1));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, long.MinValue)]
    public void ComputeSampled_OfARangeThatDoesNotEndAfterItsStart_Throws(long start, long end)
    {
        byte[] bytes = new byte[200_000];

        Assert.Throws<ArgumentOutOfRangeException>(() => SdtsAudioDigest.ComputeSampled(new MemoryStream(bytes), start, end));
    }

    private static byte[] SampledInput(byte[] bytes, long start, long end)
    {
        long length = end - start;
        var input = new List<byte>(BitConverter.GetBytes(length));
        for (int i = 0; i < 32; i++)
        {
            long offset = start + (long)(new BigInteger(length - 65536) * i / 31);
            input.AddRange(bytes[(int)offset..(int)(offset + 65536)]);
        }

        return [.. input];
    }

    private static void Wrap(FileInfo file, FlacWrapping wrapping)
    {
        byte[] id3v2 = SyntheticId3v23.Build(("TIT2", "Front"));
        byte[] ape = SyntheticTrailers.ApeV2("Title", "Ape");
        byte[] id3v1 = SyntheticTrailers.Id3v1("Version one");
        byte[] appended = SyntheticTrailers.Id3v24WithFooter("Appended");
        (byte[] Front, byte[] Back) tags = wrapping switch
        {
            FlacWrapping.None => ([], []),
            FlacWrapping.Id3v2InFront => (id3v2, []),
            FlacWrapping.ApeInFront => (ape, []),
            FlacWrapping.ApeAndId3v1AtTheEnd => ([], [.. ape, .. id3v1]),
            FlacWrapping.Id3v1AndApeAtTheEnd => ([], [.. id3v1, .. ape]),
            FlacWrapping.TwoApeAtTheEnd => ([], [.. ape, .. ape]),
            FlacWrapping.ApeAndTwoId3v1AtTheEnd => ([], [.. ape, .. id3v1, .. id3v1]),
            FlacWrapping.Id3v2AtTheEnd => ([], appended),
            FlacWrapping.Id3v2AndId3v1AtTheEnd => ([], [.. appended, .. id3v1]),
            FlacWrapping.All => (id3v2, [.. ape, .. id3v1]),
        };
        File.WriteAllBytes(file.FullName, [.. tags.Front, .. File.ReadAllBytes(file.FullName), .. tags.Back]);
    }

    private static string Whole(byte[] bytes) => "sha256:" + Hex(SHA256.HashData(bytes));

    private static string Packets(IEnumerable<byte[]> packets)
    {
        var input = new List<byte>();
        foreach (byte[] packet in packets)
        {
            byte[] length = new byte[sizeof(uint)];
            BinaryPrimitives.WriteUInt32LittleEndian(length, (uint)packet.Length);
            input.AddRange(length);
            input.AddRange(packet);
        }

        return "sha256-packets:" + Hex(SHA256.HashData([.. input]));
    }

    private static string Hex(byte[] hash) => Convert.ToHexString(hash).ToLowerInvariant();

    private static SdtsAudioRange RangeOf(ISdtsContainer container) =>
        ((ISdtsAudioData)container).FindAudioRange() ?? throw new InvalidOperationException("The audio range is unknown.");

    private static string? Digest(FileInfo file)
    {
        using ISdtsContainer container = AudioFileFormats.Default.Open(file);
        return SdtsAudioDigest.Compute(container);
    }

    private static void Append(FileInfo file, byte[] bytes)
    {
        using var stream = new FileStream(file.FullName, FileMode.Append, FileAccess.Write);
        stream.Write(bytes);
    }

    private static void AssertUnknown(FileInfo file)
    {
        using ISdtsContainer container = AudioFileFormats.Default.Open(file);
        var audio = (ISdtsAudioData)container;

        Assert.Null(audio.FindAudioRange());
        Assert.Null(audio.OpenAudio());
        Assert.Null(SdtsAudioDigest.Compute(container));
    }

    private void AssertUnknownAfterCut(string name, Func<SdtsAudioRange, long> cut)
    {
        FileInfo file = Fixture(name);
        SdtsFile.Edit(file, sdts => sdts.Dances = ["Balboa"]);
        using ISdtsContainer container = AudioFileFormats.Default.Open(file);
        var audio = (ISdtsAudioData)container;
        long length = cut(RangeOf(container));

        using (var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Write))
        {
            stream.SetLength(length);
        }

        Assert.Null(audio.FindAudioRange());
        Assert.Null(audio.OpenAudio());
        Assert.Null(SdtsAudioDigest.Compute(container));
    }

    private FileInfo PathOf(string name) => new(Path.Join(_directory.FullName, name));

    private FileInfo Fixture(string name)
    {
        FileInfo file = PathOf(name);
        switch (file.Extension)
        {
            case ".mp3":
                SyntheticMp3.Write(file);
                break;
            case ".m4a":
                SyntheticMp4.Write(file);
                break;
            case ".flac":
                SyntheticFlac.Write(file, "TITLE=Fixture");
                break;
            case ".opus":
                SyntheticOpus.WriteMultiPage(file, "TITLE=Fixture");
                break;
            case ".ogg":
                SyntheticVorbis.Write(file, "TITLE=Fixture");
                break;
            default:
                throw new ArgumentException($"No fixture for '{name}'.", nameof(name));
        }

        return file;
    }
}

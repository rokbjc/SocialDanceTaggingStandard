using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.TestKit;
using Xunit;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Tests;

public sealed class AiffFileTests : IDisposable
{
    private const string Title = "Shiny Stockings";
    private const uint Frames = 22_050;

    private static readonly byte[] Sound = SyntheticRiff.Samples((int)Frames * 2);

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-aiff-");

    public enum Shape
    {
        AllEven,
        OddChunkBeforeTheCommonChunk,
        OddChunkBetweenTheCommonAndTheSoundChunk,
        OddChunkBeforeATagChunkThatPrecedesTheSound,
        TwoOddChunksBeforeTheSound,
        OddSoundChunkBeforeTheTag,
    }

    public void Dispose() => _directory.Delete(recursive: true);

    [Theory]
    [InlineData(Shape.AllEven)]
    [InlineData(Shape.OddChunkBeforeTheCommonChunk)]
    [InlineData(Shape.OddChunkBetweenTheCommonAndTheSoundChunk)]
    [InlineData(Shape.OddChunkBeforeATagChunkThatPrecedesTheSound)]
    [InlineData(Shape.TwoOddChunksBeforeTheSound)]
    [InlineData(Shape.OddSoundChunkBeforeTheTag)]
    public void AnAiffWithOddChunks_Opens_ReadsItsTag_AndItsAudioIsExactlyTheSound(Shape shape)
    {
        byte[] sound = shape == Shape.OddSoundChunkBeforeTheTag ? SyntheticRiff.Samples(30_001) : Sound;
        byte[] content = Build(shape, sound);
        FileInfo file = Write(content);

        using var aiff = new AiffFile(file);
        SdtsAudioRange range = aiff.FindAudioRange() ?? throw new InvalidOperationException("The audio is unknown.");

        Assert.Equal(Title, aiff.Title);
        Assert.Equal(TimeSpan.FromSeconds(Frames / (double)SyntheticRiff.SampleRate).TotalMilliseconds, aiff.Duration.TotalMilliseconds, 1.0);
        Assert.Equal(SyntheticRiff.SampleRate, aiff.SampleRate);
        Assert.Equal(sound, content[(int)range.Start..(int)range.End]);
    }

    [Fact]
    public void TheSoundOffset_IsSkipped()
    {
        byte[] content = SyntheticRiff.Aiff(SyntheticRiff.AiffCommon(Frames), SyntheticRiff.AiffSound(Sound, offset: 6));
        FileInfo file = Write(content);

        using var aiff = new AiffFile(file);

        Assert.Equal(new SdtsAudioRange(content.Length - Sound.Length, content.Length), aiff.FindAudioRange());
    }

    [Fact]
    public void AnId3v23Chunk_IsReadWithItsLegacyTextRestored()
    {
        FileInfo file = Write(SyntheticRiff.Aiff(
            SyntheticRiff.AiffCommon(Frames),
            SyntheticRiff.AiffSound(Sound),
            SyntheticRiff.AiffChunk("ID3 ", SyntheticId3v23.Build(("TPE1", "AC/DC")))));

        using var aiff = new AiffFile(file);

        Assert.Equal(["AC/DC"], aiff.Artists);
    }

    public static TheoryData<string> DamagedSound => ["short", "pastTheEnd", "offsetPastTheSound", "missing", "manyChunks"];

    [Theory]
    [MemberData(nameof(DamagedSound))]
    public void ADamagedSoundChunk_LeavesTheAudioUnknown_ButTheFileOpens(string damage)
    {
        byte[] common = SyntheticRiff.AiffCommon(Frames);
        byte[] content = damage switch
        {
            "short" => SyntheticRiff.Aiff(common, SyntheticRiff.AiffChunk("SSND", new byte[6])),
            "pastTheEnd" => SyntheticRiff.Aiff(common, SyntheticRiff.AiffSound(Sound))[..^1],
            "offsetPastTheSound" => OffsetPastTheSound(common),
            "missing" => SyntheticRiff.Aiff(common),
            "manyChunks" => SyntheticRiff.Aiff(
                [common, .. Enumerable.Repeat(SyntheticRiff.AiffChunk("JUNK", []), 1100), SyntheticRiff.AiffSound(Sound)]),
            _ => throw new ArgumentOutOfRangeException(nameof(damage), damage, "Not a damage case."),
        };
        FileInfo file = Write(content);

        using var aiff = new AiffFile(file);

        Assert.Null(aiff.FindAudioRange());
        Assert.Null(aiff.OpenAudio());
    }

    [Fact]
    public void ASampleRateBelowOneHertz_LeavesTheAudioPropertiesUnknown_ButTheFileOpens()
    {
        FileInfo file = Write(SyntheticRiff.Aiff(SyntheticRiff.AiffCommonAtTinyRate(), SyntheticRiff.AiffSound(Sound)));

        using var aiff = new AiffFile(file);

        Assert.Equal(TimeSpan.Zero, aiff.Duration);
        Assert.Equal(0, aiff.SampleRate);
        Assert.Equal(0, aiff.AudioBitrate);
        Assert.NotNull(aiff.FindAudioRange());
    }

    [Fact]
    public void AnAiffCFile_IsUnreadable()
    {
        byte[] content = SyntheticRiff.Aiff(SyntheticRiff.AiffCommon(Frames), SyntheticRiff.AiffSound(Sound));
        "AIFC"u8.CopyTo(content.AsSpan(8));
        FileInfo file = Write(content);

        Assert.Throws<SdtsUnreadableFileException>(() => new AiffFile(file));
    }

    [Fact]
    public void Save_WritesNothing()
    {
        FileInfo file = Write(Build(Shape.AllEven, Sound));
        byte[] before = File.ReadAllBytes(file.FullName);

        using var aiff = new AiffFile(file);
        aiff.Title = "Changed";

        Assert.Equal(RefusalReason.ReadOnlyFormat, Assert.Throws<SdtsFieldNotSupportedException>(aiff.Save).Reason);
        Assert.Equal(before, File.ReadAllBytes(file.FullName));
    }

    private static byte[] OffsetPastTheSound(byte[] common)
    {
        byte[] content = SyntheticRiff.Aiff(common, SyntheticRiff.AiffSound(Sound));
        int offsetField = 12 + common.Length + 8;
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(content.AsSpan(offsetField), (uint)Sound.Length);
        return content;
    }

    private static byte[] Build(Shape shape, byte[] sound)
    {
        byte[] tag = SyntheticRiff.AiffChunk("ID3 ", new Id3v2Tag { Title = Title }.Render().Data);
        byte[] odd = SyntheticRiff.AiffChunk("ANNO", "abc"u8.ToArray());
        byte[] even = SyntheticRiff.AiffChunk("ANNO", "abcd"u8.ToArray());
        byte[] common = SyntheticRiff.AiffCommon(Frames);
        byte[] soundChunk = SyntheticRiff.AiffSound(sound);
        return shape switch
        {
            Shape.AllEven => SyntheticRiff.Aiff(common, even, soundChunk, tag),
            Shape.OddChunkBeforeTheCommonChunk => SyntheticRiff.Aiff(odd, common, soundChunk, tag),
            Shape.OddChunkBetweenTheCommonAndTheSoundChunk => SyntheticRiff.Aiff(common, odd, soundChunk, tag),
            Shape.OddChunkBeforeATagChunkThatPrecedesTheSound => SyntheticRiff.Aiff(common, odd, tag, soundChunk),
            Shape.TwoOddChunksBeforeTheSound => SyntheticRiff.Aiff(
                common, SyntheticRiff.AiffChunk("NAME", "Basie"u8.ToArray()), SyntheticRiff.AiffChunk("AUTH", "Count"u8.ToArray()), soundChunk, tag),
            Shape.OddSoundChunkBeforeTheTag => SyntheticRiff.Aiff(common, soundChunk, tag),
            _ => throw new ArgumentOutOfRangeException(nameof(shape), shape, "Not a shape."),
        };
    }

    private FileInfo Write(byte[] content)
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.aiff"));
        SyntheticRiff.Write(file, content);
        return file;
    }
}

using System.Security.Cryptography;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Files;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.TestKit;
using Xunit;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Tests;

public sealed class ReadOnlyFormatTests : IDisposable
{
    private const int OverThreshold = (int)SdtsAudioDigest.SampleThresholdBytes + 2;

    private static readonly byte[] Payload = SyntheticRiff.Samples(SyntheticRiff.SampleRate * 2);

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-riff-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Theory]
    [InlineData("song.wav", typeof(WavFile))]
    [InlineData("SONG.WAV", typeof(WavFile))]
    [InlineData("song.aif", typeof(AiffFile))]
    [InlineData("song.aiff", typeof(AiffFile))]
    public void Default_OpensWavAndAiff_ReadOnly(string name, Type expected)
    {
        FileInfo file = Write(name, expected == typeof(WavFile) ? Wave(Payload) : Aiff(Payload));

        Assert.True(AudioFileFormats.Default.TryGet(file, out AudioFileFormat? format));
        Assert.True(format.IsReadOnly);
        using ISdtsContainer container = AudioFileFormats.Default.Open(file);
        Assert.IsType(expected, container);
    }

    [Theory]
    [InlineData("song.mp3")]
    [InlineData("song.flac")]
    public void TheWritableFormats_AreNotReadOnly(string name)
    {
        Assert.True(AudioFileFormats.Default.TryGet(new FileInfo(name), out AudioFileFormat? format));
        Assert.False(format.IsReadOnly);
    }

    [Theory]
    [InlineData("song.avi")]
    [InlineData("song.aifc")]
    public void TryGet_IsFalse_ForAnExtensionWithoutAFormat(string name)
    {
        Assert.False(AudioFileFormats.Default.TryGet(new FileInfo(name), out AudioFileFormat? format));
        Assert.Null(format);
    }

    [Theory]
    [InlineData("song.wav")]
    [InlineData("song.aiff")]
    public void Edit_RefusesAReadOnlyFormat_BeforeOpeningTheFile(string name)
    {
        var missing = new FileInfo(Path.Join(_directory.FullName, name));
        bool mutated = false;

        Assert.Throws<NotSupportedException>(() => SdtsFile.Edit(missing, _ => mutated = true));
        Assert.False(mutated);
    }

    [Fact]
    public void AConsumerFormat_CanBeReadOnly()
    {
        var opened = new ContainerDouble();
        AudioFileFormats formats = AudioFileFormats.Default.With([".wma"], AudioFileFormat.ReadOnly(_ => opened));
        var file = new FileInfo("song.wma");

        Assert.Same(opened, formats.Open(file));
        Assert.Throws<NotSupportedException>(() => formats.Edit(file, container => new SdtsFile(container), _ => { }));
        Assert.False(opened.IsSaved);
    }

    [Fact]
    public void WavDigest_IsThePayloadOfTheDataChunk_AndATagChangeLeavesItUnchanged()
    {
        string expected = SdtsAudioDigest.DataPrefix + Hex(SHA256.HashData(Payload));
        FileInfo untagged = Write("untagged.wav", Wave(Payload));
        FileInfo tagged = Write("tagged.wav", SyntheticRiff.Wave(
            SyntheticRiff.WaveFormat(),
            SyntheticRiff.WaveInfo(("INAM", "Retagged by another tool")),
            SyntheticRiff.WaveChunk("JUNK", SyntheticRiff.Samples(3)),
            SyntheticRiff.WaveChunk("data", Payload),
            SyntheticRiff.WaveChunk("id3 ", new Id3v2Tag { Title = "Tagged" }.Render().Data)));

        Assert.Equal(expected, Digest(untagged));
        Assert.Equal(expected, Digest(tagged));
    }

    [Fact]
    public void AiffDigest_IsTheSoundData_AndATagChangeLeavesItUnchanged()
    {
        string expected = SdtsAudioDigest.WholePrefix + Hex(SHA256.HashData(Payload));
        FileInfo untagged = Write("untagged.aiff", Aiff(Payload));
        FileInfo tagged = Write("tagged.aiff", SyntheticRiff.Aiff(
            SyntheticRiff.AiffChunk("ANNO", "abc"u8.ToArray()),
            SyntheticRiff.AiffCommon((uint)(Payload.Length / 2)),
            SyntheticRiff.AiffSound(Payload, offset: 4),
            SyntheticRiff.AiffChunk("ID3 ", new Id3v2Tag { Title = "Tagged" }.Render().Data)));

        Assert.Equal(expected, Digest(untagged));
        Assert.Equal(expected, Digest(tagged));
    }

    [Theory]
    [InlineData("song.wav", SdtsAudioDigest.DataPrefix)]
    [InlineData("song.aiff", SdtsAudioDigest.WholePrefix)]
    public void AnAudioRangeOfExactlyTheThreshold_IsHashedWhole(string name, string prefix)
    {
        byte[] audio = SyntheticRiff.Samples((int)SdtsAudioDigest.SampleThresholdBytes);
        FileInfo file = Write(name, name.EndsWith(".wav", StringComparison.Ordinal) ? Wave(audio) : Aiff(audio));

        Assert.Equal(prefix + Hex(SHA256.HashData(audio)), Digest(file));
    }

    [Theory]
    [InlineData("song.wav", SdtsAudioDigest.DataSampledPrefix)]
    [InlineData("song.aiff", SdtsAudioDigest.SampledPrefix)]
    public void AnAudioRangeOverTheThreshold_IsSampled(string name, string prefix)
    {
        byte[] audio = SyntheticRiff.Samples(OverThreshold);
        FileInfo file = Write(name, name.EndsWith(".wav", StringComparison.Ordinal) ? Wave(audio) : Aiff(audio));
        string sampledOverTheAudio = SdtsAudioDigest.ComputeSampled(new MemoryStream(audio), 0, audio.Length)
            ?? throw new InvalidOperationException("The sampled digest is unknown.");

        Assert.Equal(prefix + sampledOverTheAudio[SdtsAudioDigest.SampledPrefix.Length..], Digest(file));
    }

    private static byte[] Wave(byte[] payload) =>
        SyntheticRiff.Wave(SyntheticRiff.WaveFormat(), SyntheticRiff.WaveChunk("data", payload));

    private static byte[] Aiff(byte[] sound) =>
        SyntheticRiff.Aiff(SyntheticRiff.AiffCommon((uint)(sound.Length / 2)), SyntheticRiff.AiffSound(sound));

    private static string? Digest(FileInfo file)
    {
        using ISdtsContainer container = AudioFileFormats.Default.Open(file);
        return SdtsAudioDigest.Compute(container);
    }

    private static string Hex(byte[] hash) => Convert.ToHexString(hash).ToLowerInvariant();

    private FileInfo Write(string name, byte[] content)
    {
        var file = new FileInfo(Path.Join(_directory.FullName, name));
        SyntheticRiff.Write(file, content);
        return file;
    }
}

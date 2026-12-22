using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.TestKit;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class StreamFactsTests : IDisposable
{
    private const ushort MpegLayer3Format = 0x55;

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-facts-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void AnMp3_IsMp3InMpegAudio_WithItsChannels()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.mp3"));
        SyntheticMp3.Write(file);

        using var mp3 = new Id3File(file);
        SdtsStreamFacts facts = mp3.StreamFacts;

        Assert.Equal(SdtsAudioCodec.Mp3, facts.Codec);
        Assert.Equal(SdtsAudioContainer.MpegAudio, facts.Container);
        Assert.Equal(2, facts.Channels);
        Assert.Null(facts.BitsPerSample);
        Assert.StartsWith("MPEG Version 1 Audio, Layer 3", facts.CodecDescription, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1, 16)]
    [InlineData(2, 24)]
    public void APcmWave_IsPcmInWav_WithItsChannelsAndSampleSize(short channels, short bitsPerSample)
    {
        FileInfo file = WriteWave(SyntheticRiff.WaveFormat(channels, bitsPerSample));

        using var wav = new WavFile(file);

        Assert.Equal(
            new SdtsStreamFacts(SdtsAudioCodec.Pcm, SdtsAudioContainer.Wav, channels, bitsPerSample, "PCM Audio"),
            wav.StreamFacts);
    }

    [Fact]
    public void AFloatWave_IsIeeeFloat()
    {
        FileInfo file = WriteWave(SyntheticRiff.WaveFormatOf(SyntheticRiff.IeeeFloatFormat, 2, 32, []));

        using var wav = new WavFile(file);

        Assert.Equal(
            new SdtsStreamFacts(SdtsAudioCodec.IeeeFloat, SdtsAudioContainer.Wav, 2, 32, "PCM Audio in IEEE floating-point format"),
            wav.StreamFacts);
    }

    [Theory]
    [InlineData(SyntheticRiff.PcmFormat, SdtsAudioCodec.Pcm)]
    [InlineData(SyntheticRiff.IeeeFloatFormat, SdtsAudioCodec.IeeeFloat)]
    public void AnExtensibleWave_IsTheCodecOfItsSubFormat(ushort subFormat, SdtsAudioCodec codec)
    {
        FileInfo file = WriteWave(SyntheticRiff.WaveFormatExtensible(subFormat, 6, 24));

        using var wav = new WavFile(file);

        Assert.Equal(codec, wav.StreamFacts.Codec);
        Assert.Equal(6, wav.StreamFacts.Channels);
        Assert.Equal(24, wav.StreamFacts.BitsPerSample);
    }

    [Fact]
    public void ACompressedWave_IsUnknown_WithItsChannelsAndFormatTag()
    {
        FileInfo file = WriteWave(SyntheticRiff.WaveFormatOf(MpegLayer3Format, 2, 0, []));

        using var wav = new WavFile(file);

        Assert.Equal(
            new SdtsStreamFacts(SdtsAudioCodec.Unknown, SdtsAudioContainer.Wav, 2, null, "WAVE format 0x0055"),
            wav.StreamFacts);
    }

    [Fact]
    public void AWaveWithoutAFormatChunk_KnowsOnlyItsContainer()
    {
        FileInfo file = WriteWave();

        using var wav = new WavFile(file);

        Assert.Equal(SdtsStreamFacts.Unknown with { Container = SdtsAudioContainer.Wav }, wav.StreamFacts);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void AnAiff_IsPcmInAiff_WithItsChannelsAndSampleSize(short channels)
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.aiff"));
        SyntheticRiff.Write(file, SyntheticRiff.Aiff(SyntheticRiff.AiffCommon(100, channels)));

        using var aiff = new AiffFile(file);

        Assert.Equal(
            new SdtsStreamFacts(SdtsAudioCodec.Pcm, SdtsAudioContainer.Aiff, channels, 16, "AIFF Audio"),
            aiff.StreamFacts);
    }

    [Fact]
    public void StreamFacts_ThrowAfterDispose()
    {
        var mp3File = new FileInfo(Path.Join(_directory.FullName, "song.mp3"));
        SyntheticMp3.Write(mp3File);
        FileInfo wavFile = WriteWave(SyntheticRiff.WaveFormat());

        var mp3 = new Id3File(mp3File);
        var wav = new WavFile(wavFile);
        mp3.Dispose();
        wav.Dispose();

        Assert.Throws<ObjectDisposedException>(() => mp3.StreamFacts);
        Assert.Throws<ObjectDisposedException>(() => wav.StreamFacts);
    }

    private FileInfo WriteWave(params byte[][] formatChunks)
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.wav"));
        SyntheticRiff.Write(file, SyntheticRiff.Wave(
            [.. formatChunks, SyntheticRiff.WaveChunk("data", SyntheticRiff.Samples(64))]));
        return file;
    }
}

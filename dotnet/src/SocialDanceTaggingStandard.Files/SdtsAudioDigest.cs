using System.Buffers.Binary;
using System.Security.Cryptography;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Vorbis;

namespace SocialDanceTaggingStandard.Files;

/// <summary>
/// A SHA-256 digest of the audio of a file that a tag-only change leaves unchanged, as a prefix that names what was
/// hashed followed by 64 lowercase hex digits. A later change of the hashed input gets a new prefix, so a stored value
/// never silently stops matching its file.
/// </summary>
public static class SdtsAudioDigest
{
    /// <summary>The prefix of a digest over every byte of the audio range.</summary>
    public const string WholePrefix = "sha256:";

    /// <summary>The prefix of a digest over the length and <see cref="SampleBlockCount"/> evenly spaced blocks of an
    /// audio range longer than <see cref="SampleThresholdBytes"/> (<see cref="ComputeSampled"/>).</summary>
    public const string SampledPrefix = "sha256-sampled:";

    /// <summary>The prefix of a digest over the audio packets of an Ogg file, each preceded by its length as a 4-byte
    /// little-endian unsigned integer (<see cref="ISdtsAudioData.OpenAudio"/>).</summary>
    public const string PacketsPrefix = "sha256-packets:";

    /// <summary>The prefix of a digest over every byte of the payload of the <c>data</c> chunk of a WAV file, without
    /// the chunk header. Its own prefix keeps it apart from a <see cref="WholePrefix"/> value that a TagLib-based
    /// reader stored over the window from the chunk header to the declared size.</summary>
    public const string DataPrefix = "sha256-data:";

    /// <summary>The prefix of the sampled digest of <see cref="ComputeSampled"/> over the payload of the <c>data</c>
    /// chunk of a WAV file longer than <see cref="SampleThresholdBytes"/>.</summary>
    public const string DataSampledPrefix = "sha256-data-sampled:";

    /// <summary>The length that an audio range passed to <see cref="ComputeSampled"/> must exceed.</summary>
    public const long SampleThresholdBytes = 16L * 1024 * 1024;

    /// <summary>The length of one block of <see cref="ComputeSampled"/>.</summary>
    public const int SampleBlockBytes = 65536;

    /// <summary>The number of blocks of <see cref="ComputeSampled"/>.</summary>
    public const int SampleBlockCount = 32;

    /// <summary>The digest of the audio of <paramref name="container"/> as it is on disk now: <see cref="WholePrefix"/>
    /// for MP3, MP4 and FLAC, <see cref="PacketsPrefix"/> for Ogg, <see cref="WholePrefix"/> or
    /// <see cref="SampledPrefix"/> for AIFF and <see cref="DataPrefix"/> or <see cref="DataSampledPrefix"/> for WAV, the
    /// sampled form when the audio is longer than <see cref="SampleThresholdBytes"/>. Null when the container does not
    /// implement <see cref="ISdtsAudioData"/> or its audio is unknown. Reads up to the whole audio, so call it off a UI
    /// thread.</summary>
    public static string? Compute(ISdtsContainer container)
    {
        ArgumentNullException.ThrowIfNull(container);

        if (container is not ISdtsAudioData audioData)
        {
            return null;
        }

        using Stream? audio = audioData.OpenAudio();
        if (audio is null)
        {
            return null;
        }

        return container switch
        {
            OggFile => PacketsPrefix + Hex(SHA256.HashData(audio)),
            WavFile => Uncompressed(audio, DataPrefix, DataSampledPrefix),
            AiffFile => Uncompressed(audio, WholePrefix, SampledPrefix),
            _ => WholePrefix + Hex(SHA256.HashData(audio)),
        };
    }

    /// <summary><see cref="WholePrefix"/> and the digest of <paramref name="audio"/> from its current position to its
    /// end, for a consumer's own container whose audio range it reads itself.</summary>
    public static string ComputeWhole(Stream audio)
    {
        ArgumentNullException.ThrowIfNull(audio);

        return WholePrefix + Hex(SHA256.HashData(audio));
    }

    /// <summary>
    /// <see cref="SampledPrefix"/> and the digest of the range of <paramref name="audio"/> from <paramref name="start"/>
    /// to <paramref name="end"/>: its length as a little-endian 64-bit integer, then <see cref="SampleBlockCount"/>
    /// blocks of <see cref="SampleBlockBytes"/>, block <c>i</c> at <c>start + (length - SampleBlockBytes) * i /
    /// (SampleBlockCount - 1)</c>. Meant for an uncompressed format, whose cost would otherwise grow with its length. A
    /// change that misses every block and keeps the length is not seen. Null when a block cannot be read completely.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="audio"/> cannot seek or read.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="start"/> is negative, <paramref name="end"/> is not
    /// after <paramref name="start"/>, or the range is not longer than <see cref="SampleThresholdBytes"/>.</exception>
    public static string? ComputeSampled(Stream audio, long start, long end)
    {
        ArgumentNullException.ThrowIfNull(audio);
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(end, start);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(end - start, SampleThresholdBytes, nameof(end));
        if (!audio.CanSeek || !audio.CanRead)
        {
            throw new ArgumentException("The sampled digest needs a readable stream that can seek.", nameof(audio));
        }

        return Sampled(audio, start, end) is { } hash ? SampledPrefix + Hex(hash) : null;
    }

    private static string? Uncompressed(Stream audio, string wholePrefix, string sampledPrefix)
    {
        if (audio.Length <= SampleThresholdBytes)
        {
            return wholePrefix + Hex(SHA256.HashData(audio));
        }

        return Sampled(audio, 0, audio.Length) is { } hash ? sampledPrefix + Hex(hash) : null;
    }

    private static byte[]? Sampled(Stream audio, long start, long end)
    {
        long length = end - start;
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] block = new byte[SampleBlockBytes];
        BinaryPrimitives.WriteInt64LittleEndian(block, length);
        digest.AppendData(block, 0, sizeof(long));
        for (int i = 0; i < SampleBlockCount; i++)
        {
            long offset = start + (long)((Int128)(length - SampleBlockBytes) * i / (SampleBlockCount - 1));
            if (offset > audio.Length - SampleBlockBytes)
            {
                return null;
            }

            audio.Position = offset;
            if (audio.ReadAtLeast(block, SampleBlockBytes, throwOnEndOfStream: false) != SampleBlockBytes)
            {
                return null;
            }

            digest.AppendData(block);
        }

        return digest.GetHashAndReset();
    }

    private static string Hex(byte[] hash) => Convert.ToHexString(hash).ToLowerInvariant();
}

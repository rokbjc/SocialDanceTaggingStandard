using System.Buffers.Binary;
using System.Text;

namespace SocialDanceTaggingStandard.TestKit;

/// <summary>Builds WAV and AIFF files chunk by chunk; a chunk of odd size gets the pad byte its size does not count.</summary>
public static class SyntheticRiff
{
    public const int SampleRate = 44_100;
    public const ushort PcmFormat = 1;
    public const ushort IeeeFloatFormat = 3;
    public const ushort ExtensibleFormat = 0xFFFE;

    /// <summary>A RIFF WAVE file of <paramref name="chunks"/>.</summary>
    public static byte[] Wave(params IEnumerable<byte[]> chunks) => Form("RIFF", "WAVE", chunks, bigEndian: false);

    /// <summary>An AIFF file of <paramref name="chunks"/>.</summary>
    public static byte[] Aiff(params IEnumerable<byte[]> chunks) => Form("FORM", "AIFF", chunks, bigEndian: true);

    /// <summary>A little-endian chunk of a WAV file.</summary>
    public static byte[] WaveChunk(string id, byte[] data) => Chunk(id, data, bigEndian: false);

    /// <summary>A big-endian chunk of an AIFF file.</summary>
    public static byte[] AiffChunk(string id, byte[] data) => Chunk(id, data, bigEndian: true);

    /// <summary>A PCM <c>fmt </c> chunk.</summary>
    public static byte[] WaveFormat(short channels = 1, short bitsPerSample = 16) => WaveFormatOf(PcmFormat, channels, bitsPerSample, []);

    /// <summary>A <c>WAVE_FORMAT_EXTENSIBLE</c> <c>fmt </c> chunk whose sub-format GUID is the KSDATAFORMAT GUID of
    /// <paramref name="subFormat"/>.</summary>
    public static byte[] WaveFormatExtensible(ushort subFormat, short channels, short bitsPerSample)
    {
        byte[] extension = new byte[24];
        BinaryPrimitives.WriteInt16LittleEndian(extension, 22);
        BinaryPrimitives.WriteInt16LittleEndian(extension.AsSpan(2), bitsPerSample);
        BinaryPrimitives.WriteUInt16LittleEndian(extension.AsSpan(8), subFormat);
        new byte[] { 0x00, 0x00, 0x00, 0x00, 0x10, 0x00, 0x80, 0x00, 0x00, 0xAA, 0x00, 0x38, 0x9B, 0x71 }.CopyTo(extension, 10);
        return WaveFormatOf(ExtensibleFormat, channels, bitsPerSample, extension);
    }

    /// <summary>A <c>fmt </c> chunk of <paramref name="formatTag"/>, followed by <paramref name="extension"/>.</summary>
    public static byte[] WaveFormatOf(ushort formatTag, short channels, short bitsPerSample, byte[] extension)
    {
        byte[] data = new byte[16 + extension.Length];
        extension.CopyTo(data, 16);
        short blockAlign = (short)(channels * bitsPerSample / 8);
        BinaryPrimitives.WriteUInt16LittleEndian(data, formatTag);
        BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(2), channels);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(4), SampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(8), SampleRate * blockAlign);
        BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(12), blockAlign);
        BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(14), bitsPerSample);
        return WaveChunk("fmt ", data);
    }

    /// <summary>A <c>LIST INFO</c> chunk with one item per pair, each value followed by a NUL byte.</summary>
    public static byte[] WaveInfo(params IEnumerable<(string Id, string Value)> items) =>
        WaveChunk("LIST", [.. "INFO"u8, .. items.SelectMany(item => WaveChunk(item.Id, [.. Encoding.UTF8.GetBytes(item.Value), 0]))]);

    /// <summary>A <c>COMM</c> chunk of 16-bit samples at 44.1 kHz.</summary>
    public static byte[] AiffCommon(uint frames, short channels = 1) =>
        // 44100 as an 80-bit extended float: exponent 0x400E, mantissa 0xAC44 << 48.
        AiffCommonAtRate(frames, channels, [0x40, 0x0E, 0xAC, 0x44, 0, 0, 0, 0, 0, 0]);

    /// <summary>A <c>COMM</c> chunk of 16-bit samples whose sample rate is the 80-bit extended float
    /// <paramref name="extendedRate"/>.</summary>
    public static byte[] AiffCommonAtRate(uint frames, short channels, byte[] extendedRate)
    {
        byte[] data = new byte[18];
        BinaryPrimitives.WriteInt16BigEndian(data, channels);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(2), frames);
        BinaryPrimitives.WriteInt16BigEndian(data.AsSpan(6), 16);
        extendedRate.CopyTo(data, 8);
        return AiffChunk("COMM", data);
    }

    /// <summary>A <c>COMM</c> chunk of 2^32 - 1 stereo frames at about 0.002 Hz, whose duration overflows a
    /// <see cref="TimeSpan"/>.</summary>
    public static byte[] AiffCommonAtTinyRate() => AiffCommonAtRate(uint.MaxValue, 2, [0x3F, 0xF0, 0x80, 0, 0, 0, 0, 0, 0, 0]);

    /// <summary>An <c>SSND</c> chunk: the offset field, a zero block size, <paramref name="offset"/> filler bytes, then
    /// <paramref name="sound"/>.</summary>
    public static byte[] AiffSound(byte[] sound, uint offset = 0)
    {
        byte[] header = new byte[8];
        BinaryPrimitives.WriteUInt32BigEndian(header, offset);
        return AiffChunk("SSND", [.. header, .. new byte[offset], .. sound]);
    }

    /// <summary><paramref name="length"/> bytes that differ from block to block.</summary>
    public static byte[] Samples(int length, int seed = 2044)
    {
        byte[] samples = new byte[length];
        new Random(seed).NextBytes(samples);
        return samples;
    }

    public static void Write(FileInfo file, byte[] content) => File.WriteAllBytes(file.FullName, content);

    private static byte[] Form(string formId, string formType, IEnumerable<byte[]> chunks, bool bigEndian)
    {
        byte[] body = [.. Encoding.ASCII.GetBytes(formType), .. chunks.SelectMany(chunk => chunk)];
        return [.. Encoding.ASCII.GetBytes(formId), .. Size(body.Length, bigEndian), .. body];
    }

    private static byte[] Chunk(string id, byte[] data, bool bigEndian) =>
        [.. Encoding.ASCII.GetBytes(id), .. Size(data.Length, bigEndian), .. data, .. new byte[data.Length % 2]];

    private static byte[] Size(int size, bool bigEndian)
    {
        byte[] bytes = new byte[sizeof(uint)];
        if (bigEndian)
        {
            BinaryPrimitives.WriteUInt32BigEndian(bytes, (uint)size);
        }
        else
        {
            BinaryPrimitives.WriteUInt32LittleEndian(bytes, (uint)size);
        }

        return bytes;
    }
}

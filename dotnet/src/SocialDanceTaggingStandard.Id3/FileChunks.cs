using System.Buffers.Binary;
using System.Text;
using SocialDanceTaggingStandard.Shared;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>A chunk of a RIFF or AIFF file: its four-character id, the position of its 8-byte header and the size of
/// its data as the header declares it, which may pass the end of the file.</summary>
internal readonly record struct FileChunk(string Id, long HeaderStart, uint Size)
{
    internal const int HeaderBytes = 8;

    internal long DataStart => HeaderStart + HeaderBytes;

    internal long DataEnd => DataStart + Size;
}

/// <summary>Walks the chunks of a RIFF (little-endian) or AIFF (big-endian) file. A chunk of odd size is followed by a
/// pad byte that its size does not count. Every position is checked against the stream length, and no buffer is sized
/// from a header value beyond the bytes the stream holds.</summary>
internal static class FileChunks
{
    private const int FormHeaderBytes = 12;
    private const int IdBytes = 4;
    private const int MaxChunks = 1024;

    private static ReadOnlySpan<byte> RiffForm => "RIFF"u8;
    private static ReadOnlySpan<byte> WaveType => "WAVE"u8;
    private static ReadOnlySpan<byte> AiffForm => "FORM"u8;
    private static ReadOnlySpan<byte> AiffType => "AIFF"u8;

    private delegate uint SizeReader(ReadOnlySpan<byte> bytes);

    /// <summary>The chunks of a RIFF WAVE file; null when <paramref name="stream"/> does not start with a RIFF WAVE
    /// header.</summary>
    internal static IReadOnlyList<FileChunk>? WalkWave(Stream stream) =>
        Walk(stream, RiffForm, WaveType, BinaryPrimitives.ReadUInt32LittleEndian);

    /// <summary>The chunks of an AIFF file; null when <paramref name="stream"/> does not start with a FORM AIFF header,
    /// which an AIFF-C file does not.</summary>
    internal static IReadOnlyList<FileChunk>? WalkAiff(Stream stream) =>
        Walk(stream, AiffForm, AiffType, BinaryPrimitives.ReadUInt32BigEndian);

    /// <summary>The first chunk whose id is one of <paramref name="ids"/>; null when there is none.</summary>
    internal static FileChunk? First(IEnumerable<FileChunk> chunks, params string[] ids)
    {
        foreach (FileChunk chunk in chunks)
        {
            if (ids.Contains(chunk.Id, StringComparer.Ordinal))
            {
                return chunk;
            }
        }

        return null;
    }

    /// <summary>The data of <paramref name="chunk"/>, cut at the end of <paramref name="stream"/>.</summary>
    internal static byte[] ReadData(Stream stream, FileChunk chunk)
    {
        long available = Math.Clamp(Math.Min(chunk.DataEnd, stream.Length) - chunk.DataStart, 0, Array.MaxLength);
        byte[] data = new byte[available];
        return AudioFileBytes.TryReadAt(stream, chunk.DataStart, data)
            ? data
            : throw new EndOfStreamException($"The stream ended inside {available} bytes it reported at {chunk.DataStart}.");
    }

    /// <summary>The chunks from the end of the form header to the first chunk header that does not fit in the stream,
    /// at most <see cref="MaxChunks"/>, so a file of many empty chunks costs a bounded walk.</summary>
    private static List<FileChunk>? Walk(Stream stream, ReadOnlySpan<byte> formId, ReadOnlySpan<byte> formType, SizeReader readSize)
    {
        Span<byte> form = stackalloc byte[FormHeaderBytes];
        if (!AudioFileBytes.TryReadAt(stream, 0, form) || !form[..IdBytes].SequenceEqual(formId) || !form[(FormHeaderBytes - IdBytes)..].SequenceEqual(formType))
        {
            return null;
        }

        var chunks = new List<FileChunk>();
        Span<byte> header = stackalloc byte[FileChunk.HeaderBytes];
        long position = FormHeaderBytes;
        while (chunks.Count < MaxChunks && AudioFileBytes.TryReadAt(stream, position, header))
        {
            var chunk = new FileChunk(Encoding.Latin1.GetString(header[..IdBytes]), position, readSize(header[IdBytes..]));
            chunks.Add(chunk);
            position = chunk.DataEnd + (chunk.Size & 1);
        }

        return chunks;
    }
}

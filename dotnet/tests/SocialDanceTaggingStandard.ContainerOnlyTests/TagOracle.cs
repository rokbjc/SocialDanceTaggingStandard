using System.Buffers.Binary;
using System.Text;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.TestKit;

namespace SocialDanceTaggingStandard.ContainerOnlyTests;

/// <summary>One frame, atom or comment field as the file's bytes give it, read by the TestKit parsers and not by a
/// binding: the key spelled as the file spells it, and the stored bytes.</summary>
internal sealed record OracleEntry(SourceKey Key, byte[] Bytes)
{
    private static readonly HashSet<string> Id3FramesWithQualifier = new(StringComparer.Ordinal) { "TXXX", "COMM", "PRIV", "POPM" };

    public string Comparable => ComparableOf(Key);

    /// <summary>The part of a key the oracle reads: the whole key, except for an ID3 frame whose qualifier it does not
    /// parse, where it is the frame id.</summary>
    public static string ComparableOf(SourceKey key) =>
        key.Format == TagFormat.Id3v2 && !Id3FramesWithQualifier.Contains(key.Id) ? key.Id : key.ToString();
}

internal static class TagOracle
{
    private const int Id3FrameHeaderLength = 10;
    private const int BoxHeaderLength = 8;
    private const int FullBoxHeaderLength = 4;

    internal static IReadOnlyList<OracleEntry> Read(FileInfo file, SampleFormat format) => format switch
    {
        SampleFormat.Mp3 => [.. SyntheticId3v24.ReadFrames(file).Select(frame => new OracleEntry(Id3Key(frame.Id, frame.Bytes[Id3FrameHeaderLength..]), frame.Bytes))],
        SampleFormat.M4a => [.. SyntheticMp4.ReadItems(file).Select(item => new OracleEntry(Mp4Key(item), item))],
        SampleFormat.Flac => VorbisEntries(SyntheticFlac.ReadComments(file)),
        SampleFormat.Opus => VorbisEntries(SyntheticOpus.ReadComments(file)),
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Not a sample format."),
    };

    private static OracleEntry[] VorbisEntries(IReadOnlyList<string> comments) =>
        [.. comments.Select(comment => new OracleEntry(SourceKey.VorbisField(comment[..comment.IndexOf('=', StringComparison.Ordinal)]), Encoding.UTF8.GetBytes(comment)))];

    private static SourceKey Id3Key(string id, byte[] body) => id switch
    {
        "TXXX" => SourceKey.Id3Frame(id, TerminatedText(body.AsSpan(1), body[0])),
        "COMM" => TerminatedText(body.AsSpan(4), body[0]) is { Length: > 0 } description
            ? SourceKey.Id3Frame(id, description)
            : SourceKey.Id3Frame(id),
        "PRIV" or "POPM" => SourceKey.Id3Frame(id, TerminatedText(body, 0)),
        _ => SourceKey.Id3Frame(id),
    };

    private static string TerminatedText(ReadOnlySpan<byte> bytes, byte encoding)
    {
        bool wide = encoding is 1 or 2;
        int end = 0;
        while (end < bytes.Length && !(bytes[end] == 0 && (!wide || (end + 1 < bytes.Length && bytes[end + 1] == 0))))
        {
            end += wide ? 2 : 1;
        }

        ReadOnlySpan<byte> text = bytes[..Math.Min(end, bytes.Length)];
        return encoding switch
        {
            0 => Encoding.Latin1.GetString(text),
            1 => Encoding.Unicode.GetString(text.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xFE]) ? text[2..] : text),
            2 => Encoding.BigEndianUnicode.GetString(text),
            3 => Encoding.UTF8.GetString(text),
            _ => throw new InvalidDataException($"Unknown ID3 text encoding {encoding}."),
        };
    }

    private static SourceKey Mp4Key(byte[] item)
    {
        string type = Encoding.Latin1.GetString(item, 4, 4);
        if (type != "----")
        {
            return SourceKey.Mp4Atom(type);
        }

        string? mean = null;
        string? name = null;
        int offset = BoxHeaderLength;
        while (offset + BoxHeaderLength <= item.Length)
        {
            int size = (int)BinaryPrimitives.ReadUInt32BigEndian(item.AsSpan(offset));
            string childType = Encoding.Latin1.GetString(item, offset + 4, 4);
            string label = Encoding.UTF8.GetString(item, offset + BoxHeaderLength + FullBoxHeaderLength, Math.Max(0, size - BoxHeaderLength - FullBoxHeaderLength));
            if (childType == "mean")
            {
                mean = label;
            }
            else if (childType == "name")
            {
                name = label;
            }

            offset += size;
        }

        return SourceKey.Mp4Freeform(
            mean ?? throw new InvalidDataException("A freeform item without a mean."),
            name ?? throw new InvalidDataException("A freeform item without a name."));
    }
}

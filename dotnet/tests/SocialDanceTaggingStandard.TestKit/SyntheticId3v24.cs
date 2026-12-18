using System.Text;

namespace SocialDanceTaggingStandard.TestKit;

/// <summary>Builds an ID3v2.4 tag from frame bodies given byte by byte, and reads the frames of such a tag back, so a test
/// can pin bytes that TagLib would write differently.</summary>
public static class SyntheticId3v24
{
    public const byte Latin1 = 0;
    public const byte Utf16 = 1;
    public const byte Utf8 = 3;

    private const int HeaderLength = 10;
    private const int PaddingLength = 64;

    public static byte[] Build(params IEnumerable<(string Id, byte[] Body)> frames) =>
        Tag([.. frames.SelectMany(frame => Frame(frame.Id, frame.Body))]);

    /// <summary>A frame body of the encoding byte followed by the parts as they are given, in that encoding.</summary>
    public static byte[] Text(byte encoding, params IEnumerable<string> parts) =>
        [encoding, .. parts.SelectMany(part => EncodingOf(encoding).GetBytes(part))];

    /// <summary>Writes an MP3 of silent MPEG frames behind <paramref name="tag"/>.</summary>
    public static void WriteMp3(FileInfo file, byte[] tag)
    {
        SyntheticMp3.Write(file);
        File.WriteAllBytes(file.FullName, [.. tag, .. File.ReadAllBytes(file.FullName)]);
    }

    /// <summary>The frames of the ID3v2.4 tag at the start of <paramref name="file"/>, id and whole frame bytes, in tag
    /// order.</summary>
    public static IReadOnlyList<(string Id, byte[] Bytes)> ReadFrames(FileInfo file)
    {
        byte[] bytes = File.ReadAllBytes(file.FullName);
        int end = HeaderLength + SynchsafeAt(bytes, 6);
        var frames = new List<(string Id, byte[] Bytes)>();
        int offset = HeaderLength;
        while (offset + HeaderLength <= end && bytes[offset] != 0)
        {
            int length = HeaderLength + SynchsafeAt(bytes, offset + 4);
            frames.Add((Encoding.ASCII.GetString(bytes, offset, 4), bytes[offset..(offset + length)]));
            offset += length;
        }

        return frames;
    }

    private static Encoding EncodingOf(byte encoding) => encoding switch
    {
        Latin1 => Encoding.Latin1,
        Utf16 => Encoding.Unicode,
        Utf8 => Encoding.UTF8,
        _ => throw new ArgumentOutOfRangeException(nameof(encoding), encoding, "Only Latin-1, UTF-16 and UTF-8 are built."),
    };

    private static byte[] Tag(byte[] frames) => [.. "ID3"u8, 4, 0, 0, .. Synchsafe(frames.Length + PaddingLength), .. frames, .. new byte[PaddingLength]];

    private static byte[] Frame(string id, byte[] body) => [.. Encoding.ASCII.GetBytes(id), .. Synchsafe(body.Length), 0, 0, .. body];

    private static byte[] Synchsafe(int size) =>
        [(byte)((size >> 21) & 0x7F), (byte)((size >> 14) & 0x7F), (byte)((size >> 7) & 0x7F), (byte)(size & 0x7F)];

    private static int SynchsafeAt(byte[] bytes, int offset) =>
        (bytes[offset] << 21) | (bytes[offset + 1] << 14) | (bytes[offset + 2] << 7) | bytes[offset + 3];
}

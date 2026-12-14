using System.Buffers.Binary;
using System.Text;

namespace SocialDanceTaggingStandard.TestKit;

/// <summary>Builds an ID3v2.3 or ID3v2.2 tag byte by byte, because TagLib cannot write NUL-separated text there.</summary>
public static class SyntheticId3v23
{
    private const byte Latin1 = 0;
    private const byte Utf16 = 1;
    private const int PaddingLength = 20;

    public static byte[] Build(params IEnumerable<(string Id, string Text)> frames) =>
        Tag([.. frames.SelectMany(frame => Frame(frame.Id, [Latin1, .. Encoding.Latin1.GetBytes(frame.Text)]))]);

    public static byte[] BuildVersion22(params IEnumerable<(string Id, string Text)> frames) =>
        Tag([.. frames.SelectMany(frame => Frame22(frame.Id, [Latin1, .. Encoding.Latin1.GetBytes(frame.Text)]))], version: 2);

    public static byte[] BuildUtf16(string id, params IEnumerable<string> values) =>
        Tag(Frame(id, [Utf16, .. values.SelectMany(Utf16Text)]));

    private static byte[] Utf16Text(string value, int index) =>
        [.. new byte[index == 0 ? 0 : 2], .. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes(value)];

    private static byte[] Tag(byte[] frames, byte version = 3)
    {
        int size = frames.Length + PaddingLength;
        return
        [
            .. "ID3"u8, version, 0, 0,
            (byte)((size >> 21) & 0x7F), (byte)((size >> 14) & 0x7F), (byte)((size >> 7) & 0x7F), (byte)(size & 0x7F),
            .. frames, .. new byte[PaddingLength],
        ];
    }

    private static byte[] Frame22(string id, byte[] content) =>
        [.. Encoding.ASCII.GetBytes(id), (byte)(content.Length >> 16), (byte)(content.Length >> 8), (byte)content.Length, .. content];

    private static byte[] Frame(string id, byte[] content)
    {
        var size = new byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(size, content.Length);
        return [.. Encoding.ASCII.GetBytes(id), .. size, 0, 0, .. content];
    }
}

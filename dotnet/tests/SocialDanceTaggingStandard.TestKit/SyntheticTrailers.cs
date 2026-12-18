using System.Buffers.Binary;
using System.Text;

namespace SocialDanceTaggingStandard.TestKit;

/// <summary>Builds the tags that some writers append to the end of an audio file.</summary>
public static class SyntheticTrailers
{
    private const int Id3v1FieldLength = 30;
    private const int ApeHeaderLength = 32;
    private const uint ApeVersion = 2000;
    private const uint ApeHasHeader = 0x80000000;
    private const uint ApeIsHeader = 0x20000000;
    private const byte Id3v2FooterPresent = 0x10;

    /// <summary>A 128-byte ID3v1 tag with <paramref name="title"/>.</summary>
    public static byte[] Id3v1(string title) =>
        [.. "TAG"u8, .. Field(title), .. Field("artist"), .. Field("album"), .. "1938"u8, .. Field("comment"), 0];

    /// <summary>An APEv2 tag with a header, one text item and a footer.</summary>
    public static byte[] ApeV2(string key, string value)
    {
        byte[] text = Encoding.UTF8.GetBytes(value);
        byte[] item = [.. UInt((uint)text.Length), .. UInt(0), .. Encoding.ASCII.GetBytes(key), 0, .. text];
        uint size = (uint)(item.Length + ApeHeaderLength);
        return [.. ApeHeader(size, ApeHasHeader | ApeIsHeader), .. item, .. ApeHeader(size, ApeHasHeader)];
    }

    /// <summary>An ID3v2.4 tag with a footer, the form a writer can append after the audio, holding a TIT2 frame with
    /// <paramref name="title"/>.</summary>
    public static byte[] Id3v24WithFooter(string title)
    {
        byte[] text = [0, .. Encoding.Latin1.GetBytes(title)];
        byte[] frame = [.. "TIT2"u8, .. Syncsafe(text.Length), 0, 0, .. text];
        return [.. "ID3"u8, 4, 0, Id3v2FooterPresent, .. Syncsafe(frame.Length), .. frame, .. "3DI"u8, 4, 0, Id3v2FooterPresent, .. Syncsafe(frame.Length)];
    }

    private static byte[] Syncsafe(int value) =>
        [(byte)((value >> 21) & 0x7F), (byte)((value >> 14) & 0x7F), (byte)((value >> 7) & 0x7F), (byte)(value & 0x7F)];

    private static byte[] ApeHeader(uint size, uint flags) =>
        [.. "APETAGEX"u8, .. UInt(ApeVersion), .. UInt(size), .. UInt(1), .. UInt(flags), .. new byte[8]];

    private static byte[] Field(string text)
    {
        byte[] field = new byte[Id3v1FieldLength];
        Encoding.Latin1.GetBytes(text).AsSpan(0, Math.Min(text.Length, Id3v1FieldLength)).CopyTo(field);
        return field;
    }

    private static byte[] UInt(uint value)
    {
        byte[] bytes = new byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
        return bytes;
    }
}

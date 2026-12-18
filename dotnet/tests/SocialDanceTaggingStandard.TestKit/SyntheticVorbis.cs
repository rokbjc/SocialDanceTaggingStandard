using System.Text;

namespace SocialDanceTaggingStandard.TestKit;

/// <summary>Builds a minimal Ogg Vorbis file: the three Vorbis headers and audio packets that no decoder reads.</summary>
public static class SyntheticVorbis
{
    private const byte IdentificationPacket = 1;
    private const byte CommentPacket = 3;
    private const byte SetupPacket = 5;
    private const byte FramingBit = 1;
    private const byte BlockSizes = 0xB8;
    private const int AudioPageBody = 1000;

    /// <summary>The audio packets of <see cref="Write"/>: one spans several pages, one is exactly 255 bytes long and one
    /// is empty.</summary>
    public static readonly IReadOnlyList<byte[]> AudioPackets = OggAudioPackets.Create(seed: 5);

    /// <summary>Writes the identification header alone on the first page, the comment and setup headers on the second,
    /// and <see cref="AudioPackets"/> on the pages after them.</summary>
    public static void Write(FileInfo file, params string[] comments)
    {
        byte[] identification =
        [
            IdentificationPacket, .. "vorbis"u8, .. OggPages.UInt(0), 2, .. OggPages.UInt(44_100),
            .. OggPages.UInt(0), .. OggPages.UInt(128_000), .. OggPages.UInt(0), BlockSizes, FramingBit,
        ];
        byte[] comment = [CommentPacket, .. "vorbis"u8, .. VorbisCommentBlock.Build(comments), FramingBit];
        byte[] setup = [SetupPacket, .. "vorbis"u8, .. Encoding.ASCII.GetBytes("synthetic setup"), FramingBit];
        File.WriteAllBytes(file.FullName, OggPages.Build([[identification], [comment, setup]], AudioPackets, AudioPageBody));
    }
}

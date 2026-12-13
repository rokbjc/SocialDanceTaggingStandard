using System.Buffers.Binary;
using System.Text;

namespace SocialDanceTaggingStandard.TestKit;

/// <summary>The Vorbis comment structure that Ogg and FLAC files share.</summary>
internal static class VorbisCommentBlock
{
    internal static byte[] Build(params string[] comments)
    {
        byte[] vendor = "synthetic"u8.ToArray();
        return
        [
            .. UInt((uint)vendor.Length), .. vendor, .. UInt((uint)comments.Length),
            .. comments.Select(Encoding.UTF8.GetBytes).SelectMany(comment => (byte[])[.. UInt((uint)comment.Length), .. comment]),
        ];
    }

    internal static IReadOnlyList<string> Read(ReadOnlySpan<byte> block)
    {
        int position = sizeof(uint) + ReadLength(block, 0);
        int count = ReadLength(block, position);
        position += sizeof(uint);
        var comments = new List<string>();
        for (int i = 0; i < count; i++)
        {
            int length = ReadLength(block, position);
            comments.Add(Encoding.UTF8.GetString(block.Slice(position + sizeof(uint), length)));
            position += sizeof(uint) + length;
        }

        return comments;
    }

    private static int ReadLength(ReadOnlySpan<byte> block, int position) =>
        (int)BinaryPrimitives.ReadUInt32LittleEndian(block[position..]);

    private static byte[] UInt(uint value)
    {
        var bytes = new byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
        return bytes;
    }
}

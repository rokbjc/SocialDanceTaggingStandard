using System.Buffers.Binary;
using System.Text;

namespace SocialDanceTaggingStandard.TestKit;

/// <summary>Builds a minimal Ogg Opus file and reads its pages without TagLib.</summary>
public static class SyntheticOpus
{
    private const int PageHeaderLength = 27;
    private const int SegmentCountOffset = 26;
    private const int ChecksumOffset = 22;
    private const int SequenceOffset = 18;
    private const int MaxSegmentLength = 255;
    private const uint ChecksumPolynomial = 0x04C11DB7;
    private const byte FirstPage = 2;
    private const byte LastPage = 4;
    private const long SamplesPerSecond = 48_000;
    private const string TagSignature = "OpusTags";

    public static readonly TimeSpan Duration = TimeSpan.FromSeconds(2);

    public static readonly byte[] Audio = [.. Enumerable.Range(0, 4000).Select(i => (byte)(i * 11))];

    public static void Write(FileInfo file, params string[] comments)
    {
        byte[] head = [.. "OpusHead"u8, 1, 2, 0, 0, .. UInt(48_000), 0, 0, 0];
        byte[] vendor = "synthetic"u8.ToArray();
        byte[] tags =
        [
            .. Encoding.ASCII.GetBytes(TagSignature), .. UInt((uint)vendor.Length), .. vendor, .. UInt((uint)comments.Length),
            .. comments.Select(Encoding.UTF8.GetBytes).SelectMany(comment => (byte[])[.. UInt((uint)comment.Length), .. comment]),
        ];
        File.WriteAllBytes(file.FullName,
        [
            .. Page(FirstPage, 0, 0, head),
            .. Page(0, 0, 1, tags),
            .. Page(LastPage, (long)Duration.TotalSeconds * SamplesPerSecond, 2, Audio),
        ]);
    }

    /// <summary>The comments in file order, after checking the checksum and number of every page.</summary>
    public static IReadOnlyList<string> ReadComments(FileInfo file)
    {
        byte[] packet = ReadPackets(file)[1];
        int position = TagSignature.Length;
        position += sizeof(uint) + ReadLength(packet, position);
        int count = ReadLength(packet, position);
        position += sizeof(uint);
        var comments = new List<string>();
        for (int i = 0; i < count; i++)
        {
            int length = ReadLength(packet, position);
            comments.Add(Encoding.UTF8.GetString(packet, position + sizeof(uint), length));
            position += sizeof(uint) + length;
        }

        return comments;
    }

    public static byte[] ReadAudio(FileInfo file) => ReadPackets(file)[2];

    private static List<byte[]> ReadPackets(FileInfo file)
    {
        byte[] content = File.ReadAllBytes(file.FullName);
        var packets = new List<byte[]>();
        var packet = new List<byte>();
        int position = 0;
        uint sequence = 0;
        while (position < content.Length)
        {
            byte[] segments = content[(position + PageHeaderLength)..(position + PageHeaderLength + content[position + SegmentCountOffset])];
            int bodyStart = position + PageHeaderLength + segments.Length;
            int next = bodyStart + segments.Sum(segment => segment);
            CheckPage(content[position..next], sequence++);
            foreach (byte segment in segments)
            {
                packet.AddRange(content[bodyStart..(bodyStart + segment)]);
                bodyStart += segment;
                if (segment < MaxSegmentLength)
                {
                    packets.Add([.. packet]);
                    packet.Clear();
                }
            }

            position = next;
        }

        return packets;
    }

    private static void CheckPage(byte[] page, uint expectedSequence)
    {
        uint checksum = BinaryPrimitives.ReadUInt32LittleEndian(page.AsSpan(ChecksumOffset));
        uint sequence = BinaryPrimitives.ReadUInt32LittleEndian(page.AsSpan(SequenceOffset));
        page.AsSpan(ChecksumOffset, sizeof(uint)).Clear();
        if (checksum != Checksum(page) || sequence != expectedSequence)
        {
            throw new InvalidDataException($"Ogg page {expectedSequence} is damaged.");
        }
    }

    private static byte[] Page(byte flags, long position, uint sequence, byte[] packet)
    {
        byte[] granule = new byte[sizeof(long)];
        BinaryPrimitives.WriteInt64LittleEndian(granule, position);
        byte[] segments = [.. Enumerable.Repeat((byte)MaxSegmentLength, packet.Length / MaxSegmentLength), (byte)(packet.Length % MaxSegmentLength)];
        byte[] page = [.. "OggS"u8, 0, flags, .. granule, .. UInt(1), .. UInt(sequence), .. UInt(0), (byte)segments.Length, .. segments, .. packet];
        BinaryPrimitives.WriteUInt32LittleEndian(page.AsSpan(ChecksumOffset), Checksum(page));
        return page;
    }

    private static uint Checksum(byte[] page)
    {
        uint checksum = 0;
        foreach (byte value in page)
        {
            checksum ^= (uint)value << 24;
            for (int bit = 0; bit < 8; bit++)
            {
                checksum = (checksum & 0x80000000) == 0 ? checksum << 1 : (checksum << 1) ^ ChecksumPolynomial;
            }
        }

        return checksum;
    }

    private static int ReadLength(byte[] content, int position) =>
        (int)BinaryPrimitives.ReadUInt32LittleEndian(content.AsSpan(position));

    private static byte[] UInt(uint value)
    {
        byte[] bytes = new byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
        return bytes;
    }
}

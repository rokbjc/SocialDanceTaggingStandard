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
    private const long SamplesPerSecond = 48_000;
    private const int AudioPageBody = 1000;
    private const string TagSignature = "OpusTags";

    public static readonly TimeSpan Duration = TimeSpan.FromSeconds(2);

    public static readonly byte[] Audio = [.. Enumerable.Range(0, 4000).Select(i => (byte)(i * 11))];

    /// <summary>The audio packets of <see cref="WriteMultiPage"/>: one spans several pages, one is exactly 255 bytes long
    /// and one is empty.</summary>
    public static readonly IReadOnlyList<byte[]> AudioPackets = OggAudioPackets.Create(seed: 11);

    public static void Write(FileInfo file, params string[] comments)
    {
        File.WriteAllBytes(file.FullName,
        [
            .. OggPages.Page(OggPages.FirstPage, 0, 0, OggPages.Lacing(Head()), Head()),
            .. OggPages.Page(0, 0, 1, OggPages.Lacing(Tags(comments)), Tags(comments)),
            .. OggPages.Page(OggPages.LastPage, (long)Duration.TotalSeconds * SamplesPerSecond, 2, OggPages.Lacing(Audio), Audio),
        ]);
    }

    /// <summary>Writes the header pages and <see cref="AudioPackets"/> on several audio pages.</summary>
    public static void WriteMultiPage(FileInfo file, params string[] comments) =>
        File.WriteAllBytes(file.FullName, OggPages.Build([[Head()], [Tags(comments)]], AudioPackets, AudioPageBody));

    /// <summary>Writes the header pages and then <paramref name="pages"/> pages that each hold 255 empty audio packets
    /// and nothing else, the most packets per file byte an Ogg file can hold.</summary>
    public static void WriteWithEmptyPackets(FileInfo file, int pages)
    {
        using FileStream stream = file.Create();
        stream.Write(OggPages.Build([[Head()], [Tags([])]], [], AudioPageBody));
        byte[] emptyPackets = new byte[byte.MaxValue];
        for (int page = 0; page < pages; page++)
        {
            stream.Write(OggPages.Page(0, 0, (uint)(page + 2), emptyPackets, []));
        }
    }

    /// <summary>The comments in file order, after checking the checksum and number of every page.</summary>
    public static IReadOnlyList<string> ReadComments(FileInfo file) =>
        VorbisCommentBlock.Read(ReadPackets(file)[1].AsSpan(TagSignature.Length));

    public static byte[] ReadAudio(FileInfo file) => ReadPackets(file)[2];

    private static byte[] Head() => [.. "OpusHead"u8, 1, 2, 0, 0, .. OggPages.UInt(48_000), 0, 0, 0];

    private static byte[] Tags(string[] comments) => [.. Encoding.ASCII.GetBytes(TagSignature), .. VorbisCommentBlock.Build(comments)];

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
                if (segment < OggPages.MaxSegmentLength)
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
        if (checksum != OggPages.Checksum(page) || sequence != expectedSequence)
        {
            throw new InvalidDataException($"Ogg page {expectedSequence} is damaged.");
        }
    }
}

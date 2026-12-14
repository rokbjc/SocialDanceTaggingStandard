using System.Text;

namespace SocialDanceTaggingStandard.TestKit;

/// <summary>Builds a minimal FLAC file and reads its blocks without TagLib.</summary>
public static class SyntheticFlac
{
    public const byte ApplicationBlock = 2;
    public const byte PictureBlock = 6;

    private const byte StreamInfoBlock = 0;
    private const byte CommentBlock = 4;
    private const byte LastBlockFlag = 0x80;
    private const int HeaderLength = 4;
    private const int SampleRate = 44_100;
    private const string Signature = "fLaC";

    public static readonly TimeSpan Duration = TimeSpan.FromSeconds(2);

    public static readonly byte[] Audio = [.. Enumerable.Range(0, 4000).Select(i => (byte)(i * 13))];

    public static void Write(FileInfo file, params string[] comments) => Write(file, [], comments);

    public static void Write(FileInfo file, IReadOnlyList<(byte Type, byte[] Data)> otherBlocks, params string[] comments) =>
        File.WriteAllBytes(file.FullName,
        [
            .. Encoding.ASCII.GetBytes(Signature),
            .. Block(StreamInfoBlock, StreamInfo()),
            .. otherBlocks.SelectMany(block => Block(block.Type, block.Data)),
            .. Block(CommentBlock | LastBlockFlag, VorbisCommentBlock.Build(comments)),
            .. Audio,
        ]);

    public static void WriteWithoutComments(FileInfo file, byte[] picture) =>
        File.WriteAllBytes(file.FullName,
        [
            .. Encoding.ASCII.GetBytes(Signature),
            .. Block(StreamInfoBlock, StreamInfo()),
            .. Block(PictureBlock | LastBlockFlag, picture),
            .. Audio,
        ]);

    public static IReadOnlyList<string> ReadComments(FileInfo file) => VorbisCommentBlock.Read(Single(ReadBlocks(file, CommentBlock)));

    public static IReadOnlyList<byte[]> ReadBlocks(FileInfo file, byte type) =>
        [.. Parse(file).Blocks.Where(block => block.Type == type).Select(block => block.Data)];

    public static byte[] ReadAudio(FileInfo file) => Parse(file).Audio;

    private static byte[] Single(IReadOnlyList<byte[]> blocks) =>
        blocks is [var only] ? only : throw new InvalidDataException($"Expected one comment block, found {blocks.Count}.");

    private static (IReadOnlyList<(byte Type, byte[] Data)> Blocks, byte[] Audio) Parse(FileInfo file)
    {
        byte[] content = File.ReadAllBytes(file.FullName);
        int position = Signature.Length;
        var blocks = new List<(byte Type, byte[] Data)>();
        bool isLast = false;
        while (!isLast)
        {
            isLast = (content[position] & LastBlockFlag) != 0;
            int length = (content[position + 1] << 16) | (content[position + 2] << 8) | content[position + 3];
            int start = position + HeaderLength;
            blocks.Add(((byte)(content[position] & ~LastBlockFlag), content[start..(start + length)]));
            position = start + length;
        }

        return (blocks, content[position..]);
    }

    private static byte[] Block(byte header, byte[] data) =>
        [header, (byte)(data.Length >> 16), (byte)(data.Length >> 8), (byte)data.Length, .. data];

    private static byte[] StreamInfo()
    {
        const ulong channels = 2;
        const ulong bitsPerSample = 16;
        ulong samples = (ulong)(Duration.TotalSeconds * SampleRate);
        ulong format = ((ulong)SampleRate << 44) | ((channels - 1) << 41) | ((bitsPerSample - 1) << 36) | samples;
        byte[] formatBytes = [.. Enumerable.Range(0, sizeof(ulong)).Select(i => (byte)(format >> (56 - (8 * i))))];
        return [0x10, 0, 0x10, 0, 0, 0, 0, 0, 0, 0, .. formatBytes, .. new byte[16]];
    }
}

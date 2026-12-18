using System.Buffers.Binary;
using System.Text;

namespace SocialDanceTaggingStandard.TestKit;

/// <summary>Builds a minimal MP4 file and reads its boxes without TagLib.</summary>
public static class SyntheticMp4
{
    private const int HeaderLength = 8;
    private const int FullBoxHeaderLength = 4;
    private const int DataHeaderLength = 8;
    private const int ChunkTableHeaderLength = 8;
    private const uint TextFlag = 1;
    private const uint TicksPerSecond = 1000;

    public static readonly TimeSpan Duration = TimeSpan.FromSeconds(2);

    public static readonly byte[] Audio = [.. Enumerable.Range(0, 4096).Select(i => (byte)(i * 7))];

    /// <summary>Writes ftyp, moov, optional boxes and mdat, with <c>stco</c> pointing at <see cref="Audio"/>.</summary>
    public static void Write(FileInfo file, byte[][] movieBoxes, byte[][] trackBoxes, byte[][] boxesBeforeAudio)
    {
        byte[] type = FileType();
        int audioStart = type.Length + Movie(0, movieBoxes, trackBoxes).Length + boxesBeforeAudio.Sum(box => box.Length) + HeaderLength;
        byte[] content =
        [
            .. type, .. Movie((uint)audioStart, movieBoxes, trackBoxes), .. boxesBeforeAudio.SelectMany(box => box), .. Box("mdat", Audio),
        ];
        File.WriteAllBytes(file.FullName, content);
    }

    public static void Write(FileInfo file, params byte[][] items) =>
        Write(file, items.Length == 0 ? [] : [UserData(items)], [], []);

    /// <summary>Writes ftyp, mdat and then moov, the layout of a file that is not optimized for streaming.</summary>
    public static void WriteMovieLast(FileInfo file, params byte[][] items)
    {
        byte[] type = FileType();
        byte[] movie = Movie((uint)(type.Length + HeaderLength), items.Length == 0 ? [] : [UserData(items)], []);
        File.WriteAllBytes(file.FullName, [.. type, .. Box("mdat", Audio), .. movie]);
    }

    public static byte[] UserData(params byte[][] items) =>
        Box("udta", [Box("meta", [.. UInt(0), .. Box("hdlr", new byte[25]), .. Box("ilst", items)])]);

    public static byte[] Box(string type, params byte[][] children) => Box(type, [.. children.SelectMany(child => child)]);

    public static byte[] Box(string type, byte[] payload) =>
        [.. UInt((uint)(payload.Length + HeaderLength)), .. Encoding.Latin1.GetBytes(type), .. payload];

    public static byte[] Empty(string type) => Box(type, Array.Empty<byte>());

    public static byte[] Data(uint flag, byte[] payload) => Box("data", [.. UInt(flag), .. UInt(0), .. payload]);

    public static byte[] Text(string type, params string[] values) =>
        Box(type, [.. values.Select(value => Data(TextFlag, Encoding.UTF8.GetBytes(value)))]);

    public static byte[] Freeform(string mean, string name, params string[] values) => Box("----",
    [
        Box("mean", [.. UInt(0), .. Encoding.UTF8.GetBytes(mean)]),
        Box("name", [.. UInt(0), .. Encoding.UTF8.GetBytes(name)]),
        .. values.Select(value => Data(TextFlag, Encoding.UTF8.GetBytes(value))),
    ]);

    /// <summary>The tag items of the movie-level user data, each as its raw bytes.</summary>
    public static IReadOnlyList<byte[]> ReadItems(FileInfo file)
    {
        byte[] content = File.ReadAllBytes(file.FullName);
        byte[] movie = Children(content).Single(box => box.Type == "moov").Payload;
        byte[][] lists = [.. Children(movie)
            .Where(box => box.Type == "udta")
            .SelectMany(box => Children(box.Payload))
            .Where(box => box.Type == "meta")
            .SelectMany(box => Children(box.Payload[FullBoxHeaderLength..]))
            .Where(box => box.Type == "ilst")
            .Select(box => box.Payload)];
        return lists.Length == 0 ? [] : [.. Children(lists.Single()).Select(box => Box(box.Type, box.Payload))];
    }

    /// <summary>The text of every data atom of the freeform item <paramref name="name"/>, one list per item.</summary>
    public static IReadOnlyList<IReadOnlyList<string>> ReadFreeform(FileInfo file, string name) =>
        [.. ReadItems(file)
            .Select(item => Children(item).Single())
            .Where(item => item.Type == "----" && LabelOf(item.Payload) == name)
            .Select(item => TextsOf(item.Payload))];

    public static IReadOnlyList<IReadOnlyList<string>> ReadText(FileInfo file, string type) =>
        [.. ReadItems(file).Select(item => Children(item).Single()).Where(item => item.Type == type).Select(item => TextsOf(item.Payload))];

    /// <summary>The bytes that <c>stco</c> points at.</summary>
    public static byte[] ReadAudio(FileInfo file)
    {
        byte[] content = File.ReadAllBytes(file.FullName);
        byte[] payload = content;
        foreach (string type in (string[])["moov", "trak", "mdia", "minf", "stbl", "stco"])
        {
            payload = Children(payload).Single(box => box.Type == type).Payload;
        }

        int offset = (int)BinaryPrimitives.ReadUInt32BigEndian(payload.AsSpan(ChunkTableHeaderLength));
        return content[offset..(offset + Audio.Length)];
    }

    private static byte[] FileType() => Box("ftyp", Encoding.ASCII.GetBytes("M4A \0\0\0\0"));

    private static byte[] Movie(uint audioOffset, byte[][] movieBoxes, byte[][] trackBoxes) => Box("moov",
    [
        Box("mvhd", [.. new byte[12], .. UInt(TicksPerSecond), .. UInt((uint)Duration.TotalSeconds * TicksPerSecond), .. new byte[80]]),
        Box("trak",
        [
            Box("mdia", [Box("minf", [Box("stbl", [Box("stco", [.. UInt(0), .. UInt(1), .. UInt(audioOffset)])])])]),
            .. trackBoxes,
        ]),
        .. movieBoxes,
    ]);

    private static IReadOnlyList<(string Type, byte[] Payload)> Children(byte[] content)
    {
        var boxes = new List<(string, byte[])>();
        int position = 0;
        while (position < content.Length)
        {
            int length = (int)BinaryPrimitives.ReadUInt32BigEndian(content.AsSpan(position));
            boxes.Add((Encoding.Latin1.GetString(content, position + 4, 4), content[(position + HeaderLength)..(position + length)]));
            position += length;
        }

        return boxes;
    }

    private static string LabelOf(byte[] item) =>
        Encoding.UTF8.GetString(Children(item).Single(box => box.Type == "name").Payload[FullBoxHeaderLength..]);

    private static IReadOnlyList<string> TextsOf(byte[] item) =>
        [.. Children(item).Where(box => box.Type == "data").Select(box => Encoding.UTF8.GetString(box.Payload[DataHeaderLength..]))];

    private static byte[] UInt(uint value)
    {
        byte[] bytes = new byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        return bytes;
    }
}

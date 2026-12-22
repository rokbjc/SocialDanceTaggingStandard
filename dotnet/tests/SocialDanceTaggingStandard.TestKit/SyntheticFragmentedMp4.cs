using System.Buffers.Binary;
using System.Text;

namespace SocialDanceTaggingStandard.TestKit;

/// <summary>Where a track fragment's data offsets start: the absolute <c>base_data_offset</c> of <c>tfhd</c> (here the
/// payload of the fragment's <c>mdat</c>), the start of its <c>moof</c> (<c>default-base-is-moof</c>), or a
/// <c>base_data_offset</c> of 0 in <c>ftyp</c> with the absolute position of the data in the <c>trun</c>.</summary>
public enum FragmentBase
{
    Absolute,
    MovieFragment,
    FileStart,
}

/// <summary>The <c>mfra</c> box at the end of the file: none, or one <c>tfra</c> of version 0 (32-bit offsets) or 1.</summary>
public enum RandomAccessTable
{
    None,
    Narrow,
    Wide,
}

/// <summary>Where a <c>sidx</c> over every fragment stands, if any.</summary>
public enum SegmentIndexPlace
{
    None,
    AfterMovie,
    BeforeMovie,
}

public sealed record FragmentedLayout(FragmentBase Base, RandomAccessTable RandomAccess, SegmentIndexPlace SegmentIndex);

/// <summary>A top-level box of a file: its type and byte range.</summary>
public sealed record TopLevelBox(string Type, long Start, long End);

/// <summary>Builds a fragmented MP4 file of three audio fragments and follows its fragment offsets without TagLib.</summary>
public static class SyntheticFragmentedMp4
{
    private const int HeaderLength = 8;
    private const int FullBoxHeaderLength = 4;
    private const uint BaseDataOffsetPresent = 0x000001;
    private const uint DefaultBaseIsMovieFragment = 0x020000;
    private const uint DataOffsetPresent = 0x000001;
    private const uint SampleSizePresent = 0x000200;
    private const uint TrackId = 1;
    private const uint TicksPerSecond = 1000;

    public static readonly IReadOnlyList<byte[]> Fragments =
    [
        [.. Enumerable.Range(0, 300).Select(i => (byte)(i * 3))],
        [.. Enumerable.Range(0, 500).Select(i => (byte)(i * 5 + 1))],
        [.. Enumerable.Range(0, 700).Select(i => (byte)(i * 11 + 2))],
    ];

    /// <summary>Writes ftyp, moov (with mvex and the tag <paramref name="items"/>), the fragments and the boxes that
    /// <paramref name="layout"/> asks for, every offset pointing at <see cref="Fragments"/>.</summary>
    public static void Write(FileInfo file, FragmentedLayout layout, params byte[][] items)
    {
        byte[] type = SyntheticMp4.Box("ftyp", Encoding.ASCII.GetBytes("iso6\0\0\0\0"));
        byte[] movie = Movie(items);
        int indexLength = SegmentIndex(layout.SegmentIndex, 0).Length;
        long firstFragment = type.Length + movie.Length + indexLength;
        long[] fragmentStarts = new long[Fragments.Count];
        byte[][] fragments = new byte[Fragments.Count][];
        long position = firstFragment;
        for (int i = 0; i < Fragments.Count; i++)
        {
            fragmentStarts[i] = position;
            fragments[i] = Fragment(layout.Base, position, Fragments[i]);
            position += fragments[i].Length;
        }

        byte[] index = SegmentIndex(layout.SegmentIndex, layout.SegmentIndex == SegmentIndexPlace.BeforeMovie ? movie.Length : 0, [.. fragments.Select(fragment => fragment.Length)]);
        byte[] head = layout.SegmentIndex == SegmentIndexPlace.BeforeMovie ? [.. type, .. index, .. movie] : [.. type, .. movie, .. index];
        byte[] randomAccess = layout.RandomAccess switch
        {
            RandomAccessTable.None => [],
            RandomAccessTable.Narrow => RandomAccess(0, fragmentStarts),
            RandomAccessTable.Wide => RandomAccess(1, fragmentStarts),
            _ => throw new ArgumentOutOfRangeException(nameof(layout), layout.RandomAccess, "Not a random access table."),
        };
        File.WriteAllBytes(file.FullName, [.. head, .. fragments.SelectMany(fragment => fragment), .. randomAccess]);
    }

    /// <summary>An <c>mfra</c> box with one <c>tfra</c> of <paramref name="version"/> that lists
    /// <paramref name="fragmentStarts"/>, and its <c>mfro</c>.</summary>
    public static byte[] RandomAccess(byte version, params long[] fragmentStarts)
    {
        int offsetLength = version == 1 ? 8 : 4;
        byte[] entries = [.. fragmentStarts.SelectMany((start, i) => (byte[])[.. Number(offsetLength, (ulong)i * TicksPerSecond), .. Number(offsetLength, (ulong)start), 1, 1, 1])];
        byte[] table = SyntheticMp4.Box("tfra", [version, 0, 0, 0, .. UInt(TrackId), .. UInt(0), .. UInt((uint)fragmentStarts.Length), .. entries]);
        int length = HeaderLength + table.Length + HeaderLength + FullBoxHeaderLength + 4;
        return SyntheticMp4.Box("mfra", [table, SyntheticMp4.Box("mfro", [.. UInt(0), .. UInt((uint)length)])]);
    }

    public static IReadOnlyList<TopLevelBox> TopLevel(FileInfo file)
    {
        byte[] content = File.ReadAllBytes(file.FullName);
        return [.. Boxes(content, 0, content.Length).Select(box => new TopLevelBox(box.Type, box.Start, box.End))];
    }

    /// <summary>The bytes each track fragment's <c>tfhd</c> and <c>trun</c> point at, in file order.</summary>
    public static IReadOnlyList<byte[]> ReadFragmentAudio(FileInfo file)
    {
        byte[] content = File.ReadAllBytes(file.FullName);
        var audio = new List<byte[]>();
        foreach (Box fragment in Boxes(content, 0, content.Length).Where(box => box.Type == "moof"))
        {
            Box track = Boxes(content, fragment.PayloadStart, fragment.End).Single(box => box.Type == "traf");
            Box header = Boxes(content, track.PayloadStart, track.End).Single(box => box.Type == "tfhd");
            Box run = Boxes(content, track.PayloadStart, track.End).Single(box => box.Type == "trun");
            uint flags = ReadUInt(content, header.PayloadStart) & 0xFFFFFF;
            long dataBase = (flags & BaseDataOffsetPresent) != 0
                ? (long)BinaryPrimitives.ReadUInt64BigEndian(content.AsSpan(header.PayloadStart + FullBoxHeaderLength + 4))
                : fragment.Start;
            int dataOffset = BinaryPrimitives.ReadInt32BigEndian(content.AsSpan(run.PayloadStart + FullBoxHeaderLength + 4));
            int sampleSize = (int)ReadUInt(content, run.PayloadStart + FullBoxHeaderLength + 8);
            long start = dataBase + dataOffset;
            audio.Add(content[(int)start..(int)(start + sampleSize)]);
        }

        return audio;
    }

    /// <summary>Where the <c>data_offset</c> of the <c>trun</c> in the first <c>moof</c> is stored.</summary>
    public static int FirstRunDataOffsetPosition(FileInfo file)
    {
        byte[] content = File.ReadAllBytes(file.FullName);
        Box fragment = Boxes(content, 0, content.Length).First(box => box.Type == "moof");
        Box track = Boxes(content, fragment.PayloadStart, fragment.End).Single(box => box.Type == "traf");
        Box run = Boxes(content, track.PayloadStart, track.End).Single(box => box.Type == "trun");
        return run.PayloadStart + FullBoxHeaderLength + 4;
    }

    /// <summary>The starts of the top-level <c>moof</c> boxes.</summary>
    public static IReadOnlyList<long> MovieFragmentStarts(FileInfo file) =>
        [.. TopLevel(file).Where(box => box.Type == "moof").Select(box => box.Start)];

    /// <summary>The <c>moof_offset</c> of every <c>tfra</c> entry.</summary>
    public static IReadOnlyList<long> ReadRandomAccessOffsets(FileInfo file)
    {
        byte[] content = File.ReadAllBytes(file.FullName);
        Box randomAccess = Boxes(content, 0, content.Length).Single(box => box.Type == "mfra");
        Box table = Boxes(content, randomAccess.PayloadStart, randomAccess.End).Single(box => box.Type == "tfra");
        int offsetLength = content[table.PayloadStart] == 1 ? 8 : 4;
        int count = (int)ReadUInt(content, table.PayloadStart + 12);
        int entryLength = (2 * offsetLength) + 3;
        return [.. Enumerable.Range(0, count).Select(i => (long)ReadNumber(content, table.PayloadStart + 16 + (i * entryLength) + offsetLength, offsetLength))];
    }

    /// <summary>Where the <c>sidx</c> references start: its end plus <c>first_offset</c>, then each referenced size on.</summary>
    public static IReadOnlyList<long> ReadSegmentIndexTargets(FileInfo file)
    {
        byte[] content = File.ReadAllBytes(file.FullName);
        Box index = Boxes(content, 0, content.Length).Single(box => box.Type == "sidx");
        long target = index.End + ReadUInt(content, index.PayloadStart + 16);
        int count = BinaryPrimitives.ReadUInt16BigEndian(content.AsSpan(index.PayloadStart + 22));
        var targets = new List<long>();
        for (int i = 0; i < count; i++)
        {
            targets.Add(target);
            target += ReadUInt(content, index.PayloadStart + 24 + (i * 12)) & 0x7FFFFFFF;
        }

        return targets;
    }

    private static byte[] Movie(byte[][] items) => SyntheticMp4.Box("moov",
    [
        SyntheticMp4.Box("mvhd", [.. new byte[12], .. UInt(TicksPerSecond), .. UInt(0), .. new byte[80]]),
        SyntheticMp4.Box("trak", SyntheticMp4.Box("mdia", SyntheticMp4.Box("minf", SyntheticMp4.Box("stbl", SyntheticMp4.Box("stco", [.. UInt(0), .. UInt(0)]))))),
        SyntheticMp4.Box("mvex", SyntheticMp4.Box("trex", [.. UInt(0), .. UInt(TrackId), .. UInt(1), .. UInt(0), .. UInt(0), .. UInt(0)])),
        SyntheticMp4.UserData(items),
    ]);

    private static byte[] Fragment(FragmentBase fragmentBase, long start, byte[] audio)
    {
        byte[] Build(long dataBase, int dataOffset)
        {
            byte[] header = fragmentBase == FragmentBase.MovieFragment
                ? SyntheticMp4.Box("tfhd", [.. UInt(DefaultBaseIsMovieFragment), .. UInt(TrackId)])
                : SyntheticMp4.Box("tfhd", [.. UInt(BaseDataOffsetPresent), .. UInt(TrackId), .. Number(8, (ulong)dataBase)]);
            byte[] run = SyntheticMp4.Box("trun", [.. UInt(DataOffsetPresent | SampleSizePresent), .. UInt(1), .. UInt((uint)dataOffset), .. UInt((uint)audio.Length)]);
            return SyntheticMp4.Box("moof", [SyntheticMp4.Box("mfhd", [.. UInt(0), .. UInt(1)]), SyntheticMp4.Box("traf", [header, run])]);
        }

        int fragmentLength = Build(0, 0).Length;
        long audioStart = start + fragmentLength + HeaderLength;
        byte[] fragment = fragmentBase switch
        {
            FragmentBase.Absolute => Build(audioStart, 0),
            FragmentBase.MovieFragment => Build(0, fragmentLength + HeaderLength),
            FragmentBase.FileStart => Build(0, checked((int)audioStart)),
            _ => throw new ArgumentOutOfRangeException(nameof(fragmentBase), fragmentBase, "Not a fragment base."),
        };
        return [.. fragment, .. SyntheticMp4.Box("mdat", audio)];
    }

    private static byte[] SegmentIndex(SegmentIndexPlace place, int firstOffset, params int[] referencedSizes) => place == SegmentIndexPlace.None
        ? []
        : SyntheticMp4.Box("sidx",
        [
            .. UInt(0), .. UInt(TrackId), .. UInt(TicksPerSecond), .. UInt(0), .. UInt((uint)firstOffset), 0, 0,
            .. UShort((ushort)Fragments.Count),
            .. Enumerable.Range(0, Fragments.Count).SelectMany(i => (byte[])[
                .. UInt(i < referencedSizes.Length ? (uint)referencedSizes[i] : 0), .. UInt(TicksPerSecond), .. UInt(0x90000000)]),
        ]);

    private static IReadOnlyList<Box> Boxes(byte[] content, int start, int end)
    {
        var boxes = new List<Box>();
        for (int position = start; position < end;)
        {
            int length = (int)ReadUInt(content, position);
            boxes.Add(new Box(Encoding.Latin1.GetString(content, position + 4, 4), position, position + HeaderLength, position + length));
            position += length;
        }

        return boxes;
    }

    private static uint ReadUInt(byte[] content, int position) => BinaryPrimitives.ReadUInt32BigEndian(content.AsSpan(position));

    private static ulong ReadNumber(byte[] content, int position, int length) =>
        length == 8 ? BinaryPrimitives.ReadUInt64BigEndian(content.AsSpan(position)) : ReadUInt(content, position);

    private static byte[] Number(int length, ulong value)
    {
        byte[] bytes = new byte[length];
        if (length == 8)
        {
            BinaryPrimitives.WriteUInt64BigEndian(bytes, value);
        }
        else
        {
            BinaryPrimitives.WriteUInt32BigEndian(bytes, checked((uint)value));
        }

        return bytes;
    }

    private static byte[] UInt(uint value) => Number(4, value);

    private static byte[] UShort(ushort value)
    {
        byte[] bytes = new byte[sizeof(ushort)];
        BinaryPrimitives.WriteUInt16BigEndian(bytes, value);
        return bytes;
    }

    private sealed record Box(string Type, int Start, int PayloadStart, int End);
}

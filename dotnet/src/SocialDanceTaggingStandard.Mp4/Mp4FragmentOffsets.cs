using System.Buffers.Binary;
using System.Collections.Immutable;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Shared;

namespace SocialDanceTaggingStandard.Mp4;

/// <summary>
/// The absolute file offsets of a fragmented MP4 file that TagLib does not move when a save changes the size of the
/// movie box: <c>base_data_offset</c> in the <c>tfhd</c> of every track fragment and <c>moof_offset</c> in every
/// <c>tfra</c> entry. A <c>moof_offset</c> moves by the shift of the box it points into, a <c>base_data_offset</c> by
/// the shift of the box its data lies in (the base plus each <c>trun</c> data offset), which need not be the box the
/// base points into. The <c>trun</c> data offsets themselves, <c>saio</c> in a <c>traf</c> and the <c>sidx</c>
/// references are relative and keep their value, and <c>mfro</c> holds a size.
/// </summary>
internal sealed class Mp4FragmentOffsets
{
    /// <summary>The largest value of a version 0 <c>tfra</c> offset field.</summary>
    internal const long NarrowOffsetLimit = uint.MaxValue;

    private const uint BaseDataOffsetPresent = 0x000001;
    private const uint DataOffsetPresent = 0x000001;
    private const int SampleCountBytes = 4;
    private const int DataOffsetBytes = 4;
    private const uint FlagsMask = 0xFFFFFF;
    private const int FullBoxHeaderBytes = 4;
    private const int TrackIdBytes = 4;
    private const int RandomAccessHeaderBytes = FullBoxHeaderBytes + 12;
    private const int NarrowBytes = 4;
    private const int WideBytes = 8;

    private readonly FileInfo _file;
    private readonly ImmutableArray<Mp4Box> _layout;
    private readonly int _movieIndex;
    private readonly ImmutableArray<OffsetField> _fields;
    private readonly byte[] _movie;

    private Mp4FragmentOffsets(FileInfo file, ImmutableArray<Mp4Box> layout, int movieIndex, ImmutableArray<OffsetField> fields, byte[] movie)
    {
        _file = file;
        _layout = layout;
        _movieIndex = movieIndex;
        _fields = fields;
        _movie = movie;
    }

    /// <summary>Reads the top-level boxes, the offset fields and a copy of the movie box before a save. Throws
    /// <see cref="SdtsUnreadableFileException"/> for boxes or offsets that do not fit the file and
    /// <see cref="NotSupportedException"/> for a layout whose offsets a save could not keep: not exactly one movie box,
    /// a <c>sidx</c> before it, an offset or fragment data in it, the data of one track fragment on both sides of it,
    /// or a <c>tfra</c> version other than 0 and 1.</summary>
    internal static Mp4FragmentOffsets Read(FileInfo file, Stream stream)
    {
        ImmutableArray<Mp4Box> layout = Mp4Box.ReadAll(stream, 0, stream.Length)
            ?? throw Unreadable(file, "its top-level boxes do not fit the file");
        int movieIndex = SingleMovieIndex(file, layout);
        if (layout.Take(movieIndex).Any(box => box.Type == Mp4Box.SegmentIndex))
        {
            throw Unsupported(file, "a segment index (sidx) comes before the movie box, so a save would move what it indexes");
        }

        var sides = new MovieSides(file, layout, movieIndex);
        ImmutableArray<OffsetField>.Builder fields = ImmutableArray.CreateBuilder<OffsetField>();
        foreach (Mp4Box box in layout)
        {
            if (box.Type == Mp4Box.MovieFragment)
            {
                ReadBaseDataOffsets(file, stream, box, sides, fields);
            }
            else if (box.Type == Mp4Box.MovieFragmentRandomAccess)
            {
                ReadRandomAccessOffsets(file, stream, box, sides, fields);
            }
        }

        return new Mp4FragmentOffsets(file, layout, movieIndex, fields.ToImmutable(), ReadMovie(file, stream, layout[movieIndex]));
    }

    /// <summary>
    /// After TagLib has saved the movie box, moves every offset field by the shift of the top-level box it lies in and
    /// every offset value by the shift of the box its anchor lies in. A top-level layout that differs from the one
    /// before in anything but the size of the movie box throws <see cref="InvalidOperationException"/>: the tags are
    /// then written and the fragment offsets are not. When a moved value does not fit its field (a version 0
    /// <c>tfra</c> offset above <paramref name="narrowOffsetLimit"/>, or a base data offset before the start of the
    /// file), nothing is written, <paramref name="restoreMovie"/> puts the copied movie box back over the saved one and
    /// <see cref="NotSupportedException"/> follows, the file as it was before the save.
    /// </summary>
    internal void Move(Stream stream, long narrowOffsetLimit, Action<byte[], Mp4Box> restoreMovie)
    {
        ImmutableArray<Mp4Box> layout = Mp4Box.ReadAll(stream, 0, stream.Length) ?? throw LayoutChanged();
        if (layout.Length != _layout.Length || !_layout.Zip(layout).Select((pair, index) => Matches(pair.First, pair.Second, index)).All(match => match))
        {
            throw LayoutChanged();
        }

        ImmutableArray<OffsetField> moved = [.. _fields.Select(field => field with
        {
            Position = field.Position + Shift(field.Position, layout),
            Value = field.Value + Shift(field.Anchor, layout),
        })];
        if (moved.Any(field => field.Value < 0 || (field.Bytes == NarrowBytes && field.Value > narrowOffsetLimit)))
        {
            restoreMovie(_movie, layout[_movieIndex]);
            throw Unsupported(_file, "a moved fragment offset does not fit its field (a 32-bit offset of its random access box, tfra, "
                + "or a base data offset before the start of the file); the file is unchanged");
        }

        Span<byte> bytes = stackalloc byte[WideBytes];
        foreach ((OffsetField before, OffsetField after) in _fields.Zip(moved))
        {
            if (before.Value == after.Value)
            {
                continue;
            }

            Span<byte> value = bytes[..after.Bytes];
            if (after.Bytes == WideBytes)
            {
                BinaryPrimitives.WriteUInt64BigEndian(value, (ulong)after.Value);
            }
            else
            {
                BinaryPrimitives.WriteUInt32BigEndian(value, (uint)after.Value);
            }

            stream.Position = after.Position;
            stream.Write(value);
        }

        stream.Flush();
    }

    private bool Matches(Mp4Box before, Mp4Box after, int index) =>
        before.Type == after.Type && (index == _movieIndex || before.Size == after.Size);

    private long Shift(long offset, ImmutableArray<Mp4Box> layout)
    {
        int index = IndexAt(_layout, offset);
        return layout[index].Start - _layout[index].Start;
    }

    private InvalidOperationException LayoutChanged() => new(
        $"'{_file.FullName}': the tags were written, but its top-level boxes changed in more than the movie box, so the "
        + "fragment offsets were not moved and the file may not play. Remux it to repair it (for example ffmpeg -c copy).");

    private static int SingleMovieIndex(FileInfo file, ImmutableArray<Mp4Box> layout)
    {
        int[] movies = [.. layout.Select((box, index) => (box, index)).Where(pair => pair.box.Type == Mp4Box.Movie).Select(pair => pair.index)];
        return movies is [var only]
            ? only
            : throw Unsupported(file, $"it has {movies.Length} movie boxes instead of one");
    }

    private static void ReadBaseDataOffsets(FileInfo file, Stream stream, Mp4Box fragment, MovieSides sides, ImmutableArray<OffsetField>.Builder fields)
    {
        foreach (Mp4Box track in Children(file, stream, fragment).Where(box => box.Type == Mp4Box.TrackFragment))
        {
            ImmutableArray<Mp4Box> parts = Children(file, stream, track);
            foreach (Mp4Box header in parts.Where(box => box.Type == Mp4Box.TrackFragmentHeader))
            {
                const int at = FullBoxHeaderBytes + TrackIdBytes;
                if (!HasFlag(file, stream, header, BaseDataOffsetPresent))
                {
                    continue;
                }

                OffsetField field = Field(file, Read(file, stream, header, at, WideBytes), header.PayloadStart + at);
                long[] data = [.. parts.Where(box => box.Type == Mp4Box.TrackFragmentRun).Select(run => DataStart(file, stream, run, field.Value))];
                long anchor = data is [var first, ..] ? first : field.Value;
                bool afterMovie = sides.IsAfterMovie(anchor);
                if (data.Any(start => sides.IsAfterMovie(start) != afterMovie))
                {
                    throw Unsupported(file, $"the track fragment at {track.Start} has data on both sides of the movie box");
                }

                fields.Add(field with { Anchor = anchor });
            }
        }
    }

    /// <summary>Where the data of a <c>trun</c> starts: the base plus its signed data offset, or the base without one.</summary>
    private static long DataStart(FileInfo file, Stream stream, Mp4Box run, long dataBase) =>
        HasFlag(file, stream, run, DataOffsetPresent)
            ? dataBase + BinaryPrimitives.ReadInt32BigEndian(Read(file, stream, run, FullBoxHeaderBytes + SampleCountBytes, DataOffsetBytes))
            : dataBase;

    private static bool HasFlag(FileInfo file, Stream stream, Mp4Box fullBox, uint flag) =>
        (BinaryPrimitives.ReadUInt32BigEndian(Read(file, stream, fullBox, 0, FullBoxHeaderBytes)) & FlagsMask & flag) != 0;

    private static void ReadRandomAccessOffsets(FileInfo file, Stream stream, Mp4Box randomAccess, MovieSides sides, ImmutableArray<OffsetField>.Builder fields)
    {
        foreach (Mp4Box table in Children(file, stream, randomAccess).Where(box => box.Type == Mp4Box.TrackFragmentRandomAccess))
        {
            byte[] header = Read(file, stream, table, 0, RandomAccessHeaderBytes);
            int offsetBytes = header[0] switch
            {
                0 => NarrowBytes,
                1 => WideBytes,
                _ => throw Unsupported(file, $"its track fragment random access box at {table.Start} has the unknown version {header[0]}"),
            };
            uint lengths = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(FullBoxHeaderBytes + TrackIdBytes));
            long entryBytes = (2 * offsetBytes) + ((lengths >> 4) & 3) + ((lengths >> 2) & 3) + (lengths & 3) + 3;
            uint entries = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(RandomAccessHeaderBytes - 4));
            long entriesStart = table.PayloadStart + RandomAccessHeaderBytes;
            if (entries * entryBytes > table.End - entriesStart)
            {
                throw Unreadable(file, $"the track fragment random access box at {table.Start} holds fewer entries than it counts");
            }

            for (long entry = 0; entry < entries; entry++)
            {
                long at = RandomAccessHeaderBytes + (entry * entryBytes) + offsetBytes;
                OffsetField field = Field(file, Read(file, stream, table, at, offsetBytes), table.PayloadStart + at);
                sides.RequireOutsideMovie(field.Value);
                fields.Add(field);
            }
        }
    }

    /// <summary>The field at <paramref name="position"/>, anchored at its own value.</summary>
    private static OffsetField Field(FileInfo file, byte[] bytes, long position)
    {
        ulong value = bytes.Length == WideBytes ? BinaryPrimitives.ReadUInt64BigEndian(bytes) : BinaryPrimitives.ReadUInt32BigEndian(bytes);
        return value <= long.MaxValue
            ? new OffsetField(position, (long)value, bytes.Length, (long)value)
            : throw Unreadable(file, $"the fragment offset at {position} is larger than any file");
    }

    private static ImmutableArray<Mp4Box> Children(FileInfo file, Stream stream, Mp4Box parent) =>
        Mp4Box.ReadAll(stream, parent.PayloadStart, parent.End)
            ?? throw Unreadable(file, $"the boxes inside '{parent.TypeName}' at {parent.Start} do not fit it");

    /// <summary><paramref name="count"/> bytes from <paramref name="at"/> in the payload of <paramref name="box"/>.</summary>
    private static byte[] Read(FileInfo file, Stream stream, Mp4Box box, long at, int count)
    {
        byte[] bytes = new byte[count];
        return at + count <= box.End - box.PayloadStart && AudioFileBytes.TryReadAt(stream, box.PayloadStart + at, bytes)
            ? bytes
            : throw Unreadable(file, $"the box '{box.TypeName}' at {box.Start} ends early");
    }

    private static byte[] ReadMovie(FileInfo file, Stream stream, Mp4Box movie)
    {
        if (movie.Size > Array.MaxLength)
        {
            throw Unsupported(file, $"its movie box of {movie.Size} bytes is too large to keep a copy of");
        }

        byte[] copy = new byte[movie.Size];
        return AudioFileBytes.TryReadAt(stream, movie.Start, copy) ? copy : throw Unreadable(file, "its movie box ends early");
    }

    /// <summary>The index of the box that holds <paramref name="offset"/>; -1 outside every box.</summary>
    private static int IndexAt(ImmutableArray<Mp4Box> layout, long offset)
    {
        int low = 0;
        int high = layout.Length - 1;
        while (low <= high)
        {
            int middle = low + ((high - low) / 2);
            Mp4Box box = layout[middle];
            if (offset < box.Start)
            {
                high = middle - 1;
            }
            else if (offset >= box.End)
            {
                low = middle + 1;
            }
            else
            {
                return middle;
            }
        }

        return -1;
    }

    private static SdtsUnreadableFileException Unreadable(FileInfo file, string reason) =>
        new(file, $"'{file.FullName}' cannot be saved: {reason}.");

    private static NotSupportedException Unsupported(FileInfo file, string reason) =>
        new($"'{file.FullName}' is a fragmented MP4 whose tags cannot be saved: {reason}. Remux it first (for example ffmpeg -c copy).");

    /// <summary>An absolute offset stored big-endian in <see cref="Bytes"/> bytes at <see cref="Position"/>. A save moves
    /// <see cref="Value"/> by the shift of the top-level box that holds <see cref="Anchor"/>.</summary>
    private readonly record struct OffsetField(long Position, long Value, int Bytes, long Anchor);

    /// <summary>Tells on which side of the movie box an address lies, the box a save resizes.</summary>
    private readonly struct MovieSides(FileInfo file, ImmutableArray<Mp4Box> layout, int movieIndex)
    {
        /// <summary>True after the movie box, false before it or at its start, which a save does not move. Throws
        /// <see cref="SdtsUnreadableFileException"/> outside the file and <see cref="NotSupportedException"/> inside the
        /// movie box.</summary>
        internal bool IsAfterMovie(long address)
        {
            int target = IndexAt(layout, address);
            if (target < 0)
            {
                throw Unreadable(file, $"the fragment offset {address} points outside the file");
            }

            return target == movieIndex && address != layout[movieIndex].Start
                ? throw Unsupported(file, $"the fragment offset {address} points into the movie box, which a save changes")
                : target > movieIndex;
        }

        internal void RequireOutsideMovie(long address) => _ = IsAfterMovie(address);
    }
}

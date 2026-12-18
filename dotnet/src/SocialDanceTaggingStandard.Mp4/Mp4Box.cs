using System.Buffers.Binary;
using System.Collections.Immutable;
using System.Text;
using SocialDanceTaggingStandard.Shared;

namespace SocialDanceTaggingStandard.Mp4;

/// <summary>One box of an MP4 file, read from its header without TagLib.</summary>
internal readonly record struct Mp4Box(uint Type, long Start, long PayloadStart, long End)
{
    private const int HeaderBytes = 8;
    private const int LargeHeaderBytes = 16;
    private const uint LargeSizeMarker = 1;
    private const uint ToEndOfLimitMarker = 0;

    internal static readonly uint MediaData = TypeOf("mdat"u8);
    internal static readonly uint Movie = TypeOf("moov"u8);
    internal static readonly uint MovieExtends = TypeOf("mvex"u8);
    internal static readonly uint MovieFragment = TypeOf("moof"u8);
    internal static readonly uint TrackFragment = TypeOf("traf"u8);
    internal static readonly uint TrackFragmentHeader = TypeOf("tfhd"u8);
    internal static readonly uint TrackFragmentRun = TypeOf("trun"u8);
    internal static readonly uint MovieFragmentRandomAccess = TypeOf("mfra"u8);
    internal static readonly uint TrackFragmentRandomAccess = TypeOf("tfra"u8);
    internal static readonly uint SegmentIndex = TypeOf("sidx"u8);

    internal long Size => End - Start;

    internal string TypeName
    {
        get
        {
            Span<byte> name = stackalloc byte[sizeof(uint)];
            BinaryPrimitives.WriteUInt32BigEndian(name, Type);
            return Encoding.Latin1.GetString(name);
        }
    }

    /// <summary>The box whose header starts at <paramref name="position"/>; null when its header or its size passes
    /// <paramref name="limit"/>, the end of the file or of the parent box. A size of 0 reaches to <paramref name="limit"/>.</summary>
    internal static Mp4Box? Read(Stream stream, long position, long limit)
    {
        Span<byte> header = stackalloc byte[LargeHeaderBytes];
        if (position > limit - HeaderBytes || !AudioFileBytes.TryReadAt(stream, position, header[..HeaderBytes]))
        {
            return null;
        }

        uint size = BinaryPrimitives.ReadUInt32BigEndian(header);
        uint type = BinaryPrimitives.ReadUInt32BigEndian(header[4..]);
        long headerBytes = HeaderBytes;
        long boxBytes;
        if (size == LargeSizeMarker)
        {
            if (!AudioFileBytes.TryReadAt(stream, position + HeaderBytes, header[HeaderBytes..]))
            {
                return null;
            }

            ulong largeSize = BinaryPrimitives.ReadUInt64BigEndian(header[HeaderBytes..]);
            if (largeSize > long.MaxValue)
            {
                return null;
            }

            headerBytes = LargeHeaderBytes;
            boxBytes = (long)largeSize;
        }
        else
        {
            boxBytes = size == ToEndOfLimitMarker ? limit - position : size;
        }

        return boxBytes >= headerBytes && boxBytes <= limit - position
            ? new Mp4Box(type, position, position + headerBytes, position + boxBytes)
            : null;
    }

    /// <summary>The boxes from <paramref name="start"/> to <paramref name="end"/>, in file order; null when one of them
    /// does not fit.</summary>
    internal static ImmutableArray<Mp4Box>? ReadAll(Stream stream, long start, long end)
    {
        ImmutableArray<Mp4Box>.Builder boxes = ImmutableArray.CreateBuilder<Mp4Box>();
        for (long position = start; position < end;)
        {
            if (Read(stream, position, end) is not { } box)
            {
                return null;
            }

            boxes.Add(box);
            position = box.End;
        }

        return boxes.ToImmutable();
    }

    private static uint TypeOf(ReadOnlySpan<byte> name) => BinaryPrimitives.ReadUInt32BigEndian(name);
}

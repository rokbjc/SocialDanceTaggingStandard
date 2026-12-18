using System.Buffers.Binary;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Shared;

namespace SocialDanceTaggingStandard.Mp4;

/// <summary>Finds the one media data box of a plain MP4 file by walking its top-level boxes.</summary>
internal static class Mp4AudioLayout
{
    private const int HeaderBytes = 8;
    private const int LargeHeaderBytes = 16;
    private const uint LargeSizeMarker = 1;
    private const uint ToEndOfFileMarker = 0;
    private const int MaxBoxesWalked = 4096;

    private static readonly uint MediaData = TypeOf("mdat"u8);
    private static readonly uint Movie = TypeOf("moov"u8);
    private static readonly uint MovieExtends = TypeOf("mvex"u8);
    private static readonly uint[] FragmentBoxes = [TypeOf("moof"u8), TypeOf("mfra"u8), TypeOf("sidx"u8)];

    /// <summary>The whole <c>mdat</c> box, header included; null unless the file has exactly one, is not fragmented,
    /// every box fits the file and TagLib places its invariant range on the same box.</summary>
    internal static SdtsAudioRange? Find(FileInfo file, FileStream stream)
    {
        SdtsAudioRange? mediaData = null;
        int mediaDataCount = 0;
        long position = 0;
        for (int walked = 0; position < stream.Length; walked++)
        {
            if (walked == MaxBoxesWalked || ReadBox(stream, position, stream.Length) is not { } box)
            {
                return null;
            }

            if (box.Type == MediaData)
            {
                mediaDataCount++;
                mediaData = new SdtsAudioRange(position, box.End);
            }
            else if (FragmentBoxes.Contains(box.Type) || (box.Type == Movie && !IsUnfragmentedMovie(stream, box)))
            {
                return null;
            }

            position = box.End;
        }

        return mediaDataCount == 1 && mediaData is { } only && TagLibAgrees(file, stream, only) ? only : null;
    }

    private static bool IsUnfragmentedMovie(FileStream stream, Box movie)
    {
        long position = movie.PayloadStart;
        for (int walked = 0; position < movie.End; walked++)
        {
            if (walked == MaxBoxesWalked || ReadBox(stream, position, movie.End) is not { } child || child.Type == MovieExtends)
            {
                return false;
            }

            position = child.End;
        }

        return true;
    }

    private static Box? ReadBox(FileStream stream, long position, long limit)
    {
        Span<byte> header = stackalloc byte[LargeHeaderBytes];
        if (!AudioFileBytes.TryReadAt(stream, position, header[..HeaderBytes]))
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
            boxBytes = size == ToEndOfFileMarker ? limit - position : size;
        }

        return boxBytes >= headerBytes && boxBytes <= limit - position
            ? new Box(type, position + headerBytes, position + boxBytes)
            : null;
    }

    private static bool TagLibAgrees(FileInfo file, FileStream stream, SdtsAudioRange mediaData)
    {
        try
        {
            using var onDisk = new TagLib.Mpeg4.File(new HeldFileAbstraction(file, stream), TagLib.ReadStyle.None);
            return onDisk.InvariantStartPosition == mediaData.Start && onDisk.InvariantEndPosition == mediaData.End;
        }
        catch (TagLib.CorruptFileException)
        {
            // A movie box that TagLib cannot parse leaves the audio unknown, which the null result reports.
            return false;
        }
    }

    private static uint TypeOf(ReadOnlySpan<byte> name) => BinaryPrimitives.ReadUInt32BigEndian(name);

    private readonly record struct Box(uint Type, long PayloadStart, long End);
}

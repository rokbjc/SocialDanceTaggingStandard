using System.Buffers.Binary;
using System.Security.Cryptography;

namespace SocialDanceTaggingStandard.Tests;

/// <summary>The audio digest as the reference implementation computes it over TagLib, for MP3 and FLAC: the values it
/// has already stored must keep matching the library's.</summary>
internal static class ConsumerAudioDigest
{
    private const int MarkerBytes = 4;
    private const int BlockHeaderBytes = 4;
    private const byte LastBlockFlag = 0x80;
    private const byte BlockTypeMask = 0x7F;
    private const byte InvalidBlockType = 127;
    private const int MaxBlocksWalked = 1024;
    private const int Id3v1Bytes = 128;
    private const int ApeFooterBytes = 32;
    private const uint ApeHasHeaderFlag = 0x80000000;
    private const int BlockBytes = 64 * 1024;

    public static string? Read(FileInfo file)
    {
        using TagLib.File tagLibFile = TagLib.File.Create(file.FullName);
        tagLibFile.Mode = TagLib.File.AccessMode.Read;
        try
        {
            if (!TryReadAudioRange(tagLibFile, out long start, out long end) || end - start >= tagLibFile.Length)
            {
                return null;
            }

            using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            return AppendRange(tagLibFile, digest, start, end - start)
                ? "sha256:" + Convert.ToHexString(digest.GetHashAndReset()).ToLowerInvariant()
                : null;
        }
        finally
        {
            tagLibFile.Mode = TagLib.File.AccessMode.Closed;
        }
    }

    private static bool TryReadAudioRange(TagLib.File file, out long start, out long end)
    {
        if (file is TagLib.Flac.File)
        {
            return TryFindFlac(file, out start, out end);
        }

        (start, end) = (file.InvariantStartPosition, file.InvariantEndPosition);
        return start >= 0 && end > start && end <= file.Length;
    }

    private static bool AppendRange(TagLib.File file, IncrementalHash digest, long position, long count)
    {
        file.Seek(position, SeekOrigin.Begin);
        if (file.Tell != position)
        {
            return false;
        }

        for (long remaining = count; remaining > 0;)
        {
            TagLib.ByteVector block = file.ReadBlock((int)Math.Min(BlockBytes, remaining));
            if (block is null || block.Count == 0)
            {
                return false;
            }

            digest.AppendData(block.Data, 0, block.Count);
            remaining -= block.Count;
        }

        return true;
    }

    private static bool TryFindFlac(TagLib.File file, out long start, out long end)
    {
        start = end = default;
        long length = file.Length;
        long rangeEnd = file.InvariantEndPosition;
        if (rangeEnd <= 0 || rangeEnd > length)
        {
            return false;
        }

        long position = file.InvariantStartPosition;
        if (!TryReadAt(file, position, MarkerBytes, rangeEnd, out byte[] marker) || !marker.AsSpan().SequenceEqual("fLaC"u8))
        {
            return false;
        }

        position += MarkerBytes;
        for (int walked = 0; walked < MaxBlocksWalked; walked++)
        {
            if (!TryReadAt(file, position, BlockHeaderBytes, rangeEnd, out byte[] header) || (header[0] & BlockTypeMask) == InvalidBlockType)
            {
                return false;
            }

            int blockLength = (header[1] << 16) | (header[2] << 8) | header[3];
            position += BlockHeaderBytes + blockLength;
            if (position > rangeEnd)
            {
                return false;
            }

            if ((header[0] & LastBlockFlag) == 0)
            {
                continue;
            }

            long audioEnd = WithoutTrailingTags(file, position, rangeEnd);
            if (position >= audioEnd)
            {
                return false;
            }

            (start, end) = (position, audioEnd);
            return true;
        }

        return false;
    }

    private static long WithoutTrailingTags(TagLib.File file, long audioStart, long end)
    {
        if (end - Id3v1Bytes >= audioStart
            && TryReadAt(file, end - Id3v1Bytes, 3, end, out byte[] id3v1)
            && id3v1.AsSpan().SequenceEqual("TAG"u8))
        {
            end -= Id3v1Bytes;
        }

        if (end - ApeFooterBytes >= audioStart
            && TryReadAt(file, end - ApeFooterBytes, ApeFooterBytes, end, out byte[] footer)
            && footer.AsSpan(0, 8).SequenceEqual("APETAGEX"u8))
        {
            long size = BinaryPrimitives.ReadUInt32LittleEndian(footer.AsSpan(12, 4));
            if ((BinaryPrimitives.ReadUInt32LittleEndian(footer.AsSpan(20, 4)) & ApeHasHeaderFlag) != 0)
            {
                size += ApeFooterBytes;
            }

            if (end - size >= audioStart)
            {
                end -= size;
            }
        }

        return end;
    }

    private static bool TryReadAt(TagLib.File file, long position, int count, long length, out byte[] bytes)
    {
        bytes = [];
        if (position < 0 || count > length - position)
        {
            return false;
        }

        file.Seek(position, SeekOrigin.Begin);
        if (file.Tell != position)
        {
            return false;
        }

        TagLib.ByteVector block = file.ReadBlock(count);
        if (block is null || block.Count != count)
        {
            return false;
        }

        bytes = block.Data;
        return true;
    }
}

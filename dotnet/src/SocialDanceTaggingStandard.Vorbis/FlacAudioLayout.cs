using System.Buffers.Binary;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Shared;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>
/// Finds the audio frames of a FLAC file by walking its metadata blocks, after the ID3v2 and APEv2 tags in front and
/// before the APEv2, ID3v2 and ID3v1 tags at the end, which are found as TagLib finds them. TagLib's own positions are
/// not used, because they keep the metadata blocks and go stale on the same instance when a save changes the size of
/// the metadata.
/// </summary>
internal static class FlacAudioLayout
{
    private const int Id3v2HeaderBytes = 10;
    private const int Id3v2FooterBytes = 10;
    private const int Id3v2VersionOffset = 3;
    private const int Id3v2FlagsOffset = 5;
    private const int Id3v2SizeOffset = 6;
    private const byte Id3v2FooterFlag = 0x10;
    private const byte SyncsafeLimit = 0x80;
    private const int MaxLeadingTags = 16;
    private const int MaxTrailingTags = 64;
    private const int BlockHeaderBytes = 4;
    private const byte LastBlockFlag = 0x80;
    private const byte BlockTypeMask = 0x7F;
    private const byte InvalidBlockType = 127;
    private const int MaxBlocksWalked = 1024;
    private const int Id3v1Bytes = 128;
    private const int ApeFooterBytes = 32;
    private const int ApeSizeOffset = 12;
    private const int ApeFlagsOffset = 20;
    private const uint ApeHasHeaderFlag = 0x80000000;
    private const uint ApeIsHeaderFlag = 0x20000000;

    /// <summary>From the end of the last metadata block to the start of the trailing tags; null when the stream marker
    /// is missing, a block header is cut short, invalid or runs into the trailing tags, the last block is not flagged
    /// within the walk, or no audio byte follows the metadata.</summary>
    internal static SdtsAudioRange? Find(FileStream stream)
    {
        if (StreamMarkerPosition(stream) is not { } marker || TrailingTagsStart(stream) is not { } tagsStart)
        {
            return null;
        }

        long position = marker + "fLaC"u8.Length;
        Span<byte> header = stackalloc byte[BlockHeaderBytes];
        for (int walked = 0; walked < MaxBlocksWalked; walked++)
        {
            if (position + BlockHeaderBytes > tagsStart
                || !AudioFileBytes.TryReadAt(stream, position, header)
                || (header[0] & BlockTypeMask) == InvalidBlockType)
            {
                return null;
            }

            int blockBytes = (header[1] << 16) | (header[2] << 8) | header[3];
            position += BlockHeaderBytes + blockBytes;
            if (position > tagsStart)
            {
                return null;
            }

            if ((header[0] & LastBlockFlag) == 0)
            {
                continue;
            }

            long audioEnd = WithoutOneMoreTrailingTag(stream, position, tagsStart);
            return position < audioEnd ? new SdtsAudioRange(position, audioEnd) : null;
        }

        return null;
    }

    /// <summary>The position after the ID3v2 and APEv2 tags at the start of the file, as TagLib's start tag skips them;
    /// null when no stream marker follows them.</summary>
    internal static long? StreamMarkerPosition(FileStream stream)
    {
        long position = 0;
        Span<byte> header = stackalloc byte[ApeFooterBytes];
        for (int tags = 0; tags <= MaxLeadingTags; tags++)
        {
            Span<byte> marker = header[.."fLaC"u8.Length];
            if (!AudioFileBytes.TryReadAt(stream, position, marker))
            {
                return null;
            }

            if (marker.SequenceEqual("fLaC"u8))
            {
                return position;
            }

            Span<byte> id3v2Header = header[..Id3v2HeaderBytes];
            long? tagBytes =
                marker[..3].SequenceEqual("ID3"u8) && AudioFileBytes.TryReadAt(stream, position, id3v2Header)
                    ? Id3v2TagBytes(id3v2Header, isFooter: false)
                : marker.SequenceEqual("APET"u8) && AudioFileBytes.TryReadAt(stream, position, header)
                    ? ApeTagBytes(header, isAtTheEnd: false)
                : null;
            if (tagBytes is not { } bytes)
            {
                return null;
            }

            position += bytes;
        }

        return null;
    }

    /// <summary>The start of the APEv2, ID3v2 and ID3v1 tags at the end of the file, in any order and number, found the
    /// way TagLib's end tag finds them; null when the tags reach past the start of the file or are more than the walk
    /// allows.</summary>
    private static long? TrailingTagsStart(FileStream stream)
    {
        long end = stream.Length;
        Span<byte> block = stackalloc byte[Id3v1Bytes];
        for (int tags = 0; tags <= MaxTrailingTags; tags++)
        {
            if (end < Id3v1Bytes || !AudioFileBytes.TryReadAt(stream, end - Id3v1Bytes, block))
            {
                return end;
            }

            ReadOnlySpan<byte> apeFooter = block[^ApeFooterBytes..];
            ReadOnlySpan<byte> id3v2Footer = block[^Id3v2FooterBytes..];
            long? tagBytes =
                apeFooter.StartsWith("APETAGEX"u8) ? ApeTagBytes(apeFooter, isAtTheEnd: true)
                : id3v2Footer.StartsWith("3DI"u8) ? Id3v2TagBytes(id3v2Footer, isFooter: true)
                : block.StartsWith("TAG"u8) ? Id3v1Bytes
                : null;
            if (tagBytes is not { } bytes)
            {
                return end;
            }

            end -= bytes;
            if (end < 0)
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>
    /// <paramref name="end"/> moved before one more ID3v1 tag and then one more APEv2 tag; never below
    /// <paramref name="audioStart"/>. The reference implementation strips these once more after TagLib has stripped
    /// every trailing tag, so its stored digests skip such bytes even when they belong to the audio.
    /// </summary>
    private static long WithoutOneMoreTrailingTag(FileStream stream, long audioStart, long end)
    {
        Span<byte> id3v1 = stackalloc byte[3];
        if (end - Id3v1Bytes >= audioStart
            && AudioFileBytes.TryReadAt(stream, end - Id3v1Bytes, id3v1)
            && id3v1.SequenceEqual("TAG"u8))
        {
            end -= Id3v1Bytes;
        }

        Span<byte> footer = stackalloc byte[ApeFooterBytes];
        if (end - ApeFooterBytes >= audioStart
            && AudioFileBytes.TryReadAt(stream, end - ApeFooterBytes, footer)
            && footer[..8].SequenceEqual("APETAGEX"u8))
        {
            long size = CompleteApeTagBytes(footer);
            if (end - size >= audioStart)
            {
                end -= size;
            }
        }

        return end;
    }

    /// <summary>The bytes of the APEv2 tag whose header or footer is <paramref name="headerOrFooter"/>; null where TagLib
    /// would not take it as a tag: a size of 0, or a header found where a footer belongs.</summary>
    private static long? ApeTagBytes(ReadOnlySpan<byte> headerOrFooter, bool isAtTheEnd)
    {
        if (!headerOrFooter.StartsWith("APETAGEX"u8))
        {
            return null;
        }

        long size = CompleteApeTagBytes(headerOrFooter);
        bool isHeader = (BinaryPrimitives.ReadUInt32LittleEndian(headerOrFooter[ApeFlagsOffset..]) & ApeIsHeaderFlag) != 0;
        return size == 0 || (isAtTheEnd && isHeader) ? null : size;
    }

    /// <summary>The size field counts the items and the footer; a header, when flagged, adds one more footer length.</summary>
    private static long CompleteApeTagBytes(ReadOnlySpan<byte> headerOrFooter) =>
        BinaryPrimitives.ReadUInt32LittleEndian(headerOrFooter[ApeSizeOffset..])
        + ((BinaryPrimitives.ReadUInt32LittleEndian(headerOrFooter[ApeFlagsOffset..]) & ApeHasHeaderFlag) != 0 ? ApeFooterBytes : 0);

    /// <summary>The bytes of the ID3v2 tag with header or footer <paramref name="headerOrFooter"/>; null where TagLib
    /// rejects it: flags that its version does not define, or a size that is not syncsafe.</summary>
    private static long? Id3v2TagBytes(ReadOnlySpan<byte> headerOrFooter, bool isFooter)
    {
        byte flags = headerOrFooter[Id3v2FlagsOffset];
        byte undefinedFlags = headerOrFooter[Id3v2VersionOffset] switch
        {
            2 => 0x7F,
            3 => 0x0F,
            4 => 0x07,
            _ => 0,
        };
        ReadOnlySpan<byte> size = headerOrFooter[Id3v2SizeOffset..Id3v2HeaderBytes];
        if ((flags & undefinedFlags) != 0 || size.ContainsAnyInRange(SyncsafeLimit, byte.MaxValue))
        {
            return null;
        }

        bool hasFooter = isFooter || (flags & Id3v2FooterFlag) != 0;
        return Id3v2HeaderBytes + ((size[0] << 21) | (size[1] << 14) | (size[2] << 7) | size[3]) + (hasFooter ? Id3v2FooterBytes : 0);
    }
}

using SocialDanceTaggingStandard.Shared;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>The first Vorbis comment block of a FLAC file, the one TagLib reads. It has no signature.</summary>
internal sealed class FlacCommentHeader : VorbisCommentHeader
{
    internal static readonly FlacCommentHeader Instance = new();

    private const int BlockHeaderBytes = 4;
    private const byte LastBlockFlag = 0x80;
    private const byte BlockTypeMask = 0x7F;
    private const byte CommentBlockType = 4;
    private const int MaxBlocksWalked = 1024;

    private FlacCommentHeader()
    {
    }

    internal override byte[]? NewSignature => [];

    internal override bool HasFramingBit => false;

    internal override byte[]? Read(FileStream stream)
    {
        if (FindBlock(stream) is not var (start, length))
        {
            return null;
        }

        var header = new byte[length];
        return AudioFileBytes.TryReadAt(stream, start, header) ? header : null;
    }

    internal override int? SignatureLength(ReadOnlySpan<byte> header) => 0;

    internal override bool TryOverwrite(FileStream stream, ReadOnlySpan<byte> expected, ReadOnlySpan<byte> replacement)
    {
        if (expected.Length != replacement.Length || Read(stream) is not { } stored || !expected.SequenceEqual(stored)
            || FindBlock(stream) is not var (start, _))
        {
            return false;
        }

        stream.Position = start;
        stream.Write(replacement);
        stream.Flush();
        return true;
    }

    /// <summary>The position and length of the body of the first comment block; null when the metadata ends, is cut short
    /// or runs past the end of the file first.</summary>
    private static (long Start, int Length)? FindBlock(FileStream stream)
    {
        if (FlacAudioLayout.StreamMarkerPosition(stream) is not { } marker)
        {
            return null;
        }

        long position = marker + "fLaC"u8.Length;
        Span<byte> header = stackalloc byte[BlockHeaderBytes];
        for (int walked = 0; walked < MaxBlocksWalked; walked++)
        {
            if (!AudioFileBytes.TryReadAt(stream, position, header))
            {
                return null;
            }

            int length = (header[1] << 16) | (header[2] << 8) | header[3];
            long start = position + BlockHeaderBytes;
            if (start + length > stream.Length)
            {
                return null;
            }

            if ((header[0] & BlockTypeMask) == CommentBlockType)
            {
                return (start, length);
            }

            if ((header[0] & LastBlockFlag) != 0)
            {
                return null;
            }

            position = start + length;
        }

        return null;
    }
}

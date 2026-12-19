using System.Buffers.Binary;
using SocialDanceTaggingStandard.Shared;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>
/// The comment header of the first logical stream of an Ogg file, the one TagLib reads: its second packet, which starts
/// with <c>OpusTags</c> in Opus and with <c>\x03vorbis</c> in Vorbis. A rewrite in place keeps the pages and gives each
/// page it touched a new checksum.
/// </summary>
internal sealed class OggCommentHeader : VorbisCommentHeader
{
    internal static readonly OggCommentHeader Instance = new();

    private const int PageHeaderBytes = 27;
    private const int VersionOffset = 4;
    private const int FlagsOffset = 5;
    private const int SerialOffset = 14;
    private const int ChecksumOffset = 22;
    private const int SegmentCountOffset = 26;
    private const byte FirstPageFlag = 0x02;
    private const byte MaxSegmentBytes = 255;
    private const int CommentPacket = 1;
    private const int MaxPagesWalked = 4096;
    private const uint ChecksumPolynomial = 0x04C11DB7;
    private const int BitsPerByte = 8;
    private const int TopByteShift = 24;
    private const uint TopBit = 0x80000000;

    private static readonly byte[] OpusSignature = "OpusTags"u8.ToArray();
    private static readonly byte[] VorbisSignature = [3, .. "vorbis"u8];
    private static readonly uint[] ChecksumTable = [.. Enumerable.Range(0, 256).Select(ChecksumOf)];

    private OggCommentHeader()
    {
    }

    internal override byte[]? NewSignature => null;

    internal override bool HasFramingBit => true;

    internal override byte[]? Read(FileStream stream) => FindPacket(stream)?.Bytes;

    internal override int? SignatureLength(ReadOnlySpan<byte> header) =>
        header.StartsWith(OpusSignature) ? OpusSignature.Length
        : header.StartsWith(VorbisSignature) ? VorbisSignature.Length
        : null;

    internal override bool TryOverwrite(FileStream stream, ReadOnlySpan<byte> expected, ReadOnlySpan<byte> replacement)
    {
        if (expected.Length != replacement.Length || FindPacket(stream) is not { } packet || !expected.SequenceEqual(packet.Bytes))
        {
            return false;
        }

        int offset = 0;
        foreach ((long position, int length) in packet.Segments)
        {
            stream.Position = position;
            stream.Write(replacement.Slice(offset, length));
            offset += length;
        }

        foreach ((long position, int length) in packet.Pages)
        {
            var page = new byte[length];
            if (!AudioFileBytes.TryReadAt(stream, position, page))
            {
                throw new InvalidDataException($"The Ogg page at {position} of '{stream.Name}' ended while its comment header was written.");
            }

            page.AsSpan(ChecksumOffset, sizeof(uint)).Clear();
            BinaryPrimitives.WriteUInt32LittleEndian(page.AsSpan(ChecksumOffset), Checksum(page));
            stream.Position = position + ChecksumOffset;
            stream.Write(page.AsSpan(ChecksumOffset, sizeof(uint)));
        }

        stream.Flush();
        return true;
    }

    /// <summary>The second packet of the stream whose page starts the file, with the place of each of its segments and
    /// the pages that hold them; null when a page is malformed or the packet does not end within the walk.</summary>
    private static Packet? FindPacket(FileStream stream)
    {
        byte[] pageHeader = new byte[PageHeaderBytes];
        byte[] lacing = new byte[byte.MaxValue];
        var bytes = new List<byte>();
        var segments = new List<(long Position, int Length)>();
        var pages = new List<(long Position, int Length)>();
        uint? serial = null;
        int packetIndex = 0;
        long position = 0;
        for (int walked = 0; walked < MaxPagesWalked; walked++)
        {
            if (!AudioFileBytes.TryReadAt(stream, position, pageHeader)
                || !pageHeader.AsSpan(0, 4).SequenceEqual("OggS"u8)
                || pageHeader[VersionOffset] != 0
                || (serial is null && (pageHeader[FlagsOffset] & FirstPageFlag) == 0))
            {
                return null;
            }

            Span<byte> pageLacing = lacing.AsSpan(0, pageHeader[SegmentCountOffset]);
            if (!AudioFileBytes.TryReadAt(stream, position + PageHeaderBytes, pageLacing))
            {
                return null;
            }

            uint pageSerial = BinaryPrimitives.ReadUInt32LittleEndian(pageHeader.AsSpan(SerialOffset));
            serial ??= pageSerial;
            long bodyStart = position + PageHeaderBytes + pageLacing.Length;
            int bodyLength = 0;
            foreach (byte length in pageLacing)
            {
                bodyLength += length;
            }

            byte[] body = new byte[bodyLength];
            if (!AudioFileBytes.TryReadAt(stream, bodyStart, body))
            {
                return null;
            }

            int pageLength = PageHeaderBytes + pageLacing.Length + bodyLength;
            if (pageSerial == serial)
            {
                int offset = 0;
                bool holdsComments = false;
                foreach (byte length in pageLacing)
                {
                    if (packetIndex == CommentPacket)
                    {
                        segments.Add((bodyStart + offset, length));
                        bytes.AddRange(body.AsSpan(offset, length));
                        holdsComments = true;
                    }

                    offset += length;
                    if (length < MaxSegmentBytes && ++packetIndex > CommentPacket)
                    {
                        break;
                    }
                }

                if (holdsComments)
                {
                    pages.Add((position, pageLength));
                }

                if (packetIndex > CommentPacket)
                {
                    return new Packet([.. bytes], segments, pages);
                }
            }

            position += pageLength;
        }

        return null;
    }

    private static uint Checksum(ReadOnlySpan<byte> page)
    {
        uint checksum = 0;
        foreach (byte value in page)
        {
            checksum = (checksum << BitsPerByte) ^ ChecksumTable[(int)((checksum >> TopByteShift) ^ value)];
        }

        return checksum;
    }

    private static uint ChecksumOf(int index)
    {
        uint value = (uint)index << TopByteShift;
        for (int bit = 0; bit < BitsPerByte; bit++)
        {
            value = (value & TopBit) != 0 ? (value << 1) ^ ChecksumPolynomial : value << 1;
        }

        return value;
    }

    private sealed record Packet(byte[] Bytes, IReadOnlyList<(long Position, int Length)> Segments, IReadOnlyList<(long Position, int Length)> Pages);
}

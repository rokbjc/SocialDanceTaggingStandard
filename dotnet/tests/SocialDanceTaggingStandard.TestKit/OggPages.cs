using System.Buffers.Binary;

namespace SocialDanceTaggingStandard.TestKit;

/// <summary>Writes Ogg pages of one logical stream.</summary>
internal static class OggPages
{
    internal const int MaxSegmentLength = 255;
    internal const byte ContinuedPacket = 1;
    internal const byte FirstPage = 2;
    internal const byte LastPage = 4;

    private const int ChecksumOffset = 22;
    private const uint ChecksumPolynomial = 0x04C11DB7;
    private const long SamplesPerPacket = 960;

    /// <summary>One page per entry of <paramref name="headerPages"/>, then <paramref name="audioPackets"/> split into
    /// pages of at most <paramref name="maxAudioPageBody"/> bytes, a packet continuing on the next page where it does
    /// not fit.</summary>
    internal static byte[] Build(IReadOnlyList<byte[][]> headerPages, IReadOnlyList<byte[]> audioPackets, int maxAudioPageBody)
    {
        var content = new List<byte>();
        uint sequence = 0;
        foreach (byte[][] packets in headerPages)
        {
            byte[] lacing = [.. packets.SelectMany(Lacing)];
            content.AddRange(Page(sequence == 0 ? FirstPage : (byte)0, 0, sequence, lacing, [.. packets.SelectMany(packet => packet)]));
            sequence++;
        }

        var segments = new List<(byte[] Bytes, bool EndsPacket)>();
        foreach (byte[] packet in audioPackets)
        {
            byte[] lacing = Lacing(packet);
            int offset = 0;
            foreach (byte length in lacing)
            {
                segments.Add((packet[offset..(offset + length)], length < MaxSegmentLength));
                offset += length;
            }
        }

        long granule = 0;
        bool isContinued = false;
        for (int index = 0; index < segments.Count;)
        {
            int count = 0;
            int body = 0;
            while (index + count < segments.Count && count < byte.MaxValue
                && (count == 0 || body + segments[index + count].Bytes.Length <= maxAudioPageBody))
            {
                body += segments[index + count].Bytes.Length;
                count++;
            }

            var page = segments.GetRange(index, count);
            int endedPackets = page.Count(segment => segment.EndsPacket);
            granule += endedPackets * SamplesPerPacket;
            index += count;
            byte flags = (byte)((isContinued ? ContinuedPacket : 0) | (index == segments.Count ? LastPage : 0));
            content.AddRange(Page(
                flags,
                endedPackets > 0 ? granule : -1,
                sequence++,
                [.. page.Select(segment => (byte)segment.Bytes.Length)],
                [.. page.SelectMany(segment => segment.Bytes)]));
            isContinued = !page[^1].EndsPacket;
        }

        return [.. content];
    }

    internal static byte[] Lacing(byte[] packet) =>
        [.. Enumerable.Repeat((byte)MaxSegmentLength, packet.Length / MaxSegmentLength), (byte)(packet.Length % MaxSegmentLength)];

    internal static byte[] Page(byte flags, long position, uint sequence, byte[] lacing, byte[] body)
    {
        byte[] granule = new byte[sizeof(long)];
        BinaryPrimitives.WriteInt64LittleEndian(granule, position);
        byte[] page = [.. "OggS"u8, 0, flags, .. granule, .. UInt(1), .. UInt(sequence), .. UInt(0), (byte)lacing.Length, .. lacing, .. body];
        BinaryPrimitives.WriteUInt32LittleEndian(page.AsSpan(ChecksumOffset), Checksum(page));
        return page;
    }

    /// <summary>The checksum of <paramref name="page"/>, whose checksum field must be zero.</summary>
    internal static uint Checksum(byte[] page)
    {
        uint checksum = 0;
        foreach (byte value in page)
        {
            checksum ^= (uint)value << 24;
            for (int bit = 0; bit < 8; bit++)
            {
                checksum = (checksum & 0x80000000) == 0 ? checksum << 1 : (checksum << 1) ^ ChecksumPolynomial;
            }
        }

        return checksum;
    }

    internal static byte[] UInt(uint value)
    {
        byte[] bytes = new byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
        return bytes;
    }
}

using System.Buffers.Binary;
using System.Text;

namespace SocialDanceTaggingStandard.Tests;

/// <summary>Reads the Vorbis comment header of a FLAC or Ogg file from its bytes, without TagLib and without the code
/// under test, checking the checksum of every Ogg page on the way.</summary>
internal sealed record RawVorbisHeader(byte[] Vendor, IReadOnlyList<byte[]> Fields, byte[] Trailer)
{
    private const int OggPageHeaderLength = 27;
    private const int OggChecksumOffset = 22;
    private const int OggSerialOffset = 14;
    private const int Id3HeaderLength = 10;

    /// <summary>The fields as text, <c>NAME=value</c>.</summary>
    internal IReadOnlyList<string> Texts => [.. Fields.Select(Encoding.UTF8.GetString)];

    internal static RawVorbisHeader Read(FileInfo file)
    {
        byte[] content = File.ReadAllBytes(file.FullName);
        return content.AsSpan().StartsWith("OggS"u8) ? FromOgg(content) : FromFlac(content);
    }

    private static RawVorbisHeader FromFlac(byte[] content)
    {
        int position = 0;
        if (content.AsSpan().StartsWith("ID3"u8))
        {
            position = Id3HeaderLength + ((content[6] << 21) | (content[7] << 14) | (content[8] << 7) | content[9]);
        }

        if (!content.AsSpan(position).StartsWith("fLaC"u8))
        {
            throw new InvalidDataException("No FLAC stream marker.");
        }

        position += 4;
        while (true)
        {
            byte type = (byte)(content[position] & 0x7F);
            int length = (content[position + 1] << 16) | (content[position + 2] << 8) | content[position + 3];
            if (type == 4)
            {
                return Parse(content.AsSpan(position + 4, length));
            }

            if ((content[position] & 0x80) != 0)
            {
                throw new InvalidDataException("No comment block.");
            }

            position += 4 + length;
        }
    }

    private static RawVorbisHeader FromOgg(byte[] content)
    {
        var packets = new List<byte[]>();
        var packet = new List<byte>();
        uint serial = BinaryPrimitives.ReadUInt32LittleEndian(content.AsSpan(OggSerialOffset));
        int position = 0;
        while (position < content.Length && packets.Count < 2)
        {
            int segmentCount = content[position + 26];
            int bodyStart = position + OggPageHeaderLength + segmentCount;
            int next = bodyStart + content.AsSpan(position + OggPageHeaderLength, segmentCount).ToArray().Sum(segment => segment);
            CheckPage(content[position..next]);
            if (BinaryPrimitives.ReadUInt32LittleEndian(content.AsSpan(position + OggSerialOffset)) == serial)
            {
                foreach (byte segment in content.AsSpan(position + OggPageHeaderLength, segmentCount))
                {
                    packet.AddRange(content[bodyStart..(bodyStart + segment)]);
                    bodyStart += segment;
                    if (segment < 255)
                    {
                        packets.Add([.. packet]);
                        packet.Clear();
                    }
                }
            }

            position = next;
        }

        byte[] comment = packets[1];
        int signature = comment.AsSpan().StartsWith("OpusTags"u8) ? 8 : 7;
        return Parse(comment.AsSpan(signature));
    }

    private static RawVorbisHeader Parse(ReadOnlySpan<byte> header)
    {
        int vendorLength = (int)BinaryPrimitives.ReadUInt32LittleEndian(header);
        byte[] vendor = header.Slice(4, vendorLength).ToArray();
        int position = 4 + vendorLength;
        int count = (int)BinaryPrimitives.ReadUInt32LittleEndian(header[position..]);
        position += 4;
        var fields = new List<byte[]>();
        for (int index = 0; index < count; index++)
        {
            int length = (int)BinaryPrimitives.ReadUInt32LittleEndian(header[position..]);
            fields.Add(header.Slice(position + 4, length).ToArray());
            position += 4 + length;
        }

        return new RawVorbisHeader(vendor, fields, header[position..].ToArray());
    }

    private static void CheckPage(byte[] page)
    {
        uint stored = BinaryPrimitives.ReadUInt32LittleEndian(page.AsSpan(OggChecksumOffset));
        page.AsSpan(OggChecksumOffset, 4).Clear();
        uint checksum = 0;
        foreach (byte value in page)
        {
            checksum ^= (uint)value << 24;
            for (int bit = 0; bit < 8; bit++)
            {
                checksum = (checksum & 0x80000000) == 0 ? checksum << 1 : (checksum << 1) ^ 0x04C11DB7;
            }
        }

        if (checksum != stored)
        {
            throw new InvalidDataException("An Ogg page has a wrong checksum.");
        }
    }
}

using System.Buffers.Binary;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Shared;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>
/// Walks the pages of a single Vorbis or Opus stream in an Ogg file and hands out the segments of its audio packets one
/// at a time, so its memory does not grow with the number of pages or packets. A page's checksum, sequence number and
/// granule position are not checked, because a writer that renumbers pages changes them on a tag-only change. A file
/// with a second logical stream, a truncated page or an unfinished last packet has no audio.
/// </summary>
internal sealed class OggAudioLayout(FileStream stream)
{
    private const int PageHeaderBytes = 27;
    private const int VersionOffset = 4;
    private const int FlagsOffset = 5;
    private const int SerialOffset = 14;
    private const int SegmentCountOffset = 26;
    private const byte ContinuedPacketFlag = 0x01;
    private const byte FirstPageFlag = 0x02;
    private const byte MaxSegmentBytes = 255;
    private const int CodecSignatureBytes = 8;
    private const int OpusHeaderPackets = 2;
    private const int VorbisHeaderPackets = 3;

    private readonly byte[] _header = new byte[PageHeaderBytes];
    private readonly byte[] _lacing = new byte[byte.MaxValue];
    private readonly long _length = stream.Length;
    private uint? _serial;
    private int _headerPackets;
    private long _packetIndex;
    private long _packetLength;
    private long _pageStart;
    private long _bodyStart;
    private long _offset;
    private int _segment;
    private int _segmentCount;
    private long? _audioStart;

    /// <summary>True while the segments read so far end inside a packet.</summary>
    internal bool IsInPacket { get; private set; }

    /// <summary>True once a page was found that is not part of a single Opus or Vorbis stream.</summary>
    internal bool IsMalformed { get; private set; }

    /// <summary>From the first page that starts an audio packet to the end of the last page.</summary>
    internal static SdtsAudioRange? FindRange(FileStream stream)
    {
        var layout = new OggAudioLayout(stream);
        bool hasPacket = false;
        while (layout.TryRead(out AudioSegment segment))
        {
            hasPacket |= segment.EndsPacket;
        }

        return !layout.IsMalformed && !layout.IsInPacket && layout._audioStart is { } start && hasPacket
            ? new SdtsAudioRange(start, layout._offset)
            : null;
    }

    /// <summary>The next segment of an audio packet; false at the end of the file and at the first malformed page, which
    /// sets <see cref="IsMalformed"/>. A packet never exceeds <see cref="uint.MaxValue"/> bytes.</summary>
    internal bool TryRead(out AudioSegment segment)
    {
        segment = default;
        while (!IsMalformed)
        {
            if (_segment == _segmentCount)
            {
                if (!TryReadPage())
                {
                    return false;
                }

                continue;
            }

            byte length = _lacing[_segment++];
            long position = _offset;
            bool isAudio = _packetIndex >= _headerPackets;
            if (isAudio && !IsInPacket && _packetIndex == _headerPackets)
            {
                // The range would hold header bytes if the first audio packet shared a page with them.
                if (position != _bodyStart)
                {
                    return Fail();
                }

                _audioStart = _pageStart;
            }

            _offset += length;
            _packetLength += length;
            if (_packetLength > uint.MaxValue)
            {
                return Fail();
            }

            bool endsPacket = length < MaxSegmentBytes;
            IsInPacket = !endsPacket;
            if (endsPacket)
            {
                _packetIndex++;
                _packetLength = 0;
            }

            if (isAudio)
            {
                segment = new AudioSegment(position, length, endsPacket);
                return true;
            }
        }

        return false;
    }

    /// <summary>Moves to the page after the current one; false at the end of the file or on a malformed page.</summary>
    private bool TryReadPage()
    {
        long position = _offset;
        if (position == _length)
        {
            return false;
        }

        if (position > _length)
        {
            return Fail();
        }

        if (!AudioFileBytes.TryReadAt(stream, position, _header)
            || !_header.AsSpan(0, 4).SequenceEqual("OggS"u8)
            || _header[VersionOffset] != 0
            || ((_header[FlagsOffset] & FirstPageFlag) != 0) != (position == 0)
            || ((_header[FlagsOffset] & ContinuedPacketFlag) != 0) != IsInPacket)
        {
            return Fail();
        }

        uint pageSerial = BinaryPrimitives.ReadUInt32LittleEndian(_header.AsSpan(SerialOffset));
        if ((_serial ?? pageSerial) != pageSerial)
        {
            return Fail();
        }

        _serial = pageSerial;
        Span<byte> segments = _lacing.AsSpan(0, _header[SegmentCountOffset]);
        long bodyStart = position + PageHeaderBytes + segments.Length;
        if (!AudioFileBytes.TryReadAt(stream, position + PageHeaderBytes, segments))
        {
            return Fail();
        }

        if (position == 0)
        {
            _headerPackets = HeaderPacketCount(bodyStart, segments);
            if (_headerPackets == 0)
            {
                return Fail();
            }
        }

        (_pageStart, _bodyStart, _offset, _segment, _segmentCount) = (position, bodyStart, bodyStart, 0, segments.Length);
        return true;
    }

    private bool Fail()
    {
        IsMalformed = true;
        return false;
    }

    /// <summary>2 for Opus, 3 for Vorbis, 0 for any other codec.</summary>
    private int HeaderPacketCount(long bodyStart, ReadOnlySpan<byte> segments)
    {
        Span<byte> signature = stackalloc byte[CodecSignatureBytes];
        if (segments.IsEmpty || segments[0] < CodecSignatureBytes || !AudioFileBytes.TryReadAt(stream, bodyStart, signature))
        {
            return 0;
        }

        if (signature.SequenceEqual("OpusHead"u8))
        {
            return OpusHeaderPackets;
        }

        return signature[..7].SequenceEqual("\u0001vorbis"u8) ? VorbisHeaderPackets : 0;
    }

    /// <summary><paramref name="Length"/> bytes of an audio packet at <paramref name="Position"/> in the file.</summary>
    internal readonly record struct AudioSegment(long Position, byte Length, bool EndsPacket);
}

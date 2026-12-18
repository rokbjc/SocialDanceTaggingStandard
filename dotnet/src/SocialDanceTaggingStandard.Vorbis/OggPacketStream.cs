using System.Buffers.Binary;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>The audio packets of an Ogg file whose <see cref="OggAudioLayout.FindRange"/> is known, each preceded by its
/// length as a 4-byte little-endian unsigned integer. Owns the file stream it reads. One walk runs a packet ahead to
/// find its length and a second walk copies its bytes, so memory does not grow with the size of the file.</summary>
internal sealed class OggPacketStream(FileStream file) : Stream
{
    private const int LengthPrefixBytes = sizeof(uint);

    private readonly OggAudioLayout _lengths = new(file);
    private readonly OggAudioLayout _bytes = new(file);
    private readonly byte[] _prefix = new byte[LengthPrefixBytes];
    private int _prefixOffset = LengthPrefixBytes;
    private bool _isInPacket;
    private OggAudioLayout.AudioSegment _segment;
    private int _segmentOffset;
    private bool _isDisposed;

    public override bool CanRead => !_isDisposed;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException("The packet stream cannot seek.");

    public override long Position
    {
        get => throw new NotSupportedException("The packet stream cannot seek.");
        set => throw new NotSupportedException("The packet stream cannot seek.");
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        ValidateBufferArguments(buffer, offset, count);
        return Read(buffer.AsSpan(offset, count));
    }

    public override int Read(Span<byte> buffer)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        int written = 0;
        while (written < buffer.Length)
        {
            Span<byte> target = buffer[written..];
            if (_prefixOffset < LengthPrefixBytes)
            {
                int count = Math.Min(LengthPrefixBytes - _prefixOffset, target.Length);
                _prefix.AsSpan(_prefixOffset, count).CopyTo(target);
                _prefixOffset += count;
                written += count;
            }
            else if (_segmentOffset < _segment.Length)
            {
                file.Position = _segment.Position + _segmentOffset;
                int count = file.Read(target[..Math.Min(_segment.Length - _segmentOffset, target.Length)]);
                if (count == 0)
                {
                    throw new EndOfStreamException($"'{file.Name}' ends inside an Ogg page it held when opened.");
                }

                _segmentOffset += count;
                written += count;
            }
            else if (_isInPacket)
            {
                _isInPacket = !_segment.EndsPacket;
                if (_isInPacket)
                {
                    NextSegment();
                }
            }
            else if (NextPacketLength() is { } length)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(_prefix, length);
                _prefixOffset = 0;
                _isInPacket = true;
                NextSegment();
            }
            else
            {
                break;
            }
        }

        return written;
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException("The packet stream cannot seek.");

    public override void Flush()
    {
    }

    public override void SetLength(long value) => throw new NotSupportedException("The packet stream is read-only.");

    public override void Write(byte[] buffer, int offset, int count) =>
        throw new NotSupportedException("The packet stream is read-only.");

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_isDisposed)
        {
            _isDisposed = true;
            file.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>The length of the next audio packet; null after the last one.</summary>
    private uint? NextPacketLength()
    {
        long length = 0;
        while (_lengths.TryRead(out OggAudioLayout.AudioSegment segment))
        {
            length += segment.Length;
            if (segment.EndsPacket)
            {
                return (uint)length;
            }
        }

        return _lengths.IsMalformed || _lengths.IsInPacket ? throw Changed() : null;
    }

    private void NextSegment()
    {
        _segment = _bytes.TryRead(out OggAudioLayout.AudioSegment segment) ? segment : throw Changed();
        _segmentOffset = 0;
    }

    private InvalidDataException Changed() =>
        new($"The Ogg pages of '{file.Name}' no longer read as they did when the audio was opened.");
}

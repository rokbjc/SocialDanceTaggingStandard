using SocialDanceTaggingStandard.Containers;

namespace SocialDanceTaggingStandard.Shared;

/// <summary>Bounded reads of an audio file for <see cref="ISdtsAudioData"/>.</summary>
internal static class AudioFileBytes
{
    /// <summary>Opens <paramref name="file"/> for reading and keeps writers out while the stream is open, so every read
    /// through it sees the same bytes.</summary>
    internal static FileStream OpenRead(FileInfo file) =>
        new(file.FullName, FileMode.Open, FileAccess.Read, FileShare.Read);

    /// <summary>Fills <paramref name="buffer"/> from <paramref name="position"/>; false when that would pass the end of
    /// <paramref name="stream"/>.</summary>
    internal static bool TryReadAt(Stream stream, long position, Span<byte> buffer)
    {
        if (position < 0 || buffer.Length > stream.Length - position)
        {
            return false;
        }

        stream.Position = position;
        return stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false) == buffer.Length;
    }

    /// <summary>A stream over <paramref name="range"/> of <paramref name="file"/> that owns <paramref name="file"/>;
    /// null after disposing <paramref name="file"/> when the range is unknown.</summary>
    internal static Stream? OpenRange(FileStream file, SdtsAudioRange? range)
    {
        if (range is not { } known || known.End > file.Length)
        {
            file.Dispose();
            return null;
        }

        return new AudioRangeStream(file, known);
    }

    /// <summary>Runs <paramref name="open"/> over a new read stream of <paramref name="file"/>; the stream is disposed
    /// unless <paramref name="open"/> returns a stream that owns it.</summary>
    internal static Stream? Open(FileInfo file, Func<FileStream, Stream?> open)
    {
        FileStream stream = OpenRead(file);
        try
        {
            return open(stream);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    /// <summary>Runs <paramref name="find"/> over a read stream of <paramref name="file"/> that is closed afterwards.</summary>
    internal static SdtsAudioRange? Find(FileInfo file, Func<FileStream, SdtsAudioRange?> find)
    {
        using FileStream stream = OpenRead(file);
        return find(stream);
    }

    private sealed class AudioRangeStream(FileStream file, SdtsAudioRange range) : Stream
    {
        private long _position;
        private bool _isDisposed;

        public override bool CanRead => !_isDisposed;
        public override bool CanSeek => !_isDisposed;
        public override bool CanWrite => false;
        public override long Length => Checked(range.Length);

        public override long Position
        {
            get => Checked(_position);
            set => Seek(value, SeekOrigin.Begin);
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);
            return Read(buffer.AsSpan(offset, count));
        }

        public override int Read(Span<byte> buffer)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            long remaining = range.Length - _position;
            if (remaining <= 0 || buffer.IsEmpty)
            {
                return 0;
            }

            file.Position = range.Start + _position;
            int read = file.Read(buffer[..(int)Math.Min(buffer.Length, remaining)]);
            if (read == 0)
            {
                throw new EndOfStreamException($"'{file.Name}' ends {remaining} bytes before the end of its audio.");
            }

            _position += read;
            return read;
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            long target = origin switch
            {
                SeekOrigin.Begin => offset,
                SeekOrigin.Current => _position + offset,
                SeekOrigin.End => range.Length + offset,
                _ => throw new ArgumentOutOfRangeException(nameof(origin), origin, "Not a seek origin."),
            };
            ArgumentOutOfRangeException.ThrowIfNegative(target, nameof(offset));
            _position = target;
            return target;
        }

        public override void Flush()
        {
        }

        public override void SetLength(long value) => throw new NotSupportedException("The audio stream is read-only.");

        public override void Write(byte[] buffer, int offset, int count) =>
            throw new NotSupportedException("The audio stream is read-only.");

        protected override void Dispose(bool disposing)
        {
            if (disposing && !_isDisposed)
            {
                _isDisposed = true;
                file.Dispose();
            }

            base.Dispose(disposing);
        }

        private long Checked(long value)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            return value;
        }
    }
}

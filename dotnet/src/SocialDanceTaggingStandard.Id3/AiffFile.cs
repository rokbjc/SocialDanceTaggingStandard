using System.Buffers.Binary;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Shared;
using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>
/// An AIFF file, read only: the fields come from its first <c>ID3 </c> chunk, read as
/// <see cref="LegacyId3TextExtensions"/> restores an ID3v2.2 or ID3v2.3 tag. Every chunk of odd size is followed by its
/// pad byte, the sound chunk included, so a tag after an odd chunk is found. AIFF-C is not read. The file is parsed once
/// when opened and not kept open. A set changes only memory, and <see cref="Save"/> throws.
/// </summary>
public sealed class AiffFile : ISdtsContainer, ISdtsAudioData, ISdtsStreamFacts, ISdtsKeyAndGain, ISdtsLyrics, ISdtsId3Tagged
{
    private const string CommonChunk = "COMM";
    private const string SoundChunk = "SSND";
    private const string Id3Chunk = "ID3 ";
    private const int CommonBytes = 18;
    private const int SoundHeaderBytes = 8;
    private const int ExtendedExponentBias = 16383;
    private const int ExtendedMantissaBits = 63;
    private const double BitsPerKilobit = 1000;
    private const double LowestSampleRate = 1;

    private readonly FileInfo _fileInfo;
    private readonly ChunkTagFields _fields;
    private readonly SdtsStreamFacts _streamFacts = SdtsStreamFacts.Unknown with { Container = SdtsAudioContainer.Aiff };
    private bool _isDisposed;

    /// <summary>Reads <paramref name="file"/>. A file that is not FORM AIFF or whose ID3 chunk is not an ID3v2 tag
    /// throws <see cref="SdtsUnreadableFileException"/>; a locked file throws <see cref="IOException"/>, as
    /// <see cref="ISdtsAudioData"/> tells. A missing <c>COMM</c> chunk, or one whose sample rate is below 1 Hz, leaves the audio
    /// properties unknown.</summary>
    public AiffFile(FileInfo file)
        : this(file, readsAudioProperties: true)
    {
    }

    private AiffFile(FileInfo file, bool readsAudioProperties)
    {
        ArgumentNullException.ThrowIfNull(file);

        _fileInfo = file;
        using FileStream stream = AudioFileBytes.OpenRead(file);
        IReadOnlyList<FileChunk> chunks = FileChunks.WalkAiff(stream)
            ?? throw new SdtsUnreadableFileException(file, $"'{file.FullName}' does not start with a FORM AIFF header.");

        byte[]? id3 = FileChunks.First(chunks, Id3Chunk) is { } id3Chunk ? FileChunks.ReadData(stream, id3Chunk) : null;
        _fields = new ChunkTagFields(ChunkTagFields.ParseTag(file, id3), RiffInfo.Empty);

        if (!readsAudioProperties
            || FileChunks.First(chunks, CommonChunk) is not { } common || FileChunks.ReadData(stream, common) is not { Length: >= CommonBytes } comm)
        {
            return;
        }

        int channels = BinaryPrimitives.ReadUInt16BigEndian(comm);
        uint frames = BinaryPrimitives.ReadUInt32BigEndian(comm.AsSpan(2));
        int bitsPerSample = BinaryPrimitives.ReadUInt16BigEndian(comm.AsSpan(6));
        _streamFacts = new SdtsStreamFacts(
            SdtsAudioCodec.Pcm,
            SdtsAudioContainer.Aiff,
            channels > 0 ? channels : null,
            bitsPerSample > 0 ? bitsPerSample : null,
            "AIFF Audio");
        // A rate below 1 Hz is damage, and a tiny one would overflow the TimeSpan of the duration.
        double sampleRate = ReadExtended(comm.AsSpan(8));
        if (sampleRate is >= LowestSampleRate and <= int.MaxValue)
        {
            SampleRate = (int)Math.Round(sampleRate);
            Duration = TimeSpan.FromSeconds(frames / sampleRate);
            AudioBitrate = (int)Math.Min(int.MaxValue, Math.Round(channels * bitsPerSample * sampleRate / BitsPerKilobit));
        }
    }

    /// <summary>Reads the tags of <paramref name="file"/> like the constructor, without the <c>COMM</c> chunk:
    /// <see cref="Duration"/>, <see cref="AudioBitrate"/> and <see cref="SampleRate"/> are 0 and only the container of the
    /// stream facts is known.</summary>
    public static AiffFile OpenTagsOnly(FileInfo file) => new(file, readsAudioProperties: false);

    /// <inheritdoc />
    public TagFormat Format => TagFormat.Id3v2;
    /// <inheritdoc />
    public ContainerCapabilities Capabilities { get; } = ContainerCapabilities.ReadOnly(TagFormat.Id3v2);

    /// <inheritdoc />
    public ISdtsListSource UserText => _fields.UserText;
    /// <inheritdoc />
    public ISdtsSource Comments => _fields.Comments;

    /// <inheritdoc />
    public string? Title { get => _fields.Title; set => _fields.Title = value; }
    /// <inheritdoc />
    public IReadOnlyList<string> Artists { get => _fields.Artists; set => _fields.Artists = value; }
    /// <inheritdoc />
    public string? Album { get => _fields.Album; set => _fields.Album = value; }
    /// <inheritdoc />
    public IReadOnlyList<string> AlbumArtists { get => _fields.AlbumArtists; set => _fields.AlbumArtists = value; }
    /// <inheritdoc />
    public IReadOnlyList<string> Composers { get => _fields.Composers; set => _fields.Composers = value; }
    /// <inheritdoc />
    public IReadOnlyList<string> Lyricists { get => _fields.Lyricists; set => _fields.Lyricists = value; }
    /// <inheritdoc />
    public IReadOnlyList<string> LyricLanguages { get => _fields.LyricLanguages; set => _fields.LyricLanguages = value; }
    /// <inheritdoc />
    public IReadOnlyList<string> Labels { get => _fields.Labels; set => _fields.Labels = value; }
    /// <inheritdoc />
    public IReadOnlyList<string> Genres { get => _fields.Genres; set => _fields.Genres = value; }
    /// <inheritdoc />
    public IReadOnlyList<string> StoredGenres => _fields.StoredGenres;
    /// <inheritdoc />
    public int? TrackNumber => _fields.TrackNumber;
    /// <inheritdoc />
    public int? DiscNumber => _fields.DiscNumber;
    /// <inheritdoc />
    public IReadOnlyList<string> Moods { get => _fields.Moods; set => _fields.Moods = value; }
    /// <inheritdoc />
    public int? Year { get => _fields.Year; set => _fields.Year = value; }
    /// <inheritdoc />
    public int? Bpm { get => _fields.Bpm; set => _fields.Bpm = value; }
    /// <inheritdoc />
    public string? Grouping { get => _fields.Grouping; set => _fields.Grouping = value; }
    /// <inheritdoc />
    public string? Comment { get => _fields.Comment; set => _fields.Comment = value; }
    /// <inheritdoc />
    public int? Rating { get => _fields.Rating; set => _fields.Rating = value; }

    /// <inheritdoc />
    public IReadOnlyList<OwnedRating> Ratings => _fields.Ratings;

    /// <inheritdoc />
    public void SetRating(PopmOwner owner, int? popmByte) => _fields.SetRating(owner, popmByte);

    /// <inheritdoc />
    public IReadOnlyList<string> OriginalArtists { get => _fields.OriginalArtists; set => _fields.OriginalArtists = value; }

    /// <inheritdoc />
    public string? OriginalAlbum { get => _fields.OriginalAlbum; set => _fields.OriginalAlbum = value; }

    /// <summary>The text of <c>TDOR</c> in the ID3 chunk, else of the ID3v2.3 frame <c>TORY</c>.</summary>
    public string? OriginalReleaseDate { get => _fields.OriginalReleaseDate; set => _fields.OriginalReleaseDate = value; }

    /// <inheritdoc />
    public IReadOnlyList<RawTagEntry> RawEntries => _fields.RawEntries;

    /// <inheritdoc />
    public IReadOnlyList<InvolvedPerson> InvolvedPeople { get => _fields.InvolvedPeople; set => _fields.InvolvedPeople = value; }
    /// <inheritdoc />
    public IReadOnlyList<MusicianCredit> MusicianCredits { get => _fields.MusicianCredits; set => _fields.MusicianCredits = value; }

    /// <summary>The <c>TKEY</c> frame of the ID3 chunk, read as <see cref="Id3File.InitialKey"/> reads it.</summary>
    public string? InitialKey { get => _fields.InitialKey; set => _fields.InitialKey = value; }

    /// <inheritdoc />
    public Decibels? ReplayGainTrackGain => Id3KeyFrames.Gain(_fields.ReplayGainTrackGain);

    /// <summary>The <c>USLT</c> frame of the ID3 chunk, read as <see cref="Id3File.Lyrics"/> reads it.</summary>
    public string? Lyrics { get => _fields.Lyrics; set => _fields.Lyrics = value; }

    /// <summary>The tag of the ID3 chunk; null when the file has none. A change stays in memory, because the file is read
    /// only.</summary>
    public Id3Tag? Id3Tag => _fields.Id3Tag;

    /// <summary>PCM with the channels and sample size of <c>COMM</c>, since AIFF-C is not read; without a <c>COMM</c>
    /// chunk only the container is known.</summary>
    public SdtsStreamFacts StreamFacts
    {
        get
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            return _streamFacts;
        }
    }

    /// <inheritdoc />
    public FileInfo File => _fileInfo;
    /// <summary>The sample frames of <c>COMM</c> over its sample rate.</summary>
    public TimeSpan Duration { get; }
    /// <summary>Channels times bits per sample times sample rate of <c>COMM</c>, in kbps.</summary>
    public int AudioBitrate { get; }
    /// <inheritdoc />
    public int SampleRate { get; }

    /// <summary>Throws <see cref="SdtsFieldNotSupportedException"/> with <see cref="RefusalReason.ReadOnlyFormat"/> and
    /// writes nothing: SDTS reads AIFF files only.</summary>
    public void Save() =>
        throw new SdtsFieldNotSupportedException(
            Format,
            nameof(Save),
            RefusalReason.ReadOnlyFormat,
            $"'{_fileInfo.FullName}' is an AIFF file, which SDTS reads only; nothing was written.");

    /// <summary>The sound data of the first <c>SSND</c> chunk: from its offset field past the 8-byte sound header to the
    /// end of its declared size. Null when there is no such chunk before the walk ends, the chunk is shorter than its
    /// sound header, its offset leaves no sound, or the file ends before its declared size.</summary>
    public SdtsAudioRange? FindAudioRange()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        return AudioFileBytes.Find(_fileInfo, FindAudioRange);
    }

    /// <inheritdoc />
    public Stream? OpenAudio()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        return AudioFileBytes.Open(_fileInfo, stream => AudioFileBytes.OpenRange(stream, FindAudioRange(stream)));
    }

    /// <inheritdoc />
    public void Dispose() => _isDisposed = true;

    private static SdtsAudioRange? FindAudioRange(FileStream stream)
    {
        Span<byte> soundHeader = stackalloc byte[SoundHeaderBytes];
        if (FileChunks.WalkAiff(stream) is not { } chunks
            || FileChunks.First(chunks, SoundChunk) is not { Size: >= SoundHeaderBytes } sound
            || sound.DataEnd > stream.Length
            || !AudioFileBytes.TryReadAt(stream, sound.DataStart, soundHeader))
        {
            return null;
        }

        long start = sound.DataStart + SoundHeaderBytes + BinaryPrimitives.ReadUInt32BigEndian(soundHeader);
        return start < sound.DataEnd ? new SdtsAudioRange(start, sound.DataEnd) : null;
    }

    /// <summary>An 80-bit IEEE 754 extended-precision number, big-endian, as AIFF stores its sample rate.</summary>
    private static double ReadExtended(ReadOnlySpan<byte> bytes)
    {
        int signAndExponent = BinaryPrimitives.ReadUInt16BigEndian(bytes);
        ulong mantissa = BinaryPrimitives.ReadUInt64BigEndian(bytes[2..]);
        double magnitude = Math.ScaleB(mantissa, (signAndExponent & 0x7FFF) - ExtendedExponentBias - ExtendedMantissaBits);
        return (signAndExponent & 0x8000) != 0 ? -magnitude : magnitude;
    }
}

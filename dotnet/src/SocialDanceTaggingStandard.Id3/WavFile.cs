using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Shared;
using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>
/// A RIFF WAVE file, read only: the fields come from its ID3 chunk (<c>id3 </c>, <c>ID3 </c> or <c>ID32</c>, the first
/// one) and, where that leaves a field empty, from its <see cref="Info"/> items: title <c>INAM</c>, artists <c>ISTR</c>
/// then <c>IART</c>, album artists <c>IART</c>, album <c>DIRC</c> then <c>IPRD</c>, composers <c>IWRI</c>, genres
/// <c>IGNR</c>, comment <c>ICMT</c>, year <c>ICRD</c>. An ID3v2.2 or ID3v2.3 chunk is read as
/// <see cref="LegacyId3TextExtensions"/> restores it. The file is parsed once when opened and not kept open. A set
/// changes only memory, and <see cref="Save"/> throws.
/// </summary>
public sealed class WavFile : ISdtsContainer, ISdtsAudioData, ISdtsStreamFacts, ISdtsKeyAndGain, ISdtsLyrics, ISdtsId3Tagged
{
    private const string FormatChunk = "fmt ";
    private const string DataChunk = "data";
    private const string ListChunk = "LIST";
    private const int ListTypeBytes = 4;
    private const int FormatBytes = 16;
    private const int ExtensibleFormatBytes = 40;
    private const int ChannelsOffset = 2;
    private const int BitsPerSampleOffset = 14;
    private const int SubFormatOffset = 24;
    private const ushort PcmFormat = 1;
    private const ushort IeeeFloatFormat = 3;
    private const ushort ExtensibleFormat = 0xFFFE;
    private const int BitsPerByte = 8;
    private const double BitsPerKilobit = 1000;

    private static readonly string[] Id3Chunks = ["id3 ", "ID3 ", "ID32"];
    private static ReadOnlySpan<byte> InfoList => "INFO"u8;

    private readonly FileInfo _fileInfo;
    private readonly ChunkTagFields _fields;
    private readonly SdtsStreamFacts _streamFacts = SdtsStreamFacts.Unknown with { Container = SdtsAudioContainer.Wav };
    private bool _isDisposed;

    /// <summary>Reads <paramref name="file"/>. A file that is not RIFF WAVE (RIFX and RF64 are not) or whose ID3 chunk
    /// is not an ID3v2 tag throws <see cref="SdtsUnreadableFileException"/>; a locked file throws
    /// <see cref="IOException"/>, as <see cref="ISdtsAudioData"/> tells. A missing <c>fmt </c> chunk leaves the audio properties unknown.</summary>
    public WavFile(FileInfo file)
        : this(file, readsAudioProperties: true)
    {
    }

    private WavFile(FileInfo file, bool readsAudioProperties)
    {
        ArgumentNullException.ThrowIfNull(file);

        _fileInfo = file;
        using FileStream stream = AudioFileBytes.OpenRead(file);
        IReadOnlyList<FileChunk> chunks = FileChunks.WalkWave(stream)
            ?? throw new SdtsUnreadableFileException(file, $"'{file.FullName}' does not start with a RIFF WAVE header.");

        Info = ReadInfo(stream, chunks);
        byte[]? id3 = FileChunks.First(chunks, Id3Chunks) is { } id3Chunk ? FileChunks.ReadData(stream, id3Chunk) : null;
        _fields = new ChunkTagFields(ChunkTagFields.ParseTag(file, id3), Info);
        if (!readsAudioProperties)
        {
            return;
        }

        uint bytesPerSecond = 0;
        if (FileChunks.First(chunks, FormatChunk) is { } format && FileChunks.ReadData(stream, format) is { Length: >= FormatBytes } fmt)
        {
            SampleRate = ClampToInt(BinaryPrimitives.ReadUInt32LittleEndian(fmt.AsSpan(4)));
            bytesPerSecond = BinaryPrimitives.ReadUInt32LittleEndian(fmt.AsSpan(8));
            AudioBitrate = ClampToInt(Math.Round(bytesPerSecond * (double)BitsPerByte / BitsPerKilobit));
            _streamFacts = StreamFactsOf(fmt);
        }

        if (bytesPerSecond > 0 && FileChunks.First(chunks, DataChunk) is { } data)
        {
            Duration = TimeSpan.FromSeconds(data.Size / (double)bytesPerSecond);
        }
    }

    /// <summary>Reads the tags of <paramref name="file"/> like the constructor, without the <c>fmt </c> chunk:
    /// <see cref="Duration"/>, <see cref="AudioBitrate"/> and <see cref="SampleRate"/> are 0 and only the container of the
    /// stream facts is known.</summary>
    public static WavFile OpenTagsOnly(FileInfo file) => new(file, readsAudioProperties: false);

    /// <summary>The items of the first <c>LIST INFO</c> chunk as they were on disk when the file was opened; empty when
    /// it has none.</summary>
    public RiffInfo Info { get; }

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

    /// <summary>The coding of the <c>fmt </c> chunk: format 1 is PCM and 3 IEEE float, also as the sub-format of
    /// <c>WAVE_FORMAT_EXTENSIBLE</c>; any other coding is Unknown with no bits per sample. Without a <c>fmt </c> chunk
    /// only the container is known.</summary>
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
    /// <summary>The declared size of the first <c>data</c> chunk over the bytes per second of <c>fmt </c>.</summary>
    public TimeSpan Duration { get; }
    /// <summary>The bytes per second of <c>fmt </c> in kbps.</summary>
    public int AudioBitrate { get; }
    /// <inheritdoc />
    public int SampleRate { get; }

    /// <summary>Throws <see cref="SdtsFieldNotSupportedException"/> with <see cref="RefusalReason.ReadOnlyFormat"/> and
    /// writes nothing: SDTS reads WAV files only.</summary>
    public void Save() =>
        throw new SdtsFieldNotSupportedException(
            Format,
            nameof(Save),
            RefusalReason.ReadOnlyFormat,
            $"'{_fileInfo.FullName}' is a WAV file, which SDTS reads only; nothing was written.");

    /// <summary>The payload of the first <c>data</c> chunk, without its 8-byte header. Null when there is no such
    /// chunk, it is empty, or the file ends before its declared size.</summary>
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

    private static SdtsAudioRange? FindAudioRange(FileStream stream) =>
        FileChunks.WalkWave(stream) is { } chunks
            && FileChunks.First(chunks, DataChunk) is { Size: > 0 } data
            && data.DataEnd <= stream.Length
            ? new SdtsAudioRange(data.DataStart, data.DataEnd)
            : null;

    /// <summary>The coding of the <c>fmt </c> chunk; for <c>WAVE_FORMAT_EXTENSIBLE</c> the coding its sub-format GUID
    /// names in its first two bytes.</summary>
    private static SdtsStreamFacts StreamFactsOf(byte[] fmt)
    {
        ushort formatTag = BinaryPrimitives.ReadUInt16LittleEndian(fmt);
        ushort coding = formatTag == ExtensibleFormat && fmt.Length >= ExtensibleFormatBytes
            ? BinaryPrimitives.ReadUInt16LittleEndian(fmt.AsSpan(SubFormatOffset))
            : formatTag;
        (SdtsAudioCodec codec, string description) = coding switch
        {
            PcmFormat => (SdtsAudioCodec.Pcm, "PCM Audio"),
            IeeeFloatFormat => (SdtsAudioCodec.IeeeFloat, "PCM Audio in IEEE floating-point format"),
            _ => (SdtsAudioCodec.Unknown, string.Create(CultureInfo.InvariantCulture, $"WAVE format 0x{formatTag:X4}")),
        };
        int channels = BinaryPrimitives.ReadUInt16LittleEndian(fmt.AsSpan(ChannelsOffset));
        int bitsPerSample = BinaryPrimitives.ReadUInt16LittleEndian(fmt.AsSpan(BitsPerSampleOffset));
        return new SdtsStreamFacts(
            codec,
            SdtsAudioContainer.Wav,
            channels > 0 ? channels : null,
            codec is not SdtsAudioCodec.Unknown && bitsPerSample > 0 ? bitsPerSample : null,
            description);
    }

    private static RiffInfo ReadInfo(Stream stream, IEnumerable<FileChunk> chunks)
    {
        foreach (FileChunk chunk in chunks.Where(chunk => chunk.Id == ListChunk))
        {
            byte[] list = FileChunks.ReadData(stream, chunk);
            if (list.AsSpan().StartsWith(InfoList))
            {
                return new RiffInfo(ReadInfoItems(list));
            }
        }

        return RiffInfo.Empty;
    }

    private static List<(RiffInfoId Id, string Value)> ReadInfoItems(byte[] list)
    {
        var items = new List<(RiffInfoId Id, string Value)>();
        int position = ListTypeBytes;
        while (list.Length - position >= FileChunk.HeaderBytes)
        {
            ReadOnlySpan<byte> id = list.AsSpan(position, ListTypeBytes);
            long size = BinaryPrimitives.ReadUInt32LittleEndian(list.AsSpan(position + ListTypeBytes));
            int start = position + FileChunk.HeaderBytes;
            int length = (int)Math.Min(size, list.Length - start);
            if (Ascii.IsValid(id))
            {
                string value = Encoding.UTF8.GetString(list, start, length).TrimEnd('\0');
                items.Add((new RiffInfoId(Encoding.ASCII.GetString(id)), value));
            }

            position = (int)Math.Min(list.Length, start + size + (size & 1));
        }

        return items;
    }

    private static int ClampToInt(double value) => (int)Math.Clamp(value, 0, int.MaxValue);
}

using System.Globalization;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Shared;
using SocialDanceTaggingStandard.Sync;
using TagLib.Ogg;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>
/// The Vorbis comment implementation of <see cref="ISdtsContainer"/>, common to Ogg and FLAC files. Artists, writers, labels, genres, moods and credits are repeated fields, as Vorbis comments define; an <c>SDTS_*</c>
/// value is one field joined with <c>"; "</c>. Reading accepts both forms. Changes stay in memory until <see cref="Save"/>,
/// which also writes every field name in upper case and drops fields without a value.
/// </summary>
public abstract class VorbisCommentFile : ISdtsContainer, ISdtsAudioData, ISdtsStreamFacts, ISdtsKeyAndGain, ISdtsLyrics
{
    private static readonly VorbisFieldName CommentField = new("COMMENT");
    private static readonly VorbisFieldName DescriptionField = new("DESCRIPTION");
    private static readonly VorbisFieldName InitialKeyField = new("INITIALKEY");
    private static readonly VorbisFieldName LyricsField = new("LYRICS");
    private static readonly VorbisFieldName ReplayGainTrackGainField = new("REPLAYGAIN_TRACK_GAIN");

    private readonly TagLib.File _file;
    private readonly XiphComment _comment;
    private readonly IReadOnlyList<VorbisFieldName> _fieldNamesAsRead;
    private readonly CreditFields _credits;
    private bool _isDisposed;

    private protected VorbisCommentFile(FileInfo file, Func<FileInfo, TagLib.File> open)
    {
        ArgumentNullException.ThrowIfNull(file);

        File = file;
        _file = open(file);
        if (_file.GetTag(TagLib.TagTypes.Xiph, create: false) is not XiphComment comment)
        {
            _file.Dispose();
            throw new SdtsUnreadableFileException(file, $"'{file.FullName}' has no Vorbis comment header.");
        }

        _comment = comment;
        _fieldNamesAsRead = [.. FieldNames()];
        UserText = new VorbisFieldSource(this);
        Comments = new SingleCommentSource(this);
        _credits = new CreditFields(
            name => ReadField(new VorbisFieldName(name.Value)),
            (name, values) => WriteField(new VorbisFieldName(name.Value), values));
    }

    /// <summary>Every Vorbis comment field, keyed by name: the home of <c>SDTS_*</c>, private keys and the columns of
    /// MediaMonkey. It is an <see cref="ISdtsKeyedSource"/>.</summary>
    public ISdtsSource UserText { get; }

    /// <summary>The <c>COMMENT</c> field, under the empty key. Writing a comment with a description throws
    /// <see cref="NotSupportedException"/>.</summary>
    public ISdtsSource Comments { get; }

    /// <inheritdoc />
    public string? Title { get => ReadJoined(VorbisFields.Title); set => WriteSingle(VorbisFields.Title, value); }

    /// <inheritdoc />
    public IReadOnlyList<string> Artists
    {
        get => MultiValueText.Split(ReadField(VorbisFields.Artist));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            WriteField(VorbisFields.Artist, value);
        }
    }

    /// <inheritdoc />
    public string? Album { get => ReadJoined(VorbisFields.Album); set => WriteSingle(VorbisFields.Album, value); }

    /// <inheritdoc />
    public IReadOnlyList<string> AlbumArtists
    {
        get => MultiValueText.Split(ReadField(VorbisFields.AlbumArtist));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            WriteField(VorbisFields.AlbumArtist, value);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Composers
    {
        get => MultiValueText.Split(ReadField(VorbisFields.Composer));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            WriteField(VorbisFields.Composer, value);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Lyricists
    {
        get => MultiValueText.Split(ReadField(VorbisFields.Lyricist));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            WriteField(VorbisFields.Lyricist, value);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> LyricLanguages
    {
        get => MultiValueText.Split(ReadField(VorbisFields.LyricLanguage));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            WriteField(VorbisFields.LyricLanguage, value);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Labels
    {
        get => MultiValueText.Split(ReadField(VorbisFields.Label));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            WriteField(VorbisFields.Label, value);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Genres
    {
        get => MultiValueText.Split(ReadField(VorbisFields.Genre));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            WriteField(VorbisFields.Genre, value.Distinct(StringComparer.Ordinal));
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Moods
    {
        get => MultiValueText.Split(ReadField(VorbisFields.Mood));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            WriteField(VorbisFields.Mood, value);
        }
    }

    /// <summary>Release year, the first four digits of <c>DATE</c>. Writing the year the file already has keeps a full
    /// date.</summary>
    public int? Year
    {
        get => TagText.ParseYear(ReadFirst(VorbisFields.Year));
        set
        {
            if (value is null || value != Year)
            {
                WriteSingle(VorbisFields.Year, TagText.FormatPositive(value));
            }
        }
    }

    /// <summary>Beats per minute. A fractional <c>BPM</c> reads as the nearest integer.</summary>
    public int? Bpm
    {
        get => double.TryParse(ReadFirst(VorbisFields.Bpm), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double bpm)
            && Math.Round(bpm, MidpointRounding.AwayFromZero) is >= 1 and <= int.MaxValue and var rounded
                ? (int)rounded
                : null;
        set => WriteSingle(VorbisFields.Bpm, TagText.FormatPositive(value));
    }

    /// <inheritdoc />
    public string? Grouping { get => ReadJoined(VorbisFields.Grouping); set => WriteSingle(VorbisFields.Grouping, value); }

    /// <inheritdoc />
    public string? Comment { get => ReadJoined(CommentField); set => WriteSingle(CommentField, value); }

    /// <summary><see cref="Comment"/> when it is not blank, else the first non-blank <c>DESCRIPTION</c> field, which
    /// ffmpeg writes in place of <c>COMMENT</c>; null when neither has text. Read only: a set of
    /// <see cref="Comment"/> leaves <c>DESCRIPTION</c> as it is.</summary>
    public string? CommentOrDescription =>
        Comment is { } comment && !string.IsNullOrWhiteSpace(comment) ? comment : FirstNonBlank(DescriptionField);

    /// <summary>The <c>INITIALKEY</c> field; several fields read joined with <c>"; "</c>. A set writes only that field.</summary>
    public string? InitialKey
    {
        get => ReadJoined(InitialKeyField) ?? InitialKeyOfOtherTags;
        set => WriteSingle(InitialKeyField, NullIfBlank(value));
    }

    /// <inheritdoc />
    public Decibels? ReplayGainTrackGain => Id3KeyFrames.Gain(FirstNonBlank(ReplayGainTrackGainField) ?? ReplayGainTrackGainOfOtherTags);

    /// <summary>The <c>LYRICS</c> field; several fields read joined with <c>"; "</c>. A set writes only that field.</summary>
    public string? Lyrics
    {
        get => ReadJoined(LyricsField) ?? LyricsOfOtherTags;
        set => WriteSingle(LyricsField, NullIfBlank(value));
    }

    /// <inheritdoc />
    public SdtsStreamFacts StreamFacts
    {
        get
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            return TagLibStreamFacts.Of(_file);
        }
    }

    /// <summary>
    /// The rating as a POPM byte, as on every container. The <c>RATING</c> field holds half-star steps on a 0-100
    /// scale, so a byte between two steps reads back as the byte of the nearest step (<see cref="PopmRating"/>).
    /// Unrated (0 or null) removes the field. A value from 1 to 5 was written by a tool that counts whole stars and
    /// reads as that many stars.
    /// </summary>
    public int? Rating
    {
        get => ReadFirst(VorbisFields.Rating) is { } rating
            ? TagText.ParseWholeStars(rating) ?? TagText.ParseRating(rating)
            : null;
        set => WriteSingle(VorbisFields.Rating, TagText.FormatRating(value));
    }

    /// <inheritdoc />
    public IReadOnlyList<InvolvedPerson> InvolvedPeople
    {
        get => _credits.ReadInvolvedPeople();
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _credits.WriteInvolvedPeople(value);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<MusicianCredit> MusicianCredits
    {
        get => _credits.ReadMusicians();
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _credits.WriteMusicians(value);
        }
    }

    /// <inheritdoc />
    public FileInfo File { get; }

    /// <inheritdoc />
    public TimeSpan Duration => _file.Properties?.Duration ?? TimeSpan.Zero;

    /// <inheritdoc />
    public virtual int AudioBitrate => _file.Properties?.AudioBitrate ?? 0;

    /// <inheritdoc />
    public int SampleRate => _file.Properties?.AudioSampleRate ?? 0;

    /// <inheritdoc />
    public void Save() => _file.SaveKeepingMusicianCredits();

    /// <inheritdoc />
    public SdtsAudioRange? FindAudioRange()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        return AudioFileBytes.Find(File, FindAudioRange);
    }

    /// <inheritdoc />
    public Stream? OpenAudio()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        return AudioFileBytes.Open(File, OpenAudio);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _isDisposed = true;
        _file.Dispose();
        GC.SuppressFinalize(this);
    }

    private protected abstract SdtsAudioRange? FindAudioRange(FileStream stream);

    /// <summary>A stream that owns <paramref name="stream"/>, or null after disposing it.</summary>
    private protected abstract Stream? OpenAudio(FileStream stream);

    /// <summary>The ReplayGain track gain of a tag other than the Vorbis comments, read when they have none.</summary>
    private protected virtual string? ReplayGainTrackGainOfOtherTags => null;

    /// <summary>The key of a tag other than the Vorbis comments, read when they have none.</summary>
    private protected virtual string? InitialKeyOfOtherTags => null;

    /// <summary>The lyrics of a tag other than the Vorbis comments, read when they have none.</summary>
    private protected virtual string? LyricsOfOtherTags => null;

    private protected TagLib.File TagFile => _file;

    private protected long AudioLength => _file.InvariantEndPosition - _file.InvariantStartPosition;

    /// <summary>The field names as the file was read, then the names added since, each once.</summary>
    internal IEnumerable<VorbisFieldName> FieldNamesInFileOrder() =>
        _fieldNamesAsRead.Concat(FieldNames()).DistinctBy(name => name.Value, StringComparer.OrdinalIgnoreCase);

    internal IReadOnlyList<string> ReadField(VorbisFieldName name) =>
        [.. _comment.GetField(name.Value).Where(value => value.Length > 0)];

    internal void WriteField(VorbisFieldName name, IEnumerable<string> values) =>
        _comment.SetField(name.Value, [.. values]);

    // TagLib keeps the fields in a dictionary, whose order is only the order of reading until a field is removed.
    private IEnumerable<VorbisFieldName> FieldNames() => _comment.Select(name => new VorbisFieldName(name));

    private string? ReadFirst(VorbisFieldName name) => ReadField(name) is [var first, ..] ? first : null;

    private string? FirstNonBlank(VorbisFieldName name) => ReadField(name).FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    // A write replaces every repetition of the field, so the caller has to see them all.
    private string? ReadJoined(VorbisFieldName name) =>
        MultiValueText.JoinOrNull([.. ReadField(name).Distinct(StringComparer.Ordinal)]);

    private void WriteSingle(VorbisFieldName name, string? value) =>
        WriteField(name, string.IsNullOrEmpty(value) ? [] : [value]);
}

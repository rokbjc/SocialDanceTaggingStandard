using System.Globalization;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Shared;
using SocialDanceTaggingStandard.Sync;
using TagLib.Ogg;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>
/// The Vorbis comment implementation of <see cref="ISdtsContainer"/> for Ogg files (<c>.opus</c>, <c>.ogg</c>).
/// Artists, album artists, genres and moods are repeated fields, as Vorbis comments define; an <c>SDTS_*</c> value is
/// one field joined with <c>"; "</c>. Reading accepts both forms. Changes stay in memory until <see cref="Save"/>,
/// which also writes every field name in upper case and drops fields without a value.
/// </summary>
public sealed class OggFile : ISdtsContainer
{
    private const int BitsPerByte = 8;

    private static readonly VorbisFieldName AlbumArtistField = new("ALBUMARTIST");
    private static readonly VorbisFieldName CommentField = new("COMMENT");

    private readonly OggTagFile _file;
    private readonly XiphComment _comment;

    /// <summary>Opens <paramref name="file"/> for tag reading and writing.</summary>
    public OggFile(FileInfo file)
    {
        ArgumentNullException.ThrowIfNull(file);

        File = file;
        _file = new OggTagFile(file);
        _comment = _file.GetTag(TagLib.TagTypes.Xiph, create: false) as XiphComment
            ?? throw new InvalidOperationException($"'{file.FullName}' has no Vorbis comment header.");
        UserText = new VorbisFieldSource(this);
        Comments = new SingleCommentSource(this);
    }

    /// <summary>Every Vorbis comment field, keyed by name: the home of <c>SDTS_*</c>, private keys and the columns of
    /// MediaMonkey.</summary>
    public ISdtsSource UserText { get; }

    /// <summary>The <c>COMMENT</c> field, under the empty key. Writing a comment with a description throws
    /// <see cref="NotSupportedException"/>.</summary>
    public ISdtsSource Comments { get; }

    /// <inheritdoc />
    public string? Title { get => ReadFirst(VorbisFields.Title); set => WriteSingle(VorbisFields.Title, value); }

    /// <inheritdoc />
    public IReadOnlyList<string> Artists
    {
        get => TagText.Split(ReadField(VorbisFields.Artist));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            WriteField(VorbisFields.Artist, value);
        }
    }

    /// <inheritdoc />
    public string? Album { get => ReadFirst(VorbisFields.Album); set => WriteSingle(VorbisFields.Album, value); }

    /// <inheritdoc />
    public IReadOnlyList<string> AlbumArtists
    {
        get => TagText.Split(ReadField(AlbumArtistField));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            WriteField(AlbumArtistField, value);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Genres
    {
        get => TagText.Split(ReadField(VorbisFields.Genre));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            WriteField(VorbisFields.Genre, value.Distinct(StringComparer.Ordinal));
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Moods
    {
        get => TagText.Split(ReadField(VorbisFields.Mood));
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
    public string? Grouping { get => ReadFirst(VorbisFields.Grouping); set => WriteSingle(VorbisFields.Grouping, value); }

    /// <inheritdoc />
    public string? Comment { get => ReadFirst(CommentField); set => WriteSingle(CommentField, value); }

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

    /// <summary>Always empty: SDTS defines no Vorbis comment field for involved people. Writing a credit throws
    /// <see cref="NotSupportedException"/>.</summary>
    public IReadOnlyList<InvolvedPerson> InvolvedPeople
    {
        get => [];
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            TagText.RejectCredits(value, File);
        }
    }

    /// <summary>Always empty: SDTS defines no Vorbis comment field for musician credits. Writing a credit throws
    /// <see cref="NotSupportedException"/>.</summary>
    public IReadOnlyList<MusicianCredit> MusicianCredits
    {
        get => [];
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            TagText.RejectCredits(value, File);
        }
    }

    /// <inheritdoc />
    public FileInfo File { get; }

    /// <inheritdoc />
    public TimeSpan Duration => _file.Properties?.Duration ?? TimeSpan.Zero;

    /// <summary>The bitrate in kbps. Opus headers do not state one, so for Opus it is the average over the audio
    /// pages.</summary>
    public int AudioBitrate => _file.Properties?.AudioBitrate is > 0 and var stated ? stated : AverageBitrate;

    /// <inheritdoc />
    public int SampleRate => _file.Properties?.AudioSampleRate ?? 0;

    /// <inheritdoc />
    public void Save() => _file.Save();

    /// <inheritdoc />
    public void Dispose() => _file.Dispose();

    internal IReadOnlyList<string> ReadField(VorbisFieldName name) =>
        [.. _comment.GetField(name.Value).Where(value => value.Length > 0)];

    internal void WriteField(VorbisFieldName name, IEnumerable<string> values) =>
        _comment.SetField(name.Value, [.. values]);

    private int AverageBitrate => Duration > TimeSpan.Zero
        ? (int)Math.Round((_file.InvariantEndPosition - _file.InvariantStartPosition) * BitsPerByte / Duration.TotalMilliseconds)
        : 0;

    private string? ReadFirst(VorbisFieldName name) => ReadField(name) is [var first, ..] ? first : null;

    private void WriteSingle(VorbisFieldName name, string? value) =>
        WriteField(name, string.IsNullOrEmpty(value) ? [] : [value]);
}

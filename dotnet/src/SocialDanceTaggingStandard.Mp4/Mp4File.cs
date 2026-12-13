using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Shared;
using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.Mp4;

/// <summary>
/// The MP4 implementation of <see cref="ISdtsContainer"/> (<c>.m4a</c>, <c>.m4b</c>, <c>.mp4</c>). Every value goes to
/// exactly one <c>data</c> atom, because some tools keep only the first one. Changes stay in memory until
/// <see cref="Save"/>.
/// </summary>
public sealed class Mp4File : ISdtsContainer
{
    private static readonly Mp4AtomType AlbumArtistAtom = new("aART");
    private static readonly Mp4AtomType CommentAtom = new("©cmt");
    private static readonly Mp4AtomType NumericGenreAtom = new("gnre");

    private Mp4TagFile? _file;
    private bool _isDisposed;

    /// <summary>Opens <paramref name="file"/> for tag reading and writing.</summary>
    public Mp4File(FileInfo file)
    {
        ArgumentNullException.ThrowIfNull(file);

        File = file;
        _file = new Mp4TagFile(file);
        UserText = new Mp4FreeformSource(this);
        Comments = new SingleCommentSource(this);
    }

    internal Mp4ItemList Items => Opened.Items;

    private Mp4TagFile Opened
    {
        get
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            return _file ??= new Mp4TagFile(File);
        }
    }

    /// <summary>The freeform atoms <c>----:com.apple.iTunes:NAME</c>, keyed by name: the home of <c>SDTS_*</c>,
    /// private keys and the columns of MediaMonkey.</summary>
    public ISdtsSource UserText { get; }

    /// <summary>The single MP4 comment, under the empty key. Writing a comment with a description throws
    /// <see cref="NotSupportedException"/>.</summary>
    public ISdtsSource Comments { get; }

    /// <inheritdoc />
    public string? Title { get => ReadFirst(Mp4Atoms.Title); set => Items.WriteText(Mp4Atoms.Title, value); }

    /// <inheritdoc />
    public IReadOnlyList<string> Artists
    {
        get => TagText.Split(Items.ReadText(Mp4Atoms.Artist));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Items.WriteText(Mp4Atoms.Artist, TagText.Join(value));
        }
    }

    /// <inheritdoc />
    public string? Album { get => ReadFirst(Mp4Atoms.Album); set => Items.WriteText(Mp4Atoms.Album, value); }

    /// <inheritdoc />
    public IReadOnlyList<string> AlbumArtists
    {
        get => TagText.Split(Items.ReadText(AlbumArtistAtom));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Items.WriteText(AlbumArtistAtom, TagText.Join(value));
        }
    }

    /// <summary>Genre values (<c>©gen</c>). A file with only the numeric <c>gnre</c> atom returns the name of that
    /// genre; writing removes <c>gnre</c>.</summary>
    public IReadOnlyList<string> Genres
    {
        get => TagText.Split(Items.ReadText(Mp4Atoms.Genre)) is { Count: > 0 } genres ? genres : ReadNumericGenre();
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Items.Remove(NumericGenreAtom);
            Items.WriteText(Mp4Atoms.Genre, TagText.Join(value.Distinct(StringComparer.Ordinal)));
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Moods
    {
        get => TagText.Split(Items.ReadText(Mp4Atoms.Mood));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Items.WriteText(Mp4Atoms.Mood, TagText.Join(value));
        }
    }

    /// <summary>Release year, the first four digits of <c>©day</c>. Writing the year the file already has keeps a
    /// full date.</summary>
    public int? Year
    {
        get => TagText.ParseYear(ReadFirst(Mp4Atoms.Year));
        set
        {
            if (value is null || value != Year)
            {
                Items.WriteText(Mp4Atoms.Year, TagText.FormatPositive(value));
            }
        }
    }

    /// <inheritdoc />
    public int? Bpm
    {
        get => Items.ReadInteger(Mp4Atoms.Bpm) is > 0 and <= ushort.MaxValue and var bpm ? (int)bpm : null;
        set
        {
            if (value is > ushort.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "The tmpo atom holds at most 65535.");
            }

            Items.WriteInteger(Mp4Atoms.Bpm, value is > 0 ? (ushort)value.Value : null);
        }
    }

    /// <inheritdoc />
    public string? Grouping { get => ReadFirst(Mp4Atoms.Grouping); set => Items.WriteText(Mp4Atoms.Grouping, value); }

    /// <inheritdoc />
    public string? Comment { get => ReadFirst(CommentAtom); set => Items.WriteText(CommentAtom, value); }

    /// <summary>
    /// The rating as a POPM byte, as on every container. The <c>rate</c> atom holds half-star steps, so a byte
    /// between two steps reads back as the byte of the nearest step (<see cref="PopmRating"/>). Unrated (0 or
    /// null) removes the atom.
    /// </summary>
    public int? Rating
    {
        get => TagText.ParseRating(ReadFirst(Mp4Atoms.Rating));
        set => Items.WriteText(Mp4Atoms.Rating, TagText.FormatRating(value));
    }

    /// <summary>Always empty: SDTS defines no MP4 atom for involved people. Writing a credit throws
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

    /// <summary>Always empty: SDTS defines no MP4 atom for musician credits. Writing a credit throws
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
    public TimeSpan Duration => Opened.Properties?.Duration ?? TimeSpan.Zero;

    /// <inheritdoc />
    public int AudioBitrate => Opened.Properties?.AudioBitrate ?? 0;

    /// <inheritdoc />
    public int SampleRate => Opened.Properties?.AudioSampleRate ?? 0;

    /// <summary>Writes the tags to the file. A fragmented file throws <see cref="NotSupportedException"/>, because
    /// moving its audio would break playback; remux it to a plain MP4 first.</summary>
    public void Save()
    {
        Mp4TagFile file = Opened;
        if (file.IsFragmented)
        {
            throw new NotSupportedException(
                $"'{File.FullName}' is a fragmented MP4; its tags cannot be written. Remux it first (for example ffmpeg -c copy).");
        }

        file.Save();

        // TagLib keeps the box positions from the time of reading, so a second save would damage the file. The next
        // access opens it again.
        _file = null;
        file.Dispose();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _isDisposed = true;
        _file?.Dispose();
    }

    private string? ReadFirst(Mp4AtomType type) => Items.ReadText(type) is [var first, ..] ? first : null;

    private IReadOnlyList<string> ReadNumericGenre() =>
        Items.ReadInteger(NumericGenreAtom) is > 0 and <= byte.MaxValue and var number
        && TagLib.Genres.IndexToAudio((byte)(number - 1)) is { } genre
            ? [genre]
            : [];
}

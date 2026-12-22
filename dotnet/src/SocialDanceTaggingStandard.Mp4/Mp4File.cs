using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Shared;
using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.Mp4;

/// <summary>
/// The MP4 implementation of <see cref="ISdtsContainer"/> (<c>.m4a</c>, <c>.m4b</c>, <c>.mp4</c>). Every value goes to
/// exactly one <c>data</c> atom, joined with <c>"; "</c>, because some tools keep only the first one; only
/// <see cref="ISdtsListSource.SetValues"/> on <see cref="UserText"/> writes one <c>data</c> atom per value. Changes stay in
/// memory until <see cref="Save()"/>.
/// </summary>
public sealed class Mp4File : ISdtsContainer, ISdtsAudioData, ISdtsStreamFacts, ISdtsKeyAndGain, ISdtsLyrics
{
    private static readonly Mp4AtomType CommentAtom = new("©cmt");
    private static readonly Mp4AtomType NumericGenreAtom = new("gnre");
    private static readonly Mp4AtomType LyricsAtom = new("©lyr");
    private static readonly Mp4AtomType TrackNumberAtom = new("trkn");
    private static readonly Mp4AtomType DiscNumberAtom = new("disk");
    private static readonly Mp4FreeformName ReplayGainTrackGainName = new("REPLAYGAIN_TRACK_GAIN");

    private readonly CreditFields _credits;
    private readonly TagLib.ReadStyle _style;
    private Mp4TagFile? _file;
    private bool _isDisposed;

    /// <summary>Opens <paramref name="file"/> for tag reading and writing. Bytes that are not an MP4 file throw
    /// <see cref="SdtsUnreadableFileException"/>; a locked file throws <see cref="IOException"/>, as
    /// <see cref="ISdtsAudioData"/> tells.</summary>
    public Mp4File(FileInfo file)
        : this(file, TagLib.ReadStyle.Average)
    {
    }

    private Mp4File(FileInfo file, TagLib.ReadStyle style)
    {
        ArgumentNullException.ThrowIfNull(file);

        File = file;
        _style = style;
        _file = Mp4TagFile.Open(file, style);
        Capabilities = _file.PossiblyCorrupt ? ContainerCapabilities.ReadOnly(TagFormat.Mp4) : ContainerCapabilities.Writable(TagFormat.Mp4);
        UserText = new Mp4FreeformSource(this);
        Comments = new SingleCommentSource(this);
        _credits = new CreditFields(
            name => Items.ReadText(new Mp4FreeformName(name.Value)),
            (name, values) => Items.WriteText(new Mp4FreeformName(name.Value), MultiValueText.JoinOrNull(values)));
    }

    internal Mp4ItemList Items => Opened.Items;

    private Mp4TagFile Opened
    {
        get
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            return _file ??= Mp4TagFile.Open(File, _style);
        }
    }

    /// <summary>Opens <paramref name="file"/> like the constructor, but without reading the audio track: the tags are
    /// read and can be saved, <see cref="Duration"/>, <see cref="AudioBitrate"/> and <see cref="SampleRate"/> are 0 and the
    /// codec of the stream facts is unknown.</summary>
    public static Mp4File OpenTagsOnly(FileInfo file) => new(file, TagLib.ReadStyle.None);

    /// <inheritdoc />
    public TagFormat Format => TagFormat.Mp4;

    /// <inheritdoc />
    public ContainerCapabilities Capabilities { get; }

    /// <summary>The freeform atoms <c>----:com.apple.iTunes:NAME</c>, keyed by name: the home of <c>SDTS_*</c>,
    /// private keys and the columns of MediaMonkey. A list is one atom with one <c>data</c> atom per value, empty values
    /// included; no values is one empty <c>data</c> atom, and a list of only empty values throws
    /// <see cref="SdtsFieldNotSupportedException"/>. A key also reads a name in another case when no atom has the exact
    /// name, and a write replaces every case variant.</summary>
    public ISdtsListSource UserText { get; }

    /// <summary>The single MP4 comment, under the empty key. Writing a comment with a description throws
    /// <see cref="NotSupportedException"/>.</summary>
    public ISdtsSource Comments { get; }

    /// <inheritdoc />
    public string? Title { get => ReadJoined(Mp4Atoms.Title); set => Items.WriteText(Mp4Atoms.Title, value); }

    /// <inheritdoc />
    public IReadOnlyList<string> Artists
    {
        get => MultiValueText.Split(Items.ReadText(Mp4Atoms.Artist));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Items.WriteText(Mp4Atoms.Artist, MultiValueText.Join(value));
        }
    }

    /// <inheritdoc />
    public string? Album { get => ReadJoined(Mp4Atoms.Album); set => Items.WriteText(Mp4Atoms.Album, value); }

    /// <inheritdoc />
    public IReadOnlyList<string> AlbumArtists
    {
        get => MultiValueText.Split(Items.ReadText(Mp4Atoms.AlbumArtist));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Items.WriteText(Mp4Atoms.AlbumArtist, MultiValueText.Join(value));
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Composers
    {
        get => MultiValueText.Split(Items.ReadText(Mp4Atoms.Composer));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Items.WriteText(Mp4Atoms.Composer, MultiValueText.Join(value));
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Lyricists
    {
        get => MultiValueText.Split(Items.ReadText(Mp4Atoms.Lyricist));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Items.WriteText(Mp4Atoms.Lyricist, MultiValueText.Join(value));
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> LyricLanguages
    {
        get => MultiValueText.Split(Items.ReadText(Mp4Atoms.LyricLanguage));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Items.WriteText(Mp4Atoms.LyricLanguage, MultiValueText.Join(value));
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Labels
    {
        get => MultiValueText.Split(Items.ReadText(Mp4Atoms.Label));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Items.WriteText(Mp4Atoms.Label, MultiValueText.Join(value));
        }
    }

    /// <summary>Genre values (<c>©gen</c>). A file with only the numeric <c>gnre</c> atom returns the name of that
    /// genre; writing removes <c>gnre</c>.</summary>
    public IReadOnlyList<string> Genres
    {
        get => MultiValueText.Split(Items.ReadText(Mp4Atoms.Genre)) is { Count: > 0 } genres ? genres : ReadNumericGenre();
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Items.Remove(NumericGenreAtom);
            Items.WriteText(Mp4Atoms.Genre, MultiValueText.Join(value.Distinct(StringComparer.Ordinal)));
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Moods
    {
        get => MultiValueText.Split(Items.ReadText(Mp4Atoms.Mood));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Items.WriteText(Mp4Atoms.Mood, MultiValueText.Join(value));
        }
    }

    /// <inheritdoc />
    public int? TrackNumber => Items.ReadIndex(TrackNumberAtom);

    /// <inheritdoc />
    public int? DiscNumber => Items.ReadIndex(DiscNumberAtom);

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
    public string? Grouping { get => ReadJoined(Mp4Atoms.Grouping); set => Items.WriteText(Mp4Atoms.Grouping, value); }

    /// <inheritdoc />
    public string? Comment { get => ReadJoined(CommentAtom); set => Items.WriteText(CommentAtom, value); }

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

    /// <inheritdoc />
    /// <summary>The rating of <see cref="PopmOwner.Default"/>, the only owner the <c>rate</c> atom keeps.</summary>
    public IReadOnlyList<OwnedRating> Ratings =>
        Rating is { } rating ? [new OwnedRating(PopmOwner.Default, rating, SourceKey.Mp4Atom(Mp4Atoms.Rating.Value))] : [];

    /// <summary>Sets <see cref="Rating"/>. Any owner other than <see cref="PopmOwner.Default"/> throws
    /// <see cref="SdtsFieldNotSupportedException"/> with <see cref="RefusalReason.ValueNotRepresentable"/>.</summary>
    public void SetRating(PopmOwner owner, int? popmByte)
    {
        if (owner != PopmOwner.Default)
        {
            throw new SdtsFieldNotSupportedException(Format, FieldIds.Rating, RefusalReason.ValueNotRepresentable);
        }

        Rating = popmByte;
    }

    /// <summary>The freeform atom <c>ORIGINAL ARTIST</c>, or else <c>ORIGINALARTIST</c>, names
    /// matched ignoring case. A set writes <c>ORIGINAL ARTIST</c> and removes the other spelling.</summary>
    public IReadOnlyList<string> OriginalArtists
    {
        get => MultiValueText.Split(ReadOriginal(Mp4Atoms.OriginalArtist, Mp4Atoms.OriginalArtistReadAliases));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            WriteOriginal(Mp4Atoms.OriginalArtist, Mp4Atoms.OriginalArtistReadAliases, MultiValueText.Join(value));
        }
    }

    /// <summary>The freeform atom <c>ORIGINAL ALBUM</c>, or else <c>ORIGINALALBUM</c>, as
    /// <see cref="OriginalArtists"/>. MediaMonkey writes the original title there.</summary>
    public string? OriginalAlbum
    {
        get => ReadJoined(ReadOriginal(Mp4Atoms.OriginalAlbum, Mp4Atoms.OriginalAlbumReadAliases));
        set => WriteOriginal(Mp4Atoms.OriginalAlbum, Mp4Atoms.OriginalAlbumReadAliases, value);
    }

    /// <summary>The freeform atom <c>ORIGINAL DATE</c>, or else <c>ORIGINALDATE</c>, as <see cref="OriginalArtists"/>;
    /// the first value.</summary>
    public string? OriginalReleaseDate
    {
        get => ReadOriginal(Mp4Atoms.OriginalReleaseDate, Mp4Atoms.OriginalReleaseDateReadAliases) is [var first, ..] ? first : null;
        set => WriteOriginal(Mp4Atoms.OriginalReleaseDate, Mp4Atoms.OriginalReleaseDateReadAliases, value);
    }

    /// <summary>Every atom of the item list in file order. A text <c>data</c> atom gives one value, an empty one
    /// included; an atom with any other <c>data</c> atom (a cover, <c>trkn</c>, <c>tmpo</c>) also gives its body, the
    /// child boxes after its header, as <see cref="RawTagEntry.Binary"/>.</summary>
    public IReadOnlyList<RawTagEntry> RawEntries => Items.RawEntries(CommentAtom);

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

    /// <summary>The freeform atom <c>initialkey</c>, its name matched ignoring case, as TagLib matches it; several data
    /// atoms read joined with <c>"; "</c>. A set writes the name in lower case, as TagLib does.</summary>
    public string? InitialKey
    {
        get => ReadJoined(Items.ReadTextIgnoringCase(Mp4Atoms.Key));
        set => Items.WriteTextIgnoringCase(Mp4Atoms.Key, string.IsNullOrWhiteSpace(value) ? null : value);
    }

    /// <inheritdoc />
    public Decibels? ReplayGainTrackGain =>
        Id3KeyFrames.Gain(Items.ReadTextIgnoringCase(ReplayGainTrackGainName).FirstOrDefault(text => !string.IsNullOrWhiteSpace(text)));

    /// <summary>The <c>©lyr</c> atom; several data atoms read joined with <c>"; "</c>.</summary>
    public string? Lyrics
    {
        get => ReadJoined(LyricsAtom);
        set => Items.WriteText(LyricsAtom, string.IsNullOrWhiteSpace(value) ? null : value);
    }

    /// <summary>The audio sample entry of the movie: <c>alac</c> is ALAC with its sample size; <c>mp4a</c> is AAC or
    /// MP3 by the object type of its <c>esds</c> descriptor, and AAC without one. Read from the file as it was opened
    /// or last saved.</summary>
    public SdtsStreamFacts StreamFacts => TagLibStreamFacts.Of(Opened);

    /// <inheritdoc />
    public FileInfo File { get; }

    /// <inheritdoc />
    public TimeSpan Duration => Opened.Properties?.Duration ?? TimeSpan.Zero;

    /// <inheritdoc />
    public int AudioBitrate => Opened.Properties?.AudioBitrate ?? 0;

    /// <inheritdoc />
    public int SampleRate => Opened.Properties?.AudioSampleRate ?? 0;

    /// <summary>True when the file holds a movie fragment (<c>moof</c>) box at its top level. <see cref="Save()"/> then
    /// also moves the absolute offsets of the fragments, and <see cref="FindAudioRange"/> returns null.</summary>
    public bool IsFragmented => Opened.IsFragmented;

    /// <summary>
    /// Writes the tags to the file, holding it exclusively while it writes. A file that TagLib# read as possibly corrupt
    /// (<see cref="Capabilities"/> not writable) is refused with <see cref="SdtsUnreadableFileException"/> before anything
    /// is written. When the movie box changes size, a fragmented
    /// file also gets every <c>tfhd</c> base data offset and <c>tfra</c> fragment offset moved with the box its data or
    /// fragment lies in. A fragmented file whose offsets cannot be kept is refused before anything is written:
    /// <see cref="SdtsUnreadableFileException"/> for boxes or offsets that do not fit the file,
    /// <see cref="NotSupportedException"/> for a layout the move does not cover (not exactly one movie box, a <c>sidx</c>
    /// before it, an offset or fragment data in it, the data of one track fragment on both sides of it, a tag list in a
    /// <c>udta</c> outside it). When a moved offset does not fit its field (a 32-bit <c>tfra</c> offset), the save is
    /// undone and <see cref="NotSupportedException"/> follows, the file as it was. <see cref="InvalidOperationException"/>
    /// means that TagLib changed a top-level box other than the movie box: the tags are written and the fragment offsets
    /// are not, so the file may not play. No layout that passes the checks above is known to reach it with TagLib# 2.3.0.
    /// After a refusal before writing, the changes stay in memory; once writing has started, the next access reads the
    /// file again.
    /// </summary>
    public void Save() => Save(Mp4FragmentOffsets.NarrowOffsetLimit);

    /// <summary><see cref="Save()"/> with a lower limit for a 32-bit <c>tfra</c> offset, so that a test reaches the
    /// limit without a 4 GiB file.</summary>
    internal void Save(long narrowOffsetLimit)
    {
        Mp4TagFile file = Opened;
        try
        {
            file.SaveTags(narrowOffsetLimit);
        }
        finally
        {
            if (file.HasStartedWriting)
            {
                _file = null;
                file.Dispose();
            }
        }
    }

    /// <summary>The whole <c>mdat</c> box, header included. Null for a file with more than one <c>mdat</c> box and for a
    /// fragmented file, whose audio is spread over several boxes.</summary>
    public SdtsAudioRange? FindAudioRange()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        return AudioFileBytes.Find(File, stream => Mp4AudioLayout.Find(File, stream));
    }

    /// <inheritdoc />
    public Stream? OpenAudio()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        return AudioFileBytes.Open(File, stream => AudioFileBytes.OpenRange(stream, Mp4AudioLayout.Find(File, stream)));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _isDisposed = true;
        _file?.Dispose();
    }

    // A write replaces every data atom, so the caller has to see them all.
    private string? ReadJoined(Mp4AtomType type) => ReadJoined(Items.ReadText(type));

    private static string? ReadJoined(IReadOnlyList<string> values) =>
        MultiValueText.JoinOrNull([.. values.Distinct(StringComparer.Ordinal)]);

    private IReadOnlyList<string> ReadOriginal(Mp4FreeformName home, IReadOnlyList<Mp4FreeformName> aliases) =>
        aliases.Prepend(home).Select(Items.ReadTextIgnoringCase).FirstOrDefault(values => values.Count > 0) ?? [];

    private void WriteOriginal(Mp4FreeformName home, IReadOnlyList<Mp4FreeformName> aliases, string? value)
    {
        foreach (Mp4FreeformName alias in aliases)
        {
            Items.WriteTextIgnoringCase(alias, null);
        }

        Items.WriteTextIgnoringCase(home, string.IsNullOrWhiteSpace(value) ? null : value);
    }

    private string? ReadFirst(Mp4AtomType type) => Items.ReadText(type) is [var first, ..] ? first : null;

    private IReadOnlyList<string> ReadNumericGenre() =>
        Items.ReadInteger(NumericGenreAtom) is > 0 and <= byte.MaxValue and var number
        && TagLib.Genres.IndexToAudio((byte)(number - 1)) is { } genre
            ? [genre]
            : [];
}

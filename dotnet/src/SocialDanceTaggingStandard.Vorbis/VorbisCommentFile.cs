using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Shared;
using SocialDanceTaggingStandard.Sync;
using TagLib.Ogg;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>
/// The Vorbis comment implementation of <see cref="ISdtsContainer"/>, common to Ogg and FLAC files. Artists, writers,
/// labels, genres, moods and credits are repeated fields, as Vorbis comments define; an <c>SDTS_*</c> value is one field
/// joined with <c>"; "</c>. Reading accepts both forms. Changes stay in memory until <see cref="Save"/>. A field keeps its
/// place, the spelling of its name and an empty value, and an untouched field is saved with the bytes it was read from; a
/// new field is written after the others, its name in upper case except the owner in <c>RATING:&lt;owner&gt;</c>.
/// </summary>
/// <remarks>Two headers are saved as TagLib renders them, with names in upper case, repeated fields side by side and
/// fields without a value dropped: the header of an Ogg codec other than Opus and Vorbis, and a header TagLib cannot
/// render to the same length, which has at most one field of at most seven bytes (<c>A=b</c>), or none in an Opus file
/// whose header has no framing bit.</remarks>
public abstract class VorbisCommentFile : ISdtsContainer, ISdtsAudioData, ISdtsStreamFacts, ISdtsKeyAndGain, ISdtsLyrics
{
    private static readonly VorbisFieldName CommentField = new("COMMENT");
    private static readonly VorbisFieldName DescriptionField = new("DESCRIPTION");
    private static readonly VorbisFieldName LyricsField = new("LYRICS");
    private static readonly VorbisFieldName UnsyncedLyricsField = new("UNSYNCEDLYRICS");
    private static readonly VorbisFieldName ReplayGainTrackGainField = new("REPLAYGAIN_TRACK_GAIN");
    private static readonly VorbisFieldName TrackNumberField = new("TRACKNUMBER");
    private static readonly VorbisFieldName DiscNumberField = new("DISCNUMBER");
    private static readonly VorbisFieldName[] PictureFields = [new("METADATA_BLOCK_PICTURE"), new("COVERART")];

    private const string PlaceholderName = "X";
    private const char PlaceholderCharacter = 'X';
    private const int PlaceholderFieldBytes = sizeof(uint) + 2;

    private readonly TagLib.File _file;
    private readonly XiphComment _comment;
    private readonly VorbisCommentHeader _header;
    private readonly byte[]? _signature;
    private readonly VorbisComments _comments;
    private readonly IReadOnlyList<VorbisFieldName> _fieldNamesAsRead;
    private readonly CreditFields _credits;
    private bool _isDisposed;

    private protected VorbisCommentFile(FileInfo file, Func<FileInfo, TagLib.File> open, VorbisCommentHeader header)
    {
        ArgumentNullException.ThrowIfNull(file);

        File = file;
        _header = header;
        _file = open(file);
        if (_file.GetTag(TagLib.TagTypes.Xiph, create: false) is not XiphComment comment)
        {
            _file.Dispose();
            throw new SdtsUnreadableFileException(file, $"'{file.FullName}' has no Vorbis comment header.");
        }

        _comment = comment;
        try
        {
            (_signature, _comments) = ReadComments(file, header, comment);
        }
        catch
        {
            _file.Dispose();
            throw;
        }

        _fieldNamesAsRead = [.. FieldNames()];
        UserText = new VorbisFieldSource(this);
        Comments = new SingleCommentSource(this);
        _credits = new CreditFields(
            name => ReadField(new VorbisFieldName(name.Value)),
            (name, values) => WriteField(new VorbisFieldName(name.Value), values));
    }

    /// <inheritdoc />
    public TagFormat Format => TagFormat.VorbisComment;

    /// <inheritdoc />
    public ContainerCapabilities Capabilities => _file.PossiblyCorrupt
        ? ContainerCapabilities.ReadOnly(TagFormat.VorbisComment)
        : ContainerCapabilities.Writable(TagFormat.VorbisComment);

    /// <summary>Every Vorbis comment field, keyed by its name in upper case: the home of <c>SDTS_*</c>, private keys and
    /// the columns of MediaMonkey. A value is one field, so a key with several values is a repeated field and a key
    /// present without values is one field with an empty value. A name that is not a Vorbis field name throws
    /// <see cref="SdtsFieldNotSupportedException"/> on a write, and so does a list of only empty values, which would read
    /// back as no values.</summary>
    public ISdtsListSource UserText { get; }

    /// <summary>The <c>COMMENT</c> field, under the empty key. Writing a comment with a description throws
    /// <see cref="SdtsFieldNotSupportedException"/>.</summary>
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

    /// <summary>The number of the first <c>TRACKNUMBER</c> field, before a <c>/</c> and the total.</summary>
    public int? TrackNumber => TagText.ParseIndex(ReadFirst(TrackNumberField));

    /// <summary>The number of the first <c>DISCNUMBER</c> field, before a <c>/</c> and the total.</summary>
    public int? DiscNumber => TagText.ParseIndex(ReadFirst(DiscNumberField));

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
        get => ParseBpm(ReadFirst(VorbisFields.Bpm));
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
        get => ReadJoined(VorbisFields.Key) ?? InitialKeyOfOtherTags;
        set => WriteSingle(VorbisFields.Key, NullIfBlank(value));
    }

    /// <inheritdoc />
    public Decibels? ReplayGainTrackGain => Id3KeyFrames.Gain(FirstNonBlank(ReplayGainTrackGainField) ?? ReplayGainTrackGainOfOtherTags);

    /// <summary>The <c>LYRICS</c> field, else the <c>UNSYNCEDLYRICS</c> field that Mp3tag writes; several fields read
    /// joined with <c>"; "</c>. A set writes <c>LYRICS</c> and removes <c>UNSYNCEDLYRICS</c>.</summary>
    public string? Lyrics
    {
        get => ReadJoined(LyricsField) ?? ReadJoined(UnsyncedLyricsField) ?? LyricsOfOtherTags;
        set
        {
            WriteSingle(LyricsField, NullIfBlank(value));
            WriteField(UnsyncedLyricsField, []);
        }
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
    /// The rating of <see cref="PopmOwner.Default"/> as a POPM byte, as on every container: the bare <c>RATING</c> field.
    /// It holds half-star steps on a 0-100 scale, so a byte between two steps reads back as the byte of the nearest step
    /// (<see cref="PopmRating"/>). Unrated (0 or null) removes the field. A value from 1 to 5 was written by a tool that
    /// counts whole stars and reads as that many stars; a value with a <c>.</c> is a fraction of 0.0 to 1.0.
    /// </summary>
    public int? Rating
    {
        get => ReadFirst(VorbisFields.Rating) is { } rating ? TagText.ParseBareRating(rating) : null;
        set => WriteSingle(VorbisFields.Rating, TagText.FormatRating(value));
    }

    /// <summary>The bare <c>RATING</c> field as the rating of <see cref="PopmOwner.Default"/>, and each
    /// <c>RATING:&lt;owner&gt;</c> field, a fraction of 0.0 to 1.0, as the rating of its owner, in stored order. A
    /// <c>RATING:&lt;owner&gt;</c> field of the default owner is not read, because the bare field is its home.</summary>
    public IReadOnlyList<OwnedRating> Ratings
    {
        get
        {
            var ratings = ImmutableArray.CreateBuilder<OwnedRating>();
            foreach (string name in _comments.Names().Distinct(StringComparer.OrdinalIgnoreCase))
            {
                (PopmOwner Owner, int? PopmByte)? rating =
                    string.Equals(name, VorbisFields.Rating.Value, StringComparison.OrdinalIgnoreCase) ? (PopmOwner.Default, Rating)
                    : TagText.TryParseOwnedRatingField(name, VorbisFields.Rating.Value, out PopmOwner owner) && owner != PopmOwner.Default
                        ? (owner, TagText.ParseRatingFraction(ReadFirst(new VorbisFieldName(name))))
                    : null;
                if (rating is ({ } ratingOwner, > 0 and int popmByte) && !ratings.Any(known => known.Owner == ratingOwner))
                {
                    ratings.Add(new OwnedRating(ratingOwner, popmByte, SourceKey.VorbisField(name)));
                }
            }

            return ratings.ToImmutable();
        }
    }

    /// <summary>Writes the bare <c>RATING</c> field for <see cref="PopmOwner.Default"/>, else the
    /// <c>RATING:&lt;owner&gt;</c> field as a fraction of 0.1 to 1.0 in half-star steps. An owner that cannot be part of a
    /// Vorbis field name throws <see cref="SdtsFieldNotSupportedException"/>.</summary>
    public void SetRating(PopmOwner owner, int? popmByte)
    {
        ArgumentException.ThrowIfNullOrEmpty(owner.Value, nameof(owner));
        if (owner == PopmOwner.Default)
        {
            Rating = popmByte;
            return;
        }

        string name = TagText.OwnedRatingField(VorbisFields.Rating.Value, owner);
        if (!VorbisComments.IsFieldName(name))
        {
            throw new SdtsFieldNotSupportedException(Format, name, RefusalReason.KeyNotRepresentable,
                $"The rating owner '{owner.Value}' cannot be part of a Vorbis field name; '{File.Name}' was not changed.");
        }

        WriteSingle(new VorbisFieldName(name), TagText.FormatRatingFraction(popmByte));
    }

    /// <summary>The <c>ORIGINALARTIST</c> fields, else those of a name a reader also accepts (<c>ORIGARTIST</c>). A set
    /// of other values writes <c>ORIGINALARTIST</c> and removes the other names.</summary>
    public IReadOnlyList<string> OriginalArtists
    {
        get => MultiValueText.Split(ReadFieldOrAlias(VorbisFields.OriginalArtist, VorbisFields.OriginalArtistReadAliases));
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (!value.SequenceEqual(OriginalArtists, StringComparer.Ordinal))
            {
                WriteReplacingAliases(VorbisFields.OriginalArtist, VorbisFields.OriginalArtistReadAliases, value);
            }
        }
    }

    /// <summary>The <c>ORIGINALALBUM</c> field, else that of a name a reader also accepts (<c>ORIGALBUM</c>). MediaMonkey
    /// writes the original title in this slot. A set of another value writes <c>ORIGINALALBUM</c> and removes the other
    /// names.</summary>
    public string? OriginalAlbum
    {
        get => MultiValueText.JoinOrNull(ReadFieldOrAlias(VorbisFields.OriginalAlbum, VorbisFields.OriginalAlbumReadAliases));
        set
        {
            if (!string.Equals(value, OriginalAlbum, StringComparison.Ordinal))
            {
                WriteReplacingAliases(VorbisFields.OriginalAlbum, VorbisFields.OriginalAlbumReadAliases, SingleValue(value));
            }
        }
    }

    /// <summary>The first <c>ORIGINALDATE</c> value, else that of a name a reader also accepts (<c>ORIGINALYEAR</c>,
    /// <c>ORIGYEAR</c>), as the file spells it. A set of another value writes <c>ORIGINALDATE</c> and removes the other
    /// names.</summary>
    public string? OriginalReleaseDate
    {
        get => ReadFieldOrAlias(VorbisFields.OriginalReleaseDate, VorbisFields.OriginalReleaseDateReadAliases) is [var first, ..] ? first : null;
        set
        {
            if (!string.Equals(value, OriginalReleaseDate, StringComparison.Ordinal))
            {
                WriteReplacingAliases(VorbisFields.OriginalReleaseDate, VorbisFields.OriginalReleaseDateReadAliases, SingleValue(value));
            }
        }
    }

    /// <summary>The frames of a tag of another format the file carries, then every Vorbis comment field in stored order,
    /// with the spelling of its name and an empty value kept. A field is written through <see cref="UserText"/>; a picture
    /// field also gives its decoded bytes. A field with a blank name and a field without <c>=</c> are kept on save but not
    /// listed.</summary>
    public IReadOnlyList<RawTagEntry> RawEntries =>
    [
        .. RawEntriesOfOtherTags,
        .. _comments.Fields
            .Where(stored => !string.IsNullOrWhiteSpace(stored.Name))
            .Select(stored => new RawTagEntry(
                SourceKey.VorbisField(stored.Name ?? string.Empty),
                [stored.Value],
                PictureBytes(stored),
                TagRegion.UserText)),
    ];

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
    public void Save()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        TagLibFileOpen.ThrowIfPossiblyCorrupt(_file, File);
        byte[]? replacement = _signature is null ? null : [.. _signature, .. _comments.Render()];
        if (replacement is null || !TryRenderPlaceholder(replacement.Length, out byte[] expected))
        {
            CopyCommentsToTagLib();
            _file.SaveKeepingMusicianCredits();
            return;
        }

        bool isWritten;
        try
        {
            _file.SaveKeepingMusicianCredits();
            using var stream = new FileStream(File.FullName, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);
            isWritten = _header.TryOverwrite(stream, expected, replacement);
        }
        finally
        {
            CopyCommentsToTagLib();
        }

        if (!isWritten)
        {
            _file.SaveKeepingMusicianCredits();
        }
    }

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

    /// <summary>The raw entries of a tag of another format the file carries, listed before the Vorbis comments.</summary>
    private protected virtual IEnumerable<RawTagEntry> RawEntriesOfOtherTags => [];

    private protected TagLib.File TagFile => _file;

    private protected long AudioLength => _file.InvariantEndPosition - _file.InvariantStartPosition;

    /// <summary>The field names as the file was read, then the names added since, each once.</summary>
    internal IEnumerable<VorbisFieldName> FieldNamesInFileOrder() =>
        _fieldNamesAsRead.Concat(FieldNames()).DistinctBy(name => name.Value, StringComparer.OrdinalIgnoreCase);

    /// <summary>The values of the fields named <paramref name="name"/> that are not empty.</summary>
    internal IReadOnlyList<string> ReadField(VorbisFieldName name) =>
        [.. _comments.Values(name.Value).Where(value => value.Length > 0)];

    /// <summary>Writes the values that are not blank, one field each; nothing changes when they are the values
    /// <see cref="ReadField"/> gives. No values removes every field of the name, empty ones included.</summary>
    internal void WriteField(VorbisFieldName name, IEnumerable<string> values)
    {
        string[] written = [.. values.Where(value => !string.IsNullOrWhiteSpace(value))];
        IReadOnlyList<string> current = written.Length == 0 ? StoredValues(name) : ReadField(name);
        if (!written.SequenceEqual(current, StringComparer.Ordinal))
        {
            _comments.Set(name.Value, written);
        }
    }

    /// <summary>The values of every field named <paramref name="name"/>, empty values included.</summary>
    internal IReadOnlyList<string> StoredValues(VorbisFieldName name) => _comments.Values(name.Value);

    /// <summary>Gives <paramref name="name"/> exactly the fields <paramref name="values"/>, empty values included.</summary>
    internal void StoreValues(VorbisFieldName name, IReadOnlyList<string> values) => _comments.Set(name.Value, values);

    private protected static int? ParseBpm(string? bpm) =>
        double.TryParse(bpm, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double value)
        && Math.Round(value, MidpointRounding.AwayFromZero) is >= 1 and <= int.MaxValue and var rounded
            ? (int)rounded
            : null;

    private protected void RemovePictureFields()
    {
        foreach (VorbisFieldName name in PictureFields)
        {
            _comments.Set(name.Value, []);
        }
    }

    private protected string? ReadFirst(VorbisFieldName name) => ReadField(name) is [var first, ..] ? first : null;

    private IEnumerable<VorbisFieldName> FieldNames() =>
        _comments.Names().Distinct(StringComparer.OrdinalIgnoreCase).Select(name => new VorbisFieldName(name));

    /// <summary>The stored header when this class can read it, else the fields as TagLib read or created them; the
    /// signature is null when a save has to leave the rendering to TagLib.</summary>
    private static (byte[]? Signature, VorbisComments Comments) ReadComments(FileInfo file, VorbisCommentHeader header, XiphComment comment)
    {
        byte[]? stored;
        using (FileStream stream = AudioFileBytes.OpenRead(file))
        {
            stored = header.Read(stream);
        }

        if (stored is not null
            && header.SignatureLength(stored) is { } signatureLength
            && VorbisComments.Parse(stored.AsSpan(signatureLength)) is { } parsed)
        {
            return (stored[..signatureLength], parsed);
        }

        VorbisComments created = VorbisComments.Create(
            comment.VendorId ?? string.Empty,
            [.. comment.Select(name => (name, (IReadOnlyList<string>)comment.GetField(name)))]);
        return (stored is null ? header.NewSignature : null, created);
    }

    /// <summary>Fills TagLib's comment with one field whose length makes TagLib render a header of
    /// <paramref name="length"/> bytes, so the pages or blocks it lays out on save fit the header of this class, which then
    /// replaces TagLib's in place. False, with TagLib's comment holding the fields again, when no such field exists.</summary>
    private bool TryRenderPlaceholder(int length, out byte[] expected)
    {
        expected = [];
        int fixedBytes = (_signature?.Length ?? 0) + (2 * sizeof(uint)) + Encoding.UTF8.GetByteCount(_comment.VendorId ?? string.Empty)
            + (_header.HasFramingBit ? 1 : 0);
        int fieldBytes = length - fixedBytes;
        if (fieldBytes < 0 || fieldBytes is > 0 and <= PlaceholderFieldBytes)
        {
            return false;
        }

        _comment.Clear();
        if (fieldBytes > 0)
        {
            _comment.SetField(PlaceholderName, new string(PlaceholderCharacter, fieldBytes - PlaceholderFieldBytes));
        }

        expected = [.. _signature ?? [], .. _comment.Render(_header.HasFramingBit).Data];
        if (expected.Length == length)
        {
            return true;
        }

        CopyCommentsToTagLib();
        return false;
    }

    private void CopyCommentsToTagLib()
    {
        _comment.Clear();
        foreach (IGrouping<string, string> field in _comments.Fields
            .Where(field => field.Name is not null)
            .GroupBy(field => (field.Name ?? string.Empty).ToUpperInvariant(), field => field.Value))
        {
            _comment.SetField(field.Key, [.. field]);
        }
    }

    private IReadOnlyList<string> ReadFieldOrAlias(VorbisFieldName name, IEnumerable<VorbisFieldName> aliases) =>
        ReadField(name) is { Count: > 0 } values
            ? values
            : aliases.Select(ReadField).FirstOrDefault(values => values.Count > 0) ?? [];

    private void WriteReplacingAliases(VorbisFieldName name, IEnumerable<VorbisFieldName> aliases, IEnumerable<string> values)
    {
        WriteField(name, values);
        foreach (VorbisFieldName alias in aliases)
        {
            WriteField(alias, []);
        }
    }

    private static ReadOnlyMemory<byte>? PictureBytes(VorbisComments.Field field)
    {
        if (!PictureFields.Any(picture => field.Is(picture.Value)))
        {
            return null;
        }

        var bytes = new byte[field.Value.Length];
        return Convert.TryFromBase64String(field.Value, bytes, out int written) ? bytes.AsMemory(0, written) : null;
    }

    private string? FirstNonBlank(VorbisFieldName name) => ReadField(name).FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private static IEnumerable<string> SingleValue(string? value) => string.IsNullOrEmpty(value) ? [] : [value];

    // A write replaces every repetition of the field, so the caller has to see them all.
    private string? ReadJoined(VorbisFieldName name) =>
        MultiValueText.JoinOrNull([.. ReadField(name).Distinct(StringComparer.Ordinal)]);

    private void WriteSingle(VorbisFieldName name, string? value) => WriteField(name, SingleValue(value));
}

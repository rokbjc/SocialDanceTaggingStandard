using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Shared;
using TagLib;
using TagLib.Id3v2;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>
/// The frames of an ID3v2 tag, read and written without a TagLib# type. Values are kept verbatim, empty ones included. A
/// write keeps the encoding of the frame it changes when the new text fits it and uses UTF-8 otherwise; a new frame is
/// UTF-8. Changes stay in memory until the file that owns the tag is saved, and such a save writes ID3v2.4. A file opened
/// through SDTS shows an ID3v2.2 or ID3v2.3 tag as restored by <see cref="LegacyId3TextExtensions"/>, so an <c>IPLS</c>
/// frame reads as <c>TIPL</c>. The members named after <see cref="Id3TaxonomyExtensions"/> read and write as those do on
/// TagLib's tag: a numeric ID3v1 genre code reads as its name, the canonical comment keeps the <c>XXX</c> frame and drops
/// its twins, and <c>TIPL</c> splits into pairs.
/// </summary>
public sealed class Id3Tag
{
    private const byte Id3v24 = 4;
    private const int FrameIdLength = 4;
    private const int LanguageLength = 3;
    private const char TextFramePrefix = 'T';

    private static readonly Id3FrameId UserTextId = new("TXXX");

    private readonly Id3v2Tag _tag;

    /// <summary>Wraps a TagLib# tag that a caller already holds, so code that still uses TagLib# can hand it to code that
    /// does not. Both see the same frames.</summary>
    public Id3Tag(Id3v2Tag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        _tag = tag;
    }

    internal Id3v2Tag Inner => _tag;

    /// <summary>The ID3v2 major version the tag is rendered as: 4 for a detached tag and for a file opened through
    /// SDTS, unless the process sets TagLib's <c>ForceDefaultVersion</c>, which makes it TagLib's
    /// <c>DefaultVersion</c>.</summary>
    public int Version => _tag.Version;

    /// <summary>Every frame in tag order.</summary>
    public IReadOnlyList<Id3Frame> Frames => [.. _tag.GetFrames().Select(frame => Id3Frame.Of(_tag, frame))];

    /// <summary>Every <c>TXXX</c> frame in tag order.</summary>
    public IReadOnlyList<Id3UserTextFrame> UserTextFrames => [.. _tag.GetFrames<UserTextInformationFrame>().Select(frame => new Id3UserTextFrame(_tag, frame))];

    /// <summary>Every <c>COMM</c> frame in tag order, in any language.</summary>
    public IReadOnlyList<Id3CommentFrame> CommentFrames => [.. _tag.GetFrames<CommentsFrame>().Select(frame => new Id3CommentFrame(_tag, frame))];

    /// <summary>Every <c>USLT</c> frame in tag order.</summary>
    public IReadOnlyList<Id3LyricsFrame> LyricsFrames => [.. _tag.GetFrames<UnsynchronisedLyricsFrame>().Select(frame => new Id3LyricsFrame(_tag, frame))];

    /// <summary>Every <c>PRIV</c> frame in tag order.</summary>
    public IReadOnlyList<Id3PrivateFrame> PrivateFrames => [.. _tag.GetFrames<PrivateFrame>().Select(frame => new Id3PrivateFrame(_tag, frame))];

    /// <summary>Every <c>POPM</c> frame in tag order.</summary>
    public IReadOnlyList<Id3PopularimeterFrame> Popularimeters => [.. _tag.GetFrames<PopularimeterFrame>().Select(frame => new Id3PopularimeterFrame(_tag, frame))];

    /// <summary>The text of the <c>USLT</c> frame TagLib's own <c>Lyrics</c> reads: empty description, the language of
    /// the process first; null when there is none or it is empty. A set replaces every <c>USLT</c> frame with one of empty
    /// description in the language of the frame it read, else <c>XXX</c>; null or blank removes them all.</summary>
    public string? Lyrics
    {
        get => Id3KeyFrames.Lyrics(_tag);
        set => Id3KeyFrames.SetLyrics(_tag, value);
    }

    /// <inheritdoc cref="Id3TaxonomyExtensions.GetCanonicalComment(Id3v2Tag)"/>
    public string GetCanonicalComment() => _tag.GetCanonicalComment();

    /// <inheritdoc cref="Id3TaxonomyExtensions.SetCanonicalComment(Id3v2Tag, string)"/>
    public void SetCanonicalComment(string value) => _tag.SetCanonicalComment(value);

    /// <inheritdoc cref="Id3TaxonomyExtensions.AppendCanonicalComment(Id3v2Tag, string)"/>
    public void AppendCanonicalComment(string note) => _tag.AppendCanonicalComment(note);

    /// <inheritdoc cref="Id3TaxonomyExtensions.GetGenres(Id3v2Tag)"/>
    public IEnumerable<string> GetGenres() => _tag.GetGenres();

    /// <inheritdoc cref="Id3TaxonomyExtensions.SetGenres(Id3v2Tag, IEnumerable{string})"/>
    public void SetGenres(params IEnumerable<string> genres) => _tag.SetGenres(genres);

    /// <inheritdoc cref="Id3TaxonomyExtensions.GetMoods(Id3v2Tag)"/>
    public IEnumerable<string> GetMoods() => _tag.GetMoods();

    /// <inheritdoc cref="Id3TaxonomyExtensions.SetMoods(Id3v2Tag, IEnumerable{string})"/>
    public void SetMoods(params IEnumerable<string> moods) => _tag.SetMoods(moods);

    /// <inheritdoc cref="Id3TaxonomyExtensions.GetArtists(Id3v2Tag)"/>
    public IReadOnlyList<string> GetArtists() => _tag.GetArtists();

    /// <inheritdoc cref="Id3TaxonomyExtensions.SetArtists(Id3v2Tag, IEnumerable{string})"/>
    public void SetArtists(IEnumerable<string> values) => _tag.SetArtists(values);

    /// <inheritdoc cref="Id3TaxonomyExtensions.GetAlbumArtists(Id3v2Tag)"/>
    public IReadOnlyList<string> GetAlbumArtists() => _tag.GetAlbumArtists();

    /// <inheritdoc cref="Id3TaxonomyExtensions.SetAlbumArtists(Id3v2Tag, IEnumerable{string})"/>
    public void SetAlbumArtists(IEnumerable<string> values) => _tag.SetAlbumArtists(values);

    /// <inheritdoc cref="Id3TaxonomyExtensions.GetComposers(Id3v2Tag)"/>
    public IReadOnlyList<string> GetComposers() => _tag.GetComposers();

    /// <inheritdoc cref="Id3TaxonomyExtensions.SetComposers(Id3v2Tag, IEnumerable{string})"/>
    public void SetComposers(IEnumerable<string> values) => _tag.SetComposers(values);

    /// <inheritdoc cref="Id3TaxonomyExtensions.GetLyricists(Id3v2Tag)"/>
    public IReadOnlyList<string> GetLyricists() => _tag.GetLyricists();

    /// <inheritdoc cref="Id3TaxonomyExtensions.SetLyricists(Id3v2Tag, IEnumerable{string})"/>
    public void SetLyricists(IEnumerable<string> values) => _tag.SetLyricists(values);

    /// <inheritdoc cref="Id3TaxonomyExtensions.GetLyricLanguages(Id3v2Tag)"/>
    public IReadOnlyList<string> GetLyricLanguages() => _tag.GetLyricLanguages();

    /// <inheritdoc cref="Id3TaxonomyExtensions.SetLyricLanguages(Id3v2Tag, IEnumerable{string})"/>
    public void SetLyricLanguages(IEnumerable<string> values) => _tag.SetLyricLanguages(values);

    /// <inheritdoc cref="Id3TaxonomyExtensions.GetLabels(Id3v2Tag)"/>
    public IReadOnlyList<string> GetLabels() => _tag.GetLabels();

    /// <inheritdoc cref="Id3TaxonomyExtensions.SetLabels(Id3v2Tag, IEnumerable{string})"/>
    public void SetLabels(IEnumerable<string> values) => _tag.SetLabels(values);

    /// <inheritdoc cref="Id3TaxonomyExtensions.GetBpm(Id3v2Tag)"/>
    public int? GetBpm() => _tag.GetBpm();

    /// <inheritdoc cref="Id3TaxonomyExtensions.SetBpm(Id3v2Tag, int?)"/>
    public void SetBpm(int? value) => _tag.SetBpm(value);

    /// <inheritdoc cref="Id3TaxonomyExtensions.GetRating(Id3v2Tag, PopmOwner?)"/>
    public int? GetRating(PopmOwner? owner = null) => _tag.GetRating(owner);

    /// <inheritdoc cref="Id3TaxonomyExtensions.SetRating(Id3v2Tag, int?, PopmOwner?)"/>
    public void SetRating(int? value, PopmOwner? owner = null) => _tag.SetRating(value, owner);

    /// <inheritdoc cref="Id3TaxonomyExtensions.GetInvolvedPeople(Id3v2Tag)"/>
    public IReadOnlyList<InvolvedPerson> GetInvolvedPeople() => _tag.GetInvolvedPeople();

    /// <inheritdoc cref="Id3TaxonomyExtensions.SetInvolvedPeople(Id3v2Tag, IReadOnlyList{InvolvedPerson})"/>
    public void SetInvolvedPeople(IReadOnlyList<InvolvedPerson> people) => _tag.SetInvolvedPeople(people);

    /// <inheritdoc cref="Id3TaxonomyExtensions.GetMusicianCredits(Id3v2Tag)"/>
    public IReadOnlyList<MusicianCredit> GetMusicianCredits() => _tag.GetMusicianCredits();

    /// <inheritdoc cref="Id3TaxonomyExtensions.SetMusicianCredits(Id3v2Tag, IReadOnlyList{MusicianCredit})"/>
    public void SetMusicianCredits(IReadOnlyList<MusicianCredit> credits) => _tag.SetMusicianCredits(credits);

    /// <summary>An empty ID3v2.4 tag that belongs to no file, for a file that carries none.</summary>
    public static Id3Tag CreateDetached() => new(new Id3v2Tag { Version = Id3v24 });

    /// <summary>The values of the first <paramref name="id"/> frame, verbatim; empty when there is none. Throws
    /// <see cref="ArgumentException"/> for an id that is not a text information frame (<c>T***</c> except
    /// <c>TXXX</c>).</summary>
    public IReadOnlyList<string> GetText(Id3FrameId id) => TextFrames(id) is [var first, ..] ? first.Values : [];

    /// <summary>Every text information frame in tag order, <c>TXXX</c> excluded.</summary>
    public IReadOnlyList<Id3TextFrame> TextFrames() =>
        [.. _tag.GetFrames<TextInformationFrame>().Where(IsTextInformation).Select(frame => new Id3TextFrame(_tag, frame))];

    /// <summary>Every <paramref name="id"/> frame in tag order; see <see cref="GetText"/> for the ids allowed.</summary>
    public IReadOnlyList<Id3TextFrame> TextFrames(Id3FrameId id)
    {
        RequireTextId(id);
        return [.. _tag.GetFrames<TextInformationFrame>(id.Value).Where(IsTextInformation).Select(frame => new Id3TextFrame(_tag, frame))];
    }

    /// <summary>Writes <paramref name="values"/> verbatim into the first <paramref name="id"/> frame, which keeps its
    /// position, and removes the others with that id; adds a frame when there is none. No values leaves a frame without
    /// text; <see cref="RemoveFrames"/> removes it.</summary>
    public void SetText(Id3FrameId id, IEnumerable<string> values)
    {
        RequireTextId(id);
        Id3TextFrames.Set(_tag, id, Verbatim(values));
    }

    /// <summary>Removes every frame with <paramref name="id"/>, of any kind, and returns how many there were.</summary>
    public int RemoveFrames(Id3FrameId id)
    {
        RequireFrameId(id);
        return Remove(_tag.GetFrames(id.Value));
    }

    /// <summary>The first <c>TXXX</c> frame with <paramref name="description"/>, compared ordinally; null when there is
    /// none.</summary>
    public Id3UserTextFrame? FindUserText(Id3UserTextDescription description) =>
        FindUserText(description, StringComparison.Ordinal);

    /// <summary>The first <c>TXXX</c> frame whose description equals <paramref name="description"/> under
    /// <paramref name="comparison"/>; null when there is none.</summary>
    public Id3UserTextFrame? FindUserText(Id3UserTextDescription description, StringComparison comparison) =>
        UserText(description, comparison).FirstOrDefault() is { } frame ? new Id3UserTextFrame(_tag, frame) : null;

    /// <summary>Writes <paramref name="values"/> verbatim into the first <c>TXXX</c> frame with
    /// <paramref name="description"/> (ordinal), which keeps its position, and removes the others with it; adds a frame
    /// when there is none. No values leaves a frame without text.</summary>
    public void SetUserText(Id3UserTextDescription description, IEnumerable<string> values)
    {
        string text = RequireDescription(description);
        string[] verbatim = Verbatim(values);
        UserTextInformationFrame[] frames = UserText(description, StringComparison.Ordinal);
        Remove(frames.Skip(1));
        if (frames.FirstOrDefault() is not { } frame)
        {
            frame = new UserTextInformationFrame(text, StringType.UTF8);
            _tag.AddFrame(frame);
        }

        frame.TextEncoding = Id3TextEncodings.For(frame.TextEncoding, [text, .. verbatim]);
        frame.Text = verbatim;
    }

    /// <summary>Adds a <c>TXXX</c> frame with <paramref name="description"/> and <paramref name="values"/> unless one
    /// with that description (ordinal) exists; returns whether it added one.</summary>
    public bool AddUserTextIfAbsent(Id3UserTextDescription description, IEnumerable<string> values)
    {
        string text = RequireDescription(description);
        string[] verbatim = Verbatim(values);
        if (UserText(description, StringComparison.Ordinal).Length > 0)
        {
            return false;
        }

        _tag.AddFrame(new UserTextInformationFrame(text, StringType.UTF8) { Text = verbatim });
        return true;
    }

    /// <summary>Removes every <c>TXXX</c> frame with <paramref name="description"/> (ordinal) and returns how many there
    /// were.</summary>
    public int RemoveUserText(Id3UserTextDescription description)
    {
        RequireDescription(description);
        return Remove(UserText(description, StringComparison.Ordinal));
    }

    /// <summary>Appends a new <c>COMM</c> frame in UTF-8; an existing frame with the same description is left as it
    /// is.</summary>
    public Id3CommentFrame AddComment(Id3CommentDescription description, Id3Language language, string text)
    {
        string descriptionText = description.Value ?? throw new ArgumentException("The comment description is not set.", nameof(description));
        string languageCode = RequireLanguage(language);
        ArgumentNullException.ThrowIfNull(text);

        var frame = new CommentsFrame(descriptionText, languageCode, StringType.UTF8) { Text = text };
        _tag.AddFrame(frame);
        return new Id3CommentFrame(_tag, frame);
    }

    /// <summary>Replaces the text of <paramref name="frame"/> in place; its position, description and language stay.</summary>
    public void SetCommentText(Id3CommentFrame frame, string text)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(text);
        RequireOwned(frame);

        CommentsFrame comment = frame.Comment;
        comment.TextEncoding = Id3TextEncodings.For(comment.TextEncoding, comment.Description, text);
        comment.Text = text;
    }

    /// <summary>Replaces the language of <paramref name="frame"/> in place; its position and text stay.</summary>
    public void SetCommentLanguage(Id3CommentFrame frame, Id3Language language)
    {
        ArgumentNullException.ThrowIfNull(frame);
        string languageCode = RequireLanguage(language);
        RequireOwned(frame);

        frame.Comment.Language = languageCode;
    }

    /// <summary>A copy of the data of the first <c>PRIV</c> frame of <paramref name="owner"/> (ordinal); null when there is
    /// none. A stored frame that holds only its owner and no data reads as a frame with an empty owner (TagLib# 2.3.0), so
    /// it is not found by its owner; a save writes it back unchanged.</summary>
    public ReadOnlyMemory<byte>? GetPrivate(Id3PrivateOwner owner)
    {
        RequireOwner(owner);
        return Private(owner).FirstOrDefault() is { } frame ? new Id3PrivateFrame(_tag, frame).Data : (ReadOnlyMemory<byte>?)null;
    }

    /// <summary>Writes <paramref name="data"/> into the first <c>PRIV</c> frame of <paramref name="owner"/>, which keeps
    /// its position, and removes the others of that owner; adds a frame when there is none.</summary>
    /// <exception cref="ArgumentException"><paramref name="data"/> is empty: such a frame would read back without its
    /// owner. Use <see cref="RemovePrivate"/> to clear the data of an owner.</exception>
    public void SetPrivate(Id3PrivateOwner owner, ReadOnlySpan<byte> data)
    {
        string ownerText = RequireOwner(owner);
        if (data.IsEmpty)
        {
            throw new ArgumentException("A PRIV frame needs data after its owner.", nameof(data));
        }

        PrivateFrame[] frames = Private(owner);
        Remove(frames.Skip(1));
        var bytes = new ByteVector(data.ToArray());
        if (frames.FirstOrDefault() is { } frame)
        {
            frame.PrivateData = bytes;
            return;
        }

        _tag.AddFrame(new PrivateFrame(ownerText, bytes));
    }

    /// <summary>Removes every <c>PRIV</c> frame of <paramref name="owner"/> (ordinal) and returns how many there
    /// were.</summary>
    public int RemovePrivate(Id3PrivateOwner owner)
    {
        RequireOwner(owner);
        return Remove(Private(owner));
    }

    /// <summary>The first <c>POPM</c> frame of <paramref name="owner"/> (ordinal); null when there is none.</summary>
    public Id3PopularimeterFrame? FindPopularimeter(PopmOwner owner)
    {
        RequirePopmOwner(owner);
        return Popularimeter(owner).FirstOrDefault() is { } frame ? new Id3PopularimeterFrame(_tag, frame) : null;
    }

    /// <summary>Writes <paramref name="rating"/> into the first <c>POPM</c> frame of <paramref name="owner"/>, whose play
    /// counter stays; adds a frame with a play counter of 0 when there is none.</summary>
    public void SetPopularimeter(PopmOwner owner, byte rating)
    {
        string user = RequirePopmOwner(owner);
        if (Popularimeter(owner).FirstOrDefault() is { } frame)
        {
            frame.Rating = rating;
            return;
        }

        _tag.AddFrame(new PopularimeterFrame(user) { Rating = rating });
    }

    /// <summary>Removes every <c>POPM</c> frame of <paramref name="owner"/> (ordinal) and returns how many there were.</summary>
    public int RemovePopularimeters(PopmOwner owner)
    {
        RequirePopmOwner(owner);
        return Remove(Popularimeter(owner));
    }

    /// <summary>Removes every <c>POPM</c> frame of every owner and returns how many there were.</summary>
    public int RemovePopularimeters() => Remove(_tag.GetFrames<PopularimeterFrame>());

    /// <summary>Removes <paramref name="frame"/>. Throws <see cref="ArgumentException"/> when it is not a frame of this
    /// tag.</summary>
    public void Remove(Id3Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        RequireOwned(frame);
        _tag.RemoveFrame(frame.Inner);
    }

    /// <summary>Appends a deep copy of <paramref name="frame"/>, which may come from another tag and is not changed, and
    /// returns the copy.</summary>
    public Id3Frame AddCopy(Id3Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (!frame.Tag.GetFrames().Contains(frame.Inner))
        {
            throw new ArgumentException($"The {frame.Id} frame was removed from its tag and cannot be copied.", nameof(frame));
        }

        Frame copy = frame.Inner.Clone();
        _tag.AddFrame(copy);
        return Id3Frame.Of(_tag, copy);
    }

    private static bool IsTextInformation(TextInformationFrame frame) => frame is not UserTextInformationFrame;

    private static string[] Verbatim(IEnumerable<string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        string[] verbatim = [.. values];
        return Array.IndexOf(verbatim, null) < 0
            ? verbatim
            : throw new ArgumentException("A frame value is null; write an empty string for an empty value.", nameof(values));
    }

    private static void RequireFrameId(Id3FrameId id)
    {
        if (id.Value is not { Length: FrameIdLength })
        {
            throw new ArgumentException($"'{id.Value}' is not a 4-character ID3v2 frame id.", nameof(id));
        }
    }

    private static void RequireTextId(Id3FrameId id)
    {
        RequireFrameId(id);
        if (id.Value[0] != TextFramePrefix || id == UserTextId)
        {
            throw new ArgumentException($"'{id.Value}' is not a text information frame; TXXX has its own members.", nameof(id));
        }
    }

    private static string RequireDescription(Id3UserTextDescription description) =>
        description.Value ?? throw new ArgumentException("The TXXX description is not set.", nameof(description));

    private static string RequireLanguage(Id3Language language) =>
        language.Value is { Length: LanguageLength } code
            ? code
            : throw new ArgumentException($"'{language.Value}' is not a 3-character ID3 language code.", nameof(language));

    private static string RequireOwner(Id3PrivateOwner owner) =>
        owner.Value ?? throw new ArgumentException("The PRIV owner is not set.", nameof(owner));

    private static string RequirePopmOwner(PopmOwner owner) =>
        owner.Value ?? throw new ArgumentException("The POPM owner is not set.", nameof(owner));

    private void RequireOwned(Id3Frame frame)
    {
        if (!ReferenceEquals(frame.Tag, _tag) || !_tag.GetFrames().Contains(frame.Inner))
        {
            throw new ArgumentException($"The {frame.Id} frame is not a frame of this tag.", nameof(frame));
        }
    }

    private UserTextInformationFrame[] UserText(Id3UserTextDescription description, StringComparison comparison) =>
        [.. _tag.GetFrames<UserTextInformationFrame>().Where(frame => string.Equals(frame.Description ?? "", description.Value, comparison))];

    private PrivateFrame[] Private(Id3PrivateOwner owner) =>
        [.. _tag.GetFrames<PrivateFrame>().Where(frame => string.Equals(frame.Owner, owner.Value, StringComparison.Ordinal))];

    private PopularimeterFrame[] Popularimeter(PopmOwner owner) =>
        [.. _tag.GetFrames<PopularimeterFrame>().Where(frame => string.Equals(frame.User, owner.Value, StringComparison.Ordinal))];

    private int Remove(IEnumerable<Frame> frames)
    {
        Frame[] removed = [.. frames];
        foreach (Frame frame in removed)
        {
            _tag.RemoveFrame(frame);
        }

        return removed.Length;
    }
}

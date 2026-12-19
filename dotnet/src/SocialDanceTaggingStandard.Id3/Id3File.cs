using System.Globalization;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Shared;
using SocialDanceTaggingStandard.Sync;
using TagLib;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>
/// Owns a TagLib# file and its ID3v2 tag: the ID3 implementation of <see cref="ISdtsContainer"/>.
/// Writes ID3v2.4 on save (the SDTS on-disk convention) by setting the version on this file's own tag; the
/// process-wide TagLib defaults (<c>DefaultVersion</c>, <c>ForceDefaultVersion</c>) are never touched, so a
/// host that also writes through TagLib keeps its own version. A host that sets <c>ForceDefaultVersion</c> overrides
/// this file's version too: a save then writes <c>DefaultVersion</c>, and with ID3v2.3 the <c>TMCL</c> musician credits
/// are lost. Mutations are in memory until <see cref="Save"/>.
/// Title, artists, album, year, comment and genres that the ID3v2 tag leaves empty are read from an APEv2 tag, then an
/// ID3v1 tag, until that field is set; a save leaves those tags as they are and adds none.
/// </summary>
public sealed class Id3File : ISdtsContainer, ISdtsAudioData, ISdtsStreamFacts, ISdtsKeyAndGain, ISdtsLyrics, ISdtsId3Tagged
{
    private const byte Id3v24 = 4;
    private const uint LastYear = 9999;

    private const TagTypes FallbackTagTypes = TagTypes.Ape | TagTypes.Id3v1;

    private static readonly TagTypes[] FallbackTags = [TagTypes.Ape, TagTypes.Id3v1];

    private readonly TagLib.File _file;
    private readonly FileInfo _fileInfo;
    private readonly HashSet<FallbackField> _replaced = [];
    private Id3UserTextSource? _userText;
    private Id3CommentSource? _comments;
    private bool _isDisposed;

    /// <summary>Opens <paramref name="file"/> for tag read/write and ensures an ID3v2 tag exists. Bytes that are not MPEG
    /// audio with readable tags throw <see cref="SdtsUnreadableFileException"/>; a locked file throws
    /// <see cref="IOException"/>, as <see cref="ISdtsAudioData"/> tells.</summary>
    public Id3File(FileInfo file)
        : this(file, ReadStyle.Average)
    {
    }

    private Id3File(FileInfo file, ReadStyle style)
    {
        ArgumentNullException.ThrowIfNull(file);

        _fileInfo = file;
        _file = TagLibFileOpen.Open(file, () => TagLib.File.Create(file.FullName, style), static opened => opened.RestoreLegacyId3Text());
        Tag = (Id3v2Tag)_file.GetTag(TagTypes.Id3v2, create: true);
        Tag.Version = Id3v24;
        Id3Tag = new Id3Tag(Tag);
    }

    /// <summary>Opens <paramref name="file"/> like the constructor, but without searching for the MPEG audio: the tags
    /// are read and can be saved, <see cref="Duration"/>, <see cref="AudioBitrate"/> and <see cref="SampleRate"/> are 0 and
    /// the stream facts are unknown. A file without audio frames, even an empty one, opens with an empty tag.</summary>
    public static Id3File OpenTagsOnly(FileInfo file) => new(file, ReadStyle.None);

    private enum FallbackField
    {
        Title,
        Artists,
        Album,
        Year,
        Comment,
        Genres,
    }

    /// <summary>The mutable ID3v2 tag: an advanced escape hatch. The portable, TagLib-free surface is
    /// this container's members, <see cref="Id3Tag"/> and the <c>SdtsFile</c> gateway; reach for <c>Tag</c> only for
    /// what they do not offer. Requires the consumer to reference TagLibSharp.</summary>
    public Id3v2Tag Tag { get; }

    /// <summary>The frames of the ID3v2 tag, without a TagLib# type; the same frames as <see cref="Tag"/>.</summary>
    public Id3Tag Id3Tag { get; }

    /// <inheritdoc />
    public TagFormat Format => TagFormat.Id3v2;
    /// <inheritdoc />
    public ContainerCapabilities Capabilities => _file.PossiblyCorrupt
        ? ContainerCapabilities.ReadOnly(TagFormat.Id3v2)
        : ContainerCapabilities.Writable(TagFormat.Id3v2);

    /// <inheritdoc />
    public ISdtsListSource UserText => _userText ??= new Id3UserTextSource(Tag);
    /// <inheritdoc />
    public ISdtsSource Comments => _comments ??= new Id3CommentSource(Tag);

    /// <inheritdoc />
    public string? Title
    {
        get => Text(Tag.Title, FallbackField.Title, other => other.Title);
        set => Replace(FallbackField.Title, () => Id3TextFrames.SetSingle(Tag, Id3Frames.TIT2, value));
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Artists
    {
        get => Values(Tag.GetArtists(), FallbackField.Artists, other => other.Performers);
        set => Replace(FallbackField.Artists, () => Tag.SetArtists(value));
    }

    /// <inheritdoc />
    public string? Album
    {
        get => Text(Tag.Album, FallbackField.Album, other => other.Album);
        set => Replace(FallbackField.Album, () => Id3TextFrames.SetSingle(Tag, Id3Frames.TALB, value));
    }
    /// <inheritdoc />
    public IReadOnlyList<string> AlbumArtists { get => Tag.GetAlbumArtists(); set => Tag.SetAlbumArtists(value); }
    /// <inheritdoc />
    public IReadOnlyList<string> Composers { get => Tag.GetComposers(); set => Tag.SetComposers(value); }
    /// <inheritdoc />
    public IReadOnlyList<string> Lyricists { get => Tag.GetLyricists(); set => Tag.SetLyricists(value); }
    /// <inheritdoc />
    public IReadOnlyList<string> LyricLanguages { get => Tag.GetLyricLanguages(); set => Tag.SetLyricLanguages(value); }
    /// <inheritdoc />
    public IReadOnlyList<string> Labels { get => Tag.GetLabels(); set => Tag.SetLabels(value); }
    /// <inheritdoc />
    public IReadOnlyList<string> Genres
    {
        get => Values([.. Tag.GetGenres()], FallbackField.Genres, other => other.Genres);
        set => Replace(FallbackField.Genres, () => Tag.SetGenres([.. value]));
    }

    /// <inheritdoc />
    public IReadOnlyList<string> StoredGenres => [.. Tag.GetGenres()];

    /// <inheritdoc />
    public int? TrackNumber => Id3ContainerReads.TrackNumber(Tag);

    /// <inheritdoc />
    public int? DiscNumber => Id3ContainerReads.DiscNumber(Tag);

    /// <inheritdoc />
    public IReadOnlyList<string> Moods { get => [.. Tag.GetMoods()]; set => Tag.SetMoods([.. value]); }

    /// <inheritdoc />
    public int? Year
    {
        get => Tag.Year != 0 ? (int)Tag.Year : FallbackYear();
        set => Replace(FallbackField.Year, () => Id3TextFrames.SetSingle(
            Tag, Id3Frames.TDRC, value is > 0 and <= (int)LastYear ? value.Value.ToString(CultureInfo.InvariantCulture) : null));
    }

    /// <inheritdoc />
    public int? Bpm { get => Tag.GetBpm(); set => Tag.SetBpm(value); }
    /// <inheritdoc />
    public string? Grouping { get => Tag.Grouping; set => Id3TextFrames.SetSingle(Tag, Id3Frames.TIT1, value); }

    /// <inheritdoc />
    public string? Comment
    {
        get => Text(Tag.GetCanonicalComment(), FallbackField.Comment, other => other.Comment);
        set => Replace(FallbackField.Comment, () => Tag.SetCanonicalComment(value ?? ""));
    }
    /// <inheritdoc />
    public int? Rating { get => Tag.GetRating(); set => Tag.SetRating(value); }

    /// <inheritdoc />
    public IReadOnlyList<OwnedRating> Ratings => Id3ContainerReads.Ratings(Tag);

    /// <inheritdoc />
    public void SetRating(PopmOwner owner, int? popmByte) => Id3ContainerFrames.SetRating(Tag, owner, popmByte);

    /// <inheritdoc />
    public IReadOnlyList<string> OriginalArtists
    {
        get => Id3ContainerReads.OriginalArtists(Tag);
        set => Id3ContainerFrames.SetOriginalArtists(Tag, value);
    }

    /// <inheritdoc />
    public string? OriginalAlbum
    {
        get => Id3ContainerReads.OriginalAlbum(Tag);
        set => Id3ContainerFrames.SetOriginalAlbum(Tag, value);
    }

    /// <summary>The text of <c>TDOR</c>, else of the ID3v2.3 frame <c>TORY</c>; a set writes <c>TDOR</c> and removes
    /// <c>TORY</c>.</summary>
    public string? OriginalReleaseDate
    {
        get => Id3ContainerReads.OriginalReleaseDate(Tag);
        set => Id3ContainerFrames.SetOriginalReleaseDate(Tag, value);
    }

    /// <inheritdoc />
    public IReadOnlyList<RawTagEntry> RawEntries => Id3RawFrames.Read(Tag);

    /// <inheritdoc />
    public IReadOnlyList<InvolvedPerson> InvolvedPeople { get => Tag.GetInvolvedPeople(); set => Tag.SetInvolvedPeople(value); }
    /// <inheritdoc />
    public IReadOnlyList<MusicianCredit> MusicianCredits { get => Tag.GetMusicianCredits(); set => Tag.SetMusicianCredits(value); }

    /// <summary>The text of the first <c>TKEY</c> frame, its strings joined with <c>"; "</c>, as TagLib's own
    /// <c>InitialKey</c> reads it. A set keeps the frame's encoding when the text fits it, else writes UTF-8.</summary>
    public string? InitialKey { get => Id3KeyFrames.InitialKey(Tag); set => Id3KeyFrames.SetInitialKey(Tag, value); }

    /// <inheritdoc />
    public Decibels? ReplayGainTrackGain => Id3KeyFrames.Gain(Id3KeyFrames.ReplayGainTrackGain(Tag));

    /// <summary>The <c>USLT</c> frame that TagLib's own <c>Lyrics</c> reads: empty description and the language of the
    /// process first. A set replaces every <c>USLT</c> frame with one of empty description in the language of the
    /// frame it read, else <c>XXX</c>.</summary>
    public string? Lyrics { get => Id3KeyFrames.Lyrics(Tag); set => Id3KeyFrames.SetLyrics(Tag, value); }

    /// <summary>The MPEG audio stream: <see cref="SdtsAudioCodec.Mp3"/> for Layer III, Unknown for Layers I and II with
    /// the channels still stated. Bits per sample are null.</summary>
    public SdtsStreamFacts StreamFacts
    {
        get
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            return TagLibStreamFacts.Of(_file);
        }
    }

    /// <inheritdoc />
    public FileInfo File => _fileInfo;
    /// <inheritdoc />
    public TimeSpan Duration => _file.Properties?.Duration ?? TimeSpan.Zero;
    /// <inheritdoc />
    public int AudioBitrate => _file.Properties?.AudioBitrate ?? 0;
    /// <inheritdoc />
    public int SampleRate => _file.Properties?.AudioSampleRate ?? 0;

    /// <inheritdoc />
    public void Save()
    {
        TagLibFileOpen.ThrowIfPossiblyCorrupt(_file, _fileInfo);
        Tag.Version = Id3v24;

        // TagLib# creates an ID3v1 tag in memory when it opens an MPEG file, and its save would append it.
        _file.RemoveTags(FallbackTagTypes & ~_file.TagTypesOnDisk);
        _file.SaveKeepingMusicianCredits();
    }

    /// <summary>The range between the tags at the start and the tags at the end of an MPEG audio file, as TagLib finds
    /// them on disk now. It is the whole file only when the file holds no tag at all, so an untagged file has a known
    /// range whose digest equals the digest after a first save adds tags. Null for a file that is not MPEG audio.</summary>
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
    public void Dispose()
    {
        _isDisposed = true;
        _file.Dispose();
    }

    private void Replace(FallbackField field, Action set)
    {
        set();
        _replaced.Add(field);
    }

    private IEnumerable<TagLib.Tag> FallbackTagsOnDisk(FallbackField field) =>
        _replaced.Contains(field)
            ? []
            : FallbackTags.Where(type => _file.TagTypesOnDisk.HasFlag(type)).Select(type => _file.GetTag(type, create: false)).OfType<TagLib.Tag>();

    private string? Text(string? id3, FallbackField field, Func<TagLib.Tag, string?> read) =>
        string.IsNullOrEmpty(id3)
            ? FallbackTagsOnDisk(field).Select(read).FirstOrDefault(value => !string.IsNullOrEmpty(value)) ?? id3
            : id3;

    private IReadOnlyList<string> Values(IReadOnlyList<string> id3, FallbackField field, Func<TagLib.Tag, string[]?> read) =>
        id3.Count > 0
            ? id3
            : FallbackTagsOnDisk(field)
                .Select(other => (read(other) ?? []).Where(value => !string.IsNullOrWhiteSpace(value)).ToArray())
                .FirstOrDefault(values => values.Length > 0) ?? id3;

    private int? FallbackYear() =>
        FallbackTagsOnDisk(FallbackField.Year).Select(other => other.Year).FirstOrDefault(year => year is > 0 and <= LastYear) is var year and > 0
            ? (int)year
            : null;

    private SdtsAudioRange? FindAudioRange(FileStream stream)
    {
        if (_file is not TagLib.Mpeg.AudioFile)
        {
            return null;
        }

        long start;
        long end;
        TagTypes tagsOnDisk;
        try
        {
            using var onDisk = new TagLib.Mpeg.AudioFile(new HeldFileAbstraction(_fileInfo, stream), ReadStyle.None);
            (start, end, tagsOnDisk) = (onDisk.InvariantStartPosition, onDisk.InvariantEndPosition, onDisk.TagTypesOnDisk);
        }
        catch (CorruptFileException)
        {
            // Tags that TagLib cannot parse leave the audio unknown, which the null result reports.
            return null;
        }

        bool isWholeFile = start == 0 && end == stream.Length;
        return start >= 0 && end > start && end <= stream.Length && (!isWholeFile || tagsOnDisk == TagTypes.None)
            ? new SdtsAudioRange(start, end)
            : null;
    }
}

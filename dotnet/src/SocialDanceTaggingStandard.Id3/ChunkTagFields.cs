using System.Globalization;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Shared;
using SocialDanceTaggingStandard.Sync;
using TagLib;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>
/// The fields of a WAV or AIFF file: its ID3 chunk first and, where that is empty, its RIFF INFO items, as TagLib's
/// combined tag reads them. A set changes only memory; it replaces the INFO fallback of that field, so a field set to
/// empty reads empty.
/// </summary>
internal sealed class ChunkTagFields
{
    private readonly Id3v2Tag _tag;
    private readonly RiffInfo _info;
    private readonly HashSet<InfoField> _replaced = [];

    /// <summary>Reads the fields from <paramref name="tag"/>, the tag of the ID3 chunk, or from an empty tag when the file
    /// has no such chunk, and from <paramref name="info"/>.</summary>
    internal ChunkTagFields(Id3v2Tag? tag, RiffInfo info)
    {
        _tag = tag ?? new Id3v2Tag();
        _info = info;
        Id3Tag = tag is null ? null : new Id3Tag(tag);
        UserText = new Id3UserTextSource(_tag);
        Comments = new Id3CommentSource(_tag);
    }

    private enum InfoField
    {
        Title,
        Artists,
        AlbumArtists,
        Album,
        Composers,
        Genres,
        Comment,
        Year,
    }

    internal Id3Tag? Id3Tag { get; }

    internal ISdtsListSource UserText { get; }

    internal ISdtsSource Comments { get; }

    internal string? Title
    {
        get => Text(_tag.Title, InfoField.Title, RiffInfoId.Title);
        set => Replace(InfoField.Title, () => Id3TextFrames.SetSingle(_tag, Id3Frames.TIT2, value));
    }

    internal IReadOnlyList<string> Artists
    {
        get => Values(_tag.GetArtists(), InfoField.Artists, RiffInfoId.Starring, RiffInfoId.Artist);
        set => Replace(InfoField.Artists, () => _tag.SetArtists(value));
    }

    internal string? Album
    {
        get => Text(_tag.Album, InfoField.Album, RiffInfoId.Director, RiffInfoId.Product);
        set => Replace(InfoField.Album, () => Id3TextFrames.SetSingle(_tag, Id3Frames.TALB, value));
    }

    internal IReadOnlyList<string> AlbumArtists
    {
        get => Values(_tag.GetAlbumArtists(), InfoField.AlbumArtists, RiffInfoId.Artist);
        set => Replace(InfoField.AlbumArtists, () => _tag.SetAlbumArtists(value));
    }

    internal IReadOnlyList<string> Composers
    {
        get => Values(_tag.GetComposers(), InfoField.Composers, RiffInfoId.Writer);
        set => Replace(InfoField.Composers, () => _tag.SetComposers(value));
    }

    internal IReadOnlyList<string> Lyricists { get => _tag.GetLyricists(); set => _tag.SetLyricists(value); }

    internal IReadOnlyList<string> LyricLanguages { get => _tag.GetLyricLanguages(); set => _tag.SetLyricLanguages(value); }

    internal IReadOnlyList<string> Labels { get => _tag.GetLabels(); set => _tag.SetLabels(value); }

    internal IReadOnlyList<string> Genres
    {
        get => Values([.. _tag.GetGenres()], InfoField.Genres, RiffInfoId.Genre);
        set => Replace(InfoField.Genres, () => _tag.SetGenres([.. value]));
    }

    internal IReadOnlyList<string> StoredGenres => [.. _tag.GetGenres()];

    internal int? TrackNumber => Id3ContainerReads.TrackNumber(_tag);

    internal int? DiscNumber => Id3ContainerReads.DiscNumber(_tag);

    internal IReadOnlyList<string> Moods { get => [.. _tag.GetMoods()]; set => _tag.SetMoods([.. value]); }

    /// <summary>The ID3 year, else the whole <c>ICRD</c> value when it is a positive whole number, as TagLib reads it, so
    /// a full date there reads as no year.</summary>
    internal int? Year
    {
        get => _tag.Year != 0 ? (int)_tag.Year : InfoYear();
        set => Replace(InfoField.Year, () => _tag.Year = value is > 0 ? (uint)value.Value : 0u);
    }

    internal int? Bpm { get => _tag.GetBpm(); set => _tag.SetBpm(value); }

    internal string? Grouping { get => _tag.Grouping; set => Id3TextFrames.SetSingle(_tag, Id3Frames.TIT1, value); }

    internal string? Comment
    {
        get => Text(_tag.GetCanonicalComment(), InfoField.Comment, RiffInfoId.Comment);
        set => Replace(InfoField.Comment, () => _tag.SetCanonicalComment(value ?? ""));
    }

    internal int? Rating { get => _tag.GetRating(); set => _tag.SetRating(value); }

    internal IReadOnlyList<OwnedRating> Ratings => Id3ContainerReads.Ratings(_tag);

    internal IReadOnlyList<string> OriginalArtists
    {
        get => Id3ContainerReads.OriginalArtists(_tag);
        set => Id3ContainerFrames.SetOriginalArtists(_tag, value);
    }

    internal string? OriginalAlbum { get => Id3ContainerReads.OriginalAlbum(_tag); set => Id3ContainerFrames.SetOriginalAlbum(_tag, value); }

    internal string? OriginalReleaseDate
    {
        get => Id3ContainerReads.OriginalReleaseDate(_tag);
        set => Id3ContainerFrames.SetOriginalReleaseDate(_tag, value);
    }

    internal IReadOnlyList<RawTagEntry> RawEntries => Id3RawFrames.Read(_tag);

    internal void SetRating(PopmOwner owner, int? popmByte) => Id3ContainerFrames.SetRating(_tag, owner, popmByte);

    internal string? InitialKey { get => Id3KeyFrames.InitialKey(_tag); set => Id3KeyFrames.SetInitialKey(_tag, value); }

    internal string? ReplayGainTrackGain => Id3KeyFrames.ReplayGainTrackGain(_tag);

    internal string? Lyrics { get => Id3KeyFrames.Lyrics(_tag); set => Id3KeyFrames.SetLyrics(_tag, value); }

    internal IReadOnlyList<InvolvedPerson> InvolvedPeople { get => _tag.GetInvolvedPeople(); set => _tag.SetInvolvedPeople(value); }

    internal IReadOnlyList<MusicianCredit> MusicianCredits { get => _tag.GetMusicianCredits(); set => _tag.SetMusicianCredits(value); }

    /// <summary>The tag of an ID3 chunk, parsed and with the ID3v2.2 and ID3v2.3 text restored; null when the file has no
    /// ID3 chunk.</summary>
    internal static Id3v2Tag? ParseTag(FileInfo file, byte[]? chunkData)
    {
        if (chunkData is null)
        {
            return null;
        }

        var bytes = new ByteVector(chunkData);
        try
        {
            var tag = new Id3v2Tag(bytes);
            LegacyId3TextExtensions.RestoreLegacyText(tag, bytes);
            return tag;
        }
        catch (Exception exception) when (TagLibFileOpen.IsParseFault(exception))
        {
            throw new SdtsUnreadableFileException(file, $"The ID3 chunk of '{file.FullName}' is not an ID3v2 tag.", exception);
        }
    }

    private void Replace(InfoField field, Action set)
    {
        set();
        _replaced.Add(field);
    }

    private string? Text(string? id3, InfoField field, params RiffInfoId[] fallbacks) =>
        !string.IsNullOrEmpty(id3) || _replaced.Contains(field)
            ? id3
            : fallbacks.Select(_info.First).FirstOrDefault(value => value is not null);

    private IReadOnlyList<string> Values(IReadOnlyList<string> id3, InfoField field, params RiffInfoId[] fallbacks) =>
        id3.Count > 0 || _replaced.Contains(field)
            ? id3
            : fallbacks
                .Select(id => _info.Values(id).Where(value => !string.IsNullOrWhiteSpace(value)).ToArray())
                .FirstOrDefault(values => values.Length > 0) ?? [];

    private int? InfoYear() =>
        !_replaced.Contains(InfoField.Year)
            && uint.TryParse(_info.First(RiffInfoId.CreationDate), NumberStyles.Integer, CultureInfo.InvariantCulture, out uint year)
            && year is > 0 and <= int.MaxValue
            ? (int)year
            : null;
}

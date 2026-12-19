using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Shared;
using TagLib;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>A FLAC file. Values are read from and written to its Vorbis comments. When it has none, the values of
/// <see cref="ISdtsContainer"/> start from its ID3 tag; an <c>SDTS_*</c> value in an ID3 tag is not read. Existing ID3
/// tags are kept and not updated; an ID3v2.2 or ID3v2.3 tag is saved as ID3v2.4 with the same values. The key, the lyrics
/// and the ReplayGain track gain read field by field as TagLib's combined tag reads them: when the Vorbis comments have no
/// value, the ID3 <c>TKEY</c>, <c>USLT</c> or <c>TXXX</c> frame gives it. It is not copied, so a set of null leaves the ID3
/// value readable. The frames of the ID3v2 tag come first in <see cref="VorbisCommentFile.RawEntries"/>, read only. Its
/// audio is found without the ID3v2 and APEv2 tags in front and the APEv2, ID3v2 and ID3v1 tags at the end.</summary>
public sealed class FlacFile : VorbisCommentFile, ISdtsId3Tagged
{
    private static readonly VorbisFieldName TagLibBpmField = new("TEMPO");
    private static readonly VorbisFieldName TagLibLabelField = new("ORGANIZATION");
    private static readonly VorbisFieldName TagLibRoleField = new("ARTISTROLE");

    /// <summary>Opens <paramref name="file"/> for tag reading and writing. Bytes that are not a FLAC stream throw
    /// <see cref="SdtsUnreadableFileException"/>; a locked file throws <see cref="IOException"/>, as
    /// <see cref="ISdtsAudioData"/> tells.</summary>
    public FlacFile(FileInfo file)
        : this(file, ReadStyle.Average)
    {
    }

    private FlacFile(FileInfo file, ReadStyle style)
        : base(file, path => FlacTagFile.Open(path, style), FlacCommentHeader.Instance)
    {
        if (TagFile.TagTypesOnDisk.HasFlag(TagTypes.Xiph))
        {
            return;
        }

        try
        {
            CompleteCommentsFromOtherTags();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>Opens <paramref name="file"/> like the constructor, but without reading the stream information: the
    /// tags are read and can be saved, <see cref="VorbisCommentFile.Duration"/>, <see cref="VorbisCommentFile.AudioBitrate"/>
    /// and <see cref="VorbisCommentFile.SampleRate"/> are 0 and the codec of the stream facts is unknown.</summary>
    public static FlacFile OpenTagsOnly(FileInfo file) => new(file, ReadStyle.None);

    /// <summary>The ID3v2 tag the file carries besides its Vorbis comments; null when it has none. A change through it is
    /// written by <see cref="VorbisCommentFile.Save"/>.</summary>
    public Id3Tag? Id3Tag => Id3v2 is { } tag ? new Id3Tag(tag) : null;

    /// <summary>TagLib fills the missing comments itself, but leaves out some values, uses other names for two and copies
    /// the cover, which the picture block already holds.</summary>
    private void CompleteCommentsFromOtherTags()
    {
        RemovePictureFields();
        Bpm = ParseBpm(ReadFirst(TagLibBpmField));
        Labels = ReadField(TagLibLabelField);
        WriteField(TagLibBpmField, []);
        WriteField(TagLibLabelField, []);
        WriteField(TagLibRoleField, []);

        if (Id3v2 is { } id3)
        {
            Artists = Prefer(id3.GetArtists(), Artists);
            AlbumArtists = Prefer(id3.GetAlbumArtists(), AlbumArtists);
            Composers = Prefer(id3.GetComposers(), Composers);
            Genres = Prefer([.. id3.GetGenres()], Genres);
            Comment = id3.GetCanonicalComment() is { Length: > 0 } text
                ? text
                : TagFile.GetTag(TagTypes.Id3v1, create: false)?.Comment;
            InitialKey = Id3KeyFrames.InitialKey(id3);
            Lyrics = Id3KeyFrames.Lyrics(id3);
            Moods = [.. id3.GetMoods()];
            Lyricists = id3.GetLyricists();
            LyricLanguages = id3.GetLyricLanguages();
            Rating = id3.GetRating();
            InvolvedPeople = id3.GetInvolvedPeople();
            MusicianCredits = id3.GetMusicianCredits();
            OriginalArtists = Prefer(Id3ContainerReads.OriginalArtists(id3), OriginalArtists);
            OriginalAlbum = Id3ContainerReads.OriginalAlbum(id3) ?? OriginalAlbum;
            OriginalReleaseDate = Id3ContainerReads.OriginalReleaseDate(id3) ?? OriginalReleaseDate;
            foreach (OwnedRating rating in Id3ContainerReads.Ratings(id3).Where(IsSeedableOwner))
            {
                SetRating(rating.Owner, rating.PopmByte);
            }
        }
    }

    /// <summary>The default owner's rating is seeded through <see cref="VorbisCommentFile.Rating"/>; an owner that cannot
    /// be part of a Vorbis field name stays readable only in the ID3 tag.</summary>
    private static bool IsSeedableOwner(OwnedRating rating) =>
        rating.Owner != PopmOwner.Default && VorbisComments.IsFieldName(TagText.OwnedRatingField(VorbisFields.Rating.Value, rating.Owner));

    private protected override string? ReplayGainTrackGainOfOtherTags => Id3v2 is { } id3 ? Id3KeyFrames.ReplayGainTrackGain(id3) : null;

    private protected override string? InitialKeyOfOtherTags => Id3v2 is { } id3 ? Id3KeyFrames.InitialKey(id3) : null;

    private protected override string? LyricsOfOtherTags => Id3v2 is { } id3 ? Id3KeyFrames.Lyrics(id3) : null;

    // UserText and Comments write the Vorbis comments, never these frames.
    private protected override IEnumerable<RawTagEntry> RawEntriesOfOtherTags =>
        Id3v2 is { } id3 ? Id3RawFrames.Read(id3).Select(entry => entry with { WritableRegion = TagRegion.None }) : [];

    private Id3v2Tag? Id3v2 => TagFile.GetTag(TagTypes.Id3v2, create: false) as Id3v2Tag;

    private protected override SdtsAudioRange? FindAudioRange(FileStream stream) => FlacAudioLayout.Find(stream);

    private protected override Stream? OpenAudio(FileStream stream) => AudioFileBytes.OpenRange(stream, FlacAudioLayout.Find(stream));

    private static IReadOnlyList<string> Prefer(IReadOnlyList<string> values, IReadOnlyList<string> otherwise) =>
        values.Count > 0 ? values : otherwise;
}

using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Shared;
using TagLib;
using TagLib.Ogg;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>A FLAC file. Values are read from and written to its Vorbis comments. When it has none, the values of
/// <see cref="ISdtsContainer"/> start from its ID3 tag; an <c>SDTS_*</c> value in an ID3 tag is not read. Existing ID3
/// tags are kept and not updated; an ID3v2.2 or ID3v2.3 tag is saved as ID3v2.4 with the same values. Its audio is
/// found without the ID3v2 and APEv2 tags in front and the APEv2, ID3v2 and ID3v1 tags at the end.</summary>
public sealed class FlacFile : VorbisCommentFile
{
    private const string TagLibBpmField = "TEMPO";
    private const string TagLibLabelField = "ORGANIZATION";
    private const string TagLibRoleField = "ARTISTROLE";

    /// <summary>Opens <paramref name="file"/> for tag reading and writing.</summary>
    public FlacFile(FileInfo file)
        : base(file, static path => new FlacTagFile(path))
    {
        TagFile.RestoreLegacyId3Text();
        if (!TagFile.TagTypesOnDisk.HasFlag(TagTypes.Xiph))
        {
            CompleteCommentsFromOtherTags();
        }
    }

    /// <summary>TagLib fills the missing comments itself, but leaves out some values, uses other names for two and copies
    /// the cover, which the picture block already holds.</summary>
    private void CompleteCommentsFromOtherTags()
    {
        if (TagFile.GetTag(TagTypes.Xiph, create: true) is not XiphComment comment)
        {
            return;
        }

        comment.Pictures = [];
        Bpm = (int)comment.BeatsPerMinute;
        Labels = comment.GetField(TagLibLabelField);
        comment.RemoveField(TagLibBpmField);
        comment.RemoveField(TagLibLabelField);
        comment.RemoveField(TagLibRoleField);

        if (TagFile.GetTag(TagTypes.Id3v2, create: false) is Id3v2Tag id3)
        {
            Artists = Prefer(id3.GetArtists(), Artists);
            AlbumArtists = Prefer(id3.GetAlbumArtists(), AlbumArtists);
            Composers = Prefer(id3.GetComposers(), Composers);
            Genres = Prefer([.. id3.GetGenres()], Genres);
            Comment = id3.GetCanonicalComment() is { Length: > 0 } text
                ? text
                : TagFile.GetTag(TagTypes.Id3v1, create: false)?.Comment;
            Moods = [.. id3.GetMoods()];
            Lyricists = id3.GetLyricists();
            LyricLanguages = id3.GetLyricLanguages();
            Rating = id3.GetRating();
            InvolvedPeople = id3.GetInvolvedPeople();
            MusicianCredits = id3.GetMusicianCredits();
        }
    }

    private protected override SdtsAudioRange? FindAudioRange(FileStream stream) => FlacAudioLayout.Find(stream);

    private protected override Stream? OpenAudio(FileStream stream) => AudioFileBytes.OpenRange(stream, FlacAudioLayout.Find(stream));

    private static IReadOnlyList<string> Prefer(IReadOnlyList<string> values, IReadOnlyList<string> otherwise) =>
        values.Count > 0 ? values : otherwise;
}

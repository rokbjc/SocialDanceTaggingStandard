using SocialDanceTaggingStandard.Id3;
using TagLib;
using TagLib.Ogg;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>A FLAC file. Values are read from and written to its Vorbis comments. When it has none, the values of
/// <see cref="ISdtsContainer"/> start from its ID3 tag; an <c>SDTS_*</c> value in an ID3 tag is not read. Existing ID3
/// tags are kept and not updated.</summary>
public sealed class FlacFile : VorbisCommentFile
{
    private const string TagLibBpmField = "TEMPO";
    private const string TagLibLabelField = "ORGANIZATION";

    /// <summary>Opens <paramref name="file"/> for tag reading and writing.</summary>
    public FlacFile(FileInfo file)
        : base(file, static path => new FlacTagFile(path))
    {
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

        if (TagFile.GetTag(TagTypes.Id3v2, create: false) is Id3v2Tag id3)
        {
            Genres = [.. id3.GetGenres()];
            Moods = [.. id3.GetMoods()];
            Lyricists = id3.GetLyricists();
            Rating = id3.GetRating();
            InvolvedPeople = id3.GetInvolvedPeople();
            MusicianCredits = id3.GetMusicianCredits();
        }
    }
}

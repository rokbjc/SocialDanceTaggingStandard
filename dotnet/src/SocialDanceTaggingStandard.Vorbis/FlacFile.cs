namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>A FLAC file. Values are read from and written to its Vorbis comments. When it has none, the standard
/// values (title, artists, genre) start from its ID3 tag; an <c>SDTS_*</c> value in an ID3 tag is not read. Existing
/// ID3 tags are kept and not updated.</summary>
public sealed class FlacFile : VorbisCommentFile
{
    /// <summary>Opens <paramref name="file"/> for tag reading and writing.</summary>
    public FlacFile(FileInfo file)
        : base(file, static path => new FlacTagFile(path))
    {
    }
}

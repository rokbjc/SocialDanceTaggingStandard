namespace SocialDanceTaggingStandard.Containers;

/// <summary>The tag format a container stores its values in. WAV and AIFF files carry an ID3v2 tag, FLAC files
/// carry Vorbis comments.</summary>
public enum TagFormat
{
    /// <summary>An ID3v2 tag: MP3, and the ID3 chunk of WAV and AIFF files.</summary>
    Id3v2 = 1,

    /// <summary>The iTunes item list (<c>ilst</c>) of an MP4 file.</summary>
    Mp4 = 2,

    /// <summary>Vorbis comments: Opus, Ogg Vorbis and FLAC files.</summary>
    VorbisComment = 3,
}

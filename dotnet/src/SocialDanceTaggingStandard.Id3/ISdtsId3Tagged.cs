namespace SocialDanceTaggingStandard.Id3;

/// <summary>A container that can carry an ID3v2 tag: an MP3 file, and a FLAC, WAV or AIFF file with an ID3 tag or
/// chunk.</summary>
public interface ISdtsId3Tagged
{
    /// <summary>The ID3v2 tag of the file; null when the file carries none. Use <see cref="Id3Tag.CreateDetached"/> where a
    /// tag is needed anyway.</summary>
    Id3Tag? Id3Tag { get; }
}

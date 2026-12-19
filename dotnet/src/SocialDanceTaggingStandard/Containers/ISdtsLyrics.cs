namespace SocialDanceTaggingStandard.Containers;

/// <summary>The unsynchronised lyrics of a container: ID3 <c>USLT</c>, Vorbis <c>LYRICS</c>, MP4 <c>©lyr</c>.</summary>
/// <remarks>Separate from <see cref="ISdtsContainer"/>, so a consumer's own container does not have to implement
/// it.</remarks>
public interface ISdtsLyrics
{
    /// <summary>The lyrics; null when absent. A set replaces every lyrics frame, field or atom with one; null, empty or
    /// white space removes them all.</summary>
    string? Lyrics { get; set; }
}

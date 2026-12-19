namespace SocialDanceTaggingStandard.Containers;

/// <summary>The musical key and the ReplayGain track gain of a container. The key is text that SDTS neither parses nor
/// normalises: <c>Abm</c> and <c>8A</c> read back as they were written.</summary>
/// <remarks>Separate from <see cref="ISdtsContainer"/>, so a consumer's own container does not have to implement
/// it.</remarks>
public interface ISdtsKeyAndGain
{
    /// <summary>The initial key: ID3 <c>TKEY</c>, Vorbis <c>INITIALKEY</c>, MP4 <c>----:com.apple.iTunes:initialkey</c>.
    /// Null when absent. A value is written as one text, never split; null, empty or white space removes it.</summary>
    string? InitialKey { get; set; }

    /// <summary>The first non-blank <c>REPLAYGAIN_TRACK_GAIN</c> value, its name matched ignoring case: ID3
    /// <c>TXXX</c>, Vorbis field, MP4 <c>----:com.apple.iTunes</c> atom, read as <see cref="Decibels.TryParse"/> reads
    /// it. Null when absent or when that value is not a number. SDTS does not write it.</summary>
    Decibels? ReplayGainTrackGain { get; }
}

namespace SocialDanceTaggingStandard.Containers;

/// <summary>The coding of an audio stream.</summary>
public enum SdtsAudioCodec
{
    /// <summary>A coding SDTS does not name, or one the file does not state; MPEG Layer I and II are here.</summary>
    Unknown,

    /// <summary>MPEG audio Layer III, in an MPEG audio file or in MP4.</summary>
    Mp3,

    /// <summary>Advanced Audio Coding, in MP4.</summary>
    Aac,

    /// <summary>Apple Lossless, in MP4.</summary>
    Alac,

    /// <summary>Free Lossless Audio Codec.</summary>
    Flac,

    /// <summary>Vorbis, in Ogg.</summary>
    Vorbis,

    /// <summary>Opus, in Ogg.</summary>
    Opus,

    /// <summary>Uncompressed integer samples, in WAV or AIFF.</summary>
    Pcm,

    /// <summary>Uncompressed IEEE floating-point samples, in WAV.</summary>
    IeeeFloat,
}

/// <summary>The file format that holds an audio stream.</summary>
public enum SdtsAudioContainer
{
    /// <summary>A format SDTS does not name.</summary>
    Unknown,

    /// <summary>A file of MPEG audio frames, usually <c>.mp3</c>.</summary>
    MpegAudio,

    /// <summary>An ISO base media file: <c>.m4a</c>, <c>.m4b</c>, <c>.mp4</c>.</summary>
    Mp4,

    /// <summary>An Ogg file: <c>.ogg</c>, <c>.opus</c>.</summary>
    Ogg,

    /// <summary>A native FLAC file.</summary>
    Flac,

    /// <summary>A RIFF WAVE file.</summary>
    Wav,

    /// <summary>An AIFF file.</summary>
    Aiff,
}

/// <summary>What a file states about its audio stream when it is opened. Unknown is <see cref="SdtsAudioCodec.Unknown"/>
/// or null, never 0.</summary>
/// <param name="Codec">The coding of the stream; <see cref="SdtsAudioCodec.Unknown"/> when the file holds more than one
/// audio stream.</param>
/// <param name="Container">The file format.</param>
/// <param name="Channels">The number of channels.</param>
/// <param name="BitsPerSample">The sample size of a lossless stream (PCM, IEEE float, FLAC, ALAC); null for a lossy
/// one, which has none.</param>
/// <param name="CodecDescription">Text for display, for example <c>MPEG Version 1 Audio, Layer 3</c>. Its wording may
/// change between versions, so compare <paramref name="Codec"/> instead. Empty when the file states nothing.</param>
public sealed record SdtsStreamFacts(
    SdtsAudioCodec Codec,
    SdtsAudioContainer Container,
    int? Channels,
    int? BitsPerSample,
    string CodecDescription)
{
    /// <summary>Nothing known.</summary>
    public static SdtsStreamFacts Unknown { get; } = new(SdtsAudioCodec.Unknown, SdtsAudioContainer.Unknown, null, null, "");
}

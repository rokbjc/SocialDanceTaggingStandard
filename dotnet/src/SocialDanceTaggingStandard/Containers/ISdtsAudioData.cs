namespace SocialDanceTaggingStandard.Containers;

/// <summary>
/// The audio of a file apart from its tags, read from the file as it is on disk now: changes not yet saved are not
/// seen, and a call before or after <see cref="ISdtsContainer.Save"/> on the same instance reads what is on disk at
/// that moment. A member of a disposed container throws <see cref="ObjectDisposedException"/>. The file is opened for
/// reading with read sharing, so a file that another handle locks throws <see cref="IOException"/>: on Windows a handle
/// with write access or without read sharing, on Linux and macOS only an exclusive one (<see cref="FileShare.None"/>),
/// because .NET locks there are advisory. Unknown is null, never the whole file in place of the audio.
/// </summary>
/// <remarks>Separate from <see cref="ISdtsContainer"/>, so a consumer's own container does not have to implement
/// it.</remarks>
public interface ISdtsAudioData
{
    /// <summary>The byte range of the audio, without any tag or metadata block; null when it cannot be told apart from
    /// the metadata or the file is cut short. For Ogg it spans the audio pages, whose bytes can change on a tag-only
    /// change, because a writer renumbers every later page when the header grows or shrinks by a page.</summary>
    SdtsAudioRange? FindAudioRange();

    /// <summary>A new read-only stream, which the caller disposes, over audio content whose bytes do not change on a
    /// tag-only change; null when <see cref="FindAudioRange"/> is null. MP3, MP4 and FLAC give exactly the bytes of
    /// <see cref="FindAudioRange"/>. Ogg gives every audio packet, each preceded by its length as a 4-byte
    /// little-endian unsigned integer, without the page headers. The file stays open for reading, and closed to
    /// writers, until the stream is disposed.</summary>
    Stream? OpenAudio();
}

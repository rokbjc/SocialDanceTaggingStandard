using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>An Ogg file: <c>.opus</c> or <c>.ogg</c>. Its audio is known for a single Opus or Vorbis stream; a file
/// with another codec or more than one logical stream has none.</summary>
public sealed class OggFile : VorbisCommentFile
{
    private const int BitsPerByte = 8;

    /// <summary>Opens <paramref name="file"/> for tag reading and writing. Bytes that are not an Ogg stream with Vorbis
    /// comments throw <see cref="SdtsUnreadableFileException"/>; a locked file throws <see cref="IOException"/>, as
    /// <see cref="ISdtsAudioData"/> tells.</summary>
    public OggFile(FileInfo file)
        : this(file, TagLib.ReadStyle.Average)
    {
    }

    private OggFile(FileInfo file, TagLib.ReadStyle style)
        : base(file, path => OggTagFile.Open(path, style), OggCommentHeader.Instance)
    {
    }

    /// <summary>Opens <paramref name="file"/> like the constructor, but without reading the stream headers: the tags
    /// are read and can be saved, <see cref="VorbisCommentFile.Duration"/>, <see cref="AudioBitrate"/> and
    /// <see cref="VorbisCommentFile.SampleRate"/> are 0 and the codec of the stream facts is unknown.</summary>
    public static OggFile OpenTagsOnly(FileInfo file) => new(file, TagLib.ReadStyle.None);

    /// <summary>The bitrate in kbps. Opus headers do not state one, so for Opus it is the average over the audio
    /// pages.</summary>
    public override int AudioBitrate => base.AudioBitrate is > 0 and var stated ? stated : AverageBitrate;

    private int AverageBitrate => Duration > TimeSpan.Zero
        ? (int)Math.Round(AudioLength * BitsPerByte / Duration.TotalMilliseconds)
        : 0;

    private protected override SdtsAudioRange? FindAudioRange(FileStream stream) => OggAudioLayout.FindRange(stream);

    private protected override Stream? OpenAudio(FileStream stream)
    {
        if (OggAudioLayout.FindRange(stream) is not null)
        {
            return new OggPacketStream(stream);
        }

        stream.Dispose();
        return null;
    }
}

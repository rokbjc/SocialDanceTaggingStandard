using SocialDanceTaggingStandard.Id3;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>An Ogg file: <c>.opus</c> or <c>.ogg</c>. Its audio is known for a single Opus or Vorbis stream; a file
/// with another codec or more than one logical stream has none.</summary>
public sealed class OggFile : VorbisCommentFile
{
    private const int BitsPerByte = 8;

    /// <summary>Opens <paramref name="file"/> for tag reading and writing.</summary>
    public OggFile(FileInfo file)
        : base(file, static path => new OggTagFile(path))
    {
    }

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

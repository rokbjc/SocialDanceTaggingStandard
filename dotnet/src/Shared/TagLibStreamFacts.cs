using SocialDanceTaggingStandard.Containers;
using TagLib;
using TagLib.Mpeg4;

namespace SocialDanceTaggingStandard.Shared;

/// <summary>The stream facts of a file that TagLib# has parsed with its audio properties.</summary>
internal static class TagLibStreamFacts
{
    private const int MpegLayer3 = 3;
    private const ushort WavePcm = 1;
    private const ushort WaveIeeeFloat = 3;

    private static readonly ByteVector AlacEntry = "alac";
    private static readonly ByteVector Mp4AudioEntry = "mp4a";
    private static readonly ByteVector ElementaryStreamDescriptor = "esds";

    // ISO/IEC 14496-1 object type indications.
    private static readonly byte[] AacObjectTypes = [0x40, 0x66, 0x67, 0x68];
    private static readonly byte[] Mp3ObjectTypes = [0x69, 0x6B];

    internal static SdtsStreamFacts Of(TagLib.File file)
    {
        SdtsAudioContainer container = file switch
        {
            TagLib.Mpeg.AudioFile => SdtsAudioContainer.MpegAudio,
            TagLib.Mpeg4.File => SdtsAudioContainer.Mp4,
            TagLib.Ogg.File => SdtsAudioContainer.Ogg,
            TagLib.Flac.File => SdtsAudioContainer.Flac,
            TagLib.Riff.File => SdtsAudioContainer.Wav,
            TagLib.Aiff.File => SdtsAudioContainer.Aiff,
            _ => SdtsAudioContainer.Unknown,
        };
        if (file.Properties is not { } properties)
        {
            return SdtsStreamFacts.Unknown with { Container = container };
        }

        if (properties.Codecs.OfType<IAudioCodec>().ToArray() is not [var audio])
        {
            return new SdtsStreamFacts(SdtsAudioCodec.Unknown, container, Positive(properties.AudioChannels), null, properties.Description ?? "");
        }

        SdtsAudioCodec codec = CodecOf(audio);
        int? bitsPerSample = codec switch
        {
            SdtsAudioCodec.Alac when audio is IsoAudioSampleEntry entry => Positive(entry.AudioSampleSize),
            SdtsAudioCodec.Flac or SdtsAudioCodec.Pcm or SdtsAudioCodec.IeeeFloat when audio is ILosslessAudioCodec lossless
                => Positive(lossless.BitsPerSample),
            _ => null,
        };
        return new SdtsStreamFacts(codec, container, Positive(audio.AudioChannels), bitsPerSample, audio.Description ?? "");
    }

    private static SdtsAudioCodec CodecOf(IAudioCodec audio) => audio switch
    {
        TagLib.Mpeg.AudioHeader { AudioLayer: MpegLayer3 } => SdtsAudioCodec.Mp3,
        TagLib.Flac.StreamHeader => SdtsAudioCodec.Flac,
        TagLib.Ogg.Codecs.Vorbis => SdtsAudioCodec.Vorbis,
        TagLib.Ogg.Codecs.Opus => SdtsAudioCodec.Opus,
        IsoAudioSampleEntry entry => CodecOf(entry),
        TagLib.Riff.WaveFormatEx { FormatTag: WavePcm } => SdtsAudioCodec.Pcm,
        TagLib.Riff.WaveFormatEx { FormatTag: WaveIeeeFloat } => SdtsAudioCodec.IeeeFloat,
        TagLib.Aiff.StreamHeader => SdtsAudioCodec.Pcm,
        _ => SdtsAudioCodec.Unknown,
    };

    private static SdtsAudioCodec CodecOf(IsoAudioSampleEntry entry)
    {
        if (entry.BoxType == AlacEntry)
        {
            return SdtsAudioCodec.Alac;
        }

        if (entry.BoxType != Mp4AudioEntry)
        {
            return SdtsAudioCodec.Unknown;
        }

        // An mp4a entry without a descriptor is AAC, the coding nearly every such file holds.
        if (entry.GetChildRecursively(ElementaryStreamDescriptor) is not AppleElementaryStreamDescriptor descriptor)
        {
            return SdtsAudioCodec.Aac;
        }

        return AacObjectTypes.Contains(descriptor.ObjectTypeId) ? SdtsAudioCodec.Aac
            : Mp3ObjectTypes.Contains(descriptor.ObjectTypeId) ? SdtsAudioCodec.Mp3
            : SdtsAudioCodec.Unknown;
    }

    private static int? Positive(int value) => value > 0 ? value : null;
}

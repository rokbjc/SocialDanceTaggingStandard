using SocialDanceTaggingStandard;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Files;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Mp4;
using SocialDanceTaggingStandard.Vorbis;

namespace SocialDanceTaggingStandard.ConsumerProbe;

/// <summary>Compile-proof: a consumer touches every record category through SdtsFile and names no
/// media-library type from the underlying tagging engine. If this compiles against only
/// the container packages, the gateway is self-sufficient.</summary>
public static class RecordProbe
{
    public static void RoundTripAny(FileInfo source) => RoundTrip(SdtsFile.Open(source));

    public static void RoundTripMp3(FileInfo source) => RoundTrip(SdtsFile.OpenId3(source));

    public static void RoundTripMp4(FileInfo source) => RoundTrip(SdtsFile.OpenMp4(source));

    public static void RoundTripOgg(FileInfo source) => RoundTrip(SdtsFile.OpenOgg(source));

    private static void RoundTrip(SdtsFile opened)
    {
        using SdtsFile file = opened;

        file.Dances = ["Lindy Hop", "Balboa"];          // SDTS TXXX field (typed)
        file.PlaybackStart = System.TimeSpan.FromSeconds(8);
        file.EndingType = EndingType.Definitive;
        file.Gates = file.Gates.WithGate(FieldIds.Bpm, 1);

        file.Container.Genres = ["Swing"];              // standard TCON via the container
        file.Container.Bpm = 250;                       // TBPM
        file.Container.Rating = 196;                    // POPM byte
        file.Container.Labels = ["Decca"];              // TPUB
        file.Container.MusicianCredits = [new("piano", "Count Basie")];
        var duration = file.Container.Duration;         // audio prop (TimeSpan)
        var _ = file.Container.AudioBitrate;

        file.Set(new TagKey("FS_ENERGY"), "7");          // arbitrary TXXX by key
        file.Save();
    }
}

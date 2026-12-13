using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.MediaMonkey;
using SocialDanceTaggingStandard.Mp4;
using SocialDanceTaggingStandard.Sync;
using SocialDanceTaggingStandard.Vorbis;

namespace SocialDanceTaggingStandard.Samples;

/// <summary>
/// Scenario 13: one code path for MP3, MP4 and Opus. The file extension picks the container once; everything after
/// that works on <see cref="ISdtsContainer"/> and <see cref="SdtsFile"/>.
/// </summary>
internal static class OtherContainers
{
    public static bool IsSupported(FileInfo file) =>
        file.Extension.ToUpperInvariant() is ".MP3" or ".M4A" or ".M4B" or ".MP4" or ".OPUS" or ".OGG";

    public static void RunWithFile(FileInfo file)
    {
        using ISdtsContainer container = Open(file);
        using var sdts = new SdtsFile(container);
        Console.WriteLine($"  [{file.Name}] dances '{string.Join("; ", sdts.Dances)}', bpm {sdts.Bpm}, rating {sdts.Rating}");

        using var mediaMonkey = new MediaMonkeyMirror(container);
        SyncReport report = mediaMonkey.Sync();
        Console.WriteLine($"  MediaMonkey columns: {report.Changed} fields would change (nothing is saved here)");
    }

    private static ISdtsContainer Open(FileInfo file) => file.Extension.ToUpperInvariant() switch
    {
        ".MP3" => new Id3File(file),
        ".M4A" or ".M4B" or ".MP4" => new Mp4File(file),
        ".OPUS" or ".OGG" => new OggFile(file),
        _ => throw new NotSupportedException($"'{file.Name}' is not a supported audio file."),
    };
}

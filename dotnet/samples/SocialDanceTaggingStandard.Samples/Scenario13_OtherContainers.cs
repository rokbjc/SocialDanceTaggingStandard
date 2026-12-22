using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Files;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.MediaMonkey;
using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.Samples;

/// <summary>
/// Scenario 13: one code path for MP3, MP4, Ogg and FLAC. <see cref="AudioFileFormats"/> picks the container; everything
/// after that works on <see cref="ISdtsContainer"/> and <see cref="SdtsFile"/>.
/// </summary>
internal static class OtherContainers
{
    public static bool IsSupported(FileInfo file) => AudioFileFormats.Default.Supports(file);

    public static void RunWithFile(FileInfo file)
    {
        using ISdtsContainer container = AudioFileFormats.Default.Open(file);
        using var sdts = new SdtsFile(container);
        Console.WriteLine($"  [{file.Name}] dances '{string.Join("; ", sdts.Dances)}', bpm {sdts.Bpm}, rating {sdts.Rating}");

        using var mediaMonkey = new MediaMonkeyMirror(container);
        SyncReport report = mediaMonkey.Sync();
        Console.WriteLine($"  MediaMonkey columns: {report.Changed} fields would change (nothing is saved here)");
    }
}

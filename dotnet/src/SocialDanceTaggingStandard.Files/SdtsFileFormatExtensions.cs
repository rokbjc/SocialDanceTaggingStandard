using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;

namespace SocialDanceTaggingStandard.Files;

/// <summary>Opens a file through the <see cref="SdtsFile"/> gateway without naming its format.</summary>
public static class SdtsFileFormatExtensions
{
    extension(SdtsFile)
    {
        /// <summary>Opens <paramref name="file"/> in one of the <see cref="AudioFileFormats.Default"/> formats.</summary>
        public static SdtsFile Open(FileInfo file) => AudioFileFormats.Default.Open(file, container => new SdtsFile(container));

        /// <summary>Opens <paramref name="file"/> in one of the <see cref="AudioFileFormats.Default"/> formats, applies
        /// <paramref name="mutate"/> and saves.</summary>
        public static void Edit(FileInfo file, Action<SdtsFile> mutate) =>
            AudioFileFormats.Default.Edit(file, container => new SdtsFile(container), mutate);
    }
}

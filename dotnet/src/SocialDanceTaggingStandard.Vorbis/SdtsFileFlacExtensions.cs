using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>Opens FLAC files through the same <see cref="SdtsFile"/> gateway as MP3 files.</summary>
public static class SdtsFileFlacExtensions
{
    extension(SdtsFile)
    {
        /// <summary>Opens <paramref name="file"/> as a FLAC file.</summary>
        public static SdtsFile OpenFlac(FileInfo file) => new(new FlacFile(file));

        /// <summary>Opens <paramref name="file"/> as a FLAC file, applies <paramref name="mutate"/> and saves.</summary>
        public static void EditFlac(FileInfo file, Action<SdtsFile> mutate)
        {
            ArgumentNullException.ThrowIfNull(mutate);

            using SdtsFile sdts = OpenFlac(file);
            mutate(sdts);
            sdts.Save();
        }
    }
}

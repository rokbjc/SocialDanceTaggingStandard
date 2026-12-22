using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>Opens Ogg files (<c>.opus</c>, <c>.ogg</c>) through the same <see cref="SdtsFile"/> gateway as MP3
/// files.</summary>
public static class SdtsFileOggExtensions
{
    extension(SdtsFile)
    {
        /// <summary>Opens <paramref name="file"/> as an Ogg file.</summary>
        public static SdtsFile OpenOgg(FileInfo file) => new(new OggFile(file));

        /// <summary>Opens <paramref name="file"/> as an Ogg file, applies <paramref name="mutate"/> and saves.</summary>
        public static void EditOgg(FileInfo file, Action<SdtsFile> mutate)
        {
            ArgumentNullException.ThrowIfNull(mutate);

            using SdtsFile sdts = OpenOgg(file);
            mutate(sdts);
            sdts.Save();
        }
    }
}

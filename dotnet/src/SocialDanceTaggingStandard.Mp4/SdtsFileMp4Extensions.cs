using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;

namespace SocialDanceTaggingStandard.Mp4;

/// <summary>Opens MP4 files through the same <see cref="SdtsFile"/> gateway as MP3 files.</summary>
public static class SdtsFileMp4Extensions
{
    extension(SdtsFile)
    {
        /// <summary>Opens <paramref name="file"/> as an MP4 file.</summary>
        public static SdtsFile OpenMp4(FileInfo file) => new(new Mp4File(file));

        /// <summary>Opens <paramref name="file"/> as an MP4 file, applies <paramref name="mutate"/> and saves.</summary>
        public static void EditMp4(FileInfo file, Action<SdtsFile> mutate)
        {
            ArgumentNullException.ThrowIfNull(mutate);

            using SdtsFile sdts = OpenMp4(file);
            mutate(sdts);
            sdts.Save();
        }
    }
}

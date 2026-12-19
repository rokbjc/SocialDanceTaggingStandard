using SocialDanceTaggingStandard.Containers;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>Opens MP3 files through the <see cref="SdtsFile"/> gateway.</summary>
public static class SdtsFileId3Extensions
{
    extension(SdtsFile)
    {
        /// <summary>Opens <paramref name="file"/> as an ID3 file and wires the gateway over its TXXX region.</summary>
        public static SdtsFile OpenId3(FileInfo file) => new(new Id3File(file));

        /// <summary>Opens <paramref name="file"/> as an ID3 file, applies <paramref name="mutate"/>, saves and disposes.
        /// Wrap this in a re-read/retry loop for race-safe persistence.</summary>
        public static void EditId3(FileInfo file, Action<SdtsFile> mutate)
        {
            ArgumentNullException.ThrowIfNull(mutate);

            using SdtsFile sdts = OpenId3(file);
            mutate(sdts);
            sdts.Save();
        }
    }
}

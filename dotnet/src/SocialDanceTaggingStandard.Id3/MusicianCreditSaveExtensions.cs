using File = TagLib.File;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>Saves a TagLib# file without losing its musician credits or the bytes of its unchanged ID3v2.4 frames.</summary>
public static class MusicianCreditSaveExtensions
{
    extension(File file)
    {
        /// <summary>
        /// Saves the file. Its ID3v2 tag keeps its <c>TMCL</c> frame, which <see cref="File.Save"/> of TagLib# 2.3.0 removes
        /// unless the caller used <see cref="TagLib.Tag.PerformersRole"/>; when both exist, the <c>TMCL</c> frame wins and
        /// <see cref="TagLib.Tag.PerformersRole"/> is cleared. A Latin-1 frame whose text no longer fits Latin-1 is written as
        /// UTF-8. A text, comment or lyrics frame whose values equal those of its frame in the ID3v2.4 tag on disk is
        /// written back byte for byte, whatever encoding was set in memory.
        /// </summary>
        public void SaveKeepingMusicianCredits()
        {
            ArgumentNullException.ThrowIfNull(file);
            Id3TagSave.Save(file);
        }
    }
}

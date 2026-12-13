using SocialDanceTaggingStandard.TestKit;

namespace SocialDanceTaggingStandard.Tests;

internal static class SyntheticAudio
{
    /// <summary>Writes a minimal audio file of the format that the extension of <paramref name="name"/> names.</summary>
    public static FileInfo Write(DirectoryInfo directory, string name)
    {
        var file = new FileInfo(Path.Join(directory.FullName, name));
        switch (file.Extension.ToUpperInvariant())
        {
            case ".MP3":
                SyntheticMp3.Write(file);
                break;
            case ".M4A":
                SyntheticMp4.Write(file);
                break;
            case ".FLAC":
                SyntheticFlac.Write(file);
                break;
            default:
                SyntheticOpus.Write(file);
                break;
        }

        return file;
    }
}

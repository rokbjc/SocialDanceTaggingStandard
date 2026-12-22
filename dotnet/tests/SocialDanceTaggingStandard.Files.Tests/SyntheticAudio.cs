using SocialDanceTaggingStandard.TestKit;

namespace SocialDanceTaggingStandard.Tests;

internal static class SyntheticAudio
{
    private const uint AiffFrames = SyntheticRiff.SampleRate / 10;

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
            case ".OGG":
                SyntheticVorbis.Write(file);
                break;
            case ".WAV":
                SyntheticRiff.Write(file, SyntheticRiff.Wave(
                    SyntheticRiff.WaveFormat(), SyntheticRiff.WaveChunk("data", SyntheticRiff.Samples(SyntheticRiff.SampleRate / 5))));
                break;
            case ".AIF" or ".AIFF":
                SyntheticRiff.Write(file, SyntheticRiff.Aiff(
                    SyntheticRiff.AiffCommon(AiffFrames), SyntheticRiff.AiffSound(SyntheticRiff.Samples((int)AiffFrames * 2))));
                break;
            default:
                SyntheticOpus.Write(file);
                break;
        }

        return file;
    }
}

namespace SocialDanceTaggingStandard.TestKit;

/// <summary>Builds an untagged MP3 file of silent MPEG frames.</summary>
public static class SyntheticMp3
{
    private const int FrameLength = 417;
    private const int FrameCount = 8;

    private static readonly byte[] FrameHeader = [0xFF, 0xFB, 0x90];

    public static void Write(FileInfo file)
    {
        var audio = new byte[FrameLength * FrameCount];
        for (int frame = 0; frame < FrameCount; frame++)
        {
            FrameHeader.CopyTo(audio, frame * FrameLength);
        }

        File.WriteAllBytes(file.FullName, audio);
    }
}

namespace SocialDanceTaggingStandard.TestKit;

internal static class OggAudioPackets
{
    private static readonly int[] Lengths = [120, 0, 255, 2400, 510, 37, 900, 254, 256, 64, 1300, 7, 480, 999, 1];

    internal static IReadOnlyList<byte[]> Create(int seed) =>
        [.. Lengths.Select((length, index) => Enumerable.Range(0, length).Select(i => (byte)((i * seed) + index)).ToArray())];
}

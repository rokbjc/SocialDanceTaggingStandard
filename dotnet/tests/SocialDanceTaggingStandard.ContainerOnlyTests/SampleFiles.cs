using System.Text;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Files;
using SocialDanceTaggingStandard.TestKit;
using Xunit;
using static SocialDanceTaggingStandard.TestKit.SyntheticId3v24;

namespace SocialDanceTaggingStandard.ContainerOnlyTests;

public enum SampleFormat
{
    Mp3 = 1,
    M4a = 2,
    Flac = 3,
    Opus = 4,
}

/// <summary>Files of each format with a few entries of their own, written byte by byte without a binding.</summary>
internal static class SampleFiles
{
    internal const string SeedTitle = "Seed title";
    internal const string SeedValue = "seed value";
    internal const string MoodbarOwner = "Moodbar Cache";

    internal static readonly TagKey SeedKey = new("FS_SEED");
    internal static readonly PopmOwner OtherOwner = new("other@example.com");
    internal static readonly byte[] PrivatePayload = [1, 2, 3, 0, 255];
    internal static readonly byte[] Cover = [0xFF, 0xD8, 0xFF, 0xE0, 0, 16, 7, 7];

    private const string ITunesMean = "com.apple.iTunes";

    internal static TheoryData<SampleFormat> All => [SampleFormat.Mp3, SampleFormat.M4a, SampleFormat.Flac, SampleFormat.Opus];

    internal static FileInfo Write(DirectoryInfo directory, SampleFormat format)
    {
        var file = new FileInfo(Path.Join(directory.FullName, "sample" + ExtensionOf(format)));
        switch (format)
        {
            case SampleFormat.Mp3:
                WriteMp3(file, Build(
                    ("TIT2", Text(Latin1, SeedTitle)),
                    ("TXXX", Text(Latin1, SeedKey.Value, "\0", SeedValue)),
                    ("COMM", Text(Latin1, "eng", "\0", "seed comment")),
                    ("PRIV", [.. Encoding.Latin1.GetBytes(MoodbarOwner), 0, .. PrivatePayload]),
                    ("POPM", [.. Encoding.Latin1.GetBytes(OtherOwner.Value), 0, 64, 0, 0, 0, 5])));
                break;
            case SampleFormat.M4a:
                SyntheticMp4.Write(file,
                    SyntheticMp4.Text("©nam", SeedTitle),
                    SyntheticMp4.Freeform(ITunesMean, SeedKey.Value, SeedValue),
                    SyntheticMp4.Freeform("org.example", "OTHER", "x"),
                    SyntheticMp4.Box("covr", SyntheticMp4.Data(13, Cover)),
                    SyntheticMp4.Text("©cmt", "seed comment"));
                break;
            case SampleFormat.Flac:
                SyntheticFlac.Write(file, VorbisSeed);
                break;
            case SampleFormat.Opus:
                SyntheticOpus.Write(file, VorbisSeed);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(format), format, "Not a sample format.");
        }

        return file;
    }

    internal static ISdtsContainer Open(FileInfo file) => AudioFileFormats.Default.Open(file);

    internal static void Edit(FileInfo file, Action<ISdtsContainer> mutate)
    {
        using ISdtsContainer container = Open(file);
        mutate(container);
        container.Save();
    }

    private static string[] VorbisSeed =>
    [
        "TITLE=" + SeedTitle,
        SeedKey.Value + "=" + SeedValue,
        "Mixed=case kept",
        "COMMENT=seed comment",
        "RATING:" + OtherOwner.Value + "=0.25",
    ];

    private static string ExtensionOf(SampleFormat format) => format switch
    {
        SampleFormat.Mp3 => ".mp3",
        SampleFormat.M4a => ".m4a",
        SampleFormat.Flac => ".flac",
        SampleFormat.Opus => ".opus",
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Not a sample format."),
    };
}

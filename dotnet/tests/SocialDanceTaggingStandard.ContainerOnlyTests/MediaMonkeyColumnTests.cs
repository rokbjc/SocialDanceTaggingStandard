using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.MediaMonkey;
using SocialDanceTaggingStandard.Sync;
using SocialDanceTaggingStandard.TestKit;
using Xunit;

namespace SocialDanceTaggingStandard.ContainerOnlyTests;

public sealed class MediaMonkeyColumnTests : IDisposable
{
    private const string Gates = "Bpm:1; Genres:2";
    private const string Occasion = "Social";

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-container-only-");

    public static TheoryData<SampleFormat> Formats => SampleFiles.All;

    public void Dispose() => _directory.Delete(recursive: true);

    [Theory]
    [MemberData(nameof(Formats))]
    public void Custom10AndOccasion_WrittenThroughTheColumns_ReadBack(SampleFormat format)
    {
        FileInfo file = SampleFiles.Write(_directory, format);
        SampleFiles.Edit(file, container =>
        {
            ISdtsKeyedSource columns = MediaMonkeyColumns.Open(container);
            columns.Set(MmNamedColumns.Custom10, Gates);
            columns.Set(MmNamedColumns.Occasion, Occasion);
        });

        using ISdtsContainer reopened = SampleFiles.Open(file);
        ISdtsKeyedSource read = MediaMonkeyColumns.Open(reopened);
        Assert.Equal(Gates, read.Get(MmNamedColumns.Custom10));
        Assert.Equal(Occasion, read.Get(MmNamedColumns.Occasion));
        Assert.Contains(MmNamedColumns.Custom10, read.Keys);
        Assert.Contains(MmNamedColumns.Occasion, read.Keys);
        Assert.Equal(SampleFiles.SeedValue, reopened.UserText.Get(SampleFiles.SeedKey));

        SourceKey custom10 = MediaMonkeyColumns.KeyOf(MmNamedColumns.Custom10, reopened.Format) ?? throw new InvalidOperationException("Every format has a home for Custom10.");
        Assert.Contains(reopened.RawEntries, entry => entry.Key.Matches(custom10));
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void Quality_RoundTrips_OrIsRefusedWithoutAHome(SampleFormat format)
    {
        FileInfo file = SampleFiles.Write(_directory, format);
        byte[] before = File.ReadAllBytes(file.FullName);
        using (ISdtsContainer container = SampleFiles.Open(file))
        {
            ISdtsKeyedSource columns = MediaMonkeyColumns.Open(container);
            if (MediaMonkeyColumns.KeyOf(MmNamedColumns.Quality, container.Format) is null)
            {
                var refusal = Assert.Throws<SdtsFieldNotSupportedException>(() => columns.Set(MmNamedColumns.Quality, "HQ"));
                Assert.Equal(RefusalReason.NoHome, refusal.Reason);
                Assert.Equal(container.Format, refusal.Format);
                Assert.Null(columns.Get(MmNamedColumns.Quality));
                Assert.Equal(before, File.ReadAllBytes(file.FullName));
                return;
            }

            columns.Set(MmNamedColumns.Quality, "HQ");
            container.Save();
        }

        using ISdtsContainer reopened = SampleFiles.Open(file);
        Assert.Equal("HQ", MediaMonkeyColumns.Open(reopened).Get(MmNamedColumns.Quality));
    }

    [Fact]
    public void Id3Columns_InOtherLanguagesOnly_ReadTheFirstFrame_AndAWriteLeavesOneFrameInXxx()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "languages.mp3"));
        SyntheticId3v24.WriteMp3(file, SyntheticId3v24.Build(
            ("COMM", SyntheticId3v24.Text(SyntheticId3v24.Latin1, "eng", "Songs-DB_Custom10", "\0", "Genres:2:ab12")),
            ("COMM", SyntheticId3v24.Text(SyntheticId3v24.Latin1, "deu", "Songs-DB_Custom10", "\0", "other tool")),
            ("COMM", SyntheticId3v24.Text(SyntheticId3v24.Latin1, "fra", "Songs-DB_Occasion", "\0", Occasion))));

        using (ISdtsContainer container = SampleFiles.Open(file))
        {
            ISdtsKeyedSource columns = MediaMonkeyColumns.Open(container);
            Assert.Equal("Genres:2:ab12", columns.Get(MmNamedColumns.Custom10));
            Assert.Equal(Occasion, columns.Get(MmNamedColumns.Occasion));
            columns.Set(MmNamedColumns.Custom10, Gates);
            columns.Set(MmNamedColumns.Occasion, null);
            container.Save();
        }

        IReadOnlyList<(string Id, byte[] Bytes)> frames = SyntheticId3v24.ReadFrames(file);
        byte[] custom10 = Assert.Single(frames, frame => frame.Id == "COMM").Bytes;
        Assert.Equal("XXX"u8.ToArray(), custom10[11..14]);
        using ISdtsContainer reopened = SampleFiles.Open(file);
        ISdtsKeyedSource read = MediaMonkeyColumns.Open(reopened);
        Assert.Equal(Gates, read.Get(MmNamedColumns.Custom10));
        Assert.Null(read.Get(MmNamedColumns.Occasion));
        Assert.Single(reopened.RawEntries, entry => entry.IsComment(new TagKey("Songs-DB_Custom10")));
    }

    [Fact]
    public void Quality_InAnMp4FreeformAtomOfAnotherCase_IsReadAndReplacedByOneAtom()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "quality.m4a"));
        SyntheticMp4.Write(file, SyntheticMp4.Freeform("com.apple.iTunes", "Quality", "HQ"));

        using (ISdtsContainer container = SampleFiles.Open(file))
        {
            ISdtsKeyedSource columns = MediaMonkeyColumns.Open(container);
            Assert.Equal("HQ", columns.Get(MmNamedColumns.Quality));
            Assert.Contains(MmNamedColumns.Quality, columns.Keys);
            Assert.Contains(container.RawEntries, entry => entry.IsUserText(MmNamedColumns.Quality));
            columns.Set(MmNamedColumns.Quality, "LQ");
            container.Save();
        }

        using ISdtsContainer reopened = SampleFiles.Open(file);
        Assert.Equal("LQ", MediaMonkeyColumns.Open(reopened).Get(MmNamedColumns.Quality));
        Assert.Single(reopened.RawEntries, entry => entry.IsUserText(MmNamedColumns.Quality));
    }
}

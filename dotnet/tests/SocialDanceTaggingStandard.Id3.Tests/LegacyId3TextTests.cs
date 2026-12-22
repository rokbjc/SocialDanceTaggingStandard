using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.TestKit;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class LegacyId3TextTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-id3v23-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void ASave_KeepsNamesWithASlash()
    {
        FileInfo file = Write(SyntheticId3v23.Build(
            ("TPE1", "AC/DC"), ("TCOM", "A/B; C"), ("TCON", "R&B/Soul; Swing;Blues"), ("TYER", "1938"), ("TDAT", "1601")));

        Retitle(file);

        using var read = new Id3File(file);
        Assert.Equal(["AC/DC"], read.Artists);
        Assert.Equal(["A/B", "C"], read.Composers);
        Assert.Equal(["R&B/Soul", "Swing", "Blues"], read.Genres);
        Assert.Equal(1938, read.Year);
        Assert.Equal("New", read.Title);
    }

    [Theory]
    [InlineData("eng", "eng")]
    [InlineData("engfra", "eng", "fra")]
    [InlineData("French", "French")]
    public void LanguageCodesWithoutASeparator_AreSplit(string stored, params string[] expected)
    {
        FileInfo file = Write(SyntheticId3v23.Build(("TLAN", stored)));

        using var read = new Id3File(file);
        Assert.Equal(expected, read.LyricLanguages);
    }

    [Fact]
    public void ASave_KeepsTheCreditsOfIpls()
    {
        FileInfo file = Write(SyntheticId3v23.Build(
            ("IPLS", "producer\0John Hammond\0Mixer\0Al/Bo\0"), ("TMCL", "piano\0Count Basie"), ("TPE1", "A\0B")));

        Retitle(file);

        using var read = new Id3File(file);
        Assert.Equal([new("producer", "John Hammond"), new("mix", "Al/Bo")], read.InvolvedPeople);
        Assert.Equal([new("piano", "Count Basie")], read.MusicianCredits);
        Assert.Equal(["A", "B"], read.Artists);
        Assert.Empty(read.Tag.GetFrames("IPLS"));
    }

    [Fact]
    public void Utf16Text_IsRestored()
    {
        FileInfo file = Write(SyntheticId3v23.BuildUtf16("IPLS", "producer", "Dvořák"));

        Retitle(file);

        using var read = new Id3File(file);
        Assert.Equal([new("producer", "Dvořák")], read.InvolvedPeople);
    }

    [Fact]
    public void ASave_KeepsLinks()
    {
        const string Link = "Amazon\0http://a/b";
        FileInfo file = Write(SyntheticId3v23.Build(("WXXX", Link)));

        Retitle(file);

        Assert.Contains(Link, System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(file.FullName)), StringComparison.Ordinal);
    }

    [Fact]
    public void RepeatedSaves_OfAnUnsynchronisedTag_KeepLinks()
    {
        const byte Unsynchronisation = 0x80;
        const int FlagsOffset = 5;
        const string Link = "\u00FF\u00E0Amazon\0http://a/b";
        byte[] tag = SyntheticId3v23.Build(("WXXX", Link));
        tag[FlagsOffset] = Unsynchronisation;
        FileInfo file = Write(tag);

        using (var opened = new Id3File(file))
        {
            opened.Save();
            opened.Save();
        }

        Assert.Contains(Link, System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(file.FullName)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0105", "1638", "1938-05-01T16:38")]
    [InlineData("3112", "9999", "1938-12-31")]
    [InlineData("9999", "1638", "1938")]
    [InlineData("0525", "1638", "1938-05-25T16:38")]
    public void TheDate_ReadsTheDayBeforeTheMonth(string dayAndMonth, string time, string expected)
    {
        FileInfo file = Write(SyntheticId3v23.Build(("TYER", "1938"), ("TDAT", dayAndMonth), ("TIME", time)));

        Retitle(file);

        using var read = new Id3File(file);
        Assert.Equal([expected], TagLib.Id3v2.TextInformationFrame.Get(read.Tag, "TDRC", false).Text);
        Assert.Equal(1938, read.Year);
    }

    [Fact]
    public void AnId3v22File_KeepsEveryFieldAfterASave()
    {
        FileInfo file = Write(SyntheticId3v23.BuildVersion22(
            ("TSP", "Basie"), ("RVA", "x"), ("GP1", "Group"), ("TXT", "Wordy"), ("IPL", "producer\0John Hammond"), ("TP1", "AC/DC")));

        Retitle(file);

        using var read = new Id3File(file);
        Assert.Equal(["AC/DC"], read.Artists);
        Assert.Equal(["Wordy"], read.Lyricists);
        Assert.Equal([new("producer", "John Hammond")], read.InvolvedPeople);
        Assert.Equal(["Basie"], read.Tag.PerformersSort);
        Assert.Empty(read.Tag.GetFrames("TOLY"));
        Assert.Single(read.Tag.GetFrames("GRP1"));
    }

    [Fact]
    public void TheAddedId3v1Tag_HasTheWholeName()
    {
        FileInfo file = Write(SyntheticId3v23.Build(("TPE1", "AC/DC")));

        Retitle(file);

        using var read = TagLib.File.Create(file.FullName);
        Assert.Equal(["AC/DC"], read.GetTag(TagLib.TagTypes.Id3v1).Performers);
    }

    [Fact]
    public void AGenreCode_ReadsAsItsName()
    {
        FileInfo file = Write(SyntheticId3v23.Build(("TCON", "(8)\0Swing")));

        using var read = new Id3File(file);

        Assert.Equal(["Jazz", "Swing"], read.Genres);
    }

    [Fact]
    public void ADamagedFrameSize_FailsOnlyWhereTagLibFails()
    {
        const int FirstFrameSize = 14;
        byte[] tag = SyntheticId3v23.Build(("TPE1", "AC/DC"), ("TIT2", "T"));
        tag[FirstFrameSize] = 0xFF;
        FileInfo file = Write(tag);

        Exception? expected = Record.Exception(() => TagLib.File.Create(file.FullName).Dispose());
        Exception? actual = Record.Exception(() => new Id3File(file).Dispose());

        Assert.Equal(expected?.GetType(), actual is SdtsUnreadableFileException unreadable ? unreadable.InnerException?.GetType() : actual?.GetType());
    }

    private static void Retitle(FileInfo file)
    {
        using var opened = new Id3File(file);
        opened.Title = "New";
        opened.Save();
    }

    private FileInfo Write(byte[] tag)
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.mp3"));
        SyntheticMp3.Write(file);
        File.WriteAllBytes(file.FullName, [.. tag, .. File.ReadAllBytes(file.FullName)]);
        return file;
    }
}

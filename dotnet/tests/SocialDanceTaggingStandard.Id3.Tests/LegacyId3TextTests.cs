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
    public void AGenreCode_ReadsAsItsName()
    {
        FileInfo file = Write(SyntheticId3v23.Build(("TCON", "(8)")));

        using var read = new Id3File(file);

        Assert.Equal(["Jazz"], read.Genres);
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

        Assert.Equal(expected?.GetType(), actual?.GetType());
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

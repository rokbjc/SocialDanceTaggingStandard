using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.TestKit;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class Id3FallbackTagTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-id3v1-");
    private readonly FileInfo _file;

    public Id3FallbackTagTests() => _file = new FileInfo(Path.Join(_directory.FullName, "song.mp3"));

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void AnMp3WithOnlyId3v1_ReadsItsFields_AsTagLibReadsThem()
    {
        WriteWithTrailer(SyntheticTrailers.Id3v1("Old Title"));

        using var mp3 = new Id3File(_file);
        using TagLib.File tagLib = TagLib.File.Create(_file.FullName);

        Assert.Equal("Old Title", mp3.Title);
        Assert.Equal(["artist"], mp3.Artists);
        Assert.Equal("album", mp3.Album);
        Assert.Equal(1938, mp3.Year);
        Assert.Equal("comment", mp3.Comment);
        Assert.Equal(tagLib.Tag.Genres, mp3.Genres);
        Assert.Equal((tagLib.Tag.Title, tagLib.Tag.Album, (int)tagLib.Tag.Year), (mp3.Title, mp3.Album, mp3.Year ?? 0));
    }

    [Fact]
    public void ApeComesBeforeId3v1_AsInTheTagLibTag()
    {
        WriteWithTrailer([.. SyntheticTrailers.ApeV2("Title", "Ape Title"), .. SyntheticTrailers.Id3v1("Old Title")]);

        using var mp3 = new Id3File(_file);
        using TagLib.File tagLib = TagLib.File.Create(_file.FullName);

        Assert.Equal("Ape Title", tagLib.Tag.Title);
        Assert.Equal(tagLib.Tag.Title, mp3.Title);
        Assert.Equal("album", mp3.Album);
    }

    [Fact]
    public void TheId3v2Value_Wins()
    {
        WriteWithTrailer(SyntheticTrailers.Id3v1("Old Title"));
        using (var mp3 = new Id3File(_file))
        {
            mp3.Title = "New Title";
            mp3.Save();
        }

        using var read = new Id3File(_file);
        Assert.Equal("New Title", read.Title);
        Assert.Equal("album", read.Album);
    }

    [Fact]
    public void AFieldSetToEmpty_ReadsEmpty_AndTheFallbackTagIsNotWritten()
    {
        WriteWithTrailer(SyntheticTrailers.Id3v1("Old Title"));
        byte[] trailer = File.ReadAllBytes(_file.FullName)[^128..];

        using (var mp3 = new Id3File(_file))
        {
            mp3.Title = null;
            mp3.Year = null;
            Assert.Null(mp3.Title);
            Assert.Null(mp3.Year);
            mp3.Genres = ["Swing"];
            mp3.Save();
        }

        Assert.Equal(trailer, File.ReadAllBytes(_file.FullName)[^128..]);
    }

    private void WriteWithTrailer(byte[] trailer)
    {
        SyntheticMp3.Write(_file);
        File.WriteAllBytes(_file.FullName, [.. File.ReadAllBytes(_file.FullName), .. trailer]);
    }
}

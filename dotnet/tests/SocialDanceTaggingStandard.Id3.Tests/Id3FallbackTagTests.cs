using SocialDanceTaggingStandard.Containers;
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

    [Fact]
    public void StoredGenres_LeaveOutTheId3v1Genre_ThatGenresFallsBackTo_BesideAnId3v2TagWithoutTcon()
    {
        SyntheticId3v24.WriteMp3(_file, SyntheticId3v24.Build(("TIT2", SyntheticId3v24.Text(SyntheticId3v24.Latin1, "T"))));
        File.WriteAllBytes(_file.FullName, [.. File.ReadAllBytes(_file.FullName), .. SyntheticTrailers.Id3v1("Old Title")]);
        using TagLib.File tagLib = TagLib.File.Create(_file.FullName);
        var id3v2 = (TagLib.Id3v2.Tag)tagLib.GetTag(TagLib.TagTypes.Id3v2, create: true);

        using ISdtsContainer mp3 = new Id3File(_file);

        Assert.Equal(["Blues"], mp3.Genres);
        Assert.Empty(mp3.StoredGenres);
        Assert.Equal(id3v2.GetGenres(), mp3.StoredGenres);
    }

    [Fact]
    public void StoredGenres_OfAnMp3WithoutAnId3v2Tag_AreWhatTagLibCopiesIntoTheNewTag()
    {
        WriteWithTrailer(SyntheticTrailers.Id3v1("Old Title"));
        using TagLib.File tagLib = TagLib.File.Create(_file.FullName);
        var id3v2 = (TagLib.Id3v2.Tag)tagLib.GetTag(TagLib.TagTypes.Id3v2, create: true);

        using ISdtsContainer mp3 = new Id3File(_file);

        Assert.Equal(["Blues"], mp3.StoredGenres);
        Assert.Equal(id3v2.GetGenres(), mp3.StoredGenres);
    }

    [Theory]
    [InlineData("(17)")]
    [InlineData("17")]
    [InlineData("Swing\0Blues")]
    public void StoredGenres_AreTheGenresOfTheId3v2Tag_AsTagLibNamesANumericCode(string tcon)
    {
        SyntheticId3v24.WriteMp3(_file, SyntheticId3v24.Build(("TCON", SyntheticId3v24.Text(SyntheticId3v24.Latin1, tcon))));
        File.WriteAllBytes(_file.FullName, [.. File.ReadAllBytes(_file.FullName), .. SyntheticTrailers.Id3v1("Old Title")]);
        using TagLib.File tagLib = TagLib.File.Create(_file.FullName);
        var id3v2 = (TagLib.Id3v2.Tag)tagLib.GetTag(TagLib.TagTypes.Id3v2);

        using ISdtsContainer mp3 = new Id3File(_file);

        Assert.Equal(id3v2.GetGenres(), mp3.StoredGenres);
        Assert.NotEmpty(mp3.StoredGenres);
        Assert.DoesNotContain(tcon, mp3.StoredGenres);
    }

    [Fact]
    public void SavingAnMp3WithOnlyAnId3v2Tag_AddsNoTagBehindTheAudio()
    {
        SyntheticId3v24.WriteMp3(_file, SyntheticId3v24.Build(("TIT2", SyntheticId3v24.Text(SyntheticId3v24.Latin1, "T"))));
        byte[] audio = SyntheticMp3Bytes();

        using (var mp3 = new Id3File(_file))
        {
            mp3.Album = "New Album";
            mp3.Save();
        }

        Assert.Equal(audio, File.ReadAllBytes(_file.FullName)[^audio.Length..]);
    }

    [Fact]
    public void SavingAnMp3OpenedForTagsOnly_AddsNoTagBehindTheAudio()
    {
        SyntheticId3v24.WriteMp3(_file, SyntheticId3v24.Build(("TIT2", SyntheticId3v24.Text(SyntheticId3v24.Latin1, "T"))));
        byte[] audio = SyntheticMp3Bytes();

        using (Id3File mp3 = Id3File.OpenTagsOnly(_file))
        {
            mp3.Album = "New Album";
            mp3.Save();
        }

        Assert.Equal(audio, File.ReadAllBytes(_file.FullName)[^audio.Length..]);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void SavingAnMp3_KeepsItsApeAndId3v1Trailers_ByteForByte_AndAddsNoOther(bool hasApe, bool hasId3v1)
    {
        byte[] trailers = [.. hasApe ? SyntheticTrailers.ApeV2("Title", "Ape Title") : [], .. hasId3v1 ? SyntheticTrailers.Id3v1("Old Title") : []];
        SyntheticId3v24.WriteMp3(_file, SyntheticId3v24.Build(("TIT2", SyntheticId3v24.Text(SyntheticId3v24.Latin1, "T"))));
        File.WriteAllBytes(_file.FullName, [.. File.ReadAllBytes(_file.FullName), .. trailers]);
        byte[] tail = [.. SyntheticMp3Bytes(), .. trailers];

        using (var mp3 = new Id3File(_file))
        {
            mp3.Album = "New Album";
            mp3.Save();
        }

        Assert.Equal(tail, File.ReadAllBytes(_file.FullName)[^tail.Length..]);
    }

    private byte[] SyntheticMp3Bytes()
    {
        var audioOnly = new FileInfo(Path.Join(_directory.FullName, "audio.mp3"));
        SyntheticMp3.Write(audioOnly);
        return File.ReadAllBytes(audioOnly.FullName);
    }

    private void WriteWithTrailer(byte[] trailer)
    {
        SyntheticMp3.Write(_file);
        File.WriteAllBytes(_file.FullName, [.. File.ReadAllBytes(_file.FullName), .. trailer]);
    }
}

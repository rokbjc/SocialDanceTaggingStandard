using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.TestKit;
using SocialDanceTaggingStandard.Vorbis;
using Xunit;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Tests;

public sealed class FlacFileTests : IDisposable
{
    private static readonly byte[] Application = [.. "test"u8, 1, 2, 3];
    private static readonly byte[] Picture = [0, 0, 0, 3, 0, 0, 0, 9, .. "image/png"u8, .. new byte[20], 0, 0, 0, 2, 7, 8];

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-flac-");
    private readonly FileInfo _file;

    public FlacFileTests() => _file = new FileInfo(Path.Join(_directory.FullName, "song.flac"));

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void Fields_AreWrittenAsVorbisComments()
    {
        SyntheticFlac.Write(_file);

        SdtsFile.EditFlac(_file, sdts =>
        {
            sdts.Dances = ["Lindy Hop", "Balboa"];
            sdts.Genre = ["Swing", "Hot Jazz"];
            sdts.Container.Labels = ["Decca"];
            sdts.Container.MusicianCredits = [new("piano", "Count Basie")];
        });

        Assert.Equal(
            ["GENRE=Hot Jazz", "GENRE=Swing", "LABEL=Decca", "PERFORMER=Count Basie (piano)", "SDTS_DANCES=Lindy Hop; Balboa"],
            SyntheticFlac.ReadComments(_file).Order(StringComparer.Ordinal));
        Assert.Equal(SyntheticFlac.Audio, SyntheticFlac.ReadAudio(_file));
    }

    [Fact]
    public void RepeatedSaves_KeepAudioPicturesAndOtherBlocks()
    {
        SyntheticFlac.Write(_file, [(SyntheticFlac.ApplicationBlock, Application), (SyntheticFlac.PictureBlock, Picture)], "ENCODER=x");

        using (var file = new FlacFile(_file))
        {
            file.Title = new string('A', 20_000);
            file.Save();
            file.Title = "Short";
            file.Save();
        }

        Assert.Equal(["ENCODER=x", "TITLE=Short"], SyntheticFlac.ReadComments(_file).Order(StringComparer.Ordinal));
        Assert.Equal([Picture], SyntheticFlac.ReadBlocks(_file, SyntheticFlac.PictureBlock));
        Assert.Equal([Application], SyntheticFlac.ReadBlocks(_file, SyntheticFlac.ApplicationBlock));
        Assert.Equal(SyntheticFlac.Audio, SyntheticFlac.ReadAudio(_file));
    }

    [Fact]
    public void AFileWithoutComments_KeepsItsCoverOnce()
    {
        SyntheticFlac.WriteWithoutComments(_file, Picture);

        SdtsFile.EditFlac(_file, sdts => sdts.Dances = ["Balboa"]);

        Assert.Equal(["SDTS_DANCES=Balboa"], SyntheticFlac.ReadComments(_file));
        Assert.Equal([Picture], SyntheticFlac.ReadBlocks(_file, SyntheticFlac.PictureBlock));
    }

    [Fact]
    public void AMalformedPictureComment_DoesNotBlockTheSave()
    {
        SyntheticFlac.Write(_file, "METADATA_BLOCK_PICTURE=AAAA");

        SdtsFile.EditFlac(_file, sdts => sdts.Dances = ["Balboa"]);

        Assert.Equal(["METADATA_BLOCK_PICTURE=AAAA", "SDTS_DANCES=Balboa"], SyntheticFlac.ReadComments(_file).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void AudioProperties_ComeFromTheStreamInfo()
    {
        SyntheticFlac.Write(_file);
        using var file = new FlacFile(_file);

        Assert.Equal(SyntheticFlac.Duration, file.Duration);
        Assert.Equal(44_100, file.SampleRate);
        Assert.Equal(SyntheticFlac.Audio.Length * 8 / 1000 / 2, file.AudioBitrate);
    }

    [Fact]
    public void AnId3Tag_IsKeptWithItsCredits_AndFillsMissingVorbisComments()
    {
        var id3 = new Id3v2Tag
        {
            Version = 4,
            Title = "From ID3",
            BeatsPerMinute = 180,
            Performers = ["Count Basie"],
            PerformersRole = ["piano"],
        };
        id3.SetLabels(["Decca"]);
        id3.SetMoods(["Happy", "Playful"]);
        id3.SetRating(196);
        SyntheticFlac.WriteWithoutComments(_file, Picture);
        File.WriteAllBytes(_file.FullName, [.. id3.Render().Data, .. File.ReadAllBytes(_file.FullName)]);

        SdtsFile.EditFlac(_file, sdts =>
        {
            Assert.Equal("From ID3", sdts.Container.Title);
            Assert.Equal(180, sdts.Bpm);
            Assert.Equal(["Decca"], sdts.Container.Labels);
            Assert.Equal(["Happy", "Playful"], sdts.Container.Moods);
            Assert.Equal([new MusicianCredit("piano", "Count Basie")], sdts.Container.MusicianCredits);
            Assert.NotNull(sdts.Rating);
            sdts.Dances = ["Balboa"];
        });

        using var file = new TagLib.Flac.File(_file.FullName);
        var kept = (Id3v2Tag)file.GetTag(TagLib.TagTypes.Id3v2);
        Assert.Equal("From ID3", kept.Title);
        Assert.Equal([new MusicianCredit("piano", "Count Basie")], kept.GetMusicianCredits());
        var comments = (TagLib.Ogg.XiphComment)file.GetTag(TagLib.TagTypes.Xiph);
        Assert.Equal(["Balboa"], comments.GetField("SDTS_DANCES"));
        Assert.Equal(["180"], comments.GetField("BPM"));
        Assert.Empty(comments.GetField("TEMPO"));
    }

    [Fact]
    public void AnId3v23Tag_FillsMissingVorbisComments()
    {
        SyntheticFlac.WriteWithoutComments(_file, Picture);
        Prepend(SyntheticId3v23.Build(
            ("TPE1", "AC/DC"), ("IPLS", "producer\0John Hammond"), ("COMM", "engSongs-DB_Custom1\0private column")));

        SdtsFile.EditFlac(_file, sdts => sdts.Dances = ["Balboa"]);

        using var file = new FlacFile(_file);
        Assert.Equal(["AC/DC"], file.Artists);
        Assert.Equal([new InvolvedPerson("producer", "John Hammond")], file.InvolvedPeople);
        Assert.Null(file.Comment);
    }

    [Fact]
    public void AnId3v23Tag_BesideVorbisComments_KeepsItsCredits()
    {
        SyntheticFlac.Write(_file, "TITLE=T");
        Prepend(SyntheticId3v23.Build(("IPLS", "producer\0John Hammond")));

        SdtsFile.EditFlac(_file, sdts => sdts.Dances = ["Balboa"]);

        using var file = new TagLib.Flac.File(_file.FullName);
        Assert.Equal([new InvolvedPerson("producer", "John Hammond")],
            ((Id3v2Tag)file.GetTag(TagLib.TagTypes.Id3v2)).GetInvolvedPeople());
    }

    private void Prepend(byte[] tag) =>
        File.WriteAllBytes(_file.FullName, [.. tag, .. File.ReadAllBytes(_file.FullName)]);
}

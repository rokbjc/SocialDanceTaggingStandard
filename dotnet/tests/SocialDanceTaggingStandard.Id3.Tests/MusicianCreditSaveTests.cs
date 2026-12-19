using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.TestKit;
using TagLib;
using Xunit;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Tests;

public sealed class MusicianCreditSaveTests : IDisposable
{
    private static readonly MusicianCredit[] Credits = [new("piano", "Count Basie"), new("tenor saxophone", "Lester Young")];

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-tmcl-");
    private readonly FileInfo _mp3;

    public MusicianCreditSaveTests()
    {
        _mp3 = new FileInfo(Path.Join(_directory.FullName, "song.mp3"));
        SyntheticMp3.Write(_mp3);
        using var file = new Id3File(_mp3);
        file.MusicianCredits = Credits;
        file.Save();
    }

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void Id3File_KeepsExistingCredits_OnAnUnrelatedEdit()
    {
        using (var file = new Id3File(_mp3))
        {
            file.Title = "Ja-Da";
            file.Save();
            file.Title = "Tickle-Toe";
            file.Save();
            Assert.Equal(Credits, file.MusicianCredits);
        }

        Assert.Equal(Credits, ReadCredits());
    }

    [Fact]
    public void PlainTagLibSave_StillLosesTheCredits()
    {
        using (var file = TagLib.File.Create(_mp3.FullName))
        {
            file.Save();
        }

        Assert.Empty(ReadCredits());
    }

    [Fact]
    public void TheExtension_KeepsTheCredits_AlsoAfterPerformersRoleWasRead()
    {
        using (var file = TagLib.File.Create(_mp3.FullName))
        {
            file.Tag.Performers = ["Count Basie"];
            _ = file.Tag.PerformersRole;
            file.SaveKeepingMusicianCredits();
        }

        Assert.Equal(Credits, ReadCredits());
    }

    [Fact]
    public void TheExtension_WritesPerformersRole_WhenThereAreNoCredits()
    {
        using (var file = TagLib.File.Create(_mp3.FullName))
        {
            ((Id3v2Tag)file.GetTag(TagTypes.Id3v2)).SetMusicianCredits([]);
            file.Tag.Performers = ["Count Basie"];
            file.Tag.PerformersRole = ["organ"];
            file.SaveKeepingMusicianCredits();
        }

        Assert.Equal([new MusicianCredit("organ", "Count Basie")], ReadCredits());
    }

    private IReadOnlyList<MusicianCredit> ReadCredits()
    {
        using var file = new Id3File(_mp3);
        return file.MusicianCredits;
    }
}

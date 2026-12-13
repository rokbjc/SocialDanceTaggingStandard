using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.MediaMonkey;
using SocialDanceTaggingStandard.Mp4;
using SocialDanceTaggingStandard.Sync;
using SocialDanceTaggingStandard.TestKit;
using SocialDanceTaggingStandard.Vorbis;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class MediaMonkeyNamedColumnTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-mm-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void Map_CoversTheSameFieldsAndColumnsAsId3()
    {
        MirrorMap.Validate(MediaMonkeyNamedColumnMap.Map);

        Assert.Equal(
            MediaMonkeyMirrorMap.Map.Select(m => (m.Field, m.CanonicalKey, m.MirrorKey.Value.Replace("Songs-DB_", "", StringComparison.Ordinal).ToUpperInvariant())),
            MediaMonkeyNamedColumnMap.Map.Select(m => (m.Field, m.CanonicalKey, m.MirrorKey.Value)));
    }

    [Fact]
    public void Mp4_ExportsAndImportsMediaMonkeyColumns()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.m4a"));
        SyntheticMp4.Write(file, SyntheticMp4.Freeform(Mp4FreeformName.Mean, "SDTS_VOCALITY", "Instrumental"));

        AssertColumnsFollow(() => new Mp4File(file));

        Assert.Equal([["Edited in MediaMonkey"]], SyntheticMp4.ReadFreeform(file, "SDTS_VOCALITY"));
        Assert.Equal([["Edited in MediaMonkey"]], SyntheticMp4.ReadFreeform(file, "CUSTOM3"));
    }

    [Fact]
    public void Opus_ExportsAndImportsMediaMonkeyColumns()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.opus"));
        SyntheticOpus.Write(file, "SDTS_VOCALITY=Instrumental");

        AssertColumnsFollow(() => new OggFile(file));

        Assert.Contains("SDTS_VOCALITY=Edited in MediaMonkey", SyntheticOpus.ReadComments(file));
        Assert.Contains("CUSTOM3=Edited in MediaMonkey", SyntheticOpus.ReadComments(file));
    }

    [Fact]
    public void Flac_ExportsAndImportsMediaMonkeyColumns()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.flac"));
        SyntheticFlac.Write(file, "SDTS_VOCALITY=Instrumental");

        AssertColumnsFollow(() => new FlacFile(file));

        Assert.Contains("SDTS_VOCALITY=Edited in MediaMonkey", SyntheticFlac.ReadComments(file));
        Assert.Contains("CUSTOM3=Edited in MediaMonkey", SyntheticFlac.ReadComments(file));
    }

    [Fact]
    public void Mp3File_NeedsAnId3File()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.mp3"));
        SyntheticOpus.Write(new FileInfo(Path.Join(_directory.FullName, "song.opus")));
        File.Move(Path.Join(_directory.FullName, "song.opus"), file.FullName);
        using var container = new OggFile(file);

        Assert.Throws<ArgumentException>(() => new MediaMonkeyMirror(container));
    }

    private static void AssertColumnsFollow(Func<ISdtsContainer> open)
    {
        using (var mirror = new MediaMonkeyMirror(open(), ownsFile: true))
        {
            mirror.Sync();
            mirror.Flush();
        }

        using (ISdtsContainer edited = open())
        {
            Assert.Equal("Instrumental", edited.UserText.Get(MmNamedColumns.Custom3));
            edited.UserText.Set(MmNamedColumns.Custom3, "Edited in MediaMonkey");
            edited.Save();
        }

        using (var mirror = new MediaMonkeyMirror(open(), ownsFile: true))
        {
            mirror.Sync();
            mirror.Flush();
        }
    }
}

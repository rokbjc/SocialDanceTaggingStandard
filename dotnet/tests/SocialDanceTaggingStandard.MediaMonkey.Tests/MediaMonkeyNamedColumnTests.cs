using SocialDanceTaggingStandard.Containers;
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
    public void NamedColumns_HoldEveryColumn_IncludingTheUnmirroredOnes()
    {
        string[] named = [.. typeof(MmNamedColumns).GetFields()
            .Where(field => field.FieldType == typeof(TagKey))
            .Select(field => ((TagKey)field.GetValue(null)!).Value)
            .Order(StringComparer.Ordinal)];

        Assert.Equal(
            typeof(MmColumns).GetFields()
                .Select(field => field.GetValue(null) switch
                {
                    Id3CommentDescription comment => comment.Value["Songs-DB_".Length..],
                    Id3UserTextDescription userText => userText.Value,
                    var other => throw new InvalidOperationException($"MmColumns holds a {other?.GetType()}"),
                })
                .Select(column => column.ToUpperInvariant())
                .Order(StringComparer.Ordinal),
            named);
        Assert.Equal(named, MmNamedColumns.All.Select(column => column.Value).Order(StringComparer.Ordinal));
        Assert.Equal("CUSTOM1", MmNamedColumns.Custom1.Value);
        Assert.Equal("CUSTOM2", MmNamedColumns.Custom2.Value);
        Assert.Equal("CUSTOM8", MmNamedColumns.Custom8.Value);
        Assert.Equal("CUSTOM10", MmNamedColumns.Custom10.Value);
        Assert.Equal("QUALITY", MmNamedColumns.Quality.Value);
    }

    [Fact]
    public void Custom8AndCustom10_WrittenUnderAnM4a_ReadBack()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.m4a"));
        SyntheticMp4.Write(file);

        using (var mp4 = new Mp4File(file))
        {
            mp4.UserText.Set(MmNamedColumns.Custom8, "Live");
            mp4.UserText.Set(MmNamedColumns.Custom10, "bpm:1; genre:2");
            mp4.Save();
        }

        Assert.Equal([["Live"]], SyntheticMp4.ReadFreeform(file, "CUSTOM8"));
        Assert.Equal([["bpm:1; genre:2"]], SyntheticMp4.ReadFreeform(file, "CUSTOM10"));
        using var read = new Mp4File(file);
        Assert.Equal("Live", read.UserText.Get(MmNamedColumns.Custom8));
        Assert.Equal("bpm:1; genre:2", read.UserText.Get(MmNamedColumns.Custom10));
    }

    // MediaMonkey 5 writes and reads only the exact upper-case names under this mean; it neither reads nor removes
    // an atom of another case or under another mean.
    private const string MediaMonkeyMean = "com.apple.iTunes";

    [Fact]
    public void Mp4_ColumnsAsMediaMonkeyWritesThem_ReadBack()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.m4a"));
        SyntheticMp4.Write(
            file,
            SyntheticMp4.Freeform(MediaMonkeyMean, "OCCASION", "LH"),
            SyntheticMp4.Freeform(MediaMonkeyMean, "CUSTOM3", "Instrumental"),
            SyntheticMp4.Freeform(MediaMonkeyMean, "CUSTOM8", "Live"),
            SyntheticMp4.Freeform(MediaMonkeyMean, "CUSTOM10", "bpm:1"));

        using var mp4 = new Mp4File(file);

        Assert.Equal(MediaMonkeyMean, Mp4FreeformName.Mean);
        Assert.Equal("LH", mp4.UserText.Get(MmNamedColumns.Occasion));
        Assert.Equal("Instrumental", mp4.UserText.Get(MmNamedColumns.Custom3));
        Assert.Equal("Live", mp4.UserText.Get(MmNamedColumns.Custom8));
        Assert.Equal("bpm:1", mp4.UserText.Get(MmNamedColumns.Custom10));
    }

    [Fact]
    public void Mp4_AnotherCaseIsReadWithoutTheExactName_AndAWriteReplacesIt_WhileAnotherMeanSurvives()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.m4a"));
        SyntheticMp4.Write(
            file,
            SyntheticMp4.Freeform(MediaMonkeyMean, "occasion", "lower"),
            SyntheticMp4.Freeform(MediaMonkeyMean, "Custom3", "mixed"),
            SyntheticMp4.Freeform(MediaMonkeyMean, "CUSTOM3", "upper"),
            SyntheticMp4.Freeform("com.mediamonkey", "CUSTOM4", "other mean"));

        using (var mp4 = new Mp4File(file))
        {
            Assert.Equal("lower", mp4.UserText.Get(MmNamedColumns.Occasion));
            Assert.Equal("upper", mp4.UserText.Get(MmNamedColumns.Custom3));
            Assert.Null(mp4.UserText.Get(MmNamedColumns.Custom4));

            mp4.UserText.Set(MmNamedColumns.Occasion, "LH");
            mp4.UserText.Set(MmNamedColumns.Custom3, "Vocal");
            mp4.Save();
        }

        Assert.Equal([["LH"]], SyntheticMp4.ReadFreeform(file, "OCCASION"));
        Assert.Empty(SyntheticMp4.ReadFreeform(file, "occasion"));
        Assert.Equal([["Vocal"]], SyntheticMp4.ReadFreeform(file, "CUSTOM3"));
        Assert.Empty(SyntheticMp4.ReadFreeform(file, "Custom3"));
        Assert.Equal([["other mean"]], SyntheticMp4.ReadFreeform(file, "CUSTOM4"));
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

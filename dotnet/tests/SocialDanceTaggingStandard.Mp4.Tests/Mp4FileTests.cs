using System.Reflection;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Mp4;
using SocialDanceTaggingStandard.Sync;
using SocialDanceTaggingStandard.TestKit;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class Mp4FileTests : IDisposable
{
    private const string Mean = Mp4FreeformName.Mean;
    private const uint ImageFlag = 13;
    private const uint IntegerFlag = 21;

    private static readonly byte[] Cover = SyntheticMp4.Box("covr", [SyntheticMp4.Data(ImageFlag, [1, 2, 3, 4])]);

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-mp4-");
    private readonly FileInfo _file;

    public Mp4FileTests() => _file = new FileInfo(Path.Join(_directory.FullName, "song.m4a"));

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void EverySdtsField_RoundTrips_InOneAtomWithOneValue()
    {
        SyntheticMp4.Write(_file);
        string[] names = [.. typeof(SdtsFrames).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field => ((Id3UserTextDescription)field.GetValue(null)!).Value)];

        SdtsFile.EditMp4(_file, sdts =>
        {
            foreach (string name in names)
            {
                sdts.Container.UserText.Set(new TagKey(name), $"{name} č; drugi");
            }
        });

        Assert.NotEmpty(names);
        Assert.All(names, name => Assert.Equal([[$"{name} č; drugi"]], SyntheticMp4.ReadFreeform(_file, name)));
        Assert.Equal(SyntheticMp4.Audio, SyntheticMp4.ReadAudio(_file));
    }

    [Fact]
    public void GatewayFields_RoundTrip_InTheirStandardAtoms()
    {
        SyntheticMp4.Write(_file);

        SdtsFile.EditMp4(_file, sdts =>
        {
            sdts.Dances = ["Lindy Hop", "Balboa"];
            sdts.PlaybackStart = TimeSpan.FromSeconds(8);
            sdts.Genre = ["Swing", "Hot Jazz", "Swing"];
            sdts.Mood = ["Happy", "Playful"];
            sdts.Bpm = 232;
            sdts.Rating = 196;
            sdts.Container.Title = "Title";
            sdts.Container.Artists = ["A", "B"];
            sdts.Container.Album = "Album";
            sdts.Container.AlbumArtists = ["C"];
            sdts.Container.Grouping = "Grouping";
            sdts.Container.Comment = "Comment";
            sdts.Container.Year = 1938;
        });

        using SdtsFile read = SdtsFile.OpenMp4(_file);
        Assert.Equal(["Lindy Hop", "Balboa"], read.Dances);
        Assert.Equal(TimeSpan.FromSeconds(8), read.PlaybackStart);
        Assert.Equal(["Swing", "Hot Jazz"], read.Genre);
        Assert.Equal(["Happy", "Playful"], read.Mood);
        Assert.Equal(232, read.Bpm);
        Assert.Equal(192, read.Rating);
        Assert.Equal("Title", read.Container.Title);
        Assert.Equal(["A", "B"], read.Container.Artists);
        Assert.Equal("Album", read.Container.Album);
        Assert.Equal(["C"], read.Container.AlbumArtists);
        Assert.Equal("Grouping", read.Container.Grouping);
        Assert.Equal("Comment", read.Container.Comments.Get(new TagKey("")));
        Assert.Equal(1938, read.Container.Year);
        Assert.Equal(SyntheticMp4.Duration, read.Container.Duration);
        Assert.Equal([["Swing; Hot Jazz"]], SyntheticMp4.ReadText(_file, "©gen"));
        Assert.Equal([["Happy; Playful"]], SyntheticMp4.ReadFreeform(_file, "MOOD"));
        Assert.Equal([["80"]], SyntheticMp4.ReadText(_file, "rate"));
        Assert.Contains(SyntheticMp4.Box("tmpo", [SyntheticMp4.Data(IntegerFlag, [0, 232])]), SyntheticMp4.ReadItems(_file));
    }

    [Fact]
    public void SeveralValuesOrAtoms_ReadAsFurtherValues_AndAreWrittenAsOne()
    {
        SyntheticMp4.Write(_file,
            SyntheticMp4.Freeform(Mean, "SDTS_DANCES", "Lindy Hop", "Balboa"),
            SyntheticMp4.Freeform(Mean, "SDTS_DANCES", "Charleston"),
            SyntheticMp4.Text("©gen", "Swing", "Hot Jazz"));

        using (SdtsFile sdts = SdtsFile.OpenMp4(_file))
        {
            Assert.Equal(["Lindy Hop", "Balboa", "Charleston"], sdts.Dances);
            Assert.Equal(["Swing", "Hot Jazz"], sdts.Genre);
            sdts.Dances = sdts.Dances;
            sdts.Save();
        }

        Assert.Equal([["Lindy Hop; Balboa; Charleston"]], SyntheticMp4.ReadFreeform(_file, "SDTS_DANCES"));
    }

    [Fact]
    public void Save_KeepsEveryForeignAtomUnchanged()
    {
        byte[][] foreign =
        [
            Cover,
            SyntheticMp4.Freeform("com.serato.dj", "SDTS_DANCES", "other mean"),
            SyntheticMp4.Freeform(Mean, "sdts_dances", "other case"),
            SyntheticMp4.Freeform(Mean, "BARCODE", "1", "2"),
            SyntheticMp4.Text("©day", "1938-05-01"),
            SyntheticMp4.Box("trkn", [SyntheticMp4.Data(0, [0, 0, 0, 3, 0, 9, 0, 0])]),
        ];
        SyntheticMp4.Write(_file, foreign);

        SdtsFile.EditMp4(_file, sdts =>
        {
            sdts.Dances = ["Lindy Hop"];
            sdts.Container.Year = sdts.Container.Year;
        });

        IReadOnlyList<byte[]> items = SyntheticMp4.ReadItems(_file);
        Assert.Equal(foreign, items.Take(foreign.Length));
        Assert.Equal(foreign.Length + 1, items.Count);
    }

    [Fact]
    public void RepeatedSave_OnOneInstance_KeepsTagsAndAudio()
    {
        SyntheticMp4.Write(_file, Cover);
        using (SdtsFile sdts = SdtsFile.OpenMp4(_file))
        {
            foreach (int length in (int[])[10, 3000, 1])
            {
                sdts.OriginalTitle = new string('x', length);
                sdts.Save();

                Assert.Equal([[new string('x', length)]], SyntheticMp4.ReadFreeform(_file, "SDTS_ORIGINAL_TITLE"));
                Assert.Equal(SyntheticMp4.Audio, SyntheticMp4.ReadAudio(_file));
            }
        }

        Assert.Contains(Cover, SyntheticMp4.ReadItems(_file));
    }

    [Fact]
    public void Save_CanBeRetried_WhenTheFileIsLockedAfterASave()
    {
        SyntheticMp4.Write(_file);
        using SdtsFile sdts = SdtsFile.OpenMp4(_file);
        sdts.OriginalTitle = new string('x', 3000);
        sdts.Save();

        using (_file.Open(FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.ThrowsAny<IOException>(sdts.Save);
        }

        sdts.Dances = ["Balboa"];
        sdts.Save();

        Assert.Equal([["Balboa"]], SyntheticMp4.ReadFreeform(_file, "SDTS_DANCES"));
        Assert.Equal([[new string('x', 3000)]], SyntheticMp4.ReadFreeform(_file, "SDTS_ORIGINAL_TITLE"));
        Assert.Equal(SyntheticMp4.Audio, SyntheticMp4.ReadAudio(_file));
    }

    [Fact]
    public void NonLatinKey_RoundTrips_InOneAtom()
    {
        SyntheticMp4.Write(_file);
        using var file = new Mp4File(_file);

        file.UserText.Set(new TagKey("ČAR"), "1");
        file.Save();
        file.UserText.Set(new TagKey("ČAR"), "2");
        file.Save();

        Assert.Equal("2", file.UserText.Get(new TagKey("ČAR")));
        Assert.Equal([["2"]], SyntheticMp4.ReadFreeform(_file, "ČAR"));
        Assert.Throws<ArgumentException>(() => file.UserText.Set(new TagKey(""), "x"));
    }

    [Fact]
    public void ClosedFile_IsNotReopened()
    {
        SyntheticMp4.Write(_file);
        var file = new Mp4File(_file);
        file.Dispose();

        Assert.Throws<ObjectDisposedException>(() => file.Title);
        Assert.Throws<ObjectDisposedException>(file.Save);
    }

    [Fact]
    public void ClearedValue_RemovesTheAtom()
    {
        SyntheticMp4.Write(_file, SyntheticMp4.Freeform(Mean, "SDTS_DANCES", "Balboa"), SyntheticMp4.Text("rate", "80"),
            SyntheticMp4.Text("©day", "1938"), SyntheticMp4.Text("©gen", "Swing"));

        SdtsFile.EditMp4(_file, sdts =>
        {
            sdts.Dances = [];
            sdts.Rating = 0;
            sdts.Genre = [];
            sdts.Bpm = null;
            sdts.Container.Year = null;
        });

        Assert.Empty(SyntheticMp4.ReadItems(_file));
    }

    public static TheoryData<byte[][], byte[][]> UserDataLayouts => new()
    {
        { [], [] },
        { [SyntheticMp4.Empty("udta"), SyntheticMp4.Empty("udta")], [] },
        { [], [SyntheticMp4.Box("udta", [SyntheticMp4.Box("name", [65])])] },
        { [SyntheticMp4.Empty("udta"), SyntheticMp4.UserData(Cover)], [SyntheticMp4.Empty("udta")] },
    };

    [Theory]
    [MemberData(nameof(UserDataLayouts))]
    public void Save_WritesToTheMovieLevelTagList_ForEveryUserDataLayout(byte[][] movieBoxes, byte[][] trackBoxes)
    {
        SyntheticMp4.Write(_file, movieBoxes, trackBoxes, []);

        SdtsFile.EditMp4(_file, sdts => sdts.Dances = ["Balboa"]);
        SdtsFile.EditMp4(_file, sdts => sdts.Vocality = "Instrumental");

        Assert.Equal([["Balboa"]], SyntheticMp4.ReadFreeform(_file, "SDTS_DANCES"));
        Assert.Equal([["Instrumental"]], SyntheticMp4.ReadFreeform(_file, "SDTS_VOCALITY"));
        Assert.Equal(SyntheticMp4.Audio, SyntheticMp4.ReadAudio(_file));
    }

    [Fact]
    public void FragmentedFile_IsReadable_ButRefusesToSave()
    {
        SyntheticMp4.Write(_file, [SyntheticMp4.UserData(SyntheticMp4.Freeform(Mean, "SDTS_DANCES", "Balboa"))], [], [SyntheticMp4.Empty("moof")]);
        byte[] before = File.ReadAllBytes(_file.FullName);
        using SdtsFile sdts = SdtsFile.OpenMp4(_file);

        Assert.Equal(["Balboa"], sdts.Dances);
        Assert.Throws<NotSupportedException>(sdts.Save);
        Assert.Equal(before, File.ReadAllBytes(_file.FullName));
    }

    [Fact]
    public void IsFragmented_IsTrue_ForAFileWithAMovieFragment()
    {
        SyntheticMp4.Write(_file, [SyntheticMp4.UserData()], [], [SyntheticMp4.Empty("moof")]);

        using var mp4 = new Mp4File(_file);

        Assert.True(mp4.IsFragmented);
    }

    [Fact]
    public void IsFragmented_IsFalse_ForAPlainFile_BeforeAndAfterSave()
    {
        SyntheticMp4.Write(_file);
        using var mp4 = new Mp4File(_file);

        Assert.False(mp4.IsFragmented);
        mp4.Title = "Saved";
        mp4.Save();
        Assert.False(mp4.IsFragmented);
    }

    [Fact]
    public void UserTextKeys_ListTheFreeformAtoms_InFileOrder()
    {
        SyntheticMp4.Write(_file,
            SyntheticMp4.Freeform(Mean, "ZETA", "1"),
            SyntheticMp4.Text("©nam", "Title"),
            SyntheticMp4.Freeform(Mean, "CUSTOM8", "Live"),
            SyntheticMp4.Freeform("com.example", "OTHER", "x"),
            SyntheticMp4.Freeform(Mean, "ALPHA", "2"),
            SyntheticMp4.Freeform(Mean, "ZETA", "3"));

        using var mp4 = new Mp4File(_file);
        var keyed = Assert.IsAssignableFrom<ISdtsKeyedSource>(mp4.UserText);

        Assert.Equal(["ZETA", "CUSTOM8", "ALPHA"], keyed.Keys.Select(key => key.Value));
        Assert.All(keyed.Keys, key => Assert.True(keyed.Contains(key)));
    }

    [Fact]
    public void UserTextKeys_FollowEdits_ANewKeyComingLast()
    {
        SyntheticMp4.Write(_file, SyntheticMp4.Freeform(Mean, "ZETA", "1"), SyntheticMp4.Freeform(Mean, "ALPHA", "2"));
        using var mp4 = new Mp4File(_file);
        var keyed = (ISdtsKeyedSource)mp4.UserText;

        keyed.Remove(new TagKey("ZETA"));
        keyed.Set(new TagKey("NEW"), "3");

        Assert.Equal(["ALPHA", "NEW"], keyed.Keys.Select(key => key.Value));
    }

    [Fact]
    public void NumericGenre_IsRead_AndReplacedOnWrite()
    {
        SyntheticMp4.Write(_file, SyntheticMp4.Box("gnre", [SyntheticMp4.Data(0, [0, 9])]));

        SdtsFile.EditMp4(_file, sdts =>
        {
            Assert.Equal(["Jazz"], sdts.Genre);
            sdts.Genre = ["Swing"];
        });

        Assert.Equal([SyntheticMp4.Text("©gen", "Swing")], SyntheticMp4.ReadItems(_file));
    }

    [Fact]
    public void ValuesWithoutAnMp4Home_AreRefused()
    {
        SyntheticMp4.Write(_file);
        using var file = new Mp4File(_file);

        Assert.Throws<NotSupportedException>(() => file.Comments.Set(new TagKey("Songs-DB_Custom3"), "x"));
        Assert.Throws<ArgumentOutOfRangeException>(() => file.Bpm = ushort.MaxValue + 1);
        Assert.Null(file.Comments.Get(new TagKey("Songs-DB_Custom3")));
    }

    [Fact]
    public void Credits_AreOneJoinedAtomPerName()
    {
        SyntheticMp4.Write(_file);

        SdtsFile.EditMp4(_file, sdts =>
        {
            sdts.Container.InvolvedPeople = [new("producer", "A"), new("Producer", "B"), new("remixer", "C")];
            sdts.Container.MusicianCredits = [new("piano", "D"), new("", "E")];
        });

        Assert.Equal([["A; B"]], SyntheticMp4.ReadFreeform(_file, "PRODUCER"));
        Assert.Equal([["C (remixer)"]], SyntheticMp4.ReadFreeform(_file, "INVOLVEDPEOPLE"));
        Assert.Equal([["D (piano); E"]], SyntheticMp4.ReadFreeform(_file, "PERFORMER"));

        SdtsFile.EditMp4(_file, sdts =>
        {
            sdts.Container.InvolvedPeople = [];
            sdts.Container.MusicianCredits = [];
        });

        Assert.Empty(SyntheticMp4.ReadItems(_file));
    }

    [Fact]
    public void ComposerLyricistAndLabel_HaveTheirOwnAtoms()
    {
        SyntheticMp4.Write(_file);

        SdtsFile.EditMp4(_file, sdts =>
        {
            sdts.Container.Composers = ["A", "B"];
            sdts.Container.Lyricists = ["C"];
            sdts.Container.Labels = ["Decca", "Columbia"];
        });

        Assert.Equal([["A; B"]], SyntheticMp4.ReadText(_file, "©wrt"));
        Assert.Equal([["C"]], SyntheticMp4.ReadFreeform(_file, "LYRICIST"));
        Assert.Equal([["Decca; Columbia"]], SyntheticMp4.ReadFreeform(_file, "LABEL"));
    }
}

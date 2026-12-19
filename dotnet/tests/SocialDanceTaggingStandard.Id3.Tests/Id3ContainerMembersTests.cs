using System.Security.Cryptography;
using System.Text;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Sync;
using SocialDanceTaggingStandard.TestKit;
using TagLib.Id3v2;
using Xunit;
using static SocialDanceTaggingStandard.TestKit.SyntheticId3v24;

namespace SocialDanceTaggingStandard.Tests;

public sealed class Id3ContainerMembersTests : IDisposable
{
    private static readonly TagKey Rows = new("FS_ROWS");
    private static readonly TagKey Empty = new("FS_EMPTY");
    private static readonly PopmOwner Player = new("Windows Media Player 9 Series");
    private static readonly PopmOwner Other = new("other@example.org");

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-id3members-");
    private readonly FileInfo _file;

    public Id3ContainerMembersTests() => _file = new FileInfo(Path.Join(_directory.FullName, "song.mp3"));

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void UserTextValues_KeepASemicolonInsideAValue_AndRoundTripAsAList()
    {
        WriteMp3(_file, Build(("TIT2", Text(Utf8, "title"))));

        using (ISdtsContainer mp3 = new Id3File(_file))
        {
            mp3.UserText.SetValues(Rows, ["a; b", "c"]);
            mp3.Save();
        }

        using ISdtsContainer read = new Id3File(_file);
        Assert.Equal(["a; b", "c"], read.UserText.GetValues(Rows));
        Assert.Equal("a; b; c", read.UserText.Get(Rows));
        Assert.Contains(Rows, read.UserText.Keys);
        Assert.Equal<string>(["a; b", "c"], read.RawEntries.Single(entry => entry.IsUserText(Rows)).Values);
    }

    [Fact]
    public void UserTextValues_AnEmptyList_KeepsTheKeyPresentWithNoValue()
    {
        WriteMp3(_file, Build(("TIT2", Text(Utf8, "title"))));

        using (ISdtsContainer mp3 = new Id3File(_file))
        {
            mp3.UserText.SetValues(Empty, []);
            mp3.Save();
        }

        byte[] body = ReadFrames(_file).Single(frame => frame.Id == "TXXX").Bytes[10..];
        Assert.True(body.AsSpan(1).TrimEnd((byte)0).SequenceEqual("FS_EMPTY"u8), Convert.ToHexString(body));
        using ISdtsContainer read = new Id3File(_file);
        AssertPresentAndEmpty(read.UserText.GetValues(Empty));
        Assert.Contains(Empty, read.UserText.PresentKeys);
        Assert.DoesNotContain(Empty, read.UserText.Keys);
        Assert.Null(read.UserText.Get(Empty));
        Assert.False(read.UserText.Contains(Empty));
        Assert.Empty(read.RawEntries.Single(entry => entry.IsUserText(Empty)).Values);
    }

    [Theory]
    [InlineData((byte)0)]
    [InlineData((byte)1)]
    public void UserTextValues_ReadAStoredFrameWithoutAString_AsPresentAndEmpty(byte terminators)
    {
        WriteMp3(_file, Build(("TXXX", [.. Text(Utf8, "FS_EMPTY"), .. new byte[terminators]])));

        using ISdtsContainer mp3 = new Id3File(_file);

        AssertPresentAndEmpty(mp3.UserText.GetValues(Empty));
        Assert.Equal([Empty], mp3.UserText.PresentKeys);
        Assert.Empty(mp3.UserText.Keys);
    }

    [Fact]
    public void UserTextValues_Null_RemovesTheKey()
    {
        WriteMp3(_file, Build(("TXXX", Text(Utf8, "FS_ROWS\0a"))));

        using (ISdtsContainer mp3 = new Id3File(_file))
        {
            mp3.UserText.SetValues(Rows, null);
            mp3.Save();
        }

        using ISdtsContainer read = new Id3File(_file);
        Assert.Null(read.UserText.GetValues(Rows));
        Assert.Empty(read.UserText.PresentKeys);
        Assert.DoesNotContain(ReadFrames(_file), frame => frame.Id == "TXXX");
    }

    [Fact]
    public void UserTextValues_AnEmptyValueBeforeAnother_RoundTrips()
    {
        WriteMp3(_file, Build(("TIT2", Text(Utf8, "title"))));

        using (ISdtsContainer mp3 = new Id3File(_file))
        {
            mp3.UserText.SetValues(Rows, ["", "a"]);
            mp3.Save();
        }

        using ISdtsContainer read = new Id3File(_file);
        Assert.Equal(["", "a"], read.UserText.GetValues(Rows));
    }

    [Fact]
    public void TagLib_DropsATrailingEmptyString_OfAUserTextFrame()
    {
        WriteMp3(_file, Build(("TIT2", Text(Utf8, "title"))));

        using (var mp3 = new Id3File(_file))
        {
            mp3.Tag.AddFrame(new UserTextInformationFrame(Rows.Value, TagLib.StringType.UTF8) { Text = ["a", ""] });
            mp3.Save();
        }

        using var read = new Id3File(_file);
        Assert.Equal(["a"], read.UserText.GetValues(Rows));
    }

    [Theory]
    [InlineData("a", "")]
    [InlineData("")]
    public void UserTextValues_EndingWithAnEmptyString_AreRefusedBeforeTheTagChanges(params string[] values)
    {
        WriteMp3(_file, Build(("TXXX", Text(Utf8, "FS_ROWS\0kept"))));
        using ISdtsContainer mp3 = new Id3File(_file);

        var refusal = Assert.Throws<SdtsFieldNotSupportedException>(() => mp3.UserText.SetValues(Rows, values));

        Assert.Equal(TagFormat.Id3v2, refusal.Format);
        Assert.Equal(Rows.Value, refusal.Field);
        Assert.Null(refusal.FieldId);
        Assert.Equal(RefusalReason.ValueNotRepresentable, refusal.Reason);
        Assert.Equal(["kept"], mp3.UserText.GetValues(Rows));
    }

    [Fact]
    public void UserTextValues_ANullValue_IsAnArgumentError()
    {
        WriteMp3(_file, Build(("TIT2", Text(Utf8, "title"))));
        using ISdtsContainer mp3 = new Id3File(_file);

        Assert.Throws<ArgumentException>(() => mp3.UserText.SetValues(Rows, ["a", null!]));
        Assert.Null(mp3.UserText.GetValues(Rows));
    }

    [Fact]
    public void Ratings_ListEveryOwnerWithARating_InTagOrder()
    {
        WriteMp3(_file, Build(
            ("POPM", Popm(PopmOwner.Default, 196, [0, 0, 0, 0])),
            ("POPM", Popm(Player, 255, [0, 0, 0, 3])),
            ("POPM", Popm(Other, 0, [0, 0, 0, 0]))));

        using ISdtsContainer mp3 = new Id3File(_file);

        Assert.Equal(
            [
                new OwnedRating(PopmOwner.Default, 196, SourceKey.Id3Frame("POPM", "no@email")),
                new OwnedRating(Player, 255, SourceKey.Id3Frame("POPM", Player.Value)),
            ],
            mp3.Ratings);
        Assert.Equal(196, mp3.Rating);
        Assert.True(mp3.Capabilities.HasRatingOwners);
    }

    [Fact]
    public void SetRating_ByOwner_LeavesTheOtherOwners()
    {
        WriteMp3(_file, Build(("POPM", Popm(PopmOwner.Default, 196, [0, 0, 0, 0])), ("POPM", Popm(Player, 255, [0, 0, 0, 3]))));

        using (ISdtsContainer mp3 = new Id3File(_file))
        {
            mp3.SetRating(Other, 64);
            mp3.SetRating(Player, null);
            mp3.Save();
        }

        using ISdtsContainer read = new Id3File(_file);
        Assert.Equal([(PopmOwner.Default, 196), (Other, 64)], read.Ratings.Select(rating => (rating.Owner, rating.PopmByte)));
        Assert.Equal(196, read.Rating);
    }

    [Fact]
    public void SetRating_Zero_RemovesEveryFrameOfTheOwner()
    {
        WriteMp3(_file, Build(("POPM", Popm(Player, 10, [0, 0, 0, 0])), ("POPM", Popm(Player, 20, [0, 0, 0, 0]))));
        using var mp3 = new Id3File(_file);

        mp3.SetRating(Player, 0);

        Assert.Empty(mp3.Ratings);
        Assert.DoesNotContain(mp3.RawEntries, entry => entry.Key.Id == "POPM");
    }

    [Fact]
    public void SetRating_KeepsThePlayCounter_OfTheOwnersFrame()
    {
        WriteMp3(_file, Build(("POPM", Popm(Player, 10, [0, 0, 0, 9]))));

        using (var mp3 = new Id3File(_file))
        {
            mp3.SetRating(Player, 128);
            mp3.Save();
        }

        using var read = new Id3File(_file);
        PopularimeterFrame frame = read.Tag.GetFrames<PopularimeterFrame>().Single();
        Assert.Equal((byte)128, frame.Rating);
        Assert.Equal(9UL, frame.PlayCount);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(256)]
    public void SetRating_OutsideTheByte_IsAnArgumentError(int popmByte)
    {
        WriteMp3(_file, Build(("TIT2", Text(Utf8, "title"))));
        using ISdtsContainer mp3 = new Id3File(_file);

        Assert.Throws<ArgumentOutOfRangeException>(() => mp3.SetRating(Other, popmByte));
        Assert.Empty(mp3.Ratings);
    }

    [Fact]
    public void OriginalRelease_RoundTripsThroughTopeToalAndTdor()
    {
        WriteMp3(_file, Build(("TIT2", Text(Utf8, "title"))));

        using (ISdtsContainer mp3 = new Id3File(_file))
        {
            mp3.OriginalArtists = ["Louis Jordan", "His Tympany Five"];
            mp3.OriginalAlbum = "Original Album";
            mp3.OriginalReleaseDate = "1956-03-12";
            mp3.Save();
        }

        using ISdtsContainer read = new Id3File(_file);
        Assert.Equal(["Louis Jordan", "His Tympany Five"], read.OriginalArtists);
        Assert.Equal("Original Album", read.OriginalAlbum);
        Assert.Equal("1956-03-12", read.OriginalReleaseDate);
        Assert.Equal<string>(["Louis Jordan", "His Tympany Five"], read.RawEntries.Single(entry => entry.Key.Id == "TOPE").Values);
        Assert.Equal<string>(["Original Album"], read.RawEntries.Single(entry => entry.Key.Id == "TOAL").Values);
        Assert.Equal<string>(["1956-03-12"], read.RawEntries.Single(entry => entry.Key.Id == "TDOR").Values);
    }

    [Fact]
    public void OriginalRelease_EmptyValues_RemoveTheFrames()
    {
        WriteMp3(_file, Build(("TOPE", Text(Utf8, "A")), ("TOAL", Text(Utf8, "B")), ("TDOR", Text(Utf8, "1956"))));
        using ISdtsContainer mp3 = new Id3File(_file);

        mp3.OriginalArtists = [];
        mp3.OriginalAlbum = null;
        mp3.OriginalReleaseDate = "";

        Assert.Empty(mp3.RawEntries);
        Assert.Empty(mp3.OriginalArtists);
        Assert.Null(mp3.OriginalAlbum);
        Assert.Null(mp3.OriginalReleaseDate);
    }

    [Fact]
    public void OriginalReleaseDate_ReadsTheId3v23Year_AndASetWritesTdor()
    {
        WriteMp3(_file, SyntheticId3v23.Build(("TORY", "1956")));

        using (ISdtsContainer mp3 = new Id3File(_file))
        {
            Assert.Equal("1956", mp3.OriginalReleaseDate);
            mp3.OriginalReleaseDate = "1957-01-02";
            mp3.Save();
        }

        Assert.Equal(["TDOR"], ReadFrames(_file).Select(frame => frame.Id));
        using ISdtsContainer read = new Id3File(_file);
        Assert.Equal("1957-01-02", read.OriginalReleaseDate);
    }

    [Fact]
    public void LyricsLanguagesAndCredits_RoundTripThroughTheContainer()
    {
        WriteMp3(_file, Build(("TIT2", Text(Utf8, "title"))));

        using (ISdtsContainer mp3 = new Id3File(_file))
        {
            ((ISdtsLyrics)mp3).Lyrics = "first line\nsecond line";
            mp3.LyricLanguages = ["eng", "fra"];
            mp3.Lyricists = ["Lyricist"];
            mp3.InvolvedPeople = [new InvolvedPerson("producer", "Producer Person")];
            mp3.MusicianCredits = [new MusicianCredit("piano", "Count Basie")];
            mp3.Save();
        }

        using ISdtsContainer read = new Id3File(_file);
        Assert.Equal("first line\nsecond line", ((ISdtsLyrics)read).Lyrics);
        Assert.Equal(["eng", "fra"], read.LyricLanguages);
        Assert.Equal(["Lyricist"], read.Lyricists);
        Assert.Equal([new InvolvedPerson("producer", "Producer Person")], read.InvolvedPeople);
        Assert.Equal([new MusicianCredit("piano", "Count Basie")], read.MusicianCredits);
        Assert.Equal(["TIT2", "USLT", "TLAN", "TEXT", "TIPL", "TMCL"], read.RawEntries.Select(entry => entry.Key.Id));
    }

    [Fact]
    public void RawEntries_EqualTheStoredFrames_InOrderWithDuplicates()
    {
        (string Id, byte[] Body)[] stored =
        [
            ("TIT2", Text(Utf8, "one\0two")),
            ("TXXX", Text(Utf8, "FS_ROWS\0a; b\0c")),
            ("TXXX", Text(Utf8, "FS_EMPTY")),
            ("COMM", Text(Utf8, "XXXSongs-DB_Custom1\0note")),
            ("PRIV", [.. "Moodbar Cache\0"u8, 9, 8, 7]),
            ("PRIV", [.. "Moodbar Cache\0"u8, 6]),
            ("POPM", Popm(PopmOwner.Default, 196, [0, 0, 0, 0])),
            ("APIC", [.. Text(Latin1, "image/png\0"), 3, .. "cover\0"u8, 1, 2, 3]),
            ("UFID", [.. "http://example.org\0"u8, 4, 5]),
        ];
        WriteMp3(_file, Build(stored));

        using ISdtsContainer mp3 = new Id3File(_file);
        IReadOnlyList<RawTagEntry> raw = mp3.RawEntries;

        Assert.Equal(stored.Select(frame => frame.Id), raw.Select(entry => entry.Key.Id));
        Assert.Equal(ReadFrames(_file).Select(frame => frame.Id), raw.Select(entry => entry.Key.Id));
        Assert.Equal<string>(["one", "two"], raw[0].Values);
        Assert.Equal(TagRegion.None, raw[0].WritableRegion);
        Assert.Equal((SourceKey.Id3Frame("TXXX", "FS_ROWS"), TagRegion.UserText), (raw[1].Key, raw[1].WritableRegion));
        Assert.Equal<string>(["a; b", "c"], raw[1].Values);
        Assert.Empty(raw[2].Values);
        Assert.True(raw[3].IsComment(new TagKey("Songs-DB_Custom1")));
        Assert.Equal<string>(["note"], raw[3].Values);
        Assert.True(raw[4].IsPrivate("Moodbar Cache"));
        Assert.True(raw[5].IsPrivate("Moodbar Cache"));
        Assert.False(raw[4].IsPrivate("moodbar cache"));
        Assert.Equal(PrivateData(stored[4].Body), raw[4].Binary?.ToArray());
        Assert.Equal(PrivateData(stored[5].Body), raw[5].Binary?.ToArray());
        Assert.Empty(raw[4].Values);
        Assert.Equal<string>(["196"], raw[6].Values);
        Assert.Equal(SourceKey.Id3Frame("POPM", "no@email"), raw[6].Key);
        Assert.Equal([1, 2, 3], raw[7].Binary?.ToArray());
        Assert.Equal([4, 5], raw[8].Binary?.ToArray());
    }

    [Fact]
    public void RawEntries_AgreeWithTheTagLibFrames()
    {
        WriteMp3(_file, Build(
            ("TPE1", Text(Utf8, "A\0B")),
            ("TXXX", Text(Utf8, "K\0v")),
            ("TXXX", Text(Utf8, "K\0w")),
            ("COMM", Text(Utf8, "engD\0c")),
            ("PRIV", [.. "owner\0"u8, 1])));

        using var tagLib = TagLib.File.Create(_file.FullName);
        var oracle = (TagLib.Id3v2.Tag)tagLib.GetTag(TagLib.TagTypes.Id3v2);
        using ISdtsContainer mp3 = new Id3File(_file);

        Assert.Equal(oracle.GetFrames().Select(frame => frame.FrameId.ToString()), mp3.RawEntries.Select(entry => entry.Key.Id));
        Assert.Equal(
            oracle.GetFrames<UserTextInformationFrame>().Select(frame => ((string?)frame.Description, string.Join('|', frame.Text))),
            mp3.RawEntries.Where(entry => entry.Key.Id == "TXXX").Select(entry => (entry.Key.Qualifier, string.Join('|', entry.Values))));
    }

    [Fact]
    public void MinimalSave_KeepsTheBytesOfEveryUnchangedFrame_AndTheAudio()
    {
        (string Id, byte[] Body)[] stored =
        [
            ("TIT2", Text(Utf8, "old")),
            ("APIC", [.. Text(Latin1, "image/png\0"), 3, .. "cover\0"u8, 1, 2, 3]),
            ("POPM", Popm(PopmOwner.Default, 196, [0, 0, 0, 0, 0, 5])),
            ("UFID", [.. "http://example.org\0"u8, 4, 5]),
            ("GEOB", [.. Text(Latin1, "application/x-test\0f.bin\0object\0"), 9, 9]),
            ("PRIV", [.. "Moodbar Cache\0"u8, 9, 8, 7]),
            ("PCNT", [0, 0, 0, 0, 7]),
            ("TXXX", Text(Utf8, "FS_EMPTY")),
            ("TXXX", Text(Utf8, "FS_ROWS\0a\0b")),
        ];
        WriteMp3(_file, Build(stored));
        byte[] audioBefore = AudioDigest();
        IReadOnlyList<RawTagEntry> rawBefore;
        using (var mp3 = new Id3File(_file))
        {
            rawBefore = mp3.RawEntries;
            _ = (mp3.Ratings, mp3.OriginalArtists, mp3.UserText.PresentKeys, mp3.InvolvedPeople, mp3.Lyrics);
            mp3.Title = "new";
            mp3.Save();
        }

        IReadOnlyList<(string Id, byte[] Bytes)> saved = ReadFrames(_file);
        foreach ((string id, byte[] body) in stored.Skip(1))
        {
            Assert.True(saved.Any(frame => frame.Bytes.SequenceEqual(StoredFrame(id, body))), $"The {id} frame was rewritten.");
        }

        Assert.Equal(audioBefore, AudioDigest());
        using var read = new Id3File(_file);
        Assert.Equal("new", read.Title);
        Assert.Equal(Describe(rawBefore.Skip(1)), Describe(read.RawEntries.Skip(1)));
    }

    public static TheoryData<byte[], string> UserUrlBodies => new()
    {
        { [.. Text(Latin1, "w\0"), .. "http://u"u8], "w" },
        { [.. Text(Utf8, "desc\0"), .. "http://u"u8], "desc" },
        { [Utf16, 0xFF, 0xFE, .. Encoding.Unicode.GetBytes("d\0"), .. "http://u"u8], "d" },
    };

    [Theory]
    [MemberData(nameof(UserUrlBodies))]
    public void RawEntries_ReadAUserUrlFrame_AndTheNextSaveKeepsItsBytes(byte[] body, string description)
    {
        WriteMp3(_file, Build(("TIT2", Text(Utf8, "T")), ("WXXX", body), ("WOAR", "http://a"u8.ToArray()), ("TPE1", Text(Utf8, "A"))));

        using (var mp3 = new Id3File(_file))
        {
            RawTagEntry[] urls = [.. mp3.RawEntries.Where(entry => entry.Key.Id.StartsWith('W'))];
            Assert.Equal(SourceKey.Id3Frame("WXXX", description), urls[0].Key);
            Assert.Equal<string>(["http://u"], urls[0].Values);
            Assert.Equal(body, urls[0].Binary?.ToArray());
            Assert.Equal(SourceKey.Id3Frame("WOAR"), urls[1].Key);
            Assert.Equal<string>(["http://a"], urls[1].Values);
            mp3.Title = "T2";
            mp3.Save();
        }

        IReadOnlyList<(string Id, byte[] Bytes)> saved = ReadFrames(_file);
        Assert.Contains(saved, frame => frame.Bytes.SequenceEqual(StoredFrame("WXXX", body)));
        Assert.Contains(saved, frame => frame.Bytes.SequenceEqual(StoredFrame("WOAR", "http://a"u8.ToArray())));
    }

    [Fact]
    public void MinimalSave_WritesAChangedNonTextFrame_WithItsNewValue()
    {
        WriteMp3(_file, Build(("POPM", Popm(PopmOwner.Default, 196, [0, 0, 0, 0, 0, 5])), ("PRIV", [.. "owner\0"u8, 1])));

        using (var mp3 = new Id3File(_file))
        {
            mp3.Rating = 64;
            mp3.Save();
        }

        using var read = new Id3File(_file);
        Assert.Equal(64, read.Rating);
        Assert.Equal(5UL, read.Tag.GetFrames<PopularimeterFrame>().Single().PlayCount);
        Assert.Contains(ReadFrames(_file), frame => frame.Bytes.SequenceEqual(StoredFrame("PRIV", [.. "owner\0"u8, 1])));
    }

    [Fact]
    public void WavChunk_ReadsRatingsListsAndOriginals_AndTheTypedRefusalWritesNothing()
    {
        var wavFile = new FileInfo(Path.Join(_directory.FullName, "song.wav"));
        SyntheticRiff.Write(wavFile, SyntheticRiff.Wave(
            SyntheticRiff.WaveFormat(),
            SyntheticRiff.WaveChunk("id3 ", Build(
                ("POPM", Popm(Player, 255, [0, 0, 0, 0])),
                ("TXXX", Text(Utf8, "FS_EMPTY")),
                ("TXXX", Text(Utf8, "FS_ROWS\0a; b\0c")),
                ("TOPE", Text(Utf8, "Original")),
                ("TDOR", Text(Utf8, "1956")))),
            SyntheticRiff.WaveChunk("data", SyntheticRiff.Samples(64))));
        byte[] before = File.ReadAllBytes(wavFile.FullName);

        using ISdtsContainer wav = new WavFile(wavFile);

        Assert.Equal([new OwnedRating(Player, 255, SourceKey.Id3Frame("POPM", Player.Value))], wav.Ratings);
        AssertPresentAndEmpty(wav.UserText.GetValues(Empty));
        Assert.Equal(["a; b", "c"], wav.UserText.GetValues(Rows));
        Assert.Equal(["Original"], wav.OriginalArtists);
        Assert.Equal("1956", wav.OriginalReleaseDate);
        Assert.False(wav.Capabilities.IsWritable);

        wav.SetRating(Other, 10);
        wav.OriginalAlbum = "Album";
        Assert.Equal(2, wav.Ratings.Count);
        Assert.Equal("Album", wav.OriginalAlbum);
        var refusal = Assert.Throws<SdtsFieldNotSupportedException>(wav.Save);
        Assert.Equal((TagFormat.Id3v2, "Save", RefusalReason.ReadOnlyFormat), (refusal.Format, refusal.Field, refusal.Reason));
        Assert.Equal(before, File.ReadAllBytes(wavFile.FullName));
    }

    [Fact]
    public void AiffChunk_ReadsRatingsAndOriginals()
    {
        var aiffFile = new FileInfo(Path.Join(_directory.FullName, "song.aiff"));
        SyntheticRiff.Write(aiffFile, SyntheticRiff.Aiff(
            SyntheticRiff.AiffCommon(16),
            SyntheticRiff.AiffChunk("ID3 ", Build(("POPM", Popm(PopmOwner.Default, 128, [0, 0, 0, 0])), ("TOAL", Text(Utf8, "Album")))),
            SyntheticRiff.AiffSound(SyntheticRiff.Samples(32))));

        using ISdtsContainer aiff = new AiffFile(aiffFile);

        Assert.Equal([new OwnedRating(PopmOwner.Default, 128, SourceKey.Id3Frame("POPM", "no@email"))], aiff.Ratings);
        Assert.Equal("Album", aiff.OriginalAlbum);
        AssertPresentAndEmpty(aiff.OriginalArtists);
        Assert.Null(aiff.OriginalReleaseDate);
    }

    private static void AssertPresentAndEmpty(IReadOnlyList<string>? values)
    {
        Assert.NotNull(values);
        Assert.Empty(values);
    }

    private static byte[] Popm(PopmOwner owner, byte rating, byte[] counter) =>
        [.. Encoding.Latin1.GetBytes(owner.Value), 0, rating, .. counter];

    private static byte[] PrivateData(byte[] body) => body[(Array.IndexOf(body, (byte)0) + 1)..];

    private static byte[] StoredFrame(string id, byte[] body) => [.. id.Select(letter => (byte)letter), 0, 0, 0, (byte)body.Length, 0, 0, .. body];

    private static IEnumerable<string> Describe(IEnumerable<RawTagEntry> entries) =>
        entries.Select(entry => $"{entry.Key}|{entry.WritableRegion}|{string.Join('\u0001', entry.Values)}|{Convert.ToHexString(entry.Binary?.ToArray() ?? [])}");

    private byte[] AudioDigest()
    {
        using var mp3 = new Id3File(_file);
        using Stream audio = mp3.OpenAudio() ?? throw new InvalidOperationException("The test MP3 has no audio range.");
        return SHA256.HashData(audio);
    }
}

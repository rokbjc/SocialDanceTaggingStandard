using System.Text;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Sync;
using SocialDanceTaggingStandard.TestKit;
using Xunit;
using static SocialDanceTaggingStandard.TestKit.SyntheticId3v24;

namespace SocialDanceTaggingStandard.Tests;

public sealed class Id3TagTests : IDisposable
{
    private static readonly Id3FrameId Key = new("TKEY");
    private static readonly Id3UserTextDescription Dances = new("SDTS_DANCES");
    private static readonly Id3PrivateOwner Owner = new("test-owner");
    private static readonly PopmOwner OtherPlayer = new("Windows Media Player 9 Series");

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-id3tag-");
    private readonly FileInfo _file;

    public Id3TagTests() => _file = new FileInfo(Path.Join(_directory.FullName, "song.mp3"));

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void UserTextKeys_ListTheTxxxDescriptions_InFrameOrder()
    {
        WriteMp3(_file, Build(
            ("TXXX", Text(Utf8, "ZETA\0" + "1")),
            ("TIT2", Text(Utf8, "Title")),
            ("TXXX", Text(Latin1, "ALPHA\0" + "2")),
            ("TXXX", Text(Utf8, "ZETA\0" + "3")),
            ("TXXX", Text(Utf8, "EMPTY\0")),
            ("TXXX", Text(Utf8, "MID\0" + "4"))));

        using var mp3 = new Id3File(_file);
        var keyed = Assert.IsAssignableFrom<ISdtsKeyedSource>(mp3.UserText);

        Assert.Equal(["ZETA", "ALPHA", "MID"], keyed.Keys.Select(key => key.Value));
        Assert.Equal(["ZETA", "ALPHA", "MID"], new Id3UserTextSource(mp3.Id3Tag).Keys.Select(key => key.Value));
    }

    [Fact]
    public void ALatin1TextFrame_ReadsEveryValueAndItsEncoding()
    {
        WriteMp3(_file, Build(("TIT1", Text(Latin1, "Canonical\0#FC"))));

        using var mp3 = new Id3File(_file);

        Assert.Equal(["Canonical", "#FC"], mp3.Id3Tag.GetText(Id3Frames.TIT1));
        Assert.Equal(Id3TextEncoding.Latin1, Assert.Single(mp3.Id3Tag.TextFrames(Id3Frames.TIT1)).Encoding);
    }

    [Fact]
    public void TheKey_IsWrittenReadAndRemovedByItsFrameId()
    {
        WriteMp3(_file, Build(("TKEY", Text(Latin1, "Am"))));

        using (var mp3 = new Id3File(_file))
        {
            Assert.Equal(["Am"], mp3.Id3Tag.GetText(Key));
            mp3.Id3Tag.SetText(Key, ["F#m"]);
            mp3.Save();
        }

        using (var mp3 = new Id3File(_file))
        {
            Assert.Equal(["F#m"], mp3.Id3Tag.GetText(Key));
            Assert.Equal(1, mp3.Id3Tag.RemoveFrames(Key));
            mp3.Save();
        }

        using var read = new Id3File(_file);
        Assert.Empty(read.Id3Tag.GetText(Key));
    }

    [Fact]
    public void SetUserText_UpdatesTheFirstFrameInPlace_AndRemovesTheOthers()
    {
        WriteMp3(_file, Build(
            ("TXXX", Text(Utf8, "SDTS_DANCES\0Balboa")),
            ("TIT2", Text(Utf8, "Title")),
            ("TXXX", Text(Utf8, "SDTS_DANCES\0Shag"))));

        using var mp3 = new Id3File(_file);
        mp3.Id3Tag.SetUserText(Dances, ["Lindy Hop", "", "Balboa"]);

        Assert.Equal(["TXXX", "TIT2"], mp3.Id3Tag.Frames.Select(frame => frame.Id.Value));
        Assert.Equal(["Lindy Hop", "", "Balboa"], Assert.Single(mp3.Id3Tag.UserTextFrames).Values);
    }

    [Fact]
    public void FindUserText_ComparesAsAsked()
    {
        using Id3File mp3 = Mp3With(("TXXX", Text(Utf8, "Playback Range\0" + "1-2")));
        var lowerCase = new Id3UserTextDescription("playback range");

        Assert.Null(mp3.Id3Tag.FindUserText(lowerCase));
        Assert.Equal(["1-2"], mp3.Id3Tag.FindUserText(lowerCase, StringComparison.OrdinalIgnoreCase)?.Values);
    }

    [Fact]
    public void AddUserTextIfAbsent_NeverReplaces_AndRemoveUserText_RemovesEveryMatch()
    {
        using Id3File mp3 = Mp3With(("TXXX", Text(Utf8, "SDTS_DANCES\0Balboa")), ("TXXX", Text(Utf8, "SDTS_DANCES\0Shag")));

        Assert.False(mp3.Id3Tag.AddUserTextIfAbsent(Dances, ["Lindy Hop"]));
        Assert.Equal(2, mp3.Id3Tag.RemoveUserText(Dances));
        Assert.True(mp3.Id3Tag.AddUserTextIfAbsent(Dances, ["Lindy Hop"]));
        Assert.Equal(["Lindy Hop"], mp3.Id3Tag.FindUserText(Dances)?.Values);
    }

    [Fact]
    public void Comments_ShowLanguageAndEncoding_AndChangeInPlace()
    {
        using Id3File mp3 = Mp3With(
            ("COMM", Text(Utf8, "engSongs-DB_Occasion\0Party")),
            ("COMM", Text(Latin1, "XXX\0note")));
        Id3Tag tag = mp3.Id3Tag;

        Id3CommentFrame occasion = tag.CommentFrames[0];
        Assert.Equal((new Id3CommentDescription("Songs-DB_Occasion"), new Id3Language("eng"), "Party", Id3TextEncoding.Utf8),
            (occasion.Description, occasion.Language, occasion.Text, occasion.Encoding));
        Assert.Equal((Id3CommentDescription.Canonical, Id3TextEncoding.Latin1), (tag.CommentFrames[1].Description, tag.CommentFrames[1].Encoding));

        tag.SetCommentLanguage(occasion, Id3Language.Unspecified);
        tag.SetCommentText(tag.CommentFrames[1], "plain");
        Id3CommentFrame added = tag.AddComment(new Id3CommentDescription("Songs-DB_Custom1"), Id3Language.Unspecified, "x");

        Assert.Equal(["XXX", "XXX", "XXX"], tag.CommentFrames.Select(frame => frame.Language.Value));
        Assert.Equal(["Party", "plain", "x"], tag.CommentFrames.Select(frame => frame.Text));
        Assert.Equal(Id3TextEncoding.Latin1, tag.CommentFrames[1].Encoding);
        Assert.Equal(Id3TextEncoding.Utf8, added.Encoding);
    }

    [Fact]
    public void Lyrics_LeaveOneFrame_AndNullLeavesNone()
    {
        using Id3File mp3 = Mp3With(("USLT", Text(Utf8, "eng\0first")), ("USLT", Text(Utf8, "eng\0second")));

        Assert.Equal(2, mp3.Id3Tag.LyricsFrames.Count);
        mp3.Id3Tag.Lyrics = "only";
        Assert.Equal("only", Assert.Single(mp3.Id3Tag.LyricsFrames).Text);
        mp3.Id3Tag.Lyrics = null;
        Assert.Empty(mp3.Id3Tag.LyricsFrames);
    }

    [Fact]
    public void PrivateData_IsReadAndWrittenByOwner()
    {
        WriteMp3(_file, Build(("PRIV", [.. "test-owner\0"u8, 0, 1, 2, 0xFF]), ("PRIV", [.. "empty-owner\0"u8])));

        using (var mp3 = new Id3File(_file))
        {
            Assert.Equal(new byte[] { 0, 1, 2, 0xFF }, mp3.Id3Tag.GetPrivate(Owner)?.ToArray());
            Assert.Null(mp3.Id3Tag.GetPrivate(new Id3PrivateOwner("empty-owner")));
            Assert.Throws<ArgumentException>(() => mp3.Id3Tag.SetPrivate(Owner, []));
            Assert.Null(mp3.Id3Tag.GetPrivate(new Id3PrivateOwner("absent")));
            mp3.Id3Tag.SetPrivate(Owner, [9, 8]);
            mp3.Save();
        }

        using var read = new Id3File(_file);
        Assert.Contains(ReadFrames(_file), frame => frame.Bytes.SequenceEqual((byte[])[.. "PRIV"u8, 0, 0, 0, 12, 0, 0, .. "empty-owner\0"u8]));
        Assert.Equal(new byte[] { 9, 8 }, read.Id3Tag.GetPrivate(Owner)?.ToArray());
        Assert.Equal(1, read.Id3Tag.RemovePrivate(Owner));
    }

    [Fact]
    public void Popularimeters_AreReadAndWrittenByOwner()
    {
        WriteMp3(_file, Build(
            ("POPM", [.. "no@email\0"u8, 192, 0, 0, 0, 5]),
            ("POPM", [.. Encoding.ASCII.GetBytes(OtherPlayer.Value), 0, 196])));

        using (var mp3 = new Id3File(_file))
        {
            Assert.Equal([(PopmOwner.Default, (byte)192, 5UL), (OtherPlayer, (byte)196, 0UL)],
                mp3.Id3Tag.Popularimeters.Select(frame => (frame.Owner, frame.Rating, frame.PlayCount)));
            mp3.Id3Tag.SetPopularimeter(PopmOwner.Default, 255);
            mp3.Save();
        }

        using var read = new Id3File(_file);
        Assert.Equal((byte)255, read.Id3Tag.FindPopularimeter(PopmOwner.Default)?.Rating);
        Assert.Equal(5UL, read.Id3Tag.FindPopularimeter(PopmOwner.Default)?.PlayCount);
        Assert.Equal(1, read.Id3Tag.RemovePopularimeters(OtherPlayer));
        Assert.Equal(1, read.Id3Tag.RemovePopularimeters());
        Assert.Empty(read.Id3Tag.Popularimeters);
    }

    [Fact]
    public void AddCopy_CopiesAFrameOfAnotherTag_WhichStaysUnchanged()
    {
        using Id3File mp3 = Mp3With(("PRIV", [.. "test-owner\0"u8, 1]), ("XYZW", [7, 7]));
        Id3Tag detached = Id3Tag.CreateDetached();

        foreach (Id3Frame frame in mp3.Id3Tag.Frames)
        {
            detached.AddCopy(frame);
        }

        detached.SetPrivate(Owner, [2]);

        Assert.Equal(["PRIV", "XYZW"], detached.Frames.Select(frame => frame.Id.Value));
        Assert.IsType<Id3OtherFrame>(detached.Frames[1]);
        Assert.Equal(new byte[] { 1 }, mp3.Id3Tag.GetPrivate(Owner)?.ToArray());
    }

    [Fact]
    public void ADetachedTag_IsAnEmptyId3v24Tag()
    {
        Id3Tag tag = Id3Tag.CreateDetached();

        Assert.Equal(4, tag.Version);
        Assert.Empty(tag.Frames);
        tag.SetText(Id3Frames.TIT1, ["Group"]);
        Assert.Equal(["Group"], tag.GetText(Id3Frames.TIT1));
    }

    [Fact]
    public void AnId3v23File_ReadsAsId3v24()
    {
        WriteMp3(_file, SyntheticId3v23.Build(("TIT2", "x")));

        using var mp3 = new Id3File(_file);

        Assert.Equal(4, mp3.Id3Tag.Version);
    }

    [Fact]
    public void AnId3v23InvolvedPeopleList_ReadsAsTipl_WithNamesUnsplit()
    {
        WriteMp3(_file, SyntheticId3v23.Build(("IPLS", "producer\0John Hammond\0Mixer\0Al/Bo\0"), ("TPE1", "AC/DC")));

        using var mp3 = new Id3File(_file);

        Assert.Equal(["producer", "John Hammond", "Mixer", "Al/Bo"], mp3.Id3Tag.GetText(Id3Frames.TIPL));
        Assert.Equal(["AC/DC"], mp3.Id3Tag.GetText(Id3Frames.TPE1));
    }

    [Theory]
    [InlineData("COMM")]
    [InlineData("TXXX")]
    [InlineData("PRIV")]
    [InlineData("TIT")]
    public void GetText_RefusesAnIdThatIsNotATextInformationFrame(string id) =>
        Assert.Throws<ArgumentException>(() => Id3Tag.CreateDetached().GetText(new Id3FrameId(id)));

    [Fact]
    public void AFrameOfAnotherTag_OrARemovedFrame_CannotBeChanged()
    {
        Id3Tag tag = Id3Tag.CreateDetached();
        Id3Tag other = Id3Tag.CreateDetached();
        Id3CommentFrame comment = tag.AddComment(Id3CommentDescription.Canonical, Id3Language.Unspecified, "x");

        Assert.Throws<ArgumentException>(() => other.Remove(comment));
        tag.Remove(comment);
        Assert.Throws<ArgumentException>(() => tag.SetCommentText(comment, "y"));
    }

    [Fact]
    public void TheSourcesOverATag_SeeItsFrames()
    {
        Id3Tag tag = Id3Tag.CreateDetached();
        new Id3UserTextSource(tag).Set(new TagKey("SDTS_DANCES"), "Balboa");
        Id3CommentSource.Over(tag).Set(new TagKey("Songs-DB_Occasion"), "Party");

        Assert.Equal(["Balboa"], tag.FindUserText(Dances)?.Values);
        Assert.Equal(("Songs-DB_Occasion", "XXX"), (tag.CommentFrames[0].Description.Value, tag.CommentFrames[0].Language.Value));
    }

    private Id3File Mp3With(params (string Id, byte[] Body)[] frames)
    {
        WriteMp3(_file, Build(frames));
        return new Id3File(_file);
    }
}

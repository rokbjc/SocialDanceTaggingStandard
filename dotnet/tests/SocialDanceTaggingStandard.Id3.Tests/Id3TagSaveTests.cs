using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.TestKit;
using TagLib.Id3v2;
using Xunit;
using static SocialDanceTaggingStandard.TestKit.SyntheticId3v24;

namespace SocialDanceTaggingStandard.Tests;

public sealed class Id3TagSaveTests : IDisposable
{
    private const string Letters = "Dvořák Łódź 日本";

    private static readonly Id3UserTextDescription Note = new("Note");

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-id3save-");
    private readonly FileInfo _file;

    public Id3TagSaveTests() => _file = new FileInfo(Path.Join(_directory.FullName, "song.mp3"));

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void Latin1Frames_SetThroughTheTagLibTag_KeepEveryLetter()
    {
        WriteLatin1Frames();

        using (var mp3 = new Id3File(_file))
        {
            mp3.Tag.GetFrames<UserTextInformationFrame>().Single().Text = [Letters];
            mp3.Tag.GetFrames<TextInformationFrame>("TALB").Single().Text = [Letters];
            mp3.Tag.GetFrames<CommentsFrame>().Single().Text = Letters;
            mp3.Tag.GetFrames<UnsynchronisedLyricsFrame>().Single().Text = Letters;
            mp3.Save();
        }

        AssertEveryLetterKept();
    }

    [Fact]
    public void OtherLatin1FramesWithText_SetThroughTheTagLibTag_KeepEveryLetter()
    {
        WriteMp3(_file, Build(
            ("USER", Text(Latin1, "engterms")),
            ("APIC", [.. Text(Latin1, "image/png\0"), 3, .. "cover\0"u8, 1, 2, 3]),
            ("SYLT", [.. Text(Latin1, "eng"), 2, 1, .. "words\0line\0"u8, 0, 0, 0, 7])));

        using (var mp3 = new Id3File(_file))
        {
            mp3.Tag.GetFrames<TermsOfUseFrame>().Single().Text = Letters;
            AttachmentFrame picture = mp3.Tag.GetFrames<AttachmentFrame>().Single();
            // TagLib# 2.3.0 drops a description that is set before the frame has been read.
            Assert.Equal("cover", picture.Description);
            picture.Description = Letters;
            SynchronisedLyricsFrame synchronised = mp3.Tag.GetFrames<SynchronisedLyricsFrame>().Single();
            synchronised.Description = Letters;
            synchronised.Text = [new SynchedText(7, Letters)];
            mp3.Save();
        }

        using var read = new Id3File(_file);
        Assert.Equal(Letters, read.Tag.GetFrames<TermsOfUseFrame>().Single().Text);
        Assert.Equal(Letters, read.Tag.GetFrames<AttachmentFrame>().Single().Description);
        SynchronisedLyricsFrame reread = read.Tag.GetFrames<SynchronisedLyricsFrame>().Single();
        Assert.Equal(Letters, reread.Description);
        Assert.Equal(Letters, reread.Text.Single().Text);
    }

    public static TheoryData<string> FrameIdsOfSizeZero => ["COMM", "USLT", "TXXX", "TPE1", "PRIV"];

    [Theory]
    [MemberData(nameof(FrameIdsOfSizeZero))]
    public void AFrameOfSizeZero_DoesNotStopTheSave_OfAChangedFrame(string id)
    {
        WriteMp3(_file, Build(("TIT2", Text(Utf8, "old")), (id, []), ("TALB", Text(Utf8, "album"))));

        using (var mp3 = new Id3File(_file))
        {
            mp3.Title = "new";
            mp3.Save();
        }

        using var read = new Id3File(_file);
        Assert.Equal("new", read.Title);
        Assert.Contains(ReadFrames(_file), frame => frame.Bytes.SequenceEqual(StoredFrame("TALB", Text(Utf8, "album"))));
    }

    [Fact]
    public void SaveKeepingMusicianCredits_SavesATagLibFile_WithAFrameOfSizeZero()
    {
        WriteMp3(_file, Build(("TIT2", Text(Utf8, "old")), ("COMM", [])));

        using (TagLib.File file = TagLib.File.Create(_file.FullName))
        {
            file.Tag.Title = "new";
            file.SaveKeepingMusicianCredits();
        }

        using var read = new Id3File(_file);
        Assert.Equal("new", read.Title);
    }

    [Fact]
    public void Latin1Frames_SetThroughTheFrameApi_KeepEveryLetter()
    {
        WriteLatin1Frames();

        using (var mp3 = new Id3File(_file))
        {
            Id3Tag tag = mp3.Id3Tag;
            tag.SetUserText(Note, [Letters]);
            tag.SetText(Id3Frames.TALB, [Letters]);
            tag.SetCommentText(tag.CommentFrames.Single(), Letters);
            tag.Lyrics = Letters;
            mp3.Save();
        }

        AssertEveryLetterKept();
    }

    [Fact]
    public void ALatin1Frame_KeepsLatin1_WhenTheNewTextFits()
    {
        WriteLatin1Frames();

        using (var mp3 = new Id3File(_file))
        {
            mp3.Album = "new";
            mp3.Title = "Title";
            mp3.UserText.Set(new TagKey(Note.Value), "plain");
            mp3.Save();
        }

        Dictionary<string, byte[]> frames = ReadFrames(_file).ToDictionary(frame => frame.Id, frame => frame.Bytes);
        Assert.Equal(Latin1, frames["TALB"][10]);
        Assert.Equal(Latin1, frames["TXXX"][10]);
        Assert.Equal(Utf8, frames["TIT2"][10]);
    }

    [Fact]
    public void UnchangedFrames_AreWrittenBackByteForByte()
    {
        (string Id, byte[] Body)[] stored =
        [
            ("TIT2", Text(Utf8, "title ř\0")),
            ("TXXX", Text(Utf8, "DESC\0value ř\0")),
            ("COMM", Text(Utf8, "engD\0c ř\0")),
            ("TIT3", [Utf8, 0xEF, 0xBB, 0xBF, .. "bom"u8]),
            ("TIT1", Text(Latin1, "grp\0")),
            ("TSSE", Text(Utf8, "Lavf62.3.100\0")),
            ("TENC", Text(Utf8, "A\0B\0")),
            ("TPE1", Text(Latin1, "AC/DC\0B")),
            ("TCON", Text(Latin1, "(17)Rock")),
            ("TALB", Text(Latin1, "album")),
            ("TMCL", Text(Utf8, "piano\0Count Basie\0")),
        ];
        WriteMp3(_file, Build(stored));

        using (var mp3 = new Id3File(_file))
        {
            ReadEveryField(mp3);
            mp3.Title = mp3.Title;
            mp3.Album = mp3.Album;
            mp3.Grouping = mp3.Grouping;
            mp3.Bpm = 120;
            mp3.Save();
        }

        IReadOnlyList<(string Id, byte[] Bytes)> saved = ReadFrames(_file);
        foreach ((string id, byte[] body) in stored)
        {
            byte[] expected = StoredFrame(id, body);
            Assert.True(saved.Any(frame => frame.Bytes.SequenceEqual(expected)), $"The {id} frame was rewritten.");
        }

        using var read = new Id3File(_file);
        Assert.Equal(120, read.Bpm);
    }

    [Fact]
    public void AChangedFrame_IsWrittenWithItsNewValue()
    {
        WriteMp3(_file, Build(("TIT2", Text(Utf8, "old\0")), ("TALB", Text(Utf8, "album\0"))));

        using (var mp3 = new Id3File(_file))
        {
            mp3.Title = "new";
            mp3.Save();
        }

        using var read = new Id3File(_file);
        Assert.Equal("new", read.Title);
        Assert.Contains(ReadFrames(_file), frame => frame.Bytes.SequenceEqual(StoredFrame("TALB", Text(Utf8, "album\0"))));
    }

    [Fact]
    public void FramesKeepTheirPlaceAfterASave()
    {
        WriteMp3(_file, Build(("TIT2", Text(Utf8, "title")), ("TMCL", Text(Utf8, "piano\0Count Basie")), ("TALB", Text(Utf8, "album"))));

        using var mp3 = new Id3File(_file);
        mp3.Bpm = 100;
        mp3.Save();

        Assert.Equal(["TIT2", "TMCL", "TALB", "TBPM"], mp3.Id3Tag.Frames.Select(frame => frame.Id.Value));
        Assert.Equal(["piano", "Count Basie"], mp3.Id3Tag.GetText(Id3Frames.TMCL));
    }

    private static byte[] StoredFrame(string id, byte[] body) => [.. id.Select(letter => (byte)letter), 0, 0, 0, (byte)body.Length, 0, 0, .. body];

    private static void ReadEveryField(Id3File mp3) =>
        _ = (mp3.Title, mp3.Artists, mp3.Album, mp3.AlbumArtists, mp3.Composers, mp3.Lyricists, mp3.LyricLanguages,
            mp3.Labels, mp3.Genres, mp3.Moods, mp3.Year, mp3.Bpm, mp3.Grouping, mp3.Comment, mp3.Rating,
            mp3.InvolvedPeople, mp3.MusicianCredits, mp3.InitialKey, mp3.Lyrics, mp3.Id3Tag.Frames.Select(FrameValues).ToArray());

    private static object FrameValues(Id3Frame frame) => frame switch
    {
        Id3TextFrame text => text.Values,
        Id3UserTextFrame userText => userText.Values,
        Id3CommentFrame comment => comment.Text,
        _ => frame.Id,
    };

    private void WriteLatin1Frames() =>
        WriteMp3(_file, Build(
            ("TXXX", Text(Latin1, "Note\0old")),
            ("TALB", Text(Latin1, "old")),
            ("TIT2", Text(Utf8, "title")),
            ("COMM", Text(Latin1, "engD\0old")),
            ("USLT", Text(Latin1, "eng\0old"))));

    private void AssertEveryLetterKept()
    {
        using var read = new Id3File(_file);
        Id3Tag tag = read.Id3Tag;
        Assert.Equal([Letters], tag.FindUserText(Note)?.Values);
        Assert.Equal([Letters], tag.GetText(Id3Frames.TALB));
        Assert.Equal(Letters, tag.CommentFrames.Single().Text);
        Assert.Equal(Letters, tag.Lyrics);
    }
}

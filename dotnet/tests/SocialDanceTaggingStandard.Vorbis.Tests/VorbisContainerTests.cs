using System.Security.Cryptography;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Sync;
using SocialDanceTaggingStandard.TestKit;
using SocialDanceTaggingStandard.Vorbis;
using Xunit;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Tests;

public sealed class VorbisContainerTests : IDisposable
{
    private static readonly TagKey Key = new("FS_ROWS");
    private static readonly PopmOwner Owner = new("user@example.com");

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-vorbis-container-");

    public void Dispose() => _directory.Delete(recursive: true);

    public static TheoryData<string> Formats => ["opus", "ogg", "flac"];

    [Theory]
    [MemberData(nameof(Formats))]
    public void ListValues_AreOneFieldEach_AndKeepADelimiterInsideAValue(string format)
    {
        FileInfo file = Write(format, "TITLE=T");

        using (VorbisCommentFile container = Open(file))
        {
            container.UserText.SetValues(Key, ["a; b", "", "c"]);
            container.Save();
        }

        Assert.Equal(["TITLE=T", "FS_ROWS=a; b", "FS_ROWS=", "FS_ROWS=c"], RawVorbisHeader.Read(file).Texts);
        using VorbisCommentFile read = Open(file);
        Assert.Equal(["a; b", "", "c"], read.UserText.GetValues(Key));
        Assert.Equal("a; b; c", read.UserText.Get(Key));
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void APresentKeyWithoutValues_IsOneEmptyField_AndReadsBackPresentAndEmpty(string format)
    {
        FileInfo file = Write(format, "TITLE=T");

        using (VorbisCommentFile container = Open(file))
        {
            container.UserText.SetValues(Key, []);
            container.Save();
        }

        Assert.Equal(["TITLE=T", "FS_ROWS="], RawVorbisHeader.Read(file).Texts);
        using (VorbisCommentFile read = Open(file))
        {
            Assert.Equal([], read.UserText.GetValues(Key));
            Assert.Null(read.UserText.Get(Key));
            Assert.DoesNotContain(Key, read.UserText.Keys);
            Assert.Equal([new TagKey("TITLE"), Key], read.UserText.PresentKeys);
            read.UserText.SetValues(Key, null);
            read.Save();
        }

        Assert.Equal(["TITLE=T"], RawVorbisHeader.Read(file).Texts);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void SetOfNullOrEmpty_RemovesAKeyPresentWithOnlyEmptyFields(string format)
    {
        FileInfo file = Write(format, "TITLE=T", "FS_ROWS=", "UNSYNCEDLYRICS=", "FS_EMPTY=", "FS_EMPTY=");

        using (VorbisCommentFile container = Open(file))
        {
            container.UserText.Set(Key, null);
            container.UserText.Set(new TagKey("FS_EMPTY"), "");
            container.Lyrics = null;
            Assert.Null(container.UserText.GetValues(Key));
            Assert.Equal([new TagKey("TITLE")], container.UserText.PresentKeys);
            container.Save();
        }

        Assert.Equal(["TITLE=T"], RawVorbisHeader.Read(file).Texts);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void RefusedValuesAndKeys_ThrowTyped_AndChangeNothing(string format)
    {
        FileInfo file = Write(format, "FS_ROWS=x");
        byte[] before = File.ReadAllBytes(file.FullName);
        using VorbisCommentFile container = Open(file);
        IReadOnlyList<RawTagEntry> entries = container.RawEntries;

        var onlyEmpty = Assert.Throws<SdtsFieldNotSupportedException>(() => container.UserText.SetValues(Key, ["", ""]));
        var badKey = Assert.Throws<SdtsFieldNotSupportedException>(() => container.UserText.SetValues(new TagKey("A=B"), ["x"]));
        var badOwner = Assert.Throws<SdtsFieldNotSupportedException>(() => container.SetRating(new PopmOwner("bad=owner"), 196));

        Assert.Equal((TagFormat.VorbisComment, "FS_ROWS", RefusalReason.ValueNotRepresentable), (onlyEmpty.Format, onlyEmpty.Field, onlyEmpty.Reason));
        Assert.Equal((TagFormat.VorbisComment, "A=B", RefusalReason.KeyNotRepresentable), (badKey.Format, badKey.Field, badKey.Reason));
        Assert.Equal((TagFormat.VorbisComment, "RATING:bad=owner", RefusalReason.KeyNotRepresentable), (badOwner.Format, badOwner.Field, badOwner.Reason));
        SdtsFieldNotSupportedException[] refusals = [onlyEmpty, badKey, badOwner];
        Assert.All(refusals, refusal => Assert.Null(refusal.FieldId));
        Assert.Equal(entries, container.RawEntries, RawEntryComparer.Instance);
        Assert.Equal(before, File.ReadAllBytes(file.FullName));
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void Ratings_AreTheBareFieldForTheDefaultOwner_AndAFractionPerOtherOwner(string format)
    {
        FileInfo file = Write(format, "RATING=80", "rating:Other@Example.com=1.0", "RATING:user@example.com=0.6", "RATING:no@email=0.2");

        using (VorbisCommentFile container = Open(file))
        {
            Assert.Equal(
                [
                    new OwnedRating(PopmOwner.Default, PopmRating.FromHalfStars(8), SourceKey.VorbisField("RATING")),
                    new OwnedRating(new PopmOwner("Other@Example.com"), PopmRating.FromHalfStars(10), SourceKey.VorbisField("rating:Other@Example.com")),
                    new OwnedRating(Owner, PopmRating.FromHalfStars(6), SourceKey.VorbisField("RATING:user@example.com")),
                ],
                container.Ratings);
            Assert.True(container.Capabilities.HasRatingOwners);

            container.SetRating(Owner, PopmRating.FromHalfStars(9));
            container.SetRating(new PopmOwner("Other@Example.com"), null);
            container.SetRating(PopmOwner.Default, PopmRating.FromHalfStars(3));
            container.SetRating(new PopmOwner("new@example.com"), PopmRating.FromHalfStars(1));
            container.Save();
        }

        Assert.Equal(
            ["RATING=30", "RATING:user@example.com=0.9", "RATING:no@email=0.2", "RATING:new@example.com=0.1"],
            RawVorbisHeader.Read(file).Texts);
    }

    [Theory]
    [InlineData("0.8", 8)]
    [InlineData("1.0", 10)]
    [InlineData("4", 8)]
    [InlineData("80", 8)]
    public void ABareRating_ReadsAFractionStarsOrPercent(string stored, int halfStars)
    {
        FileInfo file = Write("opus", $"RATING={stored}");

        using VorbisCommentFile container = Open(file);

        Assert.Equal(PopmRating.FromHalfStars(halfStars), container.Rating);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void Lyrics_FallBackToUnsyncedLyrics_AndASetReplacesBoth(string format)
    {
        FileInfo file = Write(format, "UNSYNCEDLYRICS=old words", "LANGUAGE=eng");

        using (VorbisCommentFile container = Open(file))
        {
            Assert.Equal("old words", container.Lyrics);
            Assert.Equal(["eng"], container.LyricLanguages);
            container.Lyrics = "new words\nsecond line";
            container.LyricLanguages = ["eng", "fra"];
            container.Save();
        }

        Assert.Equal(["LANGUAGE=eng", "LANGUAGE=fra", "LYRICS=new words\nsecond line"], RawVorbisHeader.Read(file).Texts);
        using VorbisCommentFile read = Open(file);
        Assert.Equal("new words\nsecond line", read.Lyrics);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void Credits_RoundTripAsRoleAndPerformerFields(string format)
    {
        FileInfo file = Write(format);

        using (VorbisCommentFile container = Open(file))
        {
            container.InvolvedPeople = [new("producer", "John Hammond"), new("mastering engineer", "D")];
            container.MusicianCredits = [new("piano", "Count Basie"), new("bass", "Walter Page")];
            container.Save();
        }

        Assert.Equal(
            ["PRODUCER=John Hammond", "INVOLVEDPEOPLE=D (mastering engineer)", "PERFORMER=Count Basie (piano)", "PERFORMER=Walter Page (bass)"],
            RawVorbisHeader.Read(file).Texts);
        using VorbisCommentFile read = Open(file);
        Assert.Equal([new InvolvedPerson("producer", "John Hammond"), new InvolvedPerson("mastering engineer", "D")], read.InvolvedPeople);
        Assert.Equal([new MusicianCredit("piano", "Count Basie"), new MusicianCredit("bass", "Walter Page")], read.MusicianCredits);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void OriginalRelease_IsWrittenInItsHome_AndReadFromAnAlias(string format)
    {
        FileInfo file = Write(format, "ORIGARTIST=Old Artist", "ORIGALBUM=Old Title", "ORIGINALYEAR=1956", "ORIGYEAR=1955");

        using (VorbisCommentFile container = Open(file))
        {
            Assert.Equal(["Old Artist"], container.OriginalArtists);
            Assert.Equal("Old Title", container.OriginalAlbum);
            Assert.Equal("1956", container.OriginalReleaseDate);

            container.OriginalArtists = ["Old Artist"];
            container.OriginalAlbum = "Old Title";
            container.OriginalReleaseDate = "1956-03-12";
            container.Save();
        }

        Assert.Equal(["ORIGARTIST=Old Artist", "ORIGALBUM=Old Title", "ORIGINALDATE=1956-03-12"], RawVorbisHeader.Read(file).Texts);

        using (VorbisCommentFile container = Open(file))
        {
            container.OriginalArtists = ["A", "B"];
            container.OriginalAlbum = "Album";
            container.Save();
        }

        Assert.Equal(["ORIGINALDATE=1956-03-12", "ORIGINALARTIST=A", "ORIGINALARTIST=B", "ORIGINALALBUM=Album"], RawVorbisHeader.Read(file).Texts);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void RawEntries_AreEveryFieldAsStored(string format)
    {
        string picture = Convert.ToBase64String([1, 2, 3, 250]);
        string[] comments = ["mixedCase=x", "EMPTY=", "ARTIST=A", "TITLE=T", "ARTIST=B", $"METADATA_BLOCK_PICTURE={picture}", "NOEQUALS"];
        FileInfo file = Write(format, comments);

        using VorbisCommentFile container = Open(file);

        IReadOnlyList<(string Name, string Value)> stored = [.. RawVorbisHeader.Read(file).Texts
            .Where(text => text.Contains('=', StringComparison.Ordinal))
            .Select(text => (text[..text.IndexOf('=', StringComparison.Ordinal)], text[(text.IndexOf('=', StringComparison.Ordinal) + 1)..]))];
        Assert.Equal(stored, container.RawEntries.Select(entry => (entry.Key.Id, Assert.Single(entry.Values))));
        Assert.All(container.RawEntries, entry => Assert.Equal((TagFormat.VorbisComment, TagRegion.UserText), (entry.Key.Format, entry.WritableRegion)));
        Assert.Equal([1, 2, 3, 250], container.RawEntries[5].Binary?.ToArray());
        Assert.Null(container.RawEntries[0].Binary);
        Assert.True(container.RawEntries[0].IsUserText(new TagKey("MIXEDCASE")));
    }

    [Fact]
    public void RawEntries_OfAFlac_StartWithTheFramesOfItsId3Tag()
    {
        FileInfo file = Write("flac", "TITLE=T");
        var id3 = new Id3v2Tag { Version = 4, Title = "From ID3" };
        id3.AddFrame(new TagLib.Id3v2.PrivateFrame("Moodbar Cache", new TagLib.ByteVector([9, 8, 7])));
        File.WriteAllBytes(file.FullName, [.. id3.Render().Data, .. File.ReadAllBytes(file.FullName)]);

        using VorbisCommentFile container = Open(file);

        using var tagLib = new TagLib.Flac.File(file.FullName);
        string[] frames = [.. ((Id3v2Tag)tagLib.GetTag(TagLib.TagTypes.Id3v2)).GetFrames().Select(frame => frame.FrameId.ToString())];
        Assert.Equal([.. frames, "TITLE"], container.RawEntries.Select(entry => entry.Key.Id));
        Assert.Equal(frames.Length, container.RawEntries.Count(entry => entry.Key.Format == TagFormat.Id3v2 && entry.WritableRegion == TagRegion.None));
        RawTagEntry moodbar = Assert.Single(container.RawEntries, entry => entry.IsPrivate("Moodbar Cache"));
        Assert.Equal([9, 8, 7], moodbar.Binary?.ToArray());
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void Save_ChangesOnlyTheTouchedField_AndKeepsTheBytesOfEveryOther(string format)
    {
        string[] comments = ["mixedCase=x", "EMPTY=", "TITLE=Old", "ARTIST=A", "Artist=B", "NOEQUALS", "zzz=é"];
        FileInfo file = Write(format, comments);
        RawVorbisHeader before = RawVorbisHeader.Read(file);
        byte[] audio = AudioDigest(file);

        using (VorbisCommentFile container = Open(file))
        {
            IReadOnlyList<RawTagEntry> entries = container.RawEntries;
            container.Title = "New";
            Assert.Equal(
                entries.Where(entry => entry.Key.Id != "TITLE"),
                container.RawEntries.Where(entry => entry.Key.Id != "TITLE"),
                RawEntryComparer.Instance);
            container.Save();
        }

        RawVorbisHeader after = RawVorbisHeader.Read(file);
        Assert.Equal(before.Vendor, after.Vendor);
        Assert.Equal(before.Trailer, after.Trailer);
        Assert.Equal(
            before.Fields.Select((field, index) => index == 2 ? "TITLE=New"u8.ToArray() : field),
            after.Fields);
        Assert.Equal(audio, AudioDigest(file));
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void Save_WithoutAChange_WritesTheHeaderItRead(string format)
    {
        FileInfo file = Write(format, "mixedCase=x", "EMPTY=", "ARTIST=A", "TITLE=T", "artist=B");
        RawVorbisHeader before = RawVorbisHeader.Read(file);
        byte[] audio = AudioDigest(file);

        using (VorbisCommentFile container = Open(file))
        {
            container.Artists = container.Artists;
            container.Genres = [];
            container.Save();
        }

        RawVorbisHeader after = RawVorbisHeader.Read(file);
        Assert.Equal(before.Vendor, after.Vendor);
        Assert.Equal(before.Trailer, after.Trailer);
        Assert.Equal(before.Fields, after.Fields);
        Assert.Equal(audio, AudioDigest(file));
    }

    [Fact]
    public void AnOpusHeaderTagLibCannotRenderToItsLength_IsSavedAsTagLibRendersIt()
    {
        FileInfo file = Write("opus");

        using (VorbisCommentFile container = Open(file))
        {
            container.UserText.Set(new TagKey("A"), "b");
            container.Save();
        }

        Assert.Equal(["A=b"], RawVorbisHeader.Read(file).Texts);
        using VorbisCommentFile read = Open(file);
        Assert.Equal("b", read.UserText.Get(new TagKey("A")));
    }

    private FileInfo Write(string format, params string[] comments)
    {
        var file = new FileInfo(Path.Join(_directory.FullName, $"song.{format}"));
        switch (format)
        {
            case "opus":
                SyntheticOpus.Write(file, comments);
                break;
            case "ogg":
                SyntheticVorbis.Write(file, comments);
                break;
            default:
                SyntheticFlac.Write(file, comments);
                break;
        }

        return file;
    }

    private static VorbisCommentFile Open(FileInfo file) =>
        file.Extension == ".flac" ? new FlacFile(file) : new OggFile(file);

    private static byte[] AudioDigest(FileInfo file)
    {
        using VorbisCommentFile container = Open(file);
        using Stream audio = container.OpenAudio() ?? throw new InvalidDataException($"'{file.Name}' has no audio.");
        return SHA256.HashData(audio);
    }

    private sealed class RawEntryComparer : IEqualityComparer<RawTagEntry>
    {
        internal static readonly RawEntryComparer Instance = new();

        public bool Equals(RawTagEntry? x, RawTagEntry? y) =>
            x is not null && y is not null
            && x.Key == y.Key
            && x.Values.SequenceEqual(y.Values, StringComparer.Ordinal)
            && (x.Binary?.ToArray() ?? []).AsSpan().SequenceEqual(y.Binary?.ToArray() ?? [])
            && x.WritableRegion == y.WritableRegion;

        public int GetHashCode(RawTagEntry obj) => obj.Key.GetHashCode();
    }
}

using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.TestKit;
using Xunit;

namespace SocialDanceTaggingStandard.ContainerOnlyTests;

public sealed class ContainerFieldTests : IDisposable
{
    private static readonly TagKey ListKey = new("FS_LIST");
    private static readonly TagKey EmptyKey = new("FS_EMPTY");
    private static readonly TagKey PrivateKey = new("SG_PRIVATE");
    private static readonly TagKey CommentKey = new("FS_NOTE");
    private static readonly PopmOwner DjOwner = new("dj@example.com");
    private static readonly string[] ListValues = ["a; b", "c"];

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-container-only-");

    public static TheoryData<SampleFormat> Formats => SampleFiles.All;

    public void Dispose() => _directory.Delete(recursive: true);

    [Theory]
    [MemberData(nameof(Formats))]
    public void UserText_KeepsLists_PresentEmptyKeys_AndRemovesKeys(SampleFormat format)
    {
        FileInfo file = SampleFiles.Write(_directory, format);
        SampleFiles.Edit(file, container =>
        {
            container.UserText.SetValues(ListKey, ListValues);
            container.UserText.SetValues(EmptyKey, []);
            container.UserText.SetValues(SampleFiles.SeedKey, null);
        });

        using ISdtsContainer reopened = SampleFiles.Open(file);
        Assert.Equal(ListValues, reopened.UserText.GetValues(ListKey));
        Assert.Empty(reopened.UserText.GetValues(EmptyKey) ?? throw new InvalidOperationException("A present-empty key reads as an empty list, not as absent."));
        Assert.Null(reopened.UserText.GetValues(SampleFiles.SeedKey));
        Assert.Contains(ListKey, reopened.UserText.Keys);
        Assert.Contains(EmptyKey, reopened.UserText.PresentKeys);
        Assert.DoesNotContain(EmptyKey, reopened.UserText.Keys);
        Assert.DoesNotContain(SampleFiles.SeedKey, reopened.UserText.PresentKeys);

        RawTagEntry[] listEntries = [.. reopened.RawEntries.Where(entry => entry.IsUserText(ListKey))];
        Assert.NotEmpty(listEntries);
        Assert.All(listEntries, entry => Assert.Equal(SourceKey.ForUserText(ListKey, reopened.Format), entry.Key));
        Assert.Equal(ListValues, listEntries.SelectMany(entry => entry.Values));
        Assert.Contains(reopened.RawEntries, entry => entry.IsUserText(EmptyKey));
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void ConsumerPrivateData_IsAUserTextKey_AndAnMp3PrivFrameShowsInTheRawView(SampleFormat format)
    {
        FileInfo file = SampleFiles.Write(_directory, format);
        SampleFiles.Edit(file, container => container.UserText.SetValues(PrivateKey, ["opaque"]));

        using ISdtsContainer reopened = SampleFiles.Open(file);
        Assert.Equal(["opaque"], reopened.UserText.GetValues(PrivateKey));
        Assert.Contains(reopened.RawEntries, entry => entry.Key == SourceKey.ForUserText(PrivateKey, reopened.Format));

        RawTagEntry[] cache = [.. reopened.RawEntries.Where(entry => entry.IsPrivate(SampleFiles.MoodbarOwner))];
        if (format != SampleFormat.Mp3)
        {
            Assert.Empty(cache);
            return;
        }

        RawTagEntry entry = Assert.Single(cache);
        Assert.Equal(SampleFiles.PrivatePayload, entry.Binary?.ToArray());
        Assert.Equal(TagRegion.None, entry.WritableRegion);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void DefaultRating_RoundTrips_AndNamesItsSource(SampleFormat format)
    {
        FileInfo file = SampleFiles.Write(_directory, format);
        SampleFiles.Edit(file, container => container.SetRating(PopmOwner.Default, 186));

        using ISdtsContainer reopened = SampleFiles.Open(file);
        Assert.Equal(186, reopened.Rating);
        OwnedRating rating = Assert.Single(reopened.Ratings, rating => rating.Owner == PopmOwner.Default);
        Assert.Equal(186, rating.PopmByte);
        Assert.Equal(FieldSources.Of(FieldIds.Rating, reopened.Format), rating.Source);
        Assert.Contains(reopened.RawEntries, entry => entry.Key.Matches(rating.Source));
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void RatingOfAnotherOwner_RoundTrips_OrIsRefusedBeforeAnythingChanges(SampleFormat format)
    {
        FileInfo file = SampleFiles.Write(_directory, format);
        byte[] before = File.ReadAllBytes(file.FullName);
        using (ISdtsContainer container = SampleFiles.Open(file))
        {
            if (!container.Capabilities.HasRatingOwners)
            {
                IReadOnlyList<OwnedRating> ratings = container.Ratings;
                var refusal = Assert.Throws<SdtsFieldNotSupportedException>(() => container.SetRating(DjOwner, 128));
                Assert.Equal(RefusalReason.ValueNotRepresentable, refusal.Reason);
                Assert.Equal(FieldIds.Rating, refusal.FieldId);
                Assert.Equal(container.Format, refusal.Format);
                Assert.Equal(ratings, container.Ratings);
                Assert.Equal(before, File.ReadAllBytes(file.FullName));
                return;
            }

            container.SetRating(DjOwner, 128);
            container.Save();
        }

        using ISdtsContainer reopened = SampleFiles.Open(file);
        OwnedRating dj = Assert.Single(reopened.Ratings, rating => rating.Owner == DjOwner);
        Assert.Equal(128, dj.PopmByte);
        Assert.Contains(reopened.RawEntries, entry => entry.Key.Matches(dj.Source));
        Assert.Contains(reopened.Ratings, rating => rating.Owner == SampleFiles.OtherOwner);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void LyricsLyricLanguagesAndLyricists_RoundTrip(SampleFormat format)
    {
        const string Lyrics = "First line\nSecond line; with a separator";
        FileInfo file = SampleFiles.Write(_directory, format);
        SampleFiles.Edit(file, container =>
        {
            Assert.IsAssignableFrom<ISdtsLyrics>(container).Lyrics = Lyrics;
            container.LyricLanguages = ["eng", "slv"];
            container.Lyricists = ["Writer One"];
        });

        using ISdtsContainer reopened = SampleFiles.Open(file);
        Assert.Equal(Lyrics, Assert.IsAssignableFrom<ISdtsLyrics>(reopened).Lyrics);
        Assert.Equal(["eng", "slv"], reopened.LyricLanguages);
        Assert.Equal(["Writer One"], reopened.Lyricists);
        AssertStoredAtItsSource(reopened, FieldIds.LyricLanguage);
        AssertStoredAtItsSource(reopened, FieldIds.Lyricist);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void CreditsAndOriginalRelease_RoundTrip(SampleFormat format)
    {
        InvolvedPerson[] people = [new("engineer", "E Two"), new("producer", "P One")];
        MusicianCredit[] musicians = [new("piano", "M Three"), new("trumpet", "M Four")];
        FileInfo file = SampleFiles.Write(_directory, format);
        SampleFiles.Edit(file, container =>
        {
            container.InvolvedPeople = people;
            container.MusicianCredits = musicians;
            container.OriginalArtists = ["Original Artist"];
            container.OriginalAlbum = "Original Album";
            container.OriginalReleaseDate = "1938-05-01";
        });

        using ISdtsContainer reopened = SampleFiles.Open(file);
        Assert.Equal(people, reopened.InvolvedPeople.OrderBy(person => person.Role, StringComparer.Ordinal));
        Assert.Equal(musicians, reopened.MusicianCredits.OrderBy(credit => credit.Instrument, StringComparer.Ordinal));
        Assert.Equal(["Original Artist"], reopened.OriginalArtists);
        Assert.Equal("Original Album", reopened.OriginalAlbum);
        Assert.Equal("1938-05-01", reopened.OriginalReleaseDate);
        AssertStoredAtItsSource(reopened, FieldIds.OriginalArtist);
        AssertStoredAtItsSource(reopened, FieldIds.OriginalAlbum);
        AssertStoredAtItsSource(reopened, FieldIds.OriginalReleaseDate);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void EveryWrittenField_IsStoredWhereItsSourceKeySays(SampleFormat format)
    {
        FileInfo file = SampleFiles.Write(_directory, format);
        SampleFiles.Edit(file, container =>
        {
            container.Bpm = 120;
            container.Genres = ["Swing"];
            container.Moods = ["Happy"];
            container.UserText.SetValues(SdtsKeys.Dance, ["lindy-hop", "balboa"]);
        });

        using ISdtsContainer reopened = SampleFiles.Open(file);
        AssertStoredAtItsSource(reopened, FieldIds.Bpm);
        AssertStoredAtItsSource(reopened, FieldIds.Genre);
        AssertStoredAtItsSource(reopened, FieldIds.Mood);
        AssertStoredAtItsSource(reopened, FieldIds.Dance);
        Assert.Contains(reopened.RawEntries, entry => entry.Key == SourceKey.ForUserText(SampleFiles.SeedKey, reopened.Format));
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void ACommentWithADescription_RoundTrips_OrIsRefusedBeforeAnythingChanges(SampleFormat format)
    {
        FileInfo file = SampleFiles.Write(_directory, format);
        byte[] before = File.ReadAllBytes(file.FullName);
        using (ISdtsContainer container = SampleFiles.Open(file))
        {
            if (!container.Capabilities.HasCommentDescriptions)
            {
                var refusal = Assert.Throws<SdtsFieldNotSupportedException>(() => container.Comments.Set(CommentKey, "note"));
                Assert.Equal(RefusalReason.KeyNotRepresentable, refusal.Reason);
                Assert.Equal(CommentKey.Value, refusal.Field);
                Assert.Null(refusal.FieldId);
                Assert.Null(SourceKey.ForComment(CommentKey, container.Format));
                Assert.Null(container.Comments.Get(CommentKey));
                Assert.Equal(before, File.ReadAllBytes(file.FullName));
                return;
            }

            container.Comments.Set(CommentKey, "note");
            container.Save();
        }

        using ISdtsContainer reopened = SampleFiles.Open(file);
        Assert.Equal("note", reopened.Comments.Get(CommentKey));
        SourceKey source = SourceKey.ForComment(CommentKey, reopened.Format) ?? throw new InvalidOperationException("A format with comment descriptions names the comment.");
        Assert.Contains(reopened.RawEntries, entry => entry.Key == source && entry.IsComment(CommentKey));
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void TheCapabilities_MatchTheFormat(SampleFormat format)
    {
        FileInfo file = SampleFiles.Write(_directory, format);
        using ISdtsContainer container = SampleFiles.Open(file);
        TagFormat expected = format switch
        {
            SampleFormat.Mp3 => TagFormat.Id3v2,
            SampleFormat.M4a => TagFormat.Mp4,
            SampleFormat.Flac or SampleFormat.Opus => TagFormat.VorbisComment,
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Not a sample format."),
        };
        Assert.Equal(expected, container.Format);
        Assert.Equal(expected, container.Capabilities.Format);
        Assert.True(container.Capabilities.IsWritable);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void TrackAndDiscNumbers_AreReadWithoutTheirTotals(SampleFormat format)
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "numbers." + format.ToString().ToLowerInvariant()));
        string[] vorbis = ["TITLE=T", "TRACKNUMBER=3/12", "DISCNUMBER=2"];
        switch (format)
        {
            case SampleFormat.Mp3:
                SyntheticId3v24.WriteMp3(file, SyntheticId3v24.Build(
                    ("TRCK", SyntheticId3v24.Text(SyntheticId3v24.Latin1, "3/12")),
                    ("TPOS", SyntheticId3v24.Text(SyntheticId3v24.Latin1, "2"))));
                break;
            case SampleFormat.M4a:
                SyntheticMp4.Write(file,
                    SyntheticMp4.Box("trkn", SyntheticMp4.Data(0, [0, 0, 0, 3, 0, 12, 0, 0])),
                    SyntheticMp4.Box("disk", SyntheticMp4.Data(0, [0, 0, 0, 2, 0, 0])));
                break;
            case SampleFormat.Flac:
                SyntheticFlac.Write(file, vorbis);
                break;
            case SampleFormat.Opus:
                SyntheticOpus.Write(file, vorbis);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(format), format, "Not a sample format.");
        }

        using ISdtsContainer container = SampleFiles.Open(file);
        Assert.Equal((3, 2), (container.TrackNumber, container.DiscNumber));
        using ISdtsContainer withoutNumbers = SampleFiles.Open(SampleFiles.Write(_directory, format));
        Assert.Equal((null, null), (withoutNumbers.TrackNumber, withoutNumbers.DiscNumber));
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void StoredGenres_EqualGenres_WhenTheTagHoldsThem(SampleFormat format)
    {
        FileInfo file = SampleFiles.Write(_directory, format);
        SampleFiles.Edit(file, container => container.Genres = ["Swing", "Blues"]);

        using ISdtsContainer reopened = SampleFiles.Open(file);
        Assert.Equal(["Swing", "Blues"], reopened.StoredGenres);
    }

    private static void AssertStoredAtItsSource(ISdtsContainer container, FieldId field)
    {
        SourceKey source = FieldSources.Of(field, container.Format) ?? throw new InvalidOperationException($"{field.Value} has a home in {container.Format}.");
        Assert.Contains(container.RawEntries, entry => entry.Key.Matches(source) && (entry.Values.Length > 0 || entry.Binary is not null));
    }
}

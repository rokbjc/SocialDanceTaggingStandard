using System.Buffers.Binary;
using System.Text;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Mp4;
using SocialDanceTaggingStandard.Sync;
using SocialDanceTaggingStandard.TestKit;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class Mp4ContainerContractTests : IDisposable
{
    private const string Mean = Mp4FreeformName.Mean;
    private const uint TextFlag = 1;
    private const uint ImageFlag = 13;
    private const uint IntegerFlag = 21;

    private static readonly byte[] Cover = SyntheticMp4.Box("covr", [SyntheticMp4.Data(ImageFlag, [1, 2, 3, 4])]);
    private static readonly byte[] Tempo = SyntheticMp4.Box("tmpo", [SyntheticMp4.Data(IntegerFlag, [0, 120])]);
    private static readonly TagKey Rows = new("FS_ROWS");

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-mp4-contract-");
    private readonly FileInfo _file;

    public Mp4ContainerContractTests() => _file = new FileInfo(Path.Join(_directory.FullName, "song.m4a"));

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public void ListValues_AreOneDataAtomEach_AndKeepTheDelimiterInsideAValue()
    {
        SyntheticMp4.Write(_file);

        using (var mp4 = new Mp4File(_file))
        {
            mp4.UserText.SetValues(Rows, ["a; b", "c", "č"]);
            mp4.Save();
        }

        using var read = new Mp4File(_file);
        Assert.Equal([["a; b", "c", "č"]], SyntheticMp4.ReadFreeform(_file, Rows.Value));
        Assert.Equal(["a; b", "c", "č"], read.UserText.GetValues(Rows));
        Assert.Equal("a; b; c; č", read.UserText.Get(Rows));
    }

    [Fact]
    public void AnEmptyList_IsOneEmptyDataAtom_PresentWithoutValues()
    {
        SyntheticMp4.Write(_file, SyntheticMp4.Freeform(Mean, "OTHER", "1"));

        using (var mp4 = new Mp4File(_file))
        {
            mp4.UserText.SetValues(Rows, []);
            mp4.Save();
        }

        using var read = new Mp4File(_file);
        Assert.Equal([[""]], SyntheticMp4.ReadFreeform(_file, Rows.Value));
        Assert.Equal([], read.UserText.GetValues(Rows)!);
        Assert.Null(read.UserText.Get(Rows));
        Assert.False(read.UserText.Contains(Rows));
        Assert.Equal(["OTHER", Rows.Value], read.UserText.PresentKeys.Select(key => key.Value));
        Assert.Equal(["OTHER"], read.UserText.Keys.Select(key => key.Value));
    }

    [Fact]
    public void AFreeformAtomWithoutDataAtoms_IsPresentWithoutValues()
    {
        SyntheticMp4.Write(_file, SyntheticMp4.Freeform(Mean, Rows.Value));

        using var mp4 = new Mp4File(_file);

        Assert.Equal([], mp4.UserText.GetValues(Rows)!);
        Assert.Equal([Rows], mp4.UserText.PresentKeys);
        Assert.Empty(mp4.UserText.Keys);
    }

    [Fact]
    public void NullValues_RemoveTheKey_AndAnAbsentKeyReadsNull()
    {
        SyntheticMp4.Write(_file, SyntheticMp4.Freeform(Mean, Rows.Value, "1"), SyntheticMp4.Freeform(Mean, Rows.Value, "2"));

        using (var mp4 = new Mp4File(_file))
        {
            Assert.Equal(["1", "2"], mp4.UserText.GetValues(Rows));
            mp4.UserText.SetValues(Rows, null);
            mp4.Save();
        }

        using var read = new Mp4File(_file);
        Assert.Null(read.UserText.GetValues(Rows));
        Assert.Empty(read.UserText.PresentKeys);
        Assert.Empty(SyntheticMp4.ReadItems(_file));
    }

    [Fact]
    public void EmptyValuesInAList_AreEmptyDataAtoms_AndRoundTrip()
    {
        SyntheticMp4.Write(_file);

        using (var mp4 = new Mp4File(_file))
        {
            mp4.UserText.SetValues(Rows, ["a", "", "b"]);
            mp4.Save();
        }

        using var read = new Mp4File(_file);
        Assert.Equal([["a", "", "b"]], SyntheticMp4.ReadFreeform(_file, Rows.Value));
        Assert.Equal(["a", "", "b"], read.UserText.GetValues(Rows));
        Assert.Equal<string>(["a", "", "b"], read.RawEntries.Single(entry => entry.IsUserText(Rows)).Values);
    }

    [Fact]
    public void OnlyEmptyValues_AreRefusedTyped_AndChangeNothing()
    {
        SyntheticMp4.Write(_file, SyntheticMp4.Freeform(Mean, Rows.Value, "kept"));
        using var mp4 = new Mp4File(_file);

        var refusal = Assert.Throws<SdtsFieldNotSupportedException>(() => mp4.UserText.SetValues(Rows, ["", ""]));

        Assert.Equal((TagFormat.Mp4, Rows.Value, RefusalReason.ValueNotRepresentable), (refusal.Format, refusal.Field, refusal.Reason));
        Assert.Equal(["kept"], mp4.UserText.GetValues(Rows));
    }

    [Fact]
    public void AKey_ReadsANameInAnotherCase_AndAWriteReplacesEveryCaseVariant()
    {
        SyntheticMp4.Write(_file, SyntheticMp4.Freeform(Mean, "Quality", "HQ"), SyntheticMp4.Freeform(Mean, "quality", "LQ"));
        var quality = new TagKey("QUALITY");

        using (var mp4 = new Mp4File(_file))
        {
            Assert.Equal(["HQ", "LQ"], mp4.UserText.GetValues(quality));
            Assert.Equal(["HQ"], mp4.UserText.GetValues(new TagKey("Quality")));
            mp4.UserText.Set(quality, "MQ");
            mp4.Save();
        }

        Assert.Equal([["MQ"]], SyntheticMp4.ReadFreeform(_file, "QUALITY"));
        Assert.Empty(SyntheticMp4.ReadFreeform(_file, "Quality"));
        Assert.Empty(SyntheticMp4.ReadFreeform(_file, "quality"));
    }

    [Fact]
    public void ListValues_RefuseABlankKeyOrANullValue()
    {
        SyntheticMp4.Write(_file);
        using var mp4 = new Mp4File(_file);

        Assert.Throws<ArgumentException>(() => mp4.UserText.SetValues(new TagKey(" "), ["x"]));
        Assert.Throws<ArgumentException>(() => mp4.UserText.SetValues(Rows, ["x", null!]));
        Assert.Null(mp4.UserText.GetValues(Rows));
    }

    [Fact]
    public void Ratings_HoldTheDefaultOwner_FromTheRateAtom()
    {
        SyntheticMp4.Write(_file, SyntheticMp4.Text("rate", "70"));

        using var mp4 = new Mp4File(_file);

        OwnedRating rating = Assert.Single(mp4.Ratings);
        Assert.Equal(PopmOwner.Default, rating.Owner);
        Assert.Equal(PopmRating.FromHalfStars(7), rating.PopmByte);
        Assert.Equal(mp4.Rating, rating.PopmByte);
        Assert.Equal("rate", rating.Source.ToString());
        Assert.Equal(FieldSources.Of(FieldIds.Rating, TagFormat.Mp4), rating.Source);
    }

    [Fact]
    public void SetRating_OfTheDefaultOwner_WritesTheRateAtom_AndRemovesIt()
    {
        SyntheticMp4.Write(_file);

        using (var mp4 = new Mp4File(_file))
        {
            Assert.Empty(mp4.Ratings);
            mp4.SetRating(PopmOwner.Default, PopmRating.FromHalfStars(8));
            mp4.Save();
        }

        Assert.Equal([["80"]], SyntheticMp4.ReadText(_file, "rate"));

        using (var mp4 = new Mp4File(_file))
        {
            mp4.SetRating(PopmOwner.Default, null);
            mp4.Save();
        }

        Assert.Empty(SyntheticMp4.ReadItems(_file));
    }

    [Fact]
    public void SetRating_OfAnotherOwner_IsRefused_AndChangesNothing()
    {
        SyntheticMp4.Write(_file, SyntheticMp4.Text("rate", "60"), Cover);
        byte[] before = File.ReadAllBytes(_file.FullName);
        IReadOnlyList<byte[]> itemsBefore = SyntheticMp4.ReadItems(_file);

        using (var mp4 = new Mp4File(_file))
        {
            Assert.False(mp4.Capabilities.HasRatingOwners);
            var refusal = Assert.Throws<SdtsFieldNotSupportedException>(() => mp4.SetRating(new PopmOwner("dj@example.com"), 255));

            Assert.Equal(TagFormat.Mp4, refusal.Format);
            Assert.Equal(FieldIds.Rating.Value, refusal.Field);
            Assert.Equal(FieldIds.Rating, refusal.FieldId);
            Assert.Equal(RefusalReason.ValueNotRepresentable, refusal.Reason);
            Assert.IsAssignableFrom<NotSupportedException>(refusal);
            Assert.Equal(PopmRating.FromHalfStars(6), mp4.Rating);
            Assert.Equal(before, File.ReadAllBytes(_file.FullName));
            mp4.Save();
        }

        Assert.Equal(itemsBefore, SyntheticMp4.ReadItems(_file));
        Assert.Equal(SyntheticMp4.Audio, SyntheticMp4.ReadAudio(_file));
    }

    [Fact]
    public void ACommentWithADescription_IsRefusedWithItsKey()
    {
        SyntheticMp4.Write(_file);
        using var mp4 = new Mp4File(_file);

        Assert.False(mp4.Capabilities.HasCommentDescriptions);
        var refusal = Assert.Throws<SdtsFieldNotSupportedException>(() => mp4.Comments.Set(new TagKey("Songs-DB_Custom3"), "x"));

        Assert.Equal(TagFormat.Mp4, refusal.Format);
        Assert.Equal("Songs-DB_Custom3", refusal.Field);
        Assert.Null(refusal.FieldId);
        Assert.Equal(RefusalReason.KeyNotRepresentable, refusal.Reason);
        Assert.Empty(mp4.RawEntries);
    }

    [Fact]
    public void OriginalRelease_IsReadFromTheSpacedNames_InAnyCase()
    {
        SyntheticMp4.Write(_file,
            SyntheticMp4.Freeform(Mean, "Original Artist", "Ella Fitzgerald; Louis Armstrong"),
            SyntheticMp4.Freeform(Mean, "ORIGINAL ALBUM", "Shiny Stockings"),
            SyntheticMp4.Freeform(Mean, "original date", "1956-03-12"));

        using var mp4 = new Mp4File(_file);

        Assert.Equal(["Ella Fitzgerald", "Louis Armstrong"], mp4.OriginalArtists);
        Assert.Equal("Shiny Stockings", mp4.OriginalAlbum);
        Assert.Equal("1956-03-12", mp4.OriginalReleaseDate);
    }

    [Fact]
    public void OriginalRelease_IsReadFromTheUnspacedNames_WhenTheSpacedOnesAreMissing()
    {
        SyntheticMp4.Write(_file,
            SyntheticMp4.Freeform(Mean, "originalartist", "Count Basie"),
            SyntheticMp4.Freeform(Mean, "ORIGINALALBUM", "April in Paris"),
            SyntheticMp4.Freeform(Mean, "ORIGINALDATE", "1956"));

        using var mp4 = new Mp4File(_file);

        Assert.Equal(["Count Basie"], mp4.OriginalArtists);
        Assert.Equal("April in Paris", mp4.OriginalAlbum);
        Assert.Equal("1956", mp4.OriginalReleaseDate);
    }

    [Fact]
    public void OriginalRelease_IsWrittenUnderTheSpacedNames_AndReplacesEverySpelling()
    {
        SyntheticMp4.Write(_file,
            SyntheticMp4.Freeform(Mean, "ORIGINALARTIST", "Old"),
            SyntheticMp4.Freeform(Mean, "original album", "Old"),
            SyntheticMp4.Freeform(Mean, "ORIGINALDATE", "1900"));

        using (var mp4 = new Mp4File(_file))
        {
            mp4.OriginalArtists = ["Ella Fitzgerald", "Louis Armstrong"];
            mp4.OriginalAlbum = "Ella and Louis";
            mp4.OriginalReleaseDate = "1956-10";
            mp4.Save();
        }

        Assert.Equal(3, SyntheticMp4.ReadItems(_file).Count);
        Assert.Equal([["Ella Fitzgerald; Louis Armstrong"]], SyntheticMp4.ReadFreeform(_file, "ORIGINAL ARTIST"));
        Assert.Equal([["Ella and Louis"]], SyntheticMp4.ReadFreeform(_file, "ORIGINAL ALBUM"));
        Assert.Equal([["1956-10"]], SyntheticMp4.ReadFreeform(_file, "ORIGINAL DATE"));

        using (var mp4 = new Mp4File(_file))
        {
            mp4.OriginalArtists = [];
            mp4.OriginalAlbum = " ";
            mp4.OriginalReleaseDate = null;
            mp4.Save();
        }

        Assert.Empty(SyntheticMp4.ReadItems(_file));
    }

    [Fact]
    public void LyricsAndTheirLanguage_RoundTrip()
    {
        SyntheticMp4.Write(_file);

        using (var mp4 = new Mp4File(_file))
        {
            mp4.Lyrics = "Line one\nline two; still two";
            mp4.LyricLanguages = ["eng", "slv"];
            mp4.Save();
        }

        using var read = new Mp4File(_file);
        Assert.Equal("Line one\nline two; still two", read.Lyrics);
        Assert.Equal(["eng", "slv"], read.LyricLanguages);
        Assert.Equal([["Line one\nline two; still two"]], SyntheticMp4.ReadText(_file, "©lyr"));
        Assert.Equal([["eng; slv"]], SyntheticMp4.ReadFreeform(_file, "LANGUAGE"));
    }

    [Fact]
    public void Credits_ReadBackAsWritten()
    {
        SyntheticMp4.Write(_file);
        InvolvedPerson[] people = [new("producer", "Norman Granz"), new("arranger", "Neal Hefti")];
        MusicianCredit[] musicians = [new("piano", "Count Basie"), new("trumpet (muted)", "Joe Newman")];

        using (var mp4 = new Mp4File(_file))
        {
            mp4.InvolvedPeople = people;
            mp4.MusicianCredits = musicians;
            mp4.Save();
        }

        using var read = new Mp4File(_file);
        Assert.Equal(people.OrderBy(person => person.Role, StringComparer.Ordinal), read.InvolvedPeople.OrderBy(person => person.Role, StringComparer.Ordinal));
        Assert.Equal(musicians, read.MusicianCredits);
    }

    [Fact]
    public void RawEntries_AreEveryAtom_InFileOrder_AsAnIndependentWalkReadsThem()
    {
        byte[][] items =
        [
            Cover,
            SyntheticMp4.Text("©nam", "Title"),
            SyntheticMp4.Freeform(Mean, "SDTS_DANCES", "Lindy Hop", "Balboa"),
            SyntheticMp4.Freeform("com.serato.dj", "markers", "x"),
            SyntheticMp4.Freeform(Mean, "SDTS_DANCES", "Charleston"),
            SyntheticMp4.Freeform(Mean, "FS_ROWS", ""),
            SyntheticMp4.Text("©cmt", "Comment", ""),
            Tempo,
            SyntheticMp4.Box("trkn", [SyntheticMp4.Data(0, [0, 0, 0, 3, 0, 9, 0, 0])]),
        ];
        SyntheticMp4.Write(_file, items);

        using var mp4 = new Mp4File(_file);
        IReadOnlyList<RawTagEntry> entries = mp4.RawEntries;

        AssertMatchesIndependentWalk(SyntheticMp4.ReadItems(_file), entries);
        Assert.Equal(
            [TagRegion.None, TagRegion.None, TagRegion.UserText, TagRegion.None, TagRegion.UserText, TagRegion.UserText, TagRegion.Comments, TagRegion.None, TagRegion.None],
            entries.Select(entry => entry.WritableRegion));
        Assert.Equal(2, entries.Count(entry => entry.IsUserText(new TagKey("sdts_dances"))));
        Assert.True(entries[6].IsComment(new TagKey("")));
        Assert.Equal([1, 2, 3, 4], entries[0].Binary!.Value.ToArray()[^4..]);
        Assert.All(entries, entry => Assert.Equal(TagFormat.Mp4, entry.Key.Format));
        Assert.Equal("----:com.serato.dj:markers", entries[3].Key.ToString());
    }

    [Fact]
    public void RawEntries_ShowUnsavedChanges()
    {
        SyntheticMp4.Write(_file, Cover);
        using var mp4 = new Mp4File(_file);

        mp4.UserText.SetValues(Rows, []);
        mp4.Title = "New";

        Assert.Equal(["covr", "----:com.apple.iTunes:FS_ROWS", "©nam"], mp4.RawEntries.Select(entry => entry.Key.ToString()));
        Assert.Equal([""], mp4.RawEntries[1].Values.AsEnumerable());
        Assert.Equal(["New"], mp4.RawEntries[2].Values.AsEnumerable());
    }

    [Fact]
    public void Save_KeepsTheBytesOfEveryUnchangedAtom_ItsOrder_AndTheAudio()
    {
        byte[][] items =
        [
            Cover,
            SyntheticMp4.Freeform(Mean, "SDTS_DANCES", "Balboa"),
            SyntheticMp4.Freeform("com.serato.dj", "markers", "x"),
            SyntheticMp4.Freeform(Mean, "FS_ROWS", ""),
            Tempo,
            SyntheticMp4.Text("rate", "70"),
            SyntheticMp4.Freeform(Mean, "energylevel", "-1."),
        ];
        SyntheticMp4.Write(_file, items);
        byte[] audioBefore = ReadAudioStream();
        RawTagEntry[] entriesBefore;
        using (var mp4 = new Mp4File(_file))
        {
            entriesBefore = [.. mp4.RawEntries];
            mp4.UserText.SetValues(new TagKey("SDTS_DANCES"), ["Lindy Hop", "Balboa"]);
            mp4.Save();
        }

        IReadOnlyList<byte[]> after = SyntheticMp4.ReadItems(_file);
        Assert.Equal(items.Length, after.Count);
        Assert.Equal(SyntheticMp4.Freeform(Mean, "SDTS_DANCES", "Lindy Hop", "Balboa"), after[1]);
        Assert.All(Enumerable.Range(0, items.Length).Where(index => index != 1), index => Assert.Equal(items[index], after[index]));

        using var read = new Mp4File(_file);
        IReadOnlyList<RawTagEntry> entriesAfter = read.RawEntries;
        Assert.All(Enumerable.Range(0, items.Length).Where(index => index != 1), index => AssertSameEntry(entriesBefore[index], entriesAfter[index]));
        Assert.Equal(audioBefore, ReadAudioStream());
        Assert.Equal(SyntheticMp4.Audio, SyntheticMp4.ReadAudio(_file));
    }

    private byte[] ReadAudioStream()
    {
        using var mp4 = new Mp4File(_file);
        using Stream audio = mp4.OpenAudio() ?? throw new InvalidOperationException("The synthetic file has no audio range.");
        using var copy = new MemoryStream();
        audio.CopyTo(copy);
        return copy.ToArray();
    }

    private static void AssertSameEntry(RawTagEntry expected, RawTagEntry actual)
    {
        Assert.Equal(expected.Key, actual.Key);
        Assert.Equal(expected.Values.ToArray(), actual.Values.ToArray());
        Assert.Equal(expected.Binary?.ToArray(), actual.Binary?.ToArray());
        Assert.Equal(expected.WritableRegion, actual.WritableRegion);
    }

    private static void AssertMatchesIndependentWalk(IReadOnlyList<byte[]> items, IReadOnlyList<RawTagEntry> entries)
    {
        Assert.Equal(items.Count, entries.Count);
        for (int index = 0; index < items.Count; index++)
        {
            (string type, byte[] body) = Boxes(items[index]).Single();
            List<(string Type, byte[] Payload)> children = Boxes(body);
            var data = children.Where(child => child.Type == "data").Select(child => (Flag: BinaryPrimitives.ReadUInt32BigEndian(child.Payload), Text: child.Payload[8..])).ToList();
            string key = type == "----"
                ? $"----:{Label(children, "mean")}:{Label(children, "name")}"
                : type;

            RawTagEntry entry = entries[index];
            Assert.Equal(key, entry.Key.ToString());
            Assert.Equal(data.Where(atom => atom.Flag == TextFlag).Select(atom => Encoding.UTF8.GetString(atom.Text)), entry.Values.AsEnumerable());
            Assert.Equal(data.Any(atom => atom.Flag != TextFlag) ? body : null, entry.Binary?.ToArray());
        }
    }

    private static string Label(List<(string Type, byte[] Payload)> children, string type) =>
        Encoding.UTF8.GetString(children.Single(child => child.Type == type).Payload[4..]);

    private static List<(string Type, byte[] Payload)> Boxes(byte[] content)
    {
        var boxes = new List<(string, byte[])>();
        for (int position = 0; position < content.Length;)
        {
            int length = (int)BinaryPrimitives.ReadUInt32BigEndian(content.AsSpan(position));
            boxes.Add((Encoding.Latin1.GetString(content, position + 4, 4), content[(position + 8)..(position + length)]));
            position += length;
        }

        return boxes;
    }
}

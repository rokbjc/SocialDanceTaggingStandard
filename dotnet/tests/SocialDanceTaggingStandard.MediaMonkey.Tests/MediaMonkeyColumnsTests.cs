using System.Security.Cryptography;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.MediaMonkey;
using SocialDanceTaggingStandard.Mp4;
using SocialDanceTaggingStandard.Sync;
using SocialDanceTaggingStandard.TestKit;
using SocialDanceTaggingStandard.Vorbis;
using TagLib.Id3v2;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class MediaMonkeyColumnsTests : IDisposable
{
    private const string MediaMonkeyMean = "com.apple.iTunes";
    private const string GatesWithSeparator = "Bpm:1; Genres:2";

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-mmcol-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Theory]
    [InlineData(TagFormat.Id3v2, "Occasion", "COMM:Songs-DB_Occasion")]
    [InlineData(TagFormat.Id3v2, "Custom1", "COMM:Songs-DB_Custom1")]
    [InlineData(TagFormat.Id3v2, "Custom2", "COMM:Songs-DB_Custom2")]
    [InlineData(TagFormat.Id3v2, "Custom10", "COMM:Songs-DB_Custom10")]
    [InlineData(TagFormat.Id3v2, "Quality", "TXXX:Quality")]
    [InlineData(TagFormat.Mp4, "Occasion", "----:com.apple.iTunes:OCCASION")]
    [InlineData(TagFormat.Mp4, "Custom1", "----:com.apple.iTunes:CUSTOM1")]
    [InlineData(TagFormat.Mp4, "Quality", "----:com.apple.iTunes:QUALITY")]
    [InlineData(TagFormat.VorbisComment, "Occasion", "OCCASION")]
    [InlineData(TagFormat.VorbisComment, "Custom2", "CUSTOM2")]
    [InlineData(TagFormat.VorbisComment, "Quality", null)]
    public void KeyOf_NamesWhereTheFormatStoresTheColumn(TagFormat format, string column, string? expected)
    {
        Assert.Equal(expected, MediaMonkeyColumns.KeyOf(Column(column), format)?.ToString());
    }

    [Fact]
    public void KeyOf_EveryColumn_HasAKeyInId3AndMp4()
    {
        Assert.All(MmNamedColumns.All, column =>
        {
            Assert.Equal(TagFormat.Id3v2, MediaMonkeyColumns.KeyOf(column, TagFormat.Id3v2)?.Format);
            Assert.Equal(TagFormat.Mp4, MediaMonkeyColumns.KeyOf(column, TagFormat.Mp4)?.Format);
        });
    }

    [Fact]
    public void AKeyThatIsNoColumn_IsRejected()
    {
        var file = NewMp3();
        using var mp3 = new Id3File(file);
        ISdtsKeyedSource columns = MediaMonkeyColumns.Open(mp3);

        Assert.Throws<ArgumentException>(() => MediaMonkeyColumns.KeyOf(new TagKey("SDTS_DANCES"), TagFormat.Mp4));
        Assert.Throws<ArgumentException>(() => columns.Get(new TagKey("Songs-DB_Custom3")));
        Assert.Throws<ArgumentException>(() => columns.Set(new TagKey("custom3"), "x"));
    }

    [Fact]
    public void Mp3_EveryColumn_IsWrittenWhereMediaMonkeyReadsIt()
    {
        var file = NewMp3();
        using (var mp3 = new Id3File(file))
        {
            ISdtsKeyedSource columns = MediaMonkeyColumns.Open(mp3);
            foreach (TagKey column in MmNamedColumns.All)
            {
                columns.Set(column, "value of " + column.Value);
            }

            columns.Set(MmNamedColumns.Custom10, GatesWithSeparator);
            mp3.Save();
        }

        using TagLib.File oracle = TagLib.File.Create(file.FullName);
        var tag = (TagLib.Id3v2.Tag)oracle.GetTag(TagLib.TagTypes.Id3v2);
        (string Description, string Language, string Text)[] comments = [.. tag.GetFrames<CommentsFrame>()
            .Select(frame => (frame.Description, frame.Language, frame.Text))];
        Assert.Contains(("Songs-DB_Occasion", "XXX", "value of OCCASION"), comments);
        Assert.Contains(("MusicMatch_Situation", "XXX", "value of OCCASION"), comments);
        Assert.Contains(("Songs-DB_Custom1", "XXX", "value of CUSTOM1"), comments);
        Assert.Contains(("Songs-DB_Custom2", "XXX", "value of CUSTOM2"), comments);
        Assert.Contains(("Songs-DB_Custom10", "XXX", GatesWithSeparator), comments);
        Assert.Equal(12, comments.Length);
        Assert.Equal(
            ["value of QUALITY"],
            tag.GetFrames<UserTextInformationFrame>().Single(frame => frame.Description == "Quality").Text);

        using var read = new Id3File(file);
        ISdtsKeyedSource reread = MediaMonkeyColumns.Open(read);
        Assert.Equal("value of CUSTOM2", reread.Get(MmNamedColumns.Custom2));
        Assert.Equal(GatesWithSeparator, reread.Get(MmNamedColumns.Custom10));
        Assert.Equal("value of QUALITY", reread.Get(MmNamedColumns.Quality));
    }

    [Fact]
    public void Mp3_RemovingOccasion_RemovesTheMusicMatchTwin()
    {
        var file = NewMp3();
        using var mp3 = new Id3File(file);
        ISdtsKeyedSource columns = MediaMonkeyColumns.Open(mp3);
        columns.Set(MmNamedColumns.Occasion, "LH");

        columns.Remove(MmNamedColumns.Occasion);

        Assert.Null(columns.Get(MmNamedColumns.Occasion));
        Assert.Null(mp3.Comments.Get(new TagKey(MediaMonkeyFrames.MusicMatchSituation)));
    }

    [Fact]
    public void Mp3_Keys_FollowTheFileOrder()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.mp3"));
        SyntheticId3v24.WriteMp3(file, SyntheticId3v24.Build(
            ("COMM", Comment("Songs-DB_Custom9", "Social")),
            ("TXXX", SyntheticId3v24.Text(SyntheticId3v24.Latin1, "Quality", "\0", "Good")),
            ("COMM", Comment("Songs-DB_Occasion", "LH")),
            ("COMM", Comment("Songs-DB_Custom1", "")),
            ("COMM", Comment("Unrelated", "text"))));

        using var mp3 = new Id3File(file);

        Assert.Equal(
            [MmNamedColumns.Custom9, MmNamedColumns.Quality, MmNamedColumns.Occasion],
            MediaMonkeyColumns.Open(mp3).Keys);
    }

    [Fact]
    public void Mp3_WritingAColumn_KeepsEveryOtherFrameAndTheAudio()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.mp3"));
        SyntheticId3v24.WriteMp3(file, SyntheticId3v24.Build(
            ("TIT2", SyntheticId3v24.Text(SyntheticId3v24.Utf8, "Shiny Stockings")),
            ("PRIV", [.. "Moodbar Cache\0"u8, 1, 2, 3, 0, 255]),
            ("TXXX", SyntheticId3v24.Text(SyntheticId3v24.Utf8, "SDTS_DANCES", "\0", "Lindy Hop")),
            ("COMM", Comment("Songs-DB_Custom3", "Instrumental"))));
        IReadOnlyList<(string Id, byte[] Bytes)> before = SyntheticId3v24.ReadFrames(file);
        byte[] audioBefore = Mp3Audio(file);

        using (var mp3 = new Id3File(file))
        {
            MediaMonkeyColumns.Open(mp3).Set(MmNamedColumns.Custom10, GatesWithSeparator);
            mp3.Save();
        }

        IReadOnlyList<(string Id, byte[] Bytes)> after = SyntheticId3v24.ReadFrames(file);
        Assert.All(before, frame => Assert.Contains(after, kept => kept.Id == frame.Id && kept.Bytes.AsSpan().SequenceEqual(frame.Bytes)));
        Assert.Equal(before.Count + 1, after.Count);
        Assert.Equal(SHA256.HashData(audioBefore), SHA256.HashData(Mp3Audio(file)));
    }

    [Fact]
    public void Mp4_EveryColumn_IsAnUpperCaseFreeformItem_AndOccasionHasNoTwin()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.m4a"));
        SyntheticMp4.Write(
            file,
            SyntheticMp4.Text("©nam", "Shiny Stockings"),
            SyntheticMp4.Freeform(MediaMonkeyMean, "SDTS_DANCES", "Lindy Hop"));
        IReadOnlyList<byte[]> itemsBefore = SyntheticMp4.ReadItems(file);
        byte[] audioBefore = SyntheticMp4.ReadAudio(file);

        using (var mp4 = new Mp4File(file))
        {
            ISdtsKeyedSource columns = MediaMonkeyColumns.Open(mp4);
            foreach (TagKey column in MmNamedColumns.All)
            {
                columns.Set(column, "value of " + column.Value);
            }

            columns.Set(MmNamedColumns.Custom10, GatesWithSeparator);
            mp4.Save();
        }

        Assert.Equal([["value of OCCASION"]], SyntheticMp4.ReadFreeform(file, "OCCASION"));
        Assert.Equal([["value of CUSTOM1"]], SyntheticMp4.ReadFreeform(file, "CUSTOM1"));
        Assert.Equal([["value of CUSTOM2"]], SyntheticMp4.ReadFreeform(file, "CUSTOM2"));
        Assert.Equal([["value of QUALITY"]], SyntheticMp4.ReadFreeform(file, "QUALITY"));
        Assert.Equal([[GatesWithSeparator]], SyntheticMp4.ReadFreeform(file, "CUSTOM10"));
        Assert.Empty(SyntheticMp4.ReadFreeform(file, MediaMonkeyFrames.MusicMatchSituation));
        IReadOnlyList<byte[]> itemsAfter = SyntheticMp4.ReadItems(file);
        Assert.All(itemsBefore, item => Assert.Contains(itemsAfter, kept => kept.AsSpan().SequenceEqual(item)));
        Assert.Equal(itemsBefore.Count + MmNamedColumns.All.Count, itemsAfter.Count);
        Assert.Equal(SHA256.HashData(audioBefore), SHA256.HashData(SyntheticMp4.ReadAudio(file)));

        using var read = new Mp4File(file);
        Assert.Equal("value of QUALITY", MediaMonkeyColumns.Open(read).Get(MmNamedColumns.Quality));
        Assert.Equal(GatesWithSeparator, MediaMonkeyColumns.Open(read).Get(MmNamedColumns.Custom10));
    }

    [Fact]
    public void Mp4_Keys_FollowTheFileOrder_AndIncludeAnotherCase()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.m4a"));
        SyntheticMp4.Write(
            file,
            SyntheticMp4.Freeform(MediaMonkeyMean, "occasion", "lower"),
            SyntheticMp4.Freeform(MediaMonkeyMean, "CUSTOM9", "Social"),
            SyntheticMp4.Freeform(MediaMonkeyMean, "SDTS_DANCES", "Lindy Hop"),
            SyntheticMp4.Freeform(MediaMonkeyMean, "CUSTOM2", "Fast"));

        using var mp4 = new Mp4File(file);

        Assert.Equal([MmNamedColumns.Occasion, MmNamedColumns.Custom9, MmNamedColumns.Custom2], MediaMonkeyColumns.Open(mp4).Keys);
    }

    [Fact]
    public void Opus_Columns_AreFieldsOfTheirName()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.opus"));
        SyntheticOpus.Write(file, "TITLE=Shiny Stockings", "CUSTOM9=Social");
        byte[] audioBefore = SyntheticOpus.ReadAudio(file);

        using (var ogg = new OggFile(file))
        {
            ISdtsKeyedSource columns = MediaMonkeyColumns.Open(ogg);
            columns.Set(MmNamedColumns.Custom1, "One");
            columns.Set(MmNamedColumns.Occasion, "LH");
            Assert.Equal([MmNamedColumns.Custom9, MmNamedColumns.Custom1, MmNamedColumns.Occasion], columns.Keys);
            ogg.Save();
        }

        IReadOnlyList<string> comments = SyntheticOpus.ReadComments(file);
        Assert.Contains("TITLE=Shiny Stockings", comments);
        Assert.Contains("CUSTOM9=Social", comments);
        Assert.Contains("CUSTOM1=One", comments);
        Assert.Contains("OCCASION=LH", comments);
        Assert.DoesNotContain(comments, comment => comment.StartsWith(MediaMonkeyFrames.MusicMatchSituation, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(audioBefore, SyntheticOpus.ReadAudio(file));
    }

    [Fact]
    public void Flac_AColumnSplitIntoRepeatedFields_ReadsAsOneJoinedValue()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.flac"));
        SyntheticFlac.Write(file, "CUSTOM10=Bpm:1", "CUSTOM10=Genres:2", "occasion=LH");

        using var flac = new FlacFile(file);
        ISdtsKeyedSource columns = MediaMonkeyColumns.Open(flac);

        Assert.Equal(GatesWithSeparator, columns.Get(MmNamedColumns.Custom10));
        Assert.Equal("LH", columns.Get(MmNamedColumns.Occasion));
    }

    [Fact]
    public void Flac_Quality_IsRefusedWithAReason_AndNothingChanges()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.flac"));
        SyntheticFlac.Write(file, "CUSTOM9=Social");
        byte[] bytesBefore = File.ReadAllBytes(file.FullName);

        using (var flac = new FlacFile(file))
        {
            ISdtsKeyedSource columns = MediaMonkeyColumns.Open(flac);

            var refusal = Assert.Throws<SdtsFieldNotSupportedException>(() => columns.Set(MmNamedColumns.Quality, "Good"));

            Assert.Equal(TagFormat.VorbisComment, refusal.Format);
            Assert.Equal("QUALITY", refusal.Field);
            Assert.Null(refusal.FieldId);
            Assert.Equal(RefusalReason.NoHome, refusal.Reason);
            Assert.Null(columns.Get(MmNamedColumns.Quality));
            columns.Remove(MmNamedColumns.Quality);
            Assert.Equal([MmNamedColumns.Custom9], columns.Keys);
            Assert.Equal("Social", flac.UserText.Get(MmNamedColumns.Custom9));
            Assert.Null(flac.UserText.Get(MmNamedColumns.Quality));
        }

        Assert.Equal(bytesBefore, File.ReadAllBytes(file.FullName));
    }

    [Fact]
    public void Wav_Columns_AreTheCommentFrames()
    {
        var tag = new TagLib.Id3v2.Tag();
        new Id3CommentSource(tag).Set(new TagKey("Songs-DB_Custom3"), "Instrumental");
        FileInfo file = WriteWav(tag);

        using var wav = new WavFile(file);
        ISdtsKeyedSource columns = MediaMonkeyColumns.Open(wav);

        Assert.Equal("Instrumental", columns.Get(MmNamedColumns.Custom3));
        Assert.Equal([MmNamedColumns.Custom3], columns.Keys);
    }

    [Fact]
    public void Mirror_OverAnId3ContainerThatIsNoId3File_UsesTheCommentFrames()
    {
        var tag = new TagLib.Id3v2.Tag();
        new Id3UserTextSource(tag).Set(new TagKey("SDTS_DANCES"), "Lindy Hop");
        FileInfo file = WriteWav(tag);
        using var wav = new WavFile(file);
        using var mirror = new MediaMonkeyMirror(wav);

        mirror.Export();

        Assert.Equal("Lindy Hop", wav.Comments.Get(new TagKey("Songs-DB_Occasion")));
        Assert.Equal("Lindy Hop", wav.Comments.Get(new TagKey(MediaMonkeyFrames.MusicMatchSituation)));
        Assert.Null(wav.UserText.Get(MmNamedColumns.Occasion));
    }

    [Fact]
    public void Mirror_OverAnMp3_ExportsToTheCommentFramesAndImportsBack()
    {
        var file = NewMp3();
        using (var mp3 = new Id3File(file))
        {
            mp3.UserText.Set(new TagKey("SDTS_VOCALITY"), "Instrumental");
            mp3.Save();
        }

        using (MediaMonkeyMirror mirror = MediaMonkeyMirror.Open(file))
        {
            mirror.Sync();
            mirror.Flush();
        }

        using (var mp3 = new Id3File(file))
        {
            ISdtsKeyedSource columns = MediaMonkeyColumns.Open(mp3);
            Assert.Equal("Instrumental", columns.Get(MmNamedColumns.Custom3));
            columns.Set(MmNamedColumns.Custom3, "Vocal");
            mp3.Save();
        }

        using (MediaMonkeyMirror mirror = MediaMonkeyMirror.Open(file))
        {
            mirror.Sync();
            mirror.Flush();
        }

        using var read = new Id3File(file);
        Assert.Equal("Vocal", read.UserText.Get(new TagKey("SDTS_VOCALITY")));
    }

    [Fact]
    public void Mirror_OverAnOggFileNamedMp3_UsesTheVorbisColumns()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.mp3"));
        SyntheticOpus.Write(file, "SDTS_VOCALITY=Instrumental");
        using var ogg = new OggFile(file);
        using var mirror = new MediaMonkeyMirror(ogg);

        mirror.Export();

        Assert.Equal("Instrumental", ogg.UserText.Get(MmNamedColumns.Custom3));
    }

    private static TagKey Column(string name) =>
        (TagKey)(typeof(MmNamedColumns).GetField(name)?.GetValue(null) ?? throw new ArgumentException($"No column {name}.", nameof(name)));

    private static byte[] Comment(string description, string text) =>
        SyntheticId3v24.Text(SyntheticId3v24.Latin1, "XXX", description, "\0", text);

    // The bytes between the leading ID3v2 tag and a trailing ID3v1 tag, which TagLib adds on save.
    private static byte[] Mp3Audio(FileInfo file)
    {
        const int Id3v1Length = 128;
        byte[] bytes = File.ReadAllBytes(file.FullName);
        int start = 10 + ((bytes[6] << 21) | (bytes[7] << 14) | (bytes[8] << 7) | bytes[9]);
        bool hasId3v1 = bytes.Length - start >= Id3v1Length && bytes.AsSpan(bytes.Length - Id3v1Length, 3).SequenceEqual("TAG"u8);
        return bytes[start..(hasId3v1 ? bytes.Length - Id3v1Length : bytes.Length)];
    }

    private FileInfo NewMp3()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.mp3"));
        SyntheticMp3.Write(file);
        return file;
    }

    private FileInfo WriteWav(TagLib.Id3v2.Tag tag)
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.wav"));
        SyntheticRiff.Write(file, SyntheticRiff.Wave(
            SyntheticRiff.WaveFormat(),
            SyntheticRiff.WaveChunk("data", SyntheticRiff.Samples(64)),
            SyntheticRiff.WaveChunk("id3 ", tag.Render().Data)));
        return file;
    }
}

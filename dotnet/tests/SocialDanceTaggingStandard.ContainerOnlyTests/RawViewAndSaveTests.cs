using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Files;
using SocialDanceTaggingStandard.MediaMonkey;
using Xunit;

namespace SocialDanceTaggingStandard.ContainerOnlyTests;

public sealed class RawViewAndSaveTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-container-only-");

    public static TheoryData<SampleFormat> Formats => SampleFiles.All;

    public void Dispose() => _directory.Delete(recursive: true);

    [Theory]
    [MemberData(nameof(Formats))]
    public void RawEntries_HaveTheKeysOfTheFileInFileOrder(SampleFormat format)
    {
        FileInfo file = SampleFiles.Write(_directory, format);
        AssertRawKeysMatchTheFile(file, format);

        SampleFiles.Edit(file, container =>
        {
            container.UserText.SetValues(new TagKey("FS_LIST"), ["a", "b"]);
            container.Genres = ["Swing"];
            container.LyricLanguages = ["eng"];
            container.OriginalArtists = ["Original Artist"];
            container.SetRating(PopmOwner.Default, 186);
            MediaMonkeyColumns.Open(container).Set(MmNamedColumns.Custom10, "Bpm:1");
        });

        AssertRawKeysMatchTheFile(file, format);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void SavingOneChangedField_KeepsEveryOtherEntryAndTheAudio(SampleFormat format)
    {
        FileInfo file = SampleFiles.Write(_directory, format);
        SourceKey changed;
        RawSnapshot[] rawBefore;
        string? audioBefore;
        using (ISdtsContainer container = SampleFiles.Open(file))
        {
            changed = SourceKey.ForUserText(SampleFiles.SeedKey, container.Format);
            rawBefore = [.. container.RawEntries.Where(entry => !entry.Key.Matches(changed)).Select(RawSnapshot.Of)];
            audioBefore = SdtsAudioDigest.Compute(container);
        }

        OracleEntry[] bytesBefore = [.. TagOracle.Read(file, format).Where(entry => !entry.Key.Matches(changed))];
        byte[]? mp3TailBefore = format == SampleFormat.Mp3 ? BytesAfterId3v2(file) : null;

        SampleFiles.Edit(file, container => container.UserText.SetValues(SampleFiles.SeedKey, ["changed"]));

        if (mp3TailBefore is not null)
        {
            Assert.Equal(mp3TailBefore, BytesAfterId3v2(file));
        }

        using ISdtsContainer reopened = SampleFiles.Open(file);
        Assert.Equal(["changed"], reopened.UserText.GetValues(SampleFiles.SeedKey));
        Assert.Equal(rawBefore, reopened.RawEntries.Where(entry => !entry.Key.Matches(changed)).Select(RawSnapshot.Of));
        Assert.NotNull(audioBefore);
        Assert.Equal(audioBefore, SdtsAudioDigest.Compute(reopened));

        OracleEntry[] bytesAfter = [.. TagOracle.Read(file, format).Where(entry => !entry.Key.Matches(changed))];
        Assert.Equal(bytesBefore.Select(entry => entry.Key), bytesAfter.Select(entry => entry.Key));
        Assert.All(bytesBefore.Zip(bytesAfter), pair => Assert.Equal(pair.First.Bytes, pair.Second.Bytes));
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void EveryWritableEntry_HasTheKeyOfItsRegion_AndIsWrittenBackThroughIt(SampleFormat format)
    {
        FileInfo file = SampleFiles.Write(_directory, format);

        SampleFiles.Edit(file, container =>
        {
            RawTagEntry seed = Assert.Single(container.RawEntries, entry => entry.IsUserText(SampleFiles.SeedKey));
            Assert.Equal(SampleFiles.SeedKey, seed.RegionKey);
            Assert.All(container.RawEntries.Where(entry => entry.WritableRegion == TagRegion.None), entry => Assert.Null(entry.RegionKey));
            foreach (RawTagEntry entry in container.RawEntries.Where(entry => entry.WritableRegion != TagRegion.None))
            {
                TagKey key = entry.RegionKey ?? throw new InvalidOperationException($"{entry.Key} has no region key.");
                if (entry.WritableRegion == TagRegion.UserText)
                {
                    Assert.Equal<string>(entry.Values, container.UserText.GetValues(key) ?? []);
                    container.UserText.SetValues(key, [.. entry.Values.Select(value => value + "!")]);
                }
                else
                {
                    Assert.Equal(string.Join("; ", entry.Values), container.Comments.Get(key));
                    container.Comments.Set(key, entry.Values[0] + "!");
                }
            }
        });

        using ISdtsContainer reopened = SampleFiles.Open(file);
        Assert.Equal(["seed value!"], reopened.UserText.GetValues(SampleFiles.SeedKey));
        Assert.Equal("seed comment!", reopened.Comment);
    }

    [Fact]
    public void ATruncatedM4a_IsNotWritable_AndItsSaveIsRefusedTypedBeforeWriting()
    {
        FileInfo file = SampleFiles.Write(_directory, SampleFormat.M4a);
        File.WriteAllBytes(file.FullName, File.ReadAllBytes(file.FullName)[..^1000]);
        byte[] before = File.ReadAllBytes(file.FullName);

        using ISdtsContainer container = SampleFiles.Open(file);
        Assert.False(container.Capabilities.IsWritable);
        container.Title = "changed";

        var refusal = Assert.Throws<SdtsUnreadableFileException>(container.Save);
        Assert.Equal(file.FullName, refusal.File.FullName);
        Assert.Throws<SdtsUnreadableFileException>(container.Save);
        Assert.Equal("changed", container.Title);
        Assert.Equal(before, File.ReadAllBytes(file.FullName));
    }

    /// <summary>The bytes behind the ID3v2 tag at the start of <paramref name="file"/>: the audio and any trailing
    /// tags; the whole file when it does not start with an ID3v2 tag.</summary>
    private static byte[] BytesAfterId3v2(FileInfo file)
    {
        const int HeaderLength = 10;
        const byte FooterFlag = 0x10;
        byte[] bytes = File.ReadAllBytes(file.FullName);
        if (bytes.Length < HeaderLength || bytes[0] != 'I' || bytes[1] != 'D' || bytes[2] != '3')
        {
            return bytes;
        }

        int size = (bytes[6] << 21) | (bytes[7] << 14) | (bytes[8] << 7) | bytes[9];
        int footer = (bytes[5] & FooterFlag) != 0 ? HeaderLength : 0;
        return bytes[Math.Min(bytes.Length, HeaderLength + size + footer)..];
    }

    private static void AssertRawKeysMatchTheFile(FileInfo file, SampleFormat format)
    {
        using ISdtsContainer container = SampleFiles.Open(file);
        Assert.Equal(
            TagOracle.Read(file, format).Select(entry => entry.Comparable),
            container.RawEntries.Select(entry => OracleEntry.ComparableOf(entry.Key)));
    }

    private sealed record RawSnapshot(SourceKey Key, int ValueCount, string Values, string? Binary, TagRegion Region)
    {
        public static RawSnapshot Of(RawTagEntry entry) => new(
            entry.Key,
            entry.Values.Length,
            string.Join('\u0001', entry.Values),
            entry.Binary is { } binary ? Convert.ToHexString(binary.Span) : null,
            entry.WritableRegion);
    }
}

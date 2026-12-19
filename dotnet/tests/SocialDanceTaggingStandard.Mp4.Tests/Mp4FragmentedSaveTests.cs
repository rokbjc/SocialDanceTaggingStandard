using System.Buffers.Binary;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Mp4;
using SocialDanceTaggingStandard.TestKit;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class Mp4FragmentedSaveTests : IDisposable
{
    private const string Mean = Mp4FreeformName.Mean;
    private const string PaddingName = "PADDING";

    private static readonly string LargeText = new('x', 40_000);

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-mp4-fragmented-");
    private readonly FileInfo _file;

    public Mp4FragmentedSaveTests() => _file = new FileInfo(Path.Join(_directory.FullName, "song.m4a"));

    public void Dispose() => _directory.Delete(recursive: true);

    public static TheoryData<FragmentBase, RandomAccessTable, SegmentIndexPlace> Layouts()
    {
        var layouts = new TheoryData<FragmentBase, RandomAccessTable, SegmentIndexPlace>();
        foreach (FragmentBase fragmentBase in Enum.GetValues<FragmentBase>())
        {
            foreach (RandomAccessTable randomAccess in Enum.GetValues<RandomAccessTable>())
            {
                foreach (SegmentIndexPlace index in (SegmentIndexPlace[])[SegmentIndexPlace.None, SegmentIndexPlace.AfterMovie])
                {
                    layouts.Add(fragmentBase, randomAccess, index);
                }
            }
        }

        return layouts;
    }

    [Theory]
    [MemberData(nameof(Layouts))]
    public void Save_ThatGrowsTheTags_KeepsEveryFragmentOffsetOnItsBytes(FragmentBase fragmentBase, RandomAccessTable randomAccess, SegmentIndexPlace index)
    {
        var layout = new FragmentedLayout(fragmentBase, randomAccess, index);
        SyntheticFragmentedMp4.Write(_file, layout);
        long firstBefore = SyntheticFragmentedMp4.MovieFragmentStarts(_file)[0];

        SdtsFile.EditMp4(_file, sdts => sdts.Container.UserText.Set(new TagKey(PaddingName), LargeText));

        Assert.True(SyntheticFragmentedMp4.MovieFragmentStarts(_file)[0] > firstBefore + LargeText.Length);
        AssertOffsetsHold(layout);
        Assert.Equal([[LargeText]], SyntheticMp4.ReadFreeform(_file, PaddingName));
    }

    [Theory]
    [MemberData(nameof(Layouts))]
    public void Save_ThatShrinksTheTags_KeepsEveryFragmentOffsetOnItsBytes(FragmentBase fragmentBase, RandomAccessTable randomAccess, SegmentIndexPlace index)
    {
        var layout = new FragmentedLayout(fragmentBase, randomAccess, index);
        SyntheticFragmentedMp4.Write(_file, layout, SyntheticMp4.Freeform(Mean, PaddingName, LargeText));
        long firstBefore = SyntheticFragmentedMp4.MovieFragmentStarts(_file)[0];

        SdtsFile.EditMp4(_file, sdts =>
        {
            sdts.Container.UserText.Set(new TagKey(PaddingName), null);
            sdts.Dances = ["Balboa"];
        });

        // TagLib keeps the bytes a shorter tag list frees as padding in meta, so the fragments stay where they were.
        Assert.Equal(firstBefore, SyntheticFragmentedMp4.MovieFragmentStarts(_file)[0]);
        AssertOffsetsHold(layout);
        Assert.Empty(SyntheticMp4.ReadFreeform(_file, PaddingName));
        Assert.Equal([["Balboa"]], SyntheticMp4.ReadFreeform(_file, "SDTS_DANCES"));
    }

    [Fact]
    public void SecondSave_OnTheSameInstance_KeepsTheOffsets()
    {
        var layout = new FragmentedLayout(FragmentBase.Absolute, RandomAccessTable.Wide, SegmentIndexPlace.AfterMovie);
        SyntheticFragmentedMp4.Write(_file, layout);
        using var mp4 = new Mp4File(_file);

        mp4.Title = LargeText;
        mp4.Save();
        mp4.Title = "Short";
        mp4.Save();

        AssertOffsetsHold(layout);
        Assert.Equal([["Short"]], SyntheticMp4.ReadText(_file, "©nam"));
    }

    [Fact]
    public void NarrowRandomAccessOffset_ThatTheMoveWouldOverflow_LeavesTheFileAsItWas()
    {
        SyntheticFragmentedMp4.Write(_file, new FragmentedLayout(FragmentBase.Absolute, RandomAccessTable.Narrow, SegmentIndexPlace.None));
        byte[] before = File.ReadAllBytes(_file.FullName);
        long lastFragment = SyntheticFragmentedMp4.MovieFragmentStarts(_file)[^1];
        using var mp4 = new Mp4File(_file);
        mp4.Title = LargeText;

        var refused = Assert.Throws<NotSupportedException>(() => mp4.Save(narrowOffsetLimit: lastFragment + 100));

        Assert.Contains("unchanged", refused.Message, StringComparison.Ordinal);
        Assert.Equal(before, File.ReadAllBytes(_file.FullName));
        Assert.Null(mp4.Title);
    }

    [Fact]
    public void SegmentIndexBeforeTheMovie_IsRefusedBeforeWriting()
    {
        SyntheticFragmentedMp4.Write(_file, new FragmentedLayout(FragmentBase.MovieFragment, RandomAccessTable.None, SegmentIndexPlace.BeforeMovie));
        Assert.Equal(SyntheticFragmentedMp4.MovieFragmentStarts(_file), SyntheticFragmentedMp4.ReadSegmentIndexTargets(_file));

        AssertRefusedUnchanged<NotSupportedException>();
    }

    [Fact]
    public void RandomAccessOffset_IntoTheMovieBox_IsRefusedBeforeWriting()
    {
        SyntheticFragmentedMp4.Write(_file, new FragmentedLayout(FragmentBase.MovieFragment, RandomAccessTable.None, SegmentIndexPlace.None));
        TopLevelBox movie = SyntheticFragmentedMp4.TopLevel(_file).Single(box => box.Type == "moov");
        Append(SyntheticFragmentedMp4.RandomAccess(1, movie.Start + 8));

        AssertRefusedUnchanged<NotSupportedException>();
    }

    [Fact]
    public void RandomAccessOffset_OutsideTheFile_IsRefusedBeforeWriting()
    {
        SyntheticFragmentedMp4.Write(_file, new FragmentedLayout(FragmentBase.MovieFragment, RandomAccessTable.None, SegmentIndexPlace.None));
        Append(SyntheticFragmentedMp4.RandomAccess(0, 1_000_000));

        AssertRefusedUnchanged<SdtsUnreadableFileException>();
    }

    [Fact]
    public void RandomAccessTable_ThatCountsMoreEntriesThanItHolds_IsRefusedBeforeWriting()
    {
        SyntheticFragmentedMp4.Write(_file, new FragmentedLayout(FragmentBase.MovieFragment, RandomAccessTable.None, SegmentIndexPlace.None));
        byte[] randomAccess = SyntheticFragmentedMp4.RandomAccess(1, SyntheticFragmentedMp4.MovieFragmentStarts(_file)[0]);
        randomAccess[8 + 8 + 15]++; // the low byte of number_of_entry
        Append(randomAccess);

        AssertRefusedUnchanged<SdtsUnreadableFileException>();
    }

    [Fact]
    public void TagListInATopLevelUserDataBox_IsRefusedBeforeWriting()
    {
        SyntheticFragmentedMp4.Write(_file, new FragmentedLayout(FragmentBase.Absolute, RandomAccessTable.Wide, SegmentIndexPlace.None));
        Append(SyntheticMp4.UserData(SyntheticMp4.Text("©nam", "Top level")));
        using (var mp4 = new Mp4File(_file))
        {
            Assert.Equal("Top level", mp4.Title);
        }

        AssertRefusedUnchanged<NotSupportedException>();
    }

    [Fact]
    public void RunDataOffset_IntoTheMovieBox_IsRefusedBeforeWriting()
    {
        SyntheticFragmentedMp4.Write(_file, new FragmentedLayout(FragmentBase.FileStart, RandomAccessTable.None, SegmentIndexPlace.None));
        TopLevelBox movie = SyntheticFragmentedMp4.TopLevel(_file).Single(box => box.Type == "moov");
        byte[] content = File.ReadAllBytes(_file.FullName);
        BinaryPrimitives.WriteInt32BigEndian(content.AsSpan(SyntheticFragmentedMp4.FirstRunDataOffsetPosition(_file)), checked((int)movie.Start + 8));
        File.WriteAllBytes(_file.FullName, content);

        AssertRefusedUnchanged<NotSupportedException>();
    }

    [Fact]
    public void FragmentedFile_WithoutOffsets_Saves()
    {
        SyntheticMp4.Write(_file, [SyntheticMp4.UserData(SyntheticMp4.Freeform(Mean, "SDTS_DANCES", "Balboa"))], [], [SyntheticMp4.Empty("moof")]);

        SdtsFile.EditMp4(_file, sdts => sdts.Dances = ["Lindy Hop"]);

        Assert.Equal([["Lindy Hop"]], SyntheticMp4.ReadFreeform(_file, "SDTS_DANCES"));
        Assert.Equal(SyntheticMp4.Audio, SyntheticMp4.ReadAudio(_file));
    }

    private void AssertOffsetsHold(FragmentedLayout layout)
    {
        Assert.Equal(SyntheticFragmentedMp4.Fragments, SyntheticFragmentedMp4.ReadFragmentAudio(_file));
        IReadOnlyList<long> fragmentStarts = SyntheticFragmentedMp4.MovieFragmentStarts(_file);
        if (layout.RandomAccess != RandomAccessTable.None)
        {
            Assert.Equal(fragmentStarts, SyntheticFragmentedMp4.ReadRandomAccessOffsets(_file));
        }

        if (layout.SegmentIndex != SegmentIndexPlace.None)
        {
            Assert.Equal(fragmentStarts, SyntheticFragmentedMp4.ReadSegmentIndexTargets(_file));
        }

        using var mp4 = new Mp4File(_file);
        Assert.True(mp4.IsFragmented);
        Assert.Null(mp4.FindAudioRange());
    }

    private void AssertRefusedUnchanged<TException>()
        where TException : Exception
    {
        byte[] before = File.ReadAllBytes(_file.FullName);
        using var mp4 = new Mp4File(_file);
        mp4.Title = LargeText;

        Assert.Throws<TException>(mp4.Save);
        Assert.Equal(before, File.ReadAllBytes(_file.FullName));
        Assert.Equal(LargeText, mp4.Title);
    }

    private void Append(byte[] box)
    {
        using FileStream stream = _file.Open(FileMode.Append);
        stream.Write(box);
    }
}

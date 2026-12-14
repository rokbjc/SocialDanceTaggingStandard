using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Sync;
using TagLib.Id3v2;
using Xunit;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Tests;

/// <summary>A private frame found under any of its older names reads the same as one written under the new name.</summary>
public sealed class PrivateFrameMigrationTests
{
    private const string Grid = "[120,540,960]";
    private static readonly TagKey Current = new("FS_BEATS");

    private static readonly FrameMigration[] Migrations =
    [
        new(new TagKey("SG_BEATS"), Current) { RemoveWhenTargetPresent = true },
        new(new TagKey("SB-Beats"), Current) { RemoveWhenTargetPresent = true },
    ];

    [Theory]
    [InlineData("FS_BEATS")]
    [InlineData("SG_BEATS")]
    [InlineData("SB-Beats")]
    public void EveryName_ReadsTheSame_AfterAnId3RoundTrip(string storedName)
    {
        Id3v2Tag tag = RoundTrip(TagWith((storedName, Grid)));

        MigrationRunner.Apply(new Id3UserTextSource(tag), Migrations);

        Id3v2Tag saved = RoundTrip(tag);
        Assert.Equal(Grid, new Id3UserTextSource(saved).Get(Current));
        Assert.Equal(["FS_BEATS"], FrameNames(saved));
    }

    [Fact]
    public void AnEmptyCurrentFrame_DoesNotHideAnOlderValue()
    {
        Id3v2Tag tag = TagWith(("FS_BEATS", ""), ("SB-Beats", Grid));

        MigrationRunner.Apply(new Id3UserTextSource(tag), Migrations);

        Assert.Equal(Grid, new Id3UserTextSource(tag).Get(Current));
        Assert.Equal(["FS_BEATS"], FrameNames(tag));
    }

    [Theory]
    [InlineData("FS_BEATS", "SG_BEATS")]
    [InlineData("FS_BEATS", "SB-Beats")]
    [InlineData("SG_BEATS", "SB-Beats")]
    public void TheNewerName_Wins_AndTheDroppedValueIsRemovedAndReported(string newer, string older)
    {
        Id3v2Tag tag = TagWith((older, "[1]"), (newer, Grid));
        var source = new Id3UserTextSource(tag);

        IReadOnlyList<MigrationResult> results = MigrationRunner.Apply(source, Migrations);

        Assert.Equal(Grid, source.Get(Current));
        Assert.Equal(["FS_BEATS"], FrameNames(tag));
        MigrationResult dropped = Assert.Single(results, result => result.Outcome == MigrationOutcome.RemovedTargetPresent);
        Assert.Equal(new TagKey(older), dropped.FromKey);
        Assert.Equal("[1]", dropped.Value);
    }

    [Fact]
    public void RepeatedOlderFrames_AreAllRemoved()
    {
        Id3v2Tag tag = TagWith(("SB-Beats", Grid));
        tag.AddFrame(new UserTextInformationFrame("SB-Beats") { Text = ["[1]"] });

        MigrationRunner.Apply(new Id3UserTextSource(tag), Migrations);

        Assert.Equal(["FS_BEATS"], FrameNames(tag));
    }

    [Fact]
    public void AMigrationOntoTheSameName_KeepsTheValue()
    {
        Id3v2Tag tag = TagWith(("FS_BEATS", Grid));
        var source = new Id3UserTextSource(tag);

        MigrationRunner.Apply(source, [new FrameMigration(Current, Current) { RemoveWhenTargetPresent = true }]);

        Assert.Equal(Grid, source.Get(Current));
    }

    [Fact]
    public void AnOlderValueTheGuardRejects_IsKept()
    {
        Id3v2Tag tag = TagWith(("FS_BEATS", Grid), ("SB-Beats", "unrelated"));
        var source = new Id3UserTextSource(tag);

        MigrationResult result = Assert.Single(MigrationRunner.Apply(
            source,
            [new FrameMigration(new TagKey("SB-Beats"), Current, value => value.StartsWith('[')) { RemoveWhenTargetPresent = true }]));

        Assert.Equal(MigrationOutcome.SkippedRejectedValue, result.Outcome);
        Assert.Equal("unrelated", source.Get(new TagKey("SB-Beats")));
    }

    private static IEnumerable<string> FrameNames(Id3v2Tag tag) =>
        tag.GetFrames<UserTextInformationFrame>().Select(frame => frame.Description);

    private static Id3v2Tag TagWith(params (string Name, string Value)[] frames)
    {
        var tag = new Id3v2Tag();
        foreach ((string name, string value) in frames)
        {
            UserTextInformationFrame.Get(tag, name, create: true).Text = [value];
        }

        return tag;
    }

    private static Id3v2Tag RoundTrip(Id3v2Tag tag) => new(tag.Render());
}

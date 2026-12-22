using System.Collections.Immutable;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using TagLib;
using TagLib.Id3v2;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Shared;

/// <summary>The ratings of every owner and the original release as an ID3v2 tag holds them: the values of an ID3 file,
/// of the ID3 chunk of a WAV or AIFF file, and the seed of a FLAC file whose tags are only in an ID3 tag.</summary>
internal static class Id3ContainerReads
{
    /// <summary>The first <c>POPM</c> frame of each owner, in tag order, when its rating is not 0.</summary>
    internal static ImmutableArray<OwnedRating> Ratings(Id3v2Tag tag) =>
        [.. tag.GetFrames<PopularimeterFrame>()
            .DistinctBy(frame => frame.User ?? "", StringComparer.Ordinal)
            .Where(frame => frame.Rating > 0)
            .Select(frame => new OwnedRating(
                new PopmOwner(frame.User ?? ""), frame.Rating, SourceKey.Id3Frame(Id3Frames.POPM.Value, frame.User ?? "")))];

    internal static IReadOnlyList<string> OriginalArtists(Id3v2Tag tag) =>
        MultiValueText.Split(TextInformationFrame.Get(tag, Id3Frames.TOPE.Value, StringType.UTF8, create: false)?.Text ?? []);

    internal static string? OriginalAlbum(Id3v2Tag tag) => Text(tag, Id3Frames.TOAL);

    /// <summary>The text of <c>TDOR</c>, else of the ID3v2.3 year frame <c>TORY</c>.</summary>
    internal static string? OriginalReleaseDate(Id3v2Tag tag) => Text(tag, Id3Frames.TDOR) ?? Text(tag, Id3Frames.TORY);

    /// <summary>The number before the total of <c>TRCK</c>, as TagLib# reads it.</summary>
    internal static int? TrackNumber(Id3v2Tag tag) => Positive(tag.Track);

    /// <summary>The number before the total of <c>TPOS</c>, as TagLib# reads it.</summary>
    internal static int? DiscNumber(Id3v2Tag tag) => Positive(tag.Disc);

    private static int? Positive(uint number) => number is > 0 and <= int.MaxValue ? (int)number : null;

    private static string? Text(Id3v2Tag tag, Id3FrameId id) =>
        tag.GetFrames<TextInformationFrame>(id.Value).FirstOrDefault(frame => frame is not UserTextInformationFrame)?.Text is { Length: > 0 } text
            && string.Join(MultiValueText.Delimiter, text) is { Length: > 0 } joined
            ? joined
            : null;
}

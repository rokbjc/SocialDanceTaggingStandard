using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Shared;
using TagLib.Id3v2;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>The writes of the <see cref="ISdtsContainer"/> members that every ID3v2 tag shares beyond the frames of
/// <see cref="Id3TaxonomyExtensions"/>: the ratings of every owner and the original release. They read through
/// <see cref="Id3ContainerReads"/>.</summary>
internal static class Id3ContainerFrames
{
    private const int MaxPopmByte = byte.MaxValue;

    /// <summary>Writes <paramref name="popmByte"/> into the first <c>POPM</c> frame of <paramref name="owner"/>, whose play
    /// counter stays, or adds a frame; null or 0 removes every frame of the owner.</summary>
    internal static void SetRating(Id3v2Tag tag, PopmOwner owner, int? popmByte)
    {
        string user = owner.Value ?? throw new ArgumentException("The POPM owner is not set.", nameof(owner));
        PopularimeterFrame[] frames = [.. tag.GetFrames<PopularimeterFrame>().Where(frame => string.Equals(frame.User, user, StringComparison.Ordinal))];
        if (popmByte is not { } rating || rating == 0)
        {
            foreach (PopularimeterFrame frame in frames)
            {
                tag.RemoveFrame(frame);
            }

            return;
        }

        ArgumentOutOfRangeException.ThrowIfNegative(rating, nameof(popmByte));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(rating, MaxPopmByte, nameof(popmByte));
        if (frames.FirstOrDefault() is { } first)
        {
            first.Rating = (byte)rating;
            return;
        }

        tag.AddFrame(new PopularimeterFrame(user) { Rating = (byte)rating });
    }

    internal static void SetOriginalArtists(Id3v2Tag tag, IReadOnlyList<string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        Id3TaxonomyExtensions.WriteValues(tag, Id3Frames.TOPE, values);
    }

    internal static void SetOriginalAlbum(Id3v2Tag tag, string? value) => Id3TextFrames.SetSingle(tag, Id3Frames.TOAL, value);

    /// <summary>Writes <c>TDOR</c> and removes <c>TORY</c>, which would otherwise be read when <c>TDOR</c> is empty.</summary>
    internal static void SetOriginalReleaseDate(Id3v2Tag tag, string? value)
    {
        Id3TextFrames.SetSingle(tag, Id3Frames.TDOR, value);
        tag.RemoveFrames(Id3Frames.TORY.Value);
    }
}

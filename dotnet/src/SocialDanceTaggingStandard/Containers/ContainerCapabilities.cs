namespace SocialDanceTaggingStandard.Containers;

/// <summary>What a container can store, so a caller can leave out a value the container would refuse with
/// <see cref="SdtsFieldNotSupportedException"/>.</summary>
public sealed record ContainerCapabilities
{
    private ContainerCapabilities(TagFormat format, bool isWritable)
    {
        Format = format;
        IsWritable = isWritable;
        (HasCommentDescriptions, HasRatingOwners) = format switch
        {
            TagFormat.Id3v2 => (true, true),
            TagFormat.Mp4 => (false, false),
            TagFormat.VorbisComment => (false, true),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Not a defined tag format."),
        };
    }

    /// <summary>The tag format of the container.</summary>
    public TagFormat Format { get; }

    /// <summary>True when <see cref="ISdtsContainer.Save"/> writes the file; false for a format SDTS reads only, whose
    /// save throws <see cref="SdtsFieldNotSupportedException"/>, and for a file that TagLib# read as possibly corrupt,
    /// whose save throws <see cref="SdtsUnreadableFileException"/>.</summary>
    public bool IsWritable { get; }

    /// <summary>True when <see cref="ISdtsContainer.Comments"/> keeps a comment under any key; false when it keeps only
    /// the canonical comment under the empty key.</summary>
    public bool HasCommentDescriptions { get; }

    /// <summary>True when <see cref="ISdtsContainer.SetRating"/> keeps a rating for any owner; false when it keeps only
    /// <see cref="PopmOwner.Default"/>.</summary>
    public bool HasRatingOwners { get; }

    /// <summary>A container of <paramref name="format"/> that saves its changes.</summary>
    public static ContainerCapabilities Writable(TagFormat format) => new(format, isWritable: true);

    /// <summary>A container of <paramref name="format"/> that reads the file and refuses to save: a read-only format, or a
    /// file that may be damaged.</summary>
    public static ContainerCapabilities ReadOnly(TagFormat format) => new(format, isWritable: false);
}

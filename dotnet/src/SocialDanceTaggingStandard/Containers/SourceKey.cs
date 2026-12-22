namespace SocialDanceTaggingStandard.Containers;

/// <summary>
/// Where one value is stored in a tag container: an ID3 frame with its description or owner, an MP4 atom or
/// freeform item, or a Vorbis comment field. <see cref="ToString"/> gives the spelling other taggers show, for
/// example <c>TXXX:SDTS_DANCES</c>, <c>POPM:no@email</c>, <c>----:com.apple.iTunes:CUSTOM10</c>, <c>rate</c> or
/// <c>CUSTOM10</c>. Equality is ordinal, also for Vorbis field names, which the format compares ignoring case.
/// </summary>
public readonly record struct SourceKey
{
    private const string Id3UserTextFrame = "TXXX";
    private const string Id3CommentFrame = "COMM";
    private const string Mp4FreeformAtom = "----";
    private const string Mp4FreeformMean = "com.apple.iTunes";
    private const int FourCharacterCodeLength = 4;
    private const char Separator = ':';

    private SourceKey(TagFormat format, string id, string? qualifier)
    {
        Format = format;
        Id = id;
        Qualifier = qualifier;
    }

    /// <summary>The tag format of the container.</summary>
    public TagFormat Format { get; }

    /// <summary>The ID3 frame id, the MP4 atom type, or the Vorbis field name.</summary>
    public string Id { get; }

    /// <summary>The part that selects one of several values under <see cref="Id"/>: a <c>TXXX</c> or <c>COMM</c>
    /// description, a <c>POPM</c> or <c>PRIV</c> owner, or the mean and name of an MP4 freeform item joined with
    /// <c>:</c>. Null when <see cref="Id"/> alone names the source.</summary>
    public string? Qualifier { get; }

    /// <summary>The source of <paramref name="key"/> in the user-text region of a container of
    /// <paramref name="format"/>: ID3 <c>TXXX:key</c>, MP4 <c>----:com.apple.iTunes:key</c>, Vorbis <c>key</c>. The
    /// same key names one value in every container, so this also locates a consumer's private keys.</summary>
    public static SourceKey ForUserText(TagKey key, TagFormat format)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key.Value, nameof(key));
        return format switch
        {
            TagFormat.Id3v2 => new SourceKey(format, Id3UserTextFrame, key.Value),
            TagFormat.Mp4 => Mp4Freeform(Mp4FreeformMean, key.Value),
            TagFormat.VorbisComment => VorbisField(key.Value),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Not a defined tag format."),
        };
    }

    /// <summary>The key that <see cref="ForUserText"/> turns into this source; null for a source outside the user-text
    /// region.</summary>
    internal TagKey? UserTextKey => Format switch
    {
        TagFormat.Id3v2 when string.Equals(Id, Id3UserTextFrame, StringComparison.Ordinal) && Qualifier is { } description => new TagKey(description),
        TagFormat.Mp4 when string.Equals(Id, Mp4FreeformAtom, StringComparison.Ordinal)
            && Qualifier is { } qualifier && qualifier.StartsWith(Mp4FreeformMean + Separator, StringComparison.Ordinal)
            => new TagKey(qualifier[(Mp4FreeformMean.Length + 1)..]),
        TagFormat.VorbisComment => new TagKey(Id),
        _ => null,
    };

    /// <summary>The source of the comment under <paramref name="key"/> (its description) in a container of
    /// <paramref name="format"/>, or null when the format has no comment with a description: only ID3 does
    /// (<c>COMM:key</c>). The empty key is the canonical comment, <c>COMM</c> without a description.</summary>
    public static SourceKey? ForComment(TagKey key, TagFormat format)
    {
        ArgumentNullException.ThrowIfNull(key.Value, nameof(key));
        return format switch
        {
            TagFormat.Id3v2 => new SourceKey(format, Id3CommentFrame, key.Value.Length == 0 ? null : key.Value),
            TagFormat.Mp4 or TagFormat.VorbisComment => null,
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Not a defined tag format."),
        };
    }

    /// <summary>An ID3v2 frame that <paramref name="frameId"/> alone names, for example <c>TBPM</c>.</summary>
    public static SourceKey Id3Frame(string frameId) => new(TagFormat.Id3v2, CheckedFrameId(frameId), null);

    /// <summary>The ID3v2 frame <paramref name="frameId"/> with the description, owner or role
    /// <paramref name="qualifier"/>, for example <c>POPM:no@email</c> or <c>TIPL:producer</c>.</summary>
    public static SourceKey Id3Frame(string frameId, string qualifier)
    {
        ArgumentNullException.ThrowIfNull(qualifier);
        return new SourceKey(TagFormat.Id3v2, CheckedFrameId(frameId), qualifier);
    }

    /// <summary>The MP4 item-list atom <paramref name="atomType"/>, for example <c>rate</c> or <c>©gen</c>.</summary>
    public static SourceKey Mp4Atom(string atomType)
    {
        ArgumentNullException.ThrowIfNull(atomType);
        if (atomType.Length != FourCharacterCodeLength)
        {
            throw new ArgumentException($"An MP4 atom type has {FourCharacterCodeLength} characters: '{atomType}'.", nameof(atomType));
        }

        return new SourceKey(TagFormat.Mp4, atomType, null);
    }

    /// <summary>The MP4 freeform item (<c>----</c>) with the mean <paramref name="mean"/> and the name
    /// <paramref name="name"/>.</summary>
    public static SourceKey Mp4Freeform(string mean, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mean);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new SourceKey(TagFormat.Mp4, Mp4FreeformAtom, mean + Separator + name);
    }

    /// <summary>The Vorbis comment field <paramref name="name"/>, spelled as given.</summary>
    public static SourceKey VorbisField(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Contains('=', StringComparison.Ordinal))
        {
            throw new ArgumentException($"A Vorbis field name cannot contain '=': '{name}'.", nameof(name));
        }

        return new SourceKey(TagFormat.VorbisComment, name, null);
    }

    /// <summary>True when <paramref name="other"/> names the same source as the format compares names: Vorbis field
    /// names and MP4 freeform names ignoring case, ID3 frames and MP4 atoms ordinally.</summary>
    public bool Matches(SourceKey other)
    {
        StringComparison comparison = Format is TagFormat.VorbisComment || (Format is TagFormat.Mp4 && string.Equals(Id, Mp4FreeformAtom, StringComparison.Ordinal))
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        return Format == other.Format
            && string.Equals(Id, other.Id, comparison)
            && string.Equals(Qualifier, other.Qualifier, comparison);
    }

    /// <summary><see cref="Id"/>, followed by <c>:</c> and <see cref="Qualifier"/> when there is one.</summary>
    public override string ToString() => Qualifier is null ? Id : Id + Separator + Qualifier;

    private static string CheckedFrameId(string frameId)
    {
        ArgumentNullException.ThrowIfNull(frameId);
        if (frameId.Length != FourCharacterCodeLength || !frameId.All(c => c is >= 'A' and <= 'Z' or >= '0' and <= '9'))
        {
            throw new ArgumentException($"An ID3v2 frame id is four upper-case letters or digits: '{frameId}'.", nameof(frameId));
        }

        return frameId;
    }
}

using System.Collections.Immutable;

namespace SocialDanceTaggingStandard.Containers;

/// <summary>The region of a container through which a raw entry can be written.</summary>
public enum TagRegion
{
    /// <summary>No keyed region holds the entry; only a typed member of the container or the format's own API writes
    /// it.</summary>
    None = 1,

    /// <summary><see cref="ISdtsContainer.UserText"/>, under the entry's key.</summary>
    UserText = 2,

    /// <summary><see cref="ISdtsContainer.Comments"/>, under the entry's description.</summary>
    Comments = 3,
}

/// <summary>One frame, atom or field of a container as the file stores it.</summary>
/// <param name="Key">Where the entry is stored, spelled as the file spells it.</param>
/// <param name="Values">The text values in stored order, empty values kept; empty for an entry without text.</param>
/// <param name="Binary">The payload of a binary entry (for example <c>PRIV</c>, <c>APIC</c> or an MP4 cover), or the stored
/// body of an ID3 <c>WXXX</c> frame, whose text encoding the values do not show; null for another text entry.</param>
/// <param name="WritableRegion">The region through which a caller can write the entry.</param>
public sealed record RawTagEntry(SourceKey Key, ImmutableArray<string> Values, ReadOnlyMemory<byte>? Binary, TagRegion WritableRegion)
{
    private const string Id3PrivateFrame = "PRIV";

    /// <summary>True for an ID3 <c>PRIV</c> frame of <paramref name="owner"/>, compared ordinally.</summary>
    public bool IsPrivate(string owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        return Key.Format == TagFormat.Id3v2
            && string.Equals(Key.Id, Id3PrivateFrame, StringComparison.Ordinal)
            && string.Equals(Key.Qualifier, owner, StringComparison.Ordinal);
    }

    /// <summary>The key under which <see cref="WritableRegion"/> holds the entry: the <c>TXXX</c> description, the name of
    /// an iTunes freeform item or the Vorbis field name in <see cref="ISdtsContainer.UserText"/>, the <c>COMM</c>
    /// description in <see cref="ISdtsContainer.Comments"/>, the empty key for a comment without a description. Null when
    /// <see cref="WritableRegion"/> is <see cref="TagRegion.None"/>.</summary>
    public TagKey? RegionKey => WritableRegion switch
    {
        TagRegion.UserText => Key.UserTextKey,
        TagRegion.Comments => new TagKey(Key.Format == TagFormat.Id3v2 ? Key.Qualifier ?? "" : ""),
        TagRegion.None => null,
        _ => throw new InvalidOperationException($"The entry {Key} has no defined region: {WritableRegion}."),
    };

    /// <summary>True when the entry is the value of <paramref name="key"/> in <see cref="ISdtsContainer.UserText"/>.</summary>
    public bool IsUserText(TagKey key) =>
        WritableRegion == TagRegion.UserText && Key.Matches(SourceKey.ForUserText(key, Key.Format));

    /// <summary>True when the entry is the comment under <paramref name="key"/> in
    /// <see cref="ISdtsContainer.Comments"/>.</summary>
    public bool IsComment(TagKey key) =>
        WritableRegion == TagRegion.Comments
        && (SourceKey.ForComment(key, Key.Format) is { } comment ? Key.Matches(comment) : string.IsNullOrEmpty(key.Value));
}

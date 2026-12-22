using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Shared;
using SocialDanceTaggingStandard.Sync;
using TagLib.Id3v2;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>
/// An <see cref="ISdtsSource"/> over ID3v2 <c>TXXX</c> (user-text) frames, keyed by frame
/// description: the home of the portable SDTS fields (e.g. key <c>SDTS_DANCES</c> →
/// <c>TXXX:SDTS_DANCES</c>). <see cref="Set"/> writes the SDTS <c>"; "</c>-joined string as one string;
/// <see cref="SetValues"/> writes one string per value.
/// Wraps a live <see cref="Id3v2Tag"/> so a caller that already owns an open tag (e.g. inside its
/// own race-safe save wrapper) stays in control of file lifetime.
/// </summary>
public sealed class Id3UserTextSource : ISdtsListSource
{
    private readonly Id3v2Tag _tag;

    /// <summary>Creates the source over an already-open ID3v2 tag.</summary>
    public Id3UserTextSource(Id3v2Tag tag) =>
        _tag = tag ?? throw new ArgumentNullException(nameof(tag));

    /// <summary>Creates the source over a shared <see cref="Id3File"/> (convenience).</summary>
    public Id3UserTextSource(Id3File file)
        : this((file ?? throw new ArgumentNullException(nameof(file))).Tag)
    {
    }

    /// <summary>Creates the source over the frames of <paramref name="tag"/>.</summary>
    public Id3UserTextSource(Id3Tag tag)
        : this((tag ?? throw new ArgumentNullException(nameof(tag))).Inner)
    {
    }

    /// <inheritdoc />
    public IReadOnlyList<TagKey> Keys => [.. PresentKeys.Where(key => Get(key) is not null)];

    /// <inheritdoc />
    public IReadOnlyList<TagKey> PresentKeys =>
        [.. _tag.GetFrames<UserTextInformationFrame>()
            .Where(frame => frame.Description is not null
                && ReferenceEquals(UserTextInformationFrame.Get(_tag, frame.Description, create: false), frame))
            .Select(frame => new TagKey(frame.Description))];

    /// <summary>The strings of the <c>TXXX</c> frame of <paramref name="key"/>; empty for a frame with a description and
    /// no string.</summary>
    public IReadOnlyList<string>? GetValues(TagKey key) =>
        UserTextInformationFrame.Get(_tag, key.Value, create: false) is { } frame ? [.. frame.Text ?? []] : null;

    /// <summary>Writes <paramref name="values"/> as the strings of one <c>TXXX</c> frame, so a value may hold
    /// <c>"; "</c>; an empty list leaves a frame with the description and no string. A list that ends with an empty
    /// string reads back without it, so it is refused with <see cref="RefusalReason.ValueNotRepresentable"/> before the
    /// tag changes.</summary>
    public void SetValues(TagKey key, IReadOnlyList<string>? values)
    {
        ArgumentException.ThrowIfNullOrEmpty(key.Value, nameof(key));
        if (values is null)
        {
            RemoveAll(key);
            return;
        }

        string[] text = [.. values];
        if (Array.IndexOf(text, null) >= 0)
        {
            throw new ArgumentException("A value is null; write an empty string for an empty value.", nameof(values));
        }

        if (text is [.., ""])
        {
            throw new SdtsFieldNotSupportedException(TagFormat.Id3v2, key.Value, RefusalReason.ValueNotRepresentable,
                $"A TXXX frame cannot end with an empty string, so '{key.Value}' would read back changed; nothing was changed.");
        }

        Write(key, text);
    }

    /// <inheritdoc />
    public string? Get(TagKey key)
    {
        var frame = UserTextInformationFrame.Get(_tag, key.Value, create: false);
        if (frame is null) return null;

        string text = string.Join("; ", frame.Text);
        return string.IsNullOrEmpty(text) ? null : text;
    }

    /// <inheritdoc />
    public void Set(TagKey key, string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            RemoveAll(key);
            return;
        }

        Write(key, [value]);
    }

    private void RemoveAll(TagKey key)
    {
        while (UserTextInformationFrame.Get(_tag, key.Value, create: false) is { } existing)
        {
            _tag.RemoveFrame(existing);
        }
    }

    private void Write(TagKey key, string[] text)
    {
        var frame = UserTextInformationFrame.Get(_tag, key.Value, create: true);
        frame.TextEncoding = Id3TextEncodings.For(frame.TextEncoding, [key.Value, .. text]);
        frame.Text = text;
    }
}

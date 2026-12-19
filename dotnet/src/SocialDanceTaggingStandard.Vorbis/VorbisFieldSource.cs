using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Shared;
using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>Every Vorbis comment field, keyed by its name in upper case. A repeated field reads as one joined value
/// through <see cref="Get"/> and as one value per field through <see cref="GetValues"/>.</summary>
internal sealed class VorbisFieldSource(VorbisCommentFile file) : ISdtsListSource
{
    public IReadOnlyList<TagKey> Keys => [.. NamesInFileOrder().Where(key => Get(key) is not null)];

    public IReadOnlyList<TagKey> PresentKeys => [.. NamesInFileOrder().Where(key => GetValues(key) is not null)];

    public string? Get(TagKey key) =>
        IsFieldName(key) ? MultiValueText.JoinOrNull(file.ReadField(new VorbisFieldName(key.Value))) : null;

    public void Set(TagKey key, string? value) => file.WriteField(CheckedName(key), string.IsNullOrEmpty(value) ? [] : [value]);

    /// <summary>One value per field, empty values included; a key whose every field is empty is present with no
    /// values.</summary>
    public IReadOnlyList<string>? GetValues(TagKey key)
    {
        if (!IsFieldName(key))
        {
            return null;
        }

        IReadOnlyList<string> values = file.StoredValues(new VorbisFieldName(key.Value));
        return values.Count == 0 ? null
            : values.All(value => value.Length == 0) ? []
            : values;
    }

    /// <summary>One field per value; no values is one field with an empty value. Values that are all empty cannot be told
    /// apart from no values and are refused.</summary>
    public void SetValues(TagKey key, IReadOnlyList<string>? values)
    {
        VorbisFieldName name = CheckedName(key);
        if (values is null)
        {
            file.StoreValues(name, []);
            return;
        }

        if (values.Any(value => value is null))
        {
            throw new ArgumentException($"A value of '{key.Value}' is null.", nameof(values));
        }

        if (values.Count > 0 && values.All(value => value.Length == 0))
        {
            throw new SdtsFieldNotSupportedException(TagFormat.VorbisComment, key.Value, RefusalReason.ValueNotRepresentable,
                $"Only empty values for '{key.Value}' would read back as no values; '{file.File.Name}' was not changed.");
        }

        file.StoreValues(name, values.Count == 0 ? [string.Empty] : values);
    }

    private IEnumerable<TagKey> NamesInFileOrder() =>
        file.FieldNamesInFileOrder().Select(name => new TagKey(name.Value.ToUpperInvariant()));

    private static bool IsFieldName(TagKey key) => key.Value is { } name && VorbisComments.IsFieldName(name);

    private VorbisFieldName CheckedName(TagKey key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key.Value, nameof(key));
        return IsFieldName(key)
            ? new VorbisFieldName(key.Value.ToUpperInvariant())
            : throw new SdtsFieldNotSupportedException(TagFormat.VorbisComment, key.Value, RefusalReason.KeyNotRepresentable,
                $"'{key.Value}' is not a valid Vorbis comment field name; '{file.File.Name}' was not changed.");
    }
}

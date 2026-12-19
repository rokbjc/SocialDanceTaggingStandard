using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Shared;
using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.Mp4;

/// <summary>The freeform atoms under <see cref="Mp4FreeformName.Mean"/>, keyed by name; a key matches a name in another
/// case when no atom has the exact name, and a write replaces every case variant. A list of values is one atom with one
/// <c>data</c> atom per value, empty values included; no values is the present-empty form, one empty <c>data</c> atom.
/// A list of only empty values would read back as no values and is refused.</summary>
internal sealed class Mp4FreeformSource(Mp4File file) : ISdtsListSource
{
    public IReadOnlyList<TagKey> PresentKeys =>
        [.. file.Items.FreeformNames()
            .Select(name => name.Value)
            .Distinct(StringComparer.Ordinal)
            .Select(name => new TagKey(name))];

    public IReadOnlyList<TagKey> Keys => [.. PresentKeys.Where(key => Get(key) is not null)];

    public IReadOnlyList<string>? GetValues(TagKey key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key.Value, nameof(key));
        return file.Items.ReadValues(new Mp4FreeformName(key.Value));
    }

    public void SetValues(TagKey key, IReadOnlyList<string>? values)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key.Value, nameof(key));
        if (values is not null && values.Any(value => value is null))
        {
            throw new ArgumentException($"The values of '{key.Value}' contain null.", nameof(values));
        }

        if (values is { Count: > 0 } && values.All(value => value.Length == 0))
        {
            throw new SdtsFieldNotSupportedException(TagFormat.Mp4, key.Value, RefusalReason.ValueNotRepresentable,
                $"Only empty values for '{key.Value}' would read back as no values; '{file.File.Name}' was not changed.");
        }

        file.Items.WriteValues(new Mp4FreeformName(key.Value), values);
    }

    public string? Get(TagKey key) => MultiValueText.JoinPresent(GetValues(key));

    public void Set(TagKey key, string? value) => SetValues(key, MultiValueText.ListOf(value));
}

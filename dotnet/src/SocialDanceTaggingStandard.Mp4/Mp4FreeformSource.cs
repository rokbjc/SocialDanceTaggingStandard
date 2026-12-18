using SocialDanceTaggingStandard.Shared;
using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.Mp4;

/// <summary>The freeform atoms under <see cref="Mp4FreeformName.Mean"/>, keyed by name.</summary>
internal sealed class Mp4FreeformSource(Mp4File file) : ISdtsKeyedSource
{
    public IReadOnlyList<TagKey> Keys =>
        [.. file.Items.FreeformNames()
            .Select(name => name.Value)
            .Distinct(StringComparer.Ordinal)
            .Select(name => new TagKey(name))
            .Where(key => Get(key) is not null)];

    public string? Get(TagKey key) => MultiValueText.JoinOrNull(file.Items.ReadText(new Mp4FreeformName(key.Value)));

    public void Set(TagKey key, string? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key.Value, nameof(key));
        file.Items.WriteText(new Mp4FreeformName(key.Value), value);
    }
}

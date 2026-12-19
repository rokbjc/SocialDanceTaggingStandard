using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.Shared;

/// <summary>The comment of a container whose comments have no description, under the empty key. Every other key
/// is absent, and writing one throws <see cref="SdtsFieldNotSupportedException"/> instead of losing the value.</summary>
internal sealed class SingleCommentSource(ISdtsContainer container) : ISdtsSource
{
    public string? Get(TagKey key) => IsCanonical(key) ? container.Comment : null;

    public void Set(TagKey key, string? value)
    {
        if (IsCanonical(key))
        {
            container.Comment = value;
        }
        else if (!string.IsNullOrEmpty(value))
        {
            throw new SdtsFieldNotSupportedException(
                container.Format,
                key.Value,
                RefusalReason.KeyNotRepresentable,
                $"Comments in '{container.File?.Name}' have no description; '{key.Value}' cannot be written.");
        }
    }

    private static bool IsCanonical(TagKey key) => string.IsNullOrEmpty(key.Value);
}

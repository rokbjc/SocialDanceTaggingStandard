using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.TestKit;

/// <summary>An in-memory <see cref="ISdtsListSource"/> test double: no file involved, keys kept in insertion order.</summary>
public sealed class InMemoryListSource : ISdtsListSource
{
    private const string Delimiter = "; ";

    private readonly List<(string Key, IReadOnlyList<string> Values)> _entries = [];

    public IReadOnlyList<TagKey> Keys => [.. PresentKeys.Where(key => Get(key) is not null)];

    public IReadOnlyList<TagKey> PresentKeys => [.. _entries.Select(entry => new TagKey(entry.Key))];

    public IReadOnlyList<string>? GetValues(TagKey key) => IndexOf(key) is var index and >= 0 ? _entries[index].Values : null;

    public void SetValues(TagKey key, IReadOnlyList<string>? values)
    {
        int index = IndexOf(key);
        if (values is null)
        {
            if (index >= 0) _entries.RemoveAt(index);
            return;
        }

        if (index >= 0)
        {
            _entries[index] = (key.Value, [.. values]);
        }
        else
        {
            _entries.Add((key.Value, [.. values]));
        }
    }

    public string? Get(TagKey key) => GetValues(key) is { } values && string.Join(Delimiter, values) is { Length: > 0 } joined ? joined : null;

    public void Set(TagKey key, string? value) => SetValues(key, string.IsNullOrEmpty(value) ? null : [value]);

    private int IndexOf(TagKey key) => _entries.FindIndex(entry => string.Equals(entry.Key, key.Value, StringComparison.Ordinal));
}

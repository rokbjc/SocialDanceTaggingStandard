namespace SocialDanceTaggingStandard.Sync;

/// <summary>
/// An <see cref="ISdtsKeyedSource"/> that keeps the values of a key as a list, so a value may hold <c>"; "</c> and a key
/// may be present with no values. <see cref="ISdtsSource.Get"/> still joins the values with <c>"; "</c> and reads a
/// present key without values as absent.
/// </summary>
public interface ISdtsListSource : ISdtsKeyedSource
{
    /// <summary>Every key the container holds, each once, in the order of <see cref="ISdtsKeyedSource.Keys"/>, including
    /// a key present with no values.</summary>
    IReadOnlyList<TagKey> PresentKeys { get; }

    /// <summary>The values of <paramref name="key"/> in stored order; null when the key is absent, empty when it is
    /// present with no values.</summary>
    IReadOnlyList<string>? GetValues(TagKey key);

    /// <summary>Replaces the values of <paramref name="key"/>: null removes the key, an empty list keeps it present with
    /// no values.</summary>
    void SetValues(TagKey key, IReadOnlyList<string>? values);
}

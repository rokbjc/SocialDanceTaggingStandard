namespace SocialDanceTaggingStandard.Shared;

/// <summary>The <c>"; "</c>-joined text form of a multi-value field.</summary>
internal static class MultiValueText
{
    internal const string Delimiter = "; ";

    internal static string Join(IEnumerable<string> values) => string.Join(Delimiter, values);

    internal static string? JoinOrNull(IReadOnlyList<string> values) => values.Count == 0 ? null : Join(values);

    /// <summary>Accepts both stored forms: one value per entry, and several values joined in one entry.</summary>
    internal static IReadOnlyList<string> Split(IEnumerable<string> values) =>
        [.. values.SelectMany(value => value.Split(Delimiter, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))];
}

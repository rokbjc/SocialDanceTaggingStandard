namespace SocialDanceTaggingStandard.Shared;

/// <summary>The <c>"; "</c>-joined text form of a multi-value field.</summary>
internal static class MultiValueText
{
    internal const string Delimiter = "; ";

    internal static string Join(IEnumerable<string> values) => string.Join(Delimiter, values);

    internal static string? JoinOrNull(IReadOnlyList<string> values) => values.Count == 0 ? null : Join(values);

    /// <summary>The joined form of the values of a list source, as <c>ISdtsSource.Get</c> returns it: null when the key
    /// is absent or the joined text is empty.</summary>
    internal static string? JoinPresent(IReadOnlyList<string>? values) =>
        values is not null && Join(values) is { Length: > 0 } joined ? joined : null;

    /// <summary>The values that a joined write stores, as <c>ISdtsSource.Set</c> takes it: null or empty removes the key,
    /// any other text is one value.</summary>
    internal static IReadOnlyList<string>? ListOf(string? value) => string.IsNullOrEmpty(value) ? null : [value];

    /// <summary>Accepts both stored forms: one value per entry, and several values joined in one entry.</summary>
    internal static IReadOnlyList<string> Split(IEnumerable<string> values) =>
        [.. values.SelectMany(value => value.Split(Delimiter, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))];
}

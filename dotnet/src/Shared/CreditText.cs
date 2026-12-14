namespace SocialDanceTaggingStandard.Shared;

/// <summary>The text form <c>Person (credit)</c>, where the credit is an instrument or a role.</summary>
internal static class CreditText
{
    internal static string Format(string person, string credit) =>
        string.IsNullOrWhiteSpace(credit) ? person : $"{person} ({credit})";

    /// <summary>One text per credit. A person text that names several people becomes one credit for each of them.</summary>
    internal static IEnumerable<string> FormatEach(string person, string credit) =>
        MultiValueText.Split([person]).Select(name => Format(name, credit));

    /// <summary>Splits joined credits. A delimiter inside parentheses belongs to the credit
    /// (<c>Count Basie (piano; organ)</c>), unless the parentheses do not match.</summary>
    internal static IReadOnlyList<string> Split(IEnumerable<string> values) => [.. values.SelectMany(SplitOne)];

    private static IEnumerable<string> SplitOne(string value)
    {
        var credits = new List<string>();
        int depth = 0;
        int start = 0;
        for (int i = 0; i < value.Length; i++)
        {
            depth += value[i] switch { '(' => 1, ')' => -1, _ => 0 };
            if (depth < 0)
            {
                return MultiValueText.Split([value]);
            }

            if (depth == 0 && value.AsSpan(i).StartsWith(MultiValueText.Delimiter, StringComparison.Ordinal))
            {
                credits.Add(value[start..i]);
                start = i + MultiValueText.Delimiter.Length;
            }
        }

        if (depth != 0)
        {
            return MultiValueText.Split([value]);
        }

        credits.Add(value[start..]);
        return credits.Select(credit => credit.Trim()).Where(credit => credit.Length > 0);
    }

    /// <summary>Text without a trailing credit is a person with an empty credit.</summary>
    internal static (string Person, string Credit) Parse(string text) =>
        FindCredit(text) is { } open
            ? (text[..open].TrimEnd(), text[(open + 1)..^1].Trim())
            : (text, string.Empty);

    /// <summary>The index of the parenthesis that opens the trailing credit; the credit itself may hold balanced
    /// parentheses.</summary>
    private static int? FindCredit(string text)
    {
        if (!text.EndsWith(')'))
        {
            return null;
        }

        int depth = 0;
        for (int i = text.Length - 1; i > 0; i--)
        {
            depth += text[i] switch { ')' => 1, '(' => -1, _ => 0 };
            if (depth == 0)
            {
                return text[i - 1] == ' ' && !string.IsNullOrWhiteSpace(text[..i]) ? i : null;
            }
        }

        return null;
    }
}

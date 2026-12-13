namespace SocialDanceTaggingStandard.Shared;

/// <summary>The text form <c>Person (credit)</c>, where the credit is an instrument or a role.</summary>
internal static class CreditText
{
    internal static string Format(string person, string credit) =>
        string.IsNullOrWhiteSpace(credit) ? person : $"{person} ({credit})";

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

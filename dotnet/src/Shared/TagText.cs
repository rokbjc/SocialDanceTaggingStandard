using System.Globalization;
using SocialDanceTaggingStandard.Id3;

namespace SocialDanceTaggingStandard.Shared;

/// <summary>Text forms that the containers without ID3 frames have in common.</summary>
internal static class TagText
{
    private const string Delimiter = "; ";
    private const int RatingPerHalfStar = 10;
    private const int MaxRating = 100;
    private const int MaxStars = 5;
    private const int HalfStarsPerStar = 2;
    private const int YearLength = 4;

    internal static string Join(IEnumerable<string> values) => string.Join(Delimiter, values);

    internal static string? JoinOrNull(IReadOnlyList<string> values) => values.Count == 0 ? null : Join(values);

    internal static IReadOnlyList<string> Split(IEnumerable<string> values) =>
        [.. values.SelectMany(value => value.Split(Delimiter, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))];

    /// <summary>The year that starts a date such as <c>1938-05-01</c>.</summary>
    internal static int? ParseYear(string? date) =>
        date is not null
        && int.TryParse(date.AsSpan(0, Math.Min(date.Length, YearLength)), NumberStyles.None, CultureInfo.InvariantCulture, out int year)
        && year > 0
            ? year
            : null;

    internal static string? FormatPositive(int? value) =>
        value is > 0 ? value.Value.ToString(CultureInfo.InvariantCulture) : null;

    /// <summary>Converts a 0-100 rating to the POPM byte of the nearest half-star step.</summary>
    internal static int? ParseRating(string? rating) =>
        int.TryParse(rating, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) && value is >= 0 and <= MaxRating
            ? PopmRating.FromHalfStars((int)Math.Round((double)value / RatingPerHalfStar, MidpointRounding.AwayFromZero))
            : null;

    /// <summary>Converts a count of 1 to 5 stars to its POPM byte, or returns null for any other text.</summary>
    internal static int? ParseWholeStars(string rating) =>
        int.TryParse(rating, NumberStyles.Integer, CultureInfo.InvariantCulture, out int stars) && stars is > 0 and <= MaxStars
            ? PopmRating.FromHalfStars(stars * HalfStarsPerStar)
            : null;

    /// <summary>Converts a POPM byte to a 0-100 rating, or null for unrated.</summary>
    internal static string? FormatRating(int? popmByte) =>
        FormatPositive(popmByte is { } value ? PopmRating.ToHalfStars(value) * RatingPerHalfStar : null);

    internal static void RejectCredits<T>(IReadOnlyCollection<T> credits, FileInfo file)
    {
        if (credits.Count > 0)
        {
            throw new NotSupportedException($"SDTS defines no credit tags for '{file.Name}'; only ID3 stores credits.");
        }
    }
}

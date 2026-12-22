using System.Globalization;
using SocialDanceTaggingStandard.Containers;

namespace SocialDanceTaggingStandard.Shared;

/// <summary>Text forms that the containers without ID3 frames have in common.</summary>
internal static class TagText
{
    private const int RatingPerHalfStar = 10;
    private const int MaxRating = 100;
    private const int MaxStars = 5;
    private const int HalfStarsPerStar = 2;
    private const int YearLength = 4;
    private const int MaxHalfStars = MaxStars * HalfStarsPerStar;
    private const char FractionSeparator = '.';
    private const char OwnerSeparator = ':';
    private const char TotalSeparator = '/';
    private const string FractionFormat = "0.0#";

    /// <summary>The year that starts a date such as <c>1938-05-01</c>.</summary>
    internal static int? ParseYear(string? date) =>
        date is not null
        && int.TryParse(date.AsSpan(0, Math.Min(date.Length, YearLength)), NumberStyles.None, CultureInfo.InvariantCulture, out int year)
        && year > 0
            ? year
            : null;

    /// <summary>The positive whole number before an optional <c>/</c> and total, as in <c>3/12</c>.</summary>
    internal static int? ParseIndex(string? value) =>
        value is not null
        && int.TryParse(value.AsSpan(0, value.IndexOf(TotalSeparator, StringComparison.Ordinal) is >= 0 and var end ? end : value.Length).Trim(),
            NumberStyles.None, CultureInfo.InvariantCulture, out int index)
        && index > 0
            ? index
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

    /// <summary>Reads a rating field without an owner: a fraction of 0.0 to 1.0 when it holds a <c>.</c>, else 1 to 5
    /// whole stars, else 0-100.</summary>
    internal static int? ParseBareRating(string rating) =>
        rating.Contains(FractionSeparator, StringComparison.Ordinal)
            ? ParseRatingFraction(rating)
            : ParseWholeStars(rating) ?? ParseRating(rating);

    /// <summary>Converts a fraction of 0.0 to 1.0 to the POPM byte of the nearest half-star step.</summary>
    internal static int? ParseRatingFraction(string? rating) =>
        double.TryParse(rating, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double value) && value is >= 0 and <= 1
            ? PopmRating.FromHalfStars((int)Math.Round(value * MaxHalfStars, MidpointRounding.AwayFromZero))
            : null;

    /// <summary>Converts a POPM byte to a fraction of 0.1 to 1.0 in steps of half a star, or null for unrated.</summary>
    internal static string? FormatRatingFraction(int? popmByte) =>
        popmByte is { } value && PopmRating.ToHalfStars(value) is > 0 and var halfStars
            ? (halfStars / (double)MaxHalfStars).ToString(FractionFormat, CultureInfo.InvariantCulture)
            : null;

    /// <summary>The name of the field that holds the rating of <paramref name="owner"/> beside the bare
    /// <paramref name="ratingField"/>, for example <c>RATING:owner</c>.</summary>
    internal static string OwnedRatingField(string ratingField, PopmOwner owner) => ratingField + OwnerSeparator + owner.Value;

    /// <summary>True when <paramref name="fieldName"/> is <paramref name="ratingField"/>, its case ignored, followed by
    /// <c>:</c> and a non-empty owner.</summary>
    internal static bool TryParseOwnedRatingField(string fieldName, string ratingField, out PopmOwner owner)
    {
        int ownerStart = ratingField.Length + 1;
        bool isOwned = fieldName.Length > ownerStart
            && fieldName.StartsWith(ratingField, StringComparison.OrdinalIgnoreCase)
            && fieldName[ratingField.Length] == OwnerSeparator;
        owner = isOwned ? new PopmOwner(fieldName[ownerStart..]) : PopmOwner.Default;
        return isOwned;
    }
}

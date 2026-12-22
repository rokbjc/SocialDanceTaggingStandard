namespace SocialDanceTaggingStandard.Containers;

/// <summary>Converts between the POPM rating byte and half-stars (0 = unrated, 10 = five stars).</summary>
public static class PopmRating
{
    private const int LegacyOneAndAHalfStarsByte = 32;
    private const int LegacyOneAndAHalfStars = 3;

    /// <summary>The half-star step whose byte is nearest to <paramref name="popmByte"/> (clamped to 0-255).</summary>
    public static int ToHalfStars(int popmByte)
    {
        int value = Math.Clamp(popmByte, byte.MinValue, byte.MaxValue);

        // Some writers store 1.5 stars as 32, which is nearer to the byte of half a star.
        if (value == LegacyOneAndAHalfStarsByte)
        {
            return LegacyOneAndAHalfStars;
        }

        int nearest = 0;
        for (int halfStars = 1; halfStars < PopmHalfStars.Bytes.Length; halfStars++)
        {
            if (Math.Abs(value - PopmHalfStars.Bytes[halfStars]) < Math.Abs(value - PopmHalfStars.Bytes[nearest]))
            {
                nearest = halfStars;
            }
        }

        return nearest;
    }

    /// <summary>The POPM byte that a writer stores for <paramref name="halfStars"/> (0-10).</summary>
    public static int FromHalfStars(int halfStars)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(halfStars);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(halfStars, PopmHalfStars.Bytes.Length);
        return PopmHalfStars.Bytes[halfStars];
    }
}

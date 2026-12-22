using System.Globalization;

namespace SocialDanceTaggingStandard;

/// <summary>A finite level or gain in decibels, such as a ReplayGain track gain. <c>default</c> is 0 dB.</summary>
public readonly record struct Decibels
{
    private const string Unit = "dB";

    private Decibels(double value) => Value = value;

    /// <summary>The gain in decibels; never NaN or infinite.</summary>
    public double Value { get; }

    /// <summary>Reads tag text such as <c>-6.50 dB</c>, <c>+2.1 dB</c> or <c>-6.5</c>: a finite number in the invariant
    /// culture, optionally followed by the unit <c>dB</c> in any case, white space allowed around both. Returns false for
    /// null and for any other text.</summary>
    public static bool TryParse(string? text, out Decibels value)
    {
        value = default;
        if (text is null)
        {
            return false;
        }

        ReadOnlySpan<char> number = text.AsSpan().Trim();
        if (number.EndsWith(Unit, StringComparison.OrdinalIgnoreCase))
        {
            number = number[..^Unit.Length];
        }

        if (!double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) || !double.IsFinite(parsed))
        {
            return false;
        }

        value = new Decibels(parsed);
        return true;
    }

    /// <summary>The value with two decimals and the unit, in the invariant culture: <c>-6.50 dB</c>.</summary>
    public override string ToString() => Value.ToString("0.00", CultureInfo.InvariantCulture) + " " + Unit;
}

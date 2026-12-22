using System.Diagnostics;

namespace SocialDanceTaggingStandard;

/// <summary>
/// The two kinds of five-step scale (spec: Scales). Both store a plain integer, define five anchors and treat
/// every value between two anchors as a half step.
/// </summary>
public enum ScaleKind
{
    /// <summary>From least to most, shown as stars: stored 1 to 10, position = value / 2 (half a star to 5 stars).</summary>
    Unipolar,

    /// <summary>Two opposite poles around a neutral middle: stored 1 to 9, position = (value - 5) / 2 (-2 to +2).</summary>
    Bipolar,
}

/// <summary>The stored range of a <see cref="ScaleKind"/> and where a stored value is shown on it.</summary>
public static class ScaleKindExtensions
{
    extension(ScaleKind kind)
    {
        /// <summary>The highest stored value; the lowest is 1 for both kinds.</summary>
        public int MaxValue => kind switch
        {
            ScaleKind.Unipolar => 10,
            ScaleKind.Bipolar => 9,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a defined ScaleKind."),
        };

        /// <summary>
        /// Where <paramref name="value"/> is shown, in half steps: stars for <see cref="ScaleKind.Unipolar"/>
        /// (0.5 to 5), the signed distance from the neutral middle for <see cref="ScaleKind.Bipolar"/> (-2 to +2).
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is outside 1 to <c>MaxValue</c>.</exception>
        public double Position(int value)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, kind.MaxValue);
            return kind switch
            {
                ScaleKind.Unipolar => value / 2.0,
                ScaleKind.Bipolar => (value - 5) / 2.0,
                _ => throw new UnreachableException($"MaxValue already rejected the undefined ScaleKind {kind}."),
            };
        }
    }
}

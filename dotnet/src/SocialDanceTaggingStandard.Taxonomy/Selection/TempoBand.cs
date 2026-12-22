namespace SocialDanceTaggingStandard.Taxonomy.Selection;

/// <summary>Which tempo band of a dance holds a song (spec: Tempo bands).</summary>
public enum TempoBand
{
    /// <summary><see cref="Dance.Tempo"/> holds the song.</summary>
    Comfort,

    /// <summary>Only <see cref="Dance.TempoWide"/> holds the song: it ranks lower and deserves a mark.</summary>
    Wide,
}

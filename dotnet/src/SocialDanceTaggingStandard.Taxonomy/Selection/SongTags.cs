namespace SocialDanceTaggingStandard.Taxonomy.Selection;

/// <summary>
/// The tags of a song that the selection rules read. Values are written as they stand on the file: a name, an alias or a
/// display code. A tag that is absent, or that the vocabulary does not know, counts as missing.
/// </summary>
public sealed class SongTags
{
    /// <summary>The values of the field <c>dance</c>.</summary>
    public IReadOnlyList<string> Dances { get; init; } = [];

    /// <summary>The values of the field <c>genre</c>.</summary>
    public IReadOnlyList<string> Genres { get; init; } = [];

    /// <summary>The value of the field <c>rhythmic_feel</c>.</summary>
    public string? RhythmicFeel { get; init; }

    /// <summary>Beats per minute.</summary>
    public int? Bpm { get; init; }

    /// <summary>True when <c>confirmation_gates</c> holds <c>bpm</c>: a person has checked the tempo, so half or double
    /// the number is no longer possible.</summary>
    public bool BpmConfirmed { get; init; }
}

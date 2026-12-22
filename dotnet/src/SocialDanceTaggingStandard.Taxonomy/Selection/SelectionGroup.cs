namespace SocialDanceTaggingStandard.Taxonomy.Selection;

/// <summary>What a selection rule says about a song and a dance (spec: Selection rules).</summary>
public enum SelectionGroup
{
    /// <summary>The song already names the dance.</summary>
    Tagged,

    /// <summary>The tags say that the song suits the dance.</summary>
    Fits,

    /// <summary>The tags point to the dance but leave a doubt. A person has to look at the song.</summary>
    Check,

    /// <summary>The song has too few tags to tell.</summary>
    TooFewTags,

    /// <summary>The tags say that the song does not suit the dance.</summary>
    DoesNotFit,
}

namespace SocialDanceTaggingStandard.Taxonomy.Selection;

/// <summary>The answer of a selection rule for one song.</summary>
public sealed class SelectionResult
{
    internal SelectionResult(SelectionGroup group, TempoBand? tempo, IReadOnlyList<FieldId> helps)
    {
        Group = group;
        Tempo = tempo;
        Helps = helps;
    }

    /// <summary>The group of the song.</summary>
    public SelectionGroup Group { get; }

    /// <summary>The band that holds the song, or null when none does, the song has no tempo, or the rule does not read
    /// the tempo.</summary>
    public TempoBand? Tempo { get; }

    /// <summary>The fields that put the song higher in its group, in the order of the rule.</summary>
    public IReadOnlyList<FieldId> Helps { get; }
}

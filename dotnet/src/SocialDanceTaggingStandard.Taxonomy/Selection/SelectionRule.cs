namespace SocialDanceTaggingStandard.Taxonomy.Selection;

/// <summary>
/// One rule of <c>data/vocabulary/selection_rules.yaml</c>, with the ids of the rhythmic feels it needs. Every entry of
/// <c>Decides</c> has to say yes; an entry with more fields takes the first that says yes or no.
/// </summary>
internal sealed record SelectionRule(
    IReadOnlyList<IReadOnlyList<FieldId>> Decides,
    IReadOnlyList<FieldId> Helps,
    IReadOnlyList<string> CoreFeels,
    IReadOnlyList<string> RuledOutFeels)
{
    public bool Reads(FieldId field) => Helps.Contains(field) || Decides.Any(fields => fields.Contains(field));
}

using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.MediaMonkey;

/// <summary>Translates the Custom3 text part by part: the vocality in its own dimension and the lead vocal in its own,
/// because a translator given the joined text would resolve all of it as one vocality.</summary>
internal sealed class VocalityColumnTranslator(IValueTranslator inner) : IValueTranslator
{
    public string? CanonicalToMirror(FieldId field, string? canonicalValue)
    {
        if (field != FieldIds.Vocality)
        {
            return inner.CanonicalToMirror(field, canonicalValue);
        }

        (string? vocality, string? leadVocal) = VocalityColumn.Split(canonicalValue);
        return VocalityColumn.Join(
            inner.CanonicalToMirror(FieldIds.Vocality, vocality),
            inner.CanonicalToMirror(FieldIds.LeadVocal, leadVocal));
    }

    public string? MirrorToCanonical(FieldId field, string? mirrorValue)
    {
        if (field != FieldIds.Vocality)
        {
            return inner.MirrorToCanonical(field, mirrorValue);
        }

        (string? vocality, string? leadVocal) = VocalityColumn.Split(mirrorValue);
        if (leadVocal is null && vocality is not null)
        {
            // A legacy form names both at once (Vocal Female (featured)): the lead counts only when the translator
            // recognises the whole text as a lead vocal, which it shows by changing it.
            string? resolved = inner.MirrorToCanonical(FieldIds.LeadVocal, vocality);
            leadVocal = string.Equals(resolved, vocality, StringComparison.Ordinal) ? null : resolved;
        }

        return VocalityColumn.Join(
            inner.MirrorToCanonical(FieldIds.Vocality, vocality),
            leadVocal);
    }
}

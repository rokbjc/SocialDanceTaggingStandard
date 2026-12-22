namespace SocialDanceTaggingStandard.MediaMonkey;

/// <summary>
/// MediaMonkey has no free column for <c>lead_vocal</c>, so its column Custom3 holds <c>vocality</c> and
/// <c>lead_vocal</c> as one text: <c>Vocal Male</c>, <c>Feature Female</c>, or <c>Instrumental</c> alone.
/// The two <c>SDTS_*</c> fields stay separate; only the column joins them.
/// </summary>
public static class VocalityColumn
{
    /// <summary>The column text of a vocality and a lead vocal; <see langword="null"/> when both are absent.</summary>
    public static string? Join(string? vocality, string? leadVocal)
    {
        string? how = Trimmed(vocality);
        string? who = Trimmed(leadVocal);
        return (how, who) switch
        {
            (null, null) => null,
            (null, _) => who,
            (_, null) => how,
            _ => $"{how} {who}",
        };
    }

    /// <summary>Splits the column text into vocality and lead vocal. A trailing word that is a lead-vocal name splits
    /// off, and such a name alone is a vocal track with that lead. A recognised name comes back in its canonical
    /// spelling. Any other text is returned whole as the vocality, with no lead vocal: a legacy form such as
    /// <c>Vocal Male (featured)</c> keeps its words for a taxonomy translator, which resolves it in both
    /// dimensions.</summary>
    public static (string? Vocality, string? LeadVocal) Split(string? column)
    {
        string? text = Trimmed(column);
        if (text is null)
        {
            return (null, null);
        }

        if (VocalityColumnNames.LeadVocals.TryGetValue(text, out string? alone))
        {
            return (VocalityColumnNames.Vocal, alone);
        }

        int space = text.LastIndexOf(' ');
        if (space > 0 && VocalityColumnNames.LeadVocals.TryGetValue(text[(space + 1)..], out string? lead))
        {
            string how = text[..space].TrimEnd();
            return (VocalityColumnNames.Vocalities.GetValueOrDefault(how, how), lead);
        }

        return (VocalityColumnNames.Vocalities.GetValueOrDefault(text, text), null);
    }

    private static string? Trimmed(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

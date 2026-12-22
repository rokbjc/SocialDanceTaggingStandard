using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.MediaMonkey;

/// <summary>The canonical side of a MediaMonkey mirror, where the vocality field reads and writes the Custom3 form of
/// both fields.</summary>
internal sealed class VocalityColumnSource(ISdtsSource inner) : ISdtsSource
{
    public string? Get(TagKey key) =>
        key == SdtsKeys.Vocality ? VocalityColumn.Join(inner.Get(SdtsKeys.Vocality), inner.Get(SdtsKeys.LeadVocal)) : inner.Get(key);

    public void Set(TagKey key, string? value)
    {
        if (key != SdtsKeys.Vocality)
        {
            inner.Set(key, value);
            return;
        }

        (string? vocality, string? leadVocal) = VocalityColumn.Split(value);
        inner.Set(SdtsKeys.Vocality, vocality);
        inner.Set(SdtsKeys.LeadVocal, leadVocal);
    }
}

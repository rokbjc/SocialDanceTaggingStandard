using System.Globalization;
using SocialDanceTaggingStandard.Gates;
using SocialDanceTaggingStandard.Shared;
using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.Containers;

/// <summary>
/// The typed, storage-agnostic SDTS record: typed per-field accessors (generated in
/// <c>SdtsRecordAccessors.g.cs</c>) over a backing <see cref="ISdtsSource"/> (the user-text region of a container).
/// Container-less: standard frames (genre/mood/bpm/rating), audio, and <c>Save</c> live on the
/// file-backed <see cref="SdtsFile"/> subtype. Non-sealed so a consumer can derive (e.g. a downstream
/// <c>SgdtsRecord : SdtsRecord</c>) and add typed accessors over extra <c>FS_*</c> keys through the
/// inherited backend.
/// </summary>
public partial class SdtsRecord : ISdtsSource
{
    /// <summary>The raw backend the typed accessors read/write (the user-text region).</summary>
    protected ISdtsSource Source { get; }

    /// <summary>Creates a record over any <see cref="ISdtsSource"/>.</summary>
    public SdtsRecord(ISdtsSource source) => Source = source ?? throw new ArgumentNullException(nameof(source));

    /// <inheritdoc />
    public string? Get(TagKey key) => Source.Get(key);
    /// <inheritdoc />
    public void Set(TagKey key, string? value) => Source.Set(key, value);

    /// <summary>Reads a field by its <see cref="FieldId"/> from the user-text region (<c>SDTS_*</c>-backed
    /// fields only; genre/mood/bpm/rating live on <see cref="SdtsFile.Container"/>).</summary>
    public string? GetField(FieldId id) => FieldKeys.TryGetValue(id, out TagKey key) ? Source.Get(key) : null;
    /// <summary>Writes a field by its <see cref="FieldId"/>.</summary>
    public void SetField(FieldId id, string? value)
    {
        if (FieldKeys.TryGetValue(id, out TagKey key)) Source.Set(key, value);
    }

    /// <summary>Reads a "; "-joined multi-value field.</summary>
    protected IReadOnlyList<string> GetMulti(TagKey key)
        => Source.Get(key) is { } raw ? MultiValueText.Split([raw]) : [];
    /// <summary>Writes a multi-value field, joined with "; " (empty clears).</summary>
    protected void SetMulti(TagKey key, IEnumerable<string> values)
        => Source.Set(key, MultiValueText.Join(values));

    private void SetDistinct(TagKey key, IEnumerable<string> values)
        => SetMulti(key, values.Distinct(StringComparer.Ordinal));

    /// <summary>Reads a single-value string field.</summary>
    protected string? GetScalar(TagKey key) => Source.Get(key);
    /// <summary>Writes a single-value string field.</summary>
    protected void SetScalar(TagKey key, string? value) => Source.Set(key, value);

    /// <summary>Reads an integer field; null when absent or non-numeric.</summary>
    protected int? GetInt(TagKey key)
        => int.TryParse(Source.Get(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : null;
    /// <summary>Writes an integer field (null clears).</summary>
    protected void SetInt(TagKey key, int? value)
        => Source.Set(key, value?.ToString(CultureInfo.InvariantCulture));

    /// <summary>Reads a millisecond field as a <see cref="TimeSpan"/>.</summary>
    protected TimeSpan? GetMs(TagKey key) => GetInt(key) is { } ms ? TimeSpan.FromMilliseconds(ms) : null;
    /// <summary>Writes a <see cref="TimeSpan"/> as integer milliseconds.</summary>
    protected void SetMs(TagKey key, TimeSpan? value)
        => SetInt(key, value is { } t ? (int)t.TotalMilliseconds : null);

    /// <summary>Reads the confirmation-gate ledger (keyed by field id; unknown tokens preserved).</summary>
    protected ConfirmationGates GetGates(TagKey key) => ConfirmationGates.Parse(Source.Get(key), LegacyGateTokens.Resolve).Gates;
    /// <summary>Writes the confirmation-gate ledger.</summary>
    protected void SetGates(TagKey key, ConfirmationGates value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var s = value.Serialize();
        Source.Set(key, string.IsNullOrEmpty(s) ? null : s);
    }
}

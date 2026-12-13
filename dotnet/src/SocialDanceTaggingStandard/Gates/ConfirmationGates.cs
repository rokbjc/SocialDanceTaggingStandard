using System.Collections.Immutable;
using System.Globalization;

namespace SocialDanceTaggingStandard.Gates;

/// <summary>
/// Per-track confirmation-gate layer — which SDTS fields have been human-confirmed, at which pipeline
/// version, and (optionally) the CRC of the confirmed content. Keyed by <see cref="FieldId"/> (like
/// <c>Sync.SyncState</c>): a gate records a confirmation ON A FIELD. Serialized as a semicolon-separated
/// "field:version" or "field:version:crc" string — the SDTS home is <c>TXXX:SDTS_CONFIRMATION_GATES</c>;
/// the MM5 <c>COMM:Songs-DB_Custom10</c> mirror is legacy. Carrying the version makes outdated confirmations
/// detectable after a pipeline version bump; the CRC makes external tampering detectable on load.
///
/// <para>
/// The gate vocabulary is OPEN — any field is gate-able (a core field or a consumer's extension field), so
/// there is no fixed gate list. The wire token is the field's <see cref="FieldId.Value"/>; legacy or alias
/// spellings (e.g. an MM5 catalog's <c>Genres</c> ⇒ <c>genre</c>, <c>Occasions</c> ⇒ <c>dance</c>) are
/// resolved by a <see cref="GateKeyResolver"/> such as <see cref="LegacyGateTokens.Resolve"/>. A token that is
/// neither aliased nor a canonical field id is preserved verbatim (no round-trip loss) and reported via
/// <see cref="GateParse.UnrecognizedTokens"/>. Missing keys mean "not confirmed" — never write <c>field:0</c>.
/// </para>
/// </summary>
public sealed record ConfirmationGates
{
    /// <summary>Empty — nothing confirmed.</summary>
    public static ConfirmationGates Empty { get; } = new(ImmutableDictionary<FieldId, GateEntry>.Empty, []);

    private readonly ImmutableDictionary<FieldId, GateEntry> _entries;

    /// <summary>Entries of unknown fields whose version cannot be read, as they were stored.</summary>
    private readonly ImmutableArray<string> _unread;

    private ConfirmationGates(ImmutableDictionary<FieldId, GateEntry> entries, ImmutableArray<string> unread)
    {
        _entries = entries;
        _unread = unread;
    }

    /// <summary>Returns the version this field's gate was confirmed at, or null if the field is not gated.</summary>
    public int? Get(FieldId field) => _entries.TryGetValue(field, out var e) ? e.Version : null;

    /// <summary>Returns the CRC stamped on this field's gate, or null if not gated or stamped without a CRC.</summary>
    public string? GetCrc(FieldId field) => _entries.TryGetValue(field, out var e) ? e.Crc : null;

    /// <summary>Returns the full entry (version + optional CRC) for this field's gate, or null if not gated.</summary>
    public GateEntry? GetEntry(FieldId field) => CollectionExtensions.GetValueOrDefault(_entries, field);

    /// <summary>True iff <paramref name="field"/> is gated (at any version).</summary>
    public bool IsConfirmed(FieldId field) => _entries.ContainsKey(field);

    /// <summary>
    /// Returns a new instance with <paramref name="field"/> gated at <paramref name="version"/> and an optional
    /// content CRC. Any field is gate-able; the only constraint is a well-formed wire token — the field id must
    /// not contain the reserved <c>;</c> / <c>:</c> delimiters.
    /// </summary>
    /// <param name="field">The field being confirmed.</param>
    /// <param name="version">Pipeline version (positive).</param>
    /// <param name="crc">Optional lowercase <see cref="GateContentCrc.HexLength"/>-hex CRC of the gated field's normalized content.</param>
    public ConfirmationGates WithGate(FieldId field, int version, string? crc = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field.Value);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(version);
        if (field.Value.AsSpan().IndexOfAny(';', ':') >= 0)
            throw new ArgumentException(
                $"Gate field id '{field.Value}' contains a reserved delimiter (';' or ':').", nameof(field));
        return new ConfirmationGates(_entries.SetItem(field, new GateEntry(version, NormalizeCrc(crc))), UnreadWithout(field));
    }

    /// <summary>Returns a new instance with <paramref name="field"/>'s gate removed.</summary>
    public ConfirmationGates WithoutGate(FieldId field)
    {
        ImmutableArray<string> unread = UnreadWithout(field);
        return _entries.ContainsKey(field) || unread.Length != _unread.Length
            ? new ConfirmationGates(_entries.Remove(field), unread)
            : this;
    }

    private ImmutableArray<string> UnreadWithout(FieldId field) =>
        _unread.RemoveAll(entry => string.Equals(TokenOf(entry), field.Value, StringComparison.Ordinal));

    private static string TokenOf(string entry) => entry.Split(':', 2, StringSplitOptions.TrimEntries)[0];

    /// <summary>All gated fields, in canonical (ordinal-by-id) order.</summary>
    public IEnumerable<FieldId> ConfirmedFields => Ordered.Select(kv => kv.Key);

    /// <summary>All (field, version) pairs, in canonical (ordinal-by-id) order.</summary>
    public IEnumerable<KeyValuePair<FieldId, int>> Entries =>
        Ordered.Select(kv => new KeyValuePair<FieldId, int>(kv.Key, kv.Value.Version));

    private IEnumerable<KeyValuePair<FieldId, GateEntry>> Ordered =>
        _entries.OrderBy(kv => kv.Key.Value, StringComparer.Ordinal);

    /// <summary>
    /// Serialize to the "field:version" / "field:version:crc" wire format, semicolon-separated. Tokens are the
    /// field ids (<see cref="FieldId.Value"/>) in deterministic ordinal order; the CRC suffix is written only
    /// when present. Entries <see cref="Parse"/> could not read follow unchanged. Empty gates ⇒ empty string.
    /// </summary>
    public string Serialize() =>
        string.Join("; ", Ordered.Select(kv => FormatEntry(kv.Key.Value, kv.Value)).Concat(_unread));

    private static string FormatEntry(string token, GateEntry entry) =>
        string.IsNullOrEmpty(entry.Crc)
            ? FormattableString.Invariant($"{token}:{entry.Version}")
            : FormattableString.Invariant($"{token}:{entry.Version}:{entry.Crc}");

    /// <summary>
    /// Parse "field:version" or "field:version:crc" entries separated by semicolons, resolving each wire token
    /// to a <see cref="FieldId"/>: first via <paramref name="aliases"/> (legacy/extension spellings), then as a
    /// canonical field id (<see cref="FieldIds.ByValue"/>), else preserved verbatim as an opaque field id — so
    /// nothing is lost on round-trip, and reported in <see cref="GateParse.UnrecognizedTokens"/> so it can be
    /// remediated by adding a profile alias. Version must be a positive integer; an entry of a known field with
    /// another version is skipped, one of an unknown field is no confirmation but stays in <see cref="Serialize"/>.
    /// A malformed CRC (not <see cref="GateContentCrc.HexLength"/> hex digits) is dropped to null, leaving the gate
    /// intact. Parts after the CRC are ignored. When a field has both a canonical and an aliased entry, the
    /// canonical one wins in any order.
    /// </summary>
    /// <param name="raw">The raw tag value (null/blank ⇒ empty, everything recognized).</param>
    /// <param name="aliases">Optional wire-token ⇒ field resolver (typically a personal profile's); null ⇒ canonical-only.</param>
    public static GateParse Parse(string? raw, GateKeyResolver? aliases = null)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return new GateParse(Empty, []);
        }

        var builder = ImmutableDictionary.CreateBuilder<FieldId, GateEntry>();
        var unrecognized = new List<string>();
        var unread = ImmutableArray.CreateBuilder<string>();
        var canonicalFields = new HashSet<FieldId>();
        foreach (var part in raw.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = part.Split(':', StringSplitOptions.TrimEntries);
            var token = parts[0];
            if (token.Length == 0)
                continue;

            var field = Resolve(token, aliases, out var recognized);
            if (!recognized)
            {
                unrecognized.Add(token);
            }

            if (parts.Length < 2
                || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var version)
                || version <= 0)
            {
                if (!recognized) unread.Add(part);
                continue;
            }

            var crc = parts.Length > 2 ? NormalizeCrc(parts[2]) : null;

            if (string.Equals(token, field.Value, StringComparison.Ordinal))
            {
                canonicalFields.Add(field);
            }
            else if (canonicalFields.Contains(field))
            {
                continue;
            }

            builder[field] = new GateEntry(version, crc);
        }

        var gates = builder.Count == 0 && unread.Count == 0
            ? Empty
            : new ConfirmationGates(builder.ToImmutable(), unread.ToImmutable());
        IReadOnlyList<string> unrecognizedTokens = unrecognized;
        return new GateParse(gates, unrecognizedTokens);
    }

    // Token → FieldId: profile alias first, then the exact canonical id, else an opaque preserved id.
    private static FieldId Resolve(string token, GateKeyResolver? aliases, out bool recognized)
    {
        if (aliases?.Invoke(token) is { } aliased)
        {
            recognized = true;
            return aliased;
        }

        if (FieldIds.ByValue.TryGetValue(token, out var canonical))
        {
            recognized = true;
            return canonical;
        }

        recognized = false;
        return new FieldId(token); // preserved for round-trip; flagged for profile remediation
    }

    /// <summary>Normalizes a CRC to a lowercase <see cref="GateContentCrc.HexLength"/>-hex string, or null if it
    /// isn't a valid stamp. A wrong-length stamp drops to null, so the gate is treated as unstamped/intact
    /// rather than spuriously tampered.</summary>
    private static string? NormalizeCrc(string? crc)
    {
        if (string.IsNullOrWhiteSpace(crc))
        {
            return null;
        }

        var trimmed = crc.Trim();
        if (trimmed.Length != GateContentCrc.HexLength)
        {
            return null;
        }

        return trimmed.Any(c => !Uri.IsHexDigit(c)) ? null : trimmed.ToLowerInvariant();
    }
}

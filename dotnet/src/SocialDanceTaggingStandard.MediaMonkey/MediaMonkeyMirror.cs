using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.MediaMonkey;

/// <summary>
/// Bridges the canonical SDTS fields against MediaMonkey's columns: <see cref="Import"/> (MM5 → canonical),
/// <see cref="Export"/> (canonical → MM5), and the smart 3-way <see cref="Sync"/>. The columns are the
/// <c>COMM:Songs-DB_*</c> frames in an ID3v2 tag (<see cref="MediaMonkeyFrames"/>) and the
/// <see cref="MmNamedColumns"/> keys in MP4 files and Vorbis comments. Change detection uses a per-field baseline stored under
/// <see cref="MediaMonkeyFrames.SyncStateKey"/>; conflicts are handled per <see cref="MirrorSyncOptions"/>.
/// <para>
/// Values are moved verbatim until a taxonomy-backed <see cref="IValueTranslator"/> is supplied. Mutations are in
/// memory until <see cref="Flush"/>.
/// </para>
/// <para>
/// Custom3 holds <c>vocality</c> and <c>lead_vocal</c> as one text (<see cref="VocalityColumn"/>). The mirror joins
/// them on export and splits the column on import; the translator sees each part in its own field. Both fields are
/// written through <see cref="WriteCanonical"/>, and a lead vocal without a vocality is stored as a vocal track.
/// </para>
/// </summary>
public sealed class MediaMonkeyMirror : ITagMirror, IDisposable
{
    private readonly ISdtsContainer _file;
    private readonly bool _ownsFile;
    private readonly TagMirror _inner;
    private readonly ISdtsSource _fields;

    /// <summary>Bridges an already-open file.</summary>
    /// <param name="file">The open file. Its <see cref="ISdtsContainer.Format"/> picks where MediaMonkey's columns are:
    /// the <see cref="ISdtsContainer.Comments"/> region of an ID3v2 tag (MP3, WAV, AIFF), the
    /// <see cref="ISdtsContainer.UserText"/> region of MP4 files and Vorbis comments.</param>
    /// <param name="options">Sync policy; defaults to <see cref="MirrorSyncOptions.Default"/>.</param>
    /// <param name="translator">Value translator; defaults to identity (pass-through, no taxonomy).</param>
    /// <param name="ownsFile">When true, <see cref="Dispose"/> also disposes <paramref name="file"/>.</param>
    /// <param name="additionalFields">
    /// Optional downstream/private field mappings appended to the standard MediaMonkey map (e.g. a
    /// consumer's own <c>FS_*</c> fields). Their mirror keys are the column names of the opened container. Merged via
    /// <see cref="MirrorMap.Compose"/>, which rejects any colliding field id / canonical key / mirror key.
    /// </param>
    public MediaMonkeyMirror(
        ISdtsContainer file,
        MirrorSyncOptions? options = null,
        IValueTranslator? translator = null,
        bool ownsFile = false,
        IReadOnlyList<FieldMirror>? additionalFields = null)
    {
        ArgumentNullException.ThrowIfNull(file);

        ISdtsSource canonical = new VocalityColumnSource(file.UserText);
        (ISdtsSource mirror, IReadOnlyList<FieldMirror> map) = file.Format switch
        {
            TagFormat.Id3v2 => (file.Comments, MediaMonkeyFrames.Map),
            TagFormat.Mp4 or TagFormat.VorbisComment => (file.UserText, MediaMonkeyNamedColumnMap.Map),
            _ => throw new ArgumentException($"The container has no defined tag format: {file.Format}.", nameof(file)),
        };

        _file = file;
        _ownsFile = ownsFile;
        _fields = file.UserText;

        // The baseline is a user-text value too, so the canonical source doubles as the state store.
        _inner = new TagMirror(
            canonical,
            mirror,
            stateStore: canonical,
            stateKey: MediaMonkeyFrames.SyncStateKey,
            map: additionalFields is { Count: > 0 } ? MirrorMap.Compose(map, additionalFields) : map,
            options: options,
            translator: new VocalityColumnTranslator(translator ?? IdentityValueTranslator.Instance));
    }

    /// <summary>Opens the MP3 <paramref name="file"/> and bridges it; the returned mirror owns and saves the file.</summary>
    /// <param name="file">The MP3 file to open.</param>
    /// <param name="options">Sync policy; defaults to <see cref="MirrorSyncOptions.Default"/>.</param>
    /// <param name="translator">Value translator; defaults to identity (pass-through, no taxonomy).</param>
    /// <param name="additionalFields">Optional downstream/private field mappings (see the constructor).</param>
    public static MediaMonkeyMirror Open(
        FileInfo file,
        MirrorSyncOptions? options = null,
        IValueTranslator? translator = null,
        IReadOnlyList<FieldMirror>? additionalFields = null) =>
        new(new Id3File(file), options, translator, ownsFile: true, additionalFields: additionalFields);

    /// <inheritdoc />
    public SyncReport Import() => _inner.Import();

    /// <inheritdoc />
    public SyncReport Export() => _inner.Export();

    /// <inheritdoc />
    public SyncReport Sync() => _inner.Sync();

    /// <inheritdoc />
    public void WriteCanonical(string field, string? value)
    {
        if (field == FieldIds.Vocality.Value)
        {
            _inner.WriteCanonical(field, VocalityColumn.Join(value, _fields.Get(SdtsKeys.LeadVocal)));
        }
        else if (field == FieldIds.LeadVocal.Value)
        {
            _inner.WriteCanonical(FieldIds.Vocality.Value, VocalityColumn.Join(_fields.Get(SdtsKeys.Vocality), value));
        }
        else
        {
            _inner.WriteCanonical(field, value);
        }
    }

    /// <inheritdoc />
    public string? GetCanonical(string field) =>
        field == FieldIds.Vocality.Value ? _fields.Get(SdtsKeys.Vocality)
        : field == FieldIds.LeadVocal.Value ? _fields.Get(SdtsKeys.LeadVocal)
        : _inner.GetCanonical(field);

    /// <summary>Writes the baseline back and saves the file to disk.</summary>
    public void Flush()
    {
        _inner.Flush();
        _file.Save();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_ownsFile)
        {
            _file.Dispose();
        }
    }
}

using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.MediaMonkey;

/// <summary>
/// Bridges the canonical SDTS fields against MediaMonkey's columns: <see cref="Import"/> (MM5 → canonical),
/// <see cref="Export"/> (canonical → MM5), and the smart 3-way <see cref="Sync"/>. The columns are the
/// <c>COMM:Songs-DB_*</c> frames in an MP3 file (<see cref="MediaMonkeyFrames"/>) and the
/// <see cref="MmNamedColumns"/> keys in every other container. Change detection uses a per-field baseline stored under
/// <see cref="MediaMonkeyFrames.SyncStateKey"/>; conflicts are handled per <see cref="MirrorSyncOptions"/>.
/// <para>
/// Values are moved verbatim until a taxonomy-backed <see cref="IValueTranslator"/> is supplied. Mutations are in
/// memory until <see cref="Flush"/>.
/// </para>
/// </summary>
public sealed class MediaMonkeyMirror : ITagMirror, IDisposable
{
    private const string Mp3Extension = ".mp3";

    private readonly ISdtsContainer _file;
    private readonly bool _ownsFile;
    private readonly TagMirror _inner;

    /// <summary>Bridges an already-open file.</summary>
    /// <param name="file">The open file: an <see cref="Id3File"/> or a container that keeps MediaMonkey's columns in
    /// its <see cref="ISdtsContainer.UserText"/> region (MP4, Ogg, FLAC). Any other container of an MP3 file throws
    /// <see cref="ArgumentException"/>.</param>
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

        if (file is not Id3File && string.Equals(file.File?.Extension, Mp3Extension, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"MediaMonkey's columns in an MP3 file need an {nameof(Id3File)}.", nameof(file));
        }

        _file = file;
        _ownsFile = ownsFile;

        ISdtsSource canonical = file.UserText;
        (ISdtsSource mirror, IReadOnlyList<FieldMirror> map) = file is Id3File id3
            ? (new Id3CommentSource(id3, MediaMonkeyFrames.Language), MediaMonkeyFrames.Map)
            : (canonical, MediaMonkeyNamedColumnMap.Map);

        // The baseline is a user-text value too, so the canonical source doubles as the state store.
        _inner = new TagMirror(
            canonical,
            mirror,
            stateStore: canonical,
            stateKey: MediaMonkeyFrames.SyncStateKey,
            map: additionalFields is { Count: > 0 } ? MirrorMap.Compose(map, additionalFields) : map,
            options: options,
            translator: translator);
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
    public void WriteCanonical(string field, string? value) => _inner.WriteCanonical(field, value);

    /// <inheritdoc />
    public string? GetCanonical(string field) => _inner.GetCanonical(field);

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

# SocialDanceTaggingStandard: .NET reference implementation

.NET packages (not yet on NuGet; build from source) for the [**Social-Dance Tagging Standard (SDTS)**](https://github.com/rokbjc/SocialDanceTaggingStandard):
a portable tag standard for social/partner-dance DJ music libraries (swing and blues first, with room for the
wider social-dance world).

Full documentation: **https://rokbjc.github.io/SocialDanceTaggingStandard/**

## Packages

| Package | Role |
|---|---|
| `SocialDanceTaggingStandard` | Format-neutral SDTS model + the `Sync/` 3-way reconcile engine. No taxonomy values, no container deps. |
| `SocialDanceTaggingStandard.Taxonomy` | The normative baseline vocabulary (value sets) + loader + alias/value resolution. Load via `SocialDanceVocabulary.LoadDefault()`. |
| `SocialDanceTaggingStandard.Id3` | ID3v2.4 binding (TagLibSharp): the `SdtsFile` gateway for a whole SDTS record, `Id3Tag` for the frames of an ID3 tag without TagLib types, low-level `ISdtsSource` over `TXXX` + `COMM` frames, and read-only `.wav` and `.aif`/`.aiff` files (`WavFile`, `AiffFile`). |
| `SocialDanceTaggingStandard.Mp4` | MP4 binding (TagLibSharp) for `.m4a`, `.m4b` and `.mp4`: `SdtsFile.OpenMp4`. |
| `SocialDanceTaggingStandard.Vorbis` | Vorbis comment binding (TagLibSharp) for `.opus`, `.ogg` and `.flac`: `SdtsFile.OpenOgg`, `SdtsFile.OpenFlac`. |
| `SocialDanceTaggingStandard.Files` | Opens any of these files by its extension: `SdtsFile.Open`, `SdtsFile.Edit`, `AudioFileFormats` (`Load` reports a missing, damaged or too slow file as a result, `OpenTagsOnly` skips the audio); `SdtsAudioDigest` hashes the audio without tags. |
| `SocialDanceTaggingStandard.MediaMonkey` | MediaMonkey 5 bridge: import / export / 3-way sync vs MediaMonkey's own columns, in MP3, MP4, Ogg and FLAC files. |

All target `net10.0`.

## Quick start

```bash
dotnet add package SocialDanceTaggingStandard.Taxonomy
```

```csharp
using SocialDanceTaggingStandard.Taxonomy;

var vocab  = SocialDanceVocabulary.LoadDefault();   // compiled-in baseline vocabulary: no catalog or network
var dances = vocab.Dances(PackIds.Swing);           // the swing pack's dance dimension
var lindy  = dances.Resolve("LH");                  // resolve a code or alias to its canonical term
Console.WriteLine(lindy?.Canonical);                // → "Lindy Hop"
```

`SongSelector` tells which dances a song suits, by the
[selection rules](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/docs/standard/spec.md#selection-rules) of the standard:

```csharp
using SocialDanceTaggingStandard.Taxonomy;
using SocialDanceTaggingStandard.Taxonomy.Selection;

var selector = new SongSelector(SocialDanceVocabulary.LoadDefault());
var song = new SongTags { Genres = ["Big Band"], RhythmicFeel = "Jazz Swing 8ths", Bpm = 200 };

foreach (var dance in selector.Dances)
{
    if (selector.Evaluate(dance, song)?.Group == SelectionGroup.Fits) Console.WriteLine(dance);
}
```

One gateway reads and writes every supported file; the program does not need to know its format:

```csharp
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Files;

using SdtsFile track = SdtsFile.Open(new FileInfo("track.flac"));   // or .mp3, .m4a, .m4b, .mp4, .opus, .ogg; .wav, .aif, .aiff read-only
track.Dances = ["Lindy Hop"];
track.Save();
```

`Open` is a C# 14 extension member. In an older language version write `SdtsFileFormatExtensions.Open(file)`.

A digest of the audio alone stays the same when the tags change, so it finds a file again after a retag:

```csharp
string? digest = SdtsAudioDigest.Compute(track.Container);   // "sha256:...", "sha256-packets:..." for Ogg; null if unknown
```

A library scan opens many files and must not stop at a damaged one:

```csharp
switch (AudioFileFormats.Default.Load(file, TimeSpan.FromSeconds(5)))
{
    case AudioOpenResult.Opened(var container):
        using (container) { /* read the tags */ }
        break;
    case AudioOpenResult.Damaged(_, var error):
        Console.WriteLine($"{file.Name}: {error.Message}");
        break;
}   // Unsupported, Missing and TimedOut are the other cases; a locked file still throws IOException
```

For tag read/write and sync against real files, see the
[usage scenarios](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/docs/standard/usage-scenarios.md)
and the runnable `dotnet/samples/SocialDanceTaggingStandard.Samples` project.

## Extending with private tags (downstream)

A downstream library (the reference implementation does this) can build on these packages and add its
**own private tags** while reusing every SDTS standard and the sync engine:

- **Private values in any frame**: read/write your own `TXXX` / `COMM` keys directly through
  `Id3UserTextSource` / `Id3CommentSource`. The standard owns the `SDTS_*` namespace and the mapped
  `Songs-DB_*` frames; keep private tags under your own prefix (the reference implementation uses `FS_*`).
  The engine only ever touches fields you map: unknown frames are never disturbed.
- **Private mirrored fields**: extend the MediaMonkey bridge with extra `FieldMirror` entries:

  ```csharp
  var extra = new[] { new FieldMirror(new FieldId("fs_energy"), new TagKey("FS_ENERGY"), new TagKey("Songs-DB_Custom2")) };
  using var mm = MediaMonkeyMirror.Open(path, additionalFields: extra);
  mm.Sync();   // the private field reconciles alongside the standard SDTS fields
  ```

  `MirrorMap.Compose` merges your fields with the standard map and rejects any colliding id / key.
- **Own formats and own record type**: `AudioFileFormats.Default.With([".wav"], …)` adds a container of yours, and
  `Open<TRecord>` / `Edit<TRecord>` open a file as your own class.
- **Custom value mapping**: supply an `IValueTranslator` for per-field translation (the seam where a
  taxonomy-backed translator plugs in).

## Mirroring

A field may mirror to **more than one** frame (`FieldMirror.MirrorKeys`): the first key is authoritative
for reads / change-detection, all keys receive writes on export, and secondaries are realigned on import
(e.g. `dances` → `Songs-DB_Occasion` + the legacy `MusicMatch_Situation`). A consumer can read canonical
values by field id (`ITagMirror.GetCanonical`), run idempotent, value-validating frame renames on load
(`MigrationRunner` / `FrameMigration`), and drive the Id3 sources over an **already-open** `TagLib.Id3v2.Tag`
(not just an `Id3File`) so its own save/locking machinery stays in control.

## License

Dual-licensed: library code is [**Apache-2.0**](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/LICENSE);
the specification, value registry, schemas, and conformance vectors are public domain under
[**CC0-1.0**](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/LICENSE-SPEC).

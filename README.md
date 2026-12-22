# SocialDanceTaggingStandard

[![CI](https://github.com/rokbjc/SocialDanceTaggingStandard/actions/workflows/ci.yml/badge.svg)](https://github.com/rokbjc/SocialDanceTaggingStandard/actions/workflows/ci.yml) [![Docs](https://img.shields.io/badge/docs-mkdocs--material-blue)](https://rokbjc.github.io/SocialDanceTaggingStandard/) [![Code: Apache-2.0](https://img.shields.io/badge/code-Apache--2.0-informational)](LICENSE) [![Spec: CC0-1.0](https://img.shields.io/badge/spec-CC0--1.0-informational)](LICENSE-SPEC)

**Which dance is this record for?** The Social-Dance Tagging Standard (SDTS) writes the answer into the music file:
the dance, the groove, the mood, the energy and the moment when the beat starts. It is made for DJs, teachers and
dancers, and this repository also holds its .NET library.

### 📖 [Open the documentation →](https://rokbjc.github.io/SocialDanceTaggingStandard/)

No programming needed. Look up a dance and hear what its music is about:

| | |
|---|---|
| 💃 [**Dances**](https://rokbjc.github.io/SocialDanceTaggingStandard/model/vocabulary/dances/) | [Lindy Hop](https://rokbjc.github.io/SocialDanceTaggingStandard/model/dances/lindy-hop/), [Blues](https://rokbjc.github.io/SocialDanceTaggingStandard/model/dances/blues/), [Tango](https://rokbjc.github.io/SocialDanceTaggingStandard/model/dances/tango-argentino/), [Salsa](https://rokbjc.github.io/SocialDanceTaggingStandard/model/dances/salsa/), [West Coast Swing](https://rokbjc.github.io/SocialDanceTaggingStandard/model/dances/west-coast-swing/) and 40 more: video, what to listen for, tempo, typical recordings |
| 🥁 [**Rhythmic feels**](https://rokbjc.github.io/SocialDanceTaggingStandard/model/vocabulary/rhythmic_feel/) | 46 grooves that you can see, play and slow down, each with a recording |
| 🏷️ [**Tag fields**](https://rokbjc.github.io/SocialDanceTaggingStandard/standard/fields/) | what you can write about a track, with every allowed value |

## The problem

A dance DJ needs to know *what a track is for*, not just what genre it is. Normal tags can't say that.

| | Ordinary tags | With SDTS |
|---|---|---|
| Genre | `Misc` | `Swing` |
| Dance | | `Lindy Hop` |
| Rhythmic feel | | `Jump Shuffle` |
| Mood | | `Joyful; Playful` |
| Energy (1–10) | | `8` |
| Intro until the groove starts | | `12000` ms |

*(Invented example track.)*

### Same tempo, different groove

Two tracks at the same tempo can suit different dances. The *rhythmic feel* tells them apart. Orange strokes make the
feel, gray ones accompany it; select a picture to hear it.

| [Straight 4](https://rokbjc.github.io/SocialDanceTaggingStandard/model/feels/straight-4/) | [Shuffle](https://rokbjc.github.io/SocialDanceTaggingStandard/model/feels/shuffle/) | [Jump Shuffle](https://rokbjc.github.io/SocialDanceTaggingStandard/model/feels/jump-shuffle/) |
|---|---|---|
| [![Pattern of Straight 4](docs/images/feels/straight-4.svg)](https://rokbjc.github.io/SocialDanceTaggingStandard/model/feels/straight-4/) | [![Pattern of Shuffle](docs/images/feels/shuffle.svg)](https://rokbjc.github.io/SocialDanceTaggingStandard/model/feels/shuffle/) | [![Pattern of Jump Shuffle](docs/images/feels/jump-shuffle.svg)](https://rokbjc.github.io/SocialDanceTaggingStandard/model/feels/jump-shuffle/) |

## How it fits together

```mermaid
flowchart LR
    T["Taxonomy<br/>dances, moods, feels<br/>(format-neutral)"] --> B["Binding<br/>ID3v2.4 (MP3), MP4,<br/>Vorbis comments (Opus, Ogg)"]
    B --> F["Tags in your audio files"]
    F <--> S["Sync<br/>MediaMonkey and other tools"]
```

> [!NOTE]
> **Early: seeking feedback.** SDTS is a **draft standard** (spec `0.3.0-draft`, pre-1.0) published for
> review: the field set and vocabulary may still change before the first stable release. Feedback is very
> welcome: open an [issue](https://github.com/rokbjc/SocialDanceTaggingStandard/issues) or start a
> [discussion](https://github.com/rokbjc/SocialDanceTaggingStandard/discussions). The NuGet packages are **not published yet**;
> they will be if the standard finds an audience. Until then, build from source.

## 💬 Tell us how you tag

The standard improves with real practice. If you DJ or teach social dance, tell us which properties you
tag, which values you use, and what you cannot say yet: start a thread in
[**How do you tag?**](https://github.com/rokbjc/SocialDanceTaggingStandard/discussions/categories/how-do-you-tag).
A missing dance, mood or field can also go in as an [issue](https://github.com/rokbjc/SocialDanceTaggingStandard/issues/new/choose).

## Two layers (a binding model)

1. **Taxonomy (format-neutral)**: what dances and per-track dimensions exist, and the rules for them.
   Split across two dependency-light packages: the `SocialDanceTaggingStandard` core (the standard surface + the
   `Sync/` reconcile engine, no value data) and `SocialDanceTaggingStandard.Taxonomy` (the normative baseline
   vocabulary + loader + alias/value resolution). The values are hand-maintained in `data/vocabulary/`,
   edited directly via PR.
2. **Serialization bindings**: how that taxonomy maps to a concrete tag container: **ID3v2.4** for MP3
   (`SocialDanceTaggingStandard.Id3`), **MP4** for `.m4a` (`.Mp4`) and **Vorbis comments** for `.opus`, `.ogg` and
   `.flac` (`.Vorbis`); `.Files` opens any of them by file extension. The `SdtsFile` typed gateway reads/writes a whole SDTS record in one open→save cycle on each of
   them. The field names are the same in every container (`TXXX:X` = Vorbis `X` = MP4
   `----:com.apple.iTunes:X`).

## Quick start

The packages are not on NuGet yet, so reference the project from a clone:

```bash
git clone https://github.com/rokbjc/SocialDanceTaggingStandard.git
dotnet add reference SocialDanceTaggingStandard/dotnet/src/SocialDanceTaggingStandard.Taxonomy
```

```csharp
using SocialDanceTaggingStandard.Taxonomy;

var vocab  = SocialDanceVocabulary.LoadDefault();   // compiled-in baseline vocabulary: no file I/O or network needed
var dances = vocab.Dances(PackIds.Swing);            // the swing pack's dance dimension
var lindy  = dances.Resolve("LH");                   // resolve a code or alias to its canonical term
Console.WriteLine(lindy?.Canonical);                 // → "Lindy Hop"
```

From here: validate a value (`dimension.Contains`), normalize a list to canonical terms
(`dimension.Normalize`), or read a term's display metadata (`term.Display`). For tag read/write and
sync against real files, see the [usage scenarios](docs/standard/usage-scenarios.md).

## Layout & packages

.NET lives under `dotnet/`: multi-language by design: future reference implementations go in
sibling `js/`, … folders, and the spec stays language-neutral. Folder, `.csproj`, assembly, namespace and package id all use the same name (`SocialDanceTaggingStandard.*`).

| Package | Namespace | Role |
|---|---|---|
| `SocialDanceTaggingStandard` | `SocialDanceTaggingStandard` | format-neutral SDTS model + the `Sync/` reconcile engine. No taxonomy values, no container deps. |
| `SocialDanceTaggingStandard.Taxonomy` | `SocialDanceTaggingStandard.Taxonomy` | the normative baseline vocabulary (value sets) + loader + alias/value resolution. The only package with a YAML dependency; load via `SocialDanceVocabulary.LoadDefault()`. |
| `SocialDanceTaggingStandard.Id3` | `SocialDanceTaggingStandard.Id3` | ID3v2.4 binding (TagLibSharp). The `SdtsFile` typed gateway reads/writes a whole SDTS record (SDTS TXXX fields + standard frames + audio + arbitrary TXXX) without naming a TagLib type; `Id3Tag` reads and writes the frames of an ID3 tag, also without TagLib types; low-level `ISdtsSource` frame sources remain for advanced use. Opens `.wav` and `.aif`/`.aiff` files read-only (`WavFile`, `AiffFile`). |
| `SocialDanceTaggingStandard.Mp4` | `SocialDanceTaggingStandard.Mp4` | MP4 binding (TagLibSharp) for `.m4a`, `.m4b` and `.mp4`: `SdtsFile.OpenMp4`. Fragmented files are written with their fragment offsets moved. |
| `SocialDanceTaggingStandard.Vorbis` | `SocialDanceTaggingStandard.Vorbis` | Vorbis comment binding (TagLibSharp) for `.opus`, `.ogg` and `.flac`: `SdtsFile.OpenOgg`, `SdtsFile.OpenFlac`. |
| `SocialDanceTaggingStandard.Files` | `SocialDanceTaggingStandard.Files` | opens any of these files without naming its format: `SdtsFile.Open`, `SdtsFile.Edit`, and `AudioFileFormats`, to which a consumer adds its own formats (read-write or read-only) and record type; `AudioFileFormats.Load` reports a missing, damaged or too slow file as a result instead of an exception; `SdtsAudioDigest` hashes the audio without tags. |
| `SocialDanceTaggingStandard.MediaMonkey` | `SocialDanceTaggingStandard.MediaMonkey` | MediaMonkey 5 bridge: import / export / 3-way sync vs MediaMonkey's own columns, in MP3 (`COMM:Songs-DB_*`), MP4, Ogg and FLAC files |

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

## Documentation

Two doors: full index in [`docs/README.md`](docs/README.md).

**Dances and music** (DJs, dancers, domain experts):
- [Dances and music](docs/model/index.md): the questions the standard answers about a track, and the way to every dance and rhythm.
- [Vocabulary](docs/model/vocabulary/README.md): every value, from [dances](docs/model/vocabulary/dances/index.md) and [rhythmic feels](docs/model/vocabulary/rhythmic_feel/index.md) to moods and genres.
- [Field reference](docs/standard/fields/README.md): one page per field, with its values.

**Build with it** (developers):
- [Usage scenarios](docs/standard/usage-scenarios.md): end-to-end uses with runnable code.
- [Sync strategy](docs/sync/sync-strategy.md) · [tool comparison](docs/sync/tool-comparison.md): making the tags usable in, and synced with, other software.
- [StableHash](docs/standard/stable-hash.md) · [field rationale](docs/standard/field-rationale.md): why each field exists, its provenance and demand.

**The definition:** [`docs/standard/spec.md`](docs/standard/spec.md) (the formal standard) · [`data/fields.yaml`](data/fields.yaml) (field registry) · [`data/vocabulary/`](data/vocabulary/README.md) (value sets).

### Preview the docs locally

The documentation site (MkDocs Material) is built from `docs/` and published from `main`. To browse it on
your machine, with live reload on every edit (Python 3.12+):

```bash
python -m pip install -r requirements-docs.txt
python -m mkdocs serve
```

Then open <http://127.0.0.1:8000>. The same build runs in CI as `python -m mkdocs build --strict`, which fails
on broken links and orphaned pages: run it before opening a pull request.

The field reference and the vocabulary pages are generated: edit `data/fields.yaml` or `data/vocabulary/`,
then run `python scripts/gen_field_docs.py`, `python scripts/gen_vocab_docs.py`, `python scripts/gen_start_page.py`,
`python scripts/gen_dance_pages.py` and `python scripts/gen_feel_pages.py` instead of editing the generated Markdown.
The pages of the rhythmic feels play their pattern only on the built site; GitHub shows a picture of it.

## Frame naming

SDTS fields that no standard tag covers are stored under a portable, uppercase name: ID3 `TXXX:SDTS_*`
(e.g. `SDTS_DANCES`, `SDTS_THEME`), Vorbis `SDTS_*`, MP4 `----:com.apple.iTunes:SDTS_*`. Fields with a standard
home keep it (genre → `TCON`, mood → `TMOO`, BPM → `TBPM`, rating → `POPM`). The `COMM:Songs-DB_*` frames
that MediaMonkey uses are read and synced, not renamed. The per-field mapping is in the
[field reference](docs/standard/fields/README.md).

## Status

**Working today:**
- **Baseline vocabulary + loader** (`…Taxonomy`): the value sets are compiled into C# (`BaselineVocabulary.g.cs`);
  `SocialDanceVocabulary.LoadDefault()` builds them with alias/value resolution, validation, and per-term display metadata.
- **Value translation**: `TaxonomyValueTranslator` (an `IValueTranslator`) maps mirror ⇄ canonical
  (e.g. `LH` ⇄ `Lindy Hop`), backed by that vocabulary. (`IdentityValueTranslator` remains the no-op default
  for consumers that want raw strings.)
- **Sync core** (`SocialDanceTaggingStandard`, namespace `…Sync`): a *value-agnostic* 3-way reconcile engine
  (`MirrorSyncEngine` / `TagMirror`) with per-field baseline change-detection, conflict resolution
  (`ReportOnly` / `PreferCanonical` / `PreferMirror`), and direction / write-through policies.
- **Whole-record ID3 binding** (`…Id3`, TagLibSharp): the `SdtsFile` typed gateway reads/writes a
  complete SDTS record (SDTS `TXXX` fields + standard TCON/TMOO/TBPM/POPM frames + audio properties +
  arbitrary TXXX) in one open→save cycle, without a consumer naming any `TagLib` type; the low-level
  `ISdtsSource` frame sources (TXXX + COMM) remain for advanced use. Plus the **MediaMonkey bridge**
  (`…MediaMonkey`, import / export / sync vs `COMM:Songs-DB_*`).

A field may mirror to **more than one** frame (`FieldMirror.MirrorKeys`): the first key is authoritative
for reads / change-detection, all keys receive writes on export, and secondaries are realigned on import
(e.g. `dances` → `Songs-DB_Occasion` + the legacy `MusicMatch_Situation`). A consumer can read canonical
values by field id (`ITagMirror.GetCanonical`), run idempotent, value-validating frame renames on load
(`MigrationRunner` / `FrameMigration`), and drive the Id3 sources over an **already-open** `TagLib.Id3v2.Tag`
(not just an `Id3File`) so its own save/locking machinery stays in control.

All build on `net10.0` and are covered by .NET (xUnit) tests, including the
language-neutral conformance vectors in [`conformance/`](conformance/): the cross-language contract any
future port must satisfy.

## Non-goals & roadmap

**Out of portable scope (deliberately):** DJ cue points / beat grids and library play-statistics (tool-DB
territory, not file tags); per-scene tags (the field *shapes* generalize; values are owned by the SDTS baseline vocabulary per dance);
the private `FS_*` audio-analysis caches (they live in the reference implementation, not the standard).

**Roadmap:** the `niche` dance pack (built when a consumer needs it) · promoting `proposed` fields to `active` as they are
validated and written to disk.

## License

**Dual-licensed:**
- **Specification, value registry, schemas, and conformance vectors** (`docs/`, `data/`, `conformance/`,
  `schemas/`): public domain under [**CC0-1.0**](LICENSE-SPEC), so the standard can be embedded and
  re-implemented freely.
- **Library code and build tooling** (`dotnet/`, `scripts/`, future ports): [**Apache-2.0**](LICENSE).

See [`CONTRIBUTING.md`](CONTRIBUTING.md) for how to propose changes (minimal fixes vs. taxonomy) and
[`GOVERNANCE.md`](GOVERNANCE.md) for how decisions are made.

<a href="https://buymeacoffee.com/rokbjc"><img src="https://cdn.buymeacoffee.com/buttons/v2/default-yellow.png" alt="Buy me a coffee" height="48"></a>

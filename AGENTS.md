# SocialDanceTaggingStandard

The Social-Dance Tagging Standard (SDTS): a tag standard for social/partner-dance DJ music libraries
(swing and blues first) and its .NET reference implementation. Spec and data are CC0 (`LICENSE-SPEC`),
code is Apache-2.0 (`LICENSE`).

## Commands

```bash
cd dotnet && dotnet build SocialDanceTaggingStandard.slnx -c Release   # release gate: 0 warnings
cd dotnet && dotnet test SocialDanceTaggingStandard.slnx
dotnet format dotnet/SocialDanceTaggingStandard.slnx --verify-no-changes
python scripts/validate_data.py                  # data/ against schemas/ + vocabulary cross-checks
python scripts/gen_field_docs.py                 # data/fields.yaml -> docs/standard/fields/ + docs/images/scales/ + docs/images/one-field.svg
python scripts/gen_vocab_docs.py                 # data/vocabulary/ + origins.yaml + dance-pages.yaml + feel-pages.yaml -> docs/model/vocabulary/ + docs/javascripts/sdts-relations.json + BaselineVocabulary.g.cs
python scripts/gen_start_page.py                # data/example-tracks.yaml + fields + vocabulary -> docs/README.md (marked parts), docs/images/, docs/model/typical-tracks.md
python scripts/gen_dance_pages.py               # data/dance-pages.yaml + dance-links.yaml + dance-evenings.yaml + dance-contests.yaml + origins.yaml + example tracks + vocabulary -> docs/model/dances/ + docs/model/social-and-contests.md (marked parts)
python scripts/gen_feel_pages.py                # data/feel-pages.yaml + vocabulary -> docs/model/feels/ + docs/images/feels/
python scripts/gen_conformance_vectors.py        # data/field-constraints.yaml -> conformance/vectors/validation/
python scripts/gen_ids.py                        # data/fields.yaml -> dotnet/src/*/Generated/*.g.cs
python scripts/gen_overlay_schema.py             # schemas/sdvo.schema.json.in -> schemas/sdvo.schema.json + SdvoFormat.g.cs
python -m mkdocs build --strict                  # needs requirements-docs.txt
dotnet run --project dotnet/samples/SocialDanceTaggingStandard.Samples
```

## Generated output

After an edit under `data/` or to `schemas/sdvo.schema.json.in`, run all eight generators and commit their
output. `.github/workflows/ci.yml` regenerates and fails on `git diff`. Never hand-edit generated output:
`docs/standard/fields/`, `docs/model/vocabulary/`, `docs/model/dances/`, `docs/model/feels/`, `docs/images/`, `docs/audio/instruments/`, `docs/javascripts/sdts-relations.json`,
the marked parts of `docs/README.md`,
`conformance/vectors/validation/`,
`schemas/sdvo.schema.json`, `dotnet/src/*/Generated/`.

A value with a YAML source is generated, never hand-written: extend `scripts/gen_ids.py` or
`scripts/gen_*_docs.py`. Hand-write only what has no YAML source (example:
`MediaMonkeyFrames.MusicMatchSituation`).

## Map

| Path | Content |
|---|---|
| `data/fields.yaml` | field registry: schema, bindings, field `status`, spec `version` |
| `data/vocabulary/` | hand-maintained values: `core/` = music dimensions, `packs/<name>/` = dances of one family, `manifest.yaml` = index. Rules: `data/vocabulary/README.md` |
| `data/genre-pages.yaml` | which families of genres share a page of the documentation; presentation only |
| `docs/audio/instruments/` | the sounds of the rhythm player and their `index.json`, made by hand with `node scripts/rhythm-sounds.mts` (Node 24, ffmpeg, network) from CC0 recordings; not part of CI |
| `data/line-up-pages.yaml` | which line-ups share a page of the documentation, and the videos of each with the reason for the choice; informative. Rules: the head of the file, `scripts/_line_ups.py` |
| `data/dance-evenings.yaml` | at which kinds of event a dance is danced, with a source for each; informative. Rules: the head of the file |
| `data/dance-contests.yaml` | how contests in a dance differ from a social evening, with a source for each; informative. Rules: the head of the file, `scripts/_contests.py` |
| `data/origins.yaml` | how a dance or a genre came about, with sources; informative. Rules: the head of the file, `schemas/origins.schema.json`, `scripts/_origins.py` |
| `docs/standard/spec.md` | the spec; normative rules are in §Conformance |
| `requirements/` | `standard.md` (STD-*), `library.md` (LIB-* and the public-release checklist) |
| `conformance/vectors/` | language-neutral vectors that the .NET tests reproduce |
| `schemas/` | JSON Schemas for the data, overlay and profile files |
| `scripts/` | Python generators and `validate_data.py` |
| `dotnet/src/SocialDanceTaggingStandard` | `SocialDanceTaggingStandard`: format-neutral model, `Containers/` container contract (`ISdtsContainer`, the `SdtsFile` gateway, `SourceKey`, `FieldSources`), `Sync/` mirror engine, `Validation/`, `Gates/`. No container dependency, no YAML dependency |
| `dotnet/src/SocialDanceTaggingStandard.Taxonomy` | `SocialDanceTaggingStandard.Taxonomy`: compiled-in baseline vocabulary, alias and value resolution, overlays and profiles, path ingest. The only package that references YamlDotNet |
| `dotnet/src/SocialDanceTaggingStandard.Id3` | `SocialDanceTaggingStandard.Id3`: ID3v2.4 binding over TagLibSharp (`Id3File`, `SdtsFile.OpenId3`); the `SdtsFile` gateway exposes no TagLib type, while `Id3File.Tag`, the constructors of `Id3Tag`, `Id3CommentSource` and `Id3UserTextSource` and the extension blocks over TagLib types (`Id3TaxonomyExtensions`, `LegacyId3TextExtensions`, `MusicianCreditSaveExtensions`) do; `Id3Tag` edits ID3 frames without TagLib types; `WavFile` and `AiffFile` open WAV and AIFF read-only through their ID3 chunk |
| `dotnet/src/SocialDanceTaggingStandard.Mp4` | `SocialDanceTaggingStandard.Mp4`: MP4 binding over TagLibSharp (`Mp4File`, `SdtsFile.OpenMp4`) |
| `dotnet/src/SocialDanceTaggingStandard.Vorbis` | `SocialDanceTaggingStandard.Vorbis`: Vorbis comment binding over TagLibSharp for `.opus`, `.ogg` and `.flac` (`OggFile`, `FlacFile`, `SdtsFile.OpenOgg`, `SdtsFile.OpenFlac`) |
| `dotnet/src/SocialDanceTaggingStandard.Files` | `SocialDanceTaggingStandard.Files`: opens a file by its extension (`SdtsFile.Open`, `AudioFileFormats`, extensible with a consumer's read-write or read-only formats and record type; `Load` returns an `AudioOpenResult` within a parse budget), and `SdtsAudioDigest`. The only package that references all bindings |
| `dotnet/src/SocialDanceTaggingStandard.MediaMonkey` | `SocialDanceTaggingStandard.MediaMonkey`: mirror of SDTS fields to MediaMonkey's columns (`COMM:Songs-DB_*` in MP3, `CUSTOMn` and `OCCASION` in MP4, Ogg and FLAC) |
| `dotnet/src/Shared` | internal helpers compiled into `.Mp4` and `.Vorbis`, the files listed in `SocialDanceTaggingStandard.Id3.csproj` also into `.Id3`, and `MultiValueText.cs` also into the core, so it must stay free of TagLib; not a project |
| `dotnet/tests` | xUnit test projects and `SocialDanceTaggingStandard.TestKit`; `SocialDanceTaggingStandard.ConsumerTests` has no TagLibSharp reference, so what compiles there needs no TagLib type; `SocialDanceTaggingStandard.ContainerOnlyTests` references only the core, `.Files` and `.MediaMonkey`, and a metadata scan proves it names no `.Id3`, `.Mp4` or `.Vorbis` type |
| `dotnet/samples` | `SocialDanceTaggingStandard.Samples` (usage scenarios), `SocialDanceTaggingStandard.ConsumerProbe` (compiles only if a consumer needs no TagLib type) |

A new dance pack is a directory `data/vocabulary/packs/<name>/` listed in `manifest.yaml`.

## Frozen identities

- Package ids and namespaces: `SocialDanceTaggingStandard`, `SocialDanceTaggingStandard.Taxonomy`, `SocialDanceTaggingStandard.Id3`,
  `SocialDanceTaggingStandard.Mp4`, `SocialDanceTaggingStandard.Vorbis`, `SocialDanceTaggingStandard.Files`,
  `SocialDanceTaggingStandard.MediaMonkey`. Folder and `.csproj` names match the package ids.
- The standard owns the name space `TXXX:SDTS_*`. One name serves three containers: ID3 `TXXX:SDTS_X`,
  Vorbis `SDTS_X`, MP4 `----:com.apple.iTunes:SDTS_X`.
- A concept with a real standard frame (TCON, TMOO, TBPM, POPM) is stored in that frame; `data/fields.yaml`
  defines no `SDTS_*` copy for it.
- Legacy on-disk frames are never renamed: `COMM:Songs-DB_*` and `TXXX:Quality`
  (`dotnet/src/SocialDanceTaggingStandard.MediaMonkey/Generated/MmColumns.g.cs`), `MusicMatch_Situation` and the sync-state key
  `SDTS_MM5_SYNC` (`dotnet/src/SocialDanceTaggingStandard.MediaMonkey/MediaMonkeyFrames.cs`).
- `FS_*` are private frames of the consumers, listed with their older names (`SG_*`, `SB-*`) in `data/fields.yaml`
  under `reference_impl_private`; this repository does not write them. Their owner may rename them by the
  Private frames rule (`docs/standard/spec.md` §Conformance).
- The multi-value delimiter is `"; "`. A time value is an integer number of milliseconds.
- A writer must not emit an `SDTS_*` tag of a field whose `status` is `proposed` (`docs/standard/spec.md` §Conformance levels).
- Two independent version streams (`docs/standard/versioning.md`): the spec version is `version` in
  `data/fields.yaml` (also the `sdts_version` stamp and every vector's `suite_version`); the package
  version is `<Version>` in `dotnet/Directory.Build.props`.
- Requirement ids (`STD-F-NN`, `STD-N-NN`, `LIB-F-NN`, `LIB-N-NN`) are never renumbered.
- A requirement added to `requirements/*.md` gets a ledger row in `docs/status/standard.yaml` or
  `docs/status/library.yaml` in the same change.

## Terms

| Term | Meaning |
|---|---|
| binding | mapping of the format-neutral taxonomy to one tag container (ID3, MP4, Vorbis comments) |
| canonical, mirror | in `Sync/`: the authoritative storage location of a field, and a second location kept in sync with it (for example a MediaMonkey column) |
| pack | the dance values of one dance family; an implementation may enable a subset |
| baseline | the vocabulary compiled into `SocialDanceTaggingStandard.Taxonomy` |
| overlay | one user's changes to the baseline, stored in a `.sdvo.yaml` file |
| profile | an overlay plus read-time rules (`docs/standard/profile.md`) |

## Code rules

- No em dash (U+2014) in a tracked file, generated output included: use a comma, a colon or a new sentence. A CI step
  greps for it. The only exception is the root `.editorconfig`, a copy of a shared file.
- Each kind of id has its own type (`FieldId`, `TagKey`, `Id3FrameId`, `Id3UserTextDescription`,
  `Id3CommentDescription`, `DimensionId`, `PackId`); a `FieldId` is not assignable where an `Id3FrameId` is
  expected. A bare literal such as `"COMM"` or `"Songs-DB_Custom7"` at a call site is a defect.
- The container packages (`.Id3`, `.Mp4`, `.Vorbis`) contain no MediaMonkey identifier in executable code; those live in
  `dotnet/src/SocialDanceTaggingStandard.MediaMonkey` (LIB-F-10).
- A change of the public API is recorded in the project's `PublicAPI.Unshipped.txt` (a removed member as
  `*REMOVED*<line>`); a release moves the lines to `PublicAPI.Shipped.txt`.
- A path that the code opens, reads or writes is a `FileInfo` or `DirectoryInfo` in the public API, not a `string`. A path
  pattern that is only parsed (`PathIngest`, `PathParser`) stays a `string`: `FileInfo` would resolve it against the
  current directory.
- Consumers use the published packages, so a breaking API change reaches them with the next release. Concurrent builds of one checkout share `bin/` and `obj/` unless they pass
  `-p:SdtsArtifactsPath=<dir>` (`dotnet/Directory.Build.props`).
- The root `.editorconfig` is the shared editor configuration; `dotnet/.editorconfig` adds analyzer
  severities for `dotnet/`.
- Code, comments and commit messages are in English. Comments are the exception: write one only where the
  code cannot say it.
- Defensive input handling and explicit error handling are required; a build produces 0 warnings.

## Deviations from common defaults

- `LangVersion` stays `14.0`: the repository builds with the .NET 10 SDK, and C# 15 needs the .NET 11 SDK.
- The tests use plain xUnit `Assert` and no assertion library, to keep the repository free of an extra test
  dependency.

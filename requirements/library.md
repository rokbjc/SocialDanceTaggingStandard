# Requirements: the .NET reference library

SRS for the **`SocialDanceTaggingStandard.*`** packages: the reference implementation of the SDTS
standard. Requirement keywords are **MUST / SHOULD / MAY** per RFC 2119. See [`README.md`](README.md)
for conventions and [`standard.md`](standard.md) for the standard these implement.

## 1. Scope

Seven packages, layered so value data and container deps do not bleed across the standard surface:

- **`SocialDanceTaggingStandard`** (core): the format-neutral model, the container contract (`Containers/`: `ISdtsContainer`, the `SdtsFile` gateway) + the `Sync/` mirror engine. No taxonomy values, no container deps.
- **`SocialDanceTaggingStandard.Taxonomy`**: the baseline vocabulary (compiled C#) + loader + alias/value resolution. The only package with a YAML dependency (now only for runtime overlays + the drift-gate).
- **`SocialDanceTaggingStandard.Id3`**: the portable ID3v2.4 binding (TagLibSharp): standard frames + the `TXXX:SDTS_*` surface.
- **`SocialDanceTaggingStandard.Mp4`**: the MP4 binding (TagLibSharp) for `.m4a`, `.m4b` and `.mp4`, behind the same `SdtsFile` gateway.
- **`SocialDanceTaggingStandard.Vorbis`**: the Vorbis comment binding (TagLibSharp) for `.opus`, `.ogg` and `.flac`, behind the same `SdtsFile` gateway.
- **`SocialDanceTaggingStandard.Files`**: opens any supported file by its extension; a consumer adds its own formats and record type.
- **`SocialDanceTaggingStandard.MediaMonkey`**: the MM5 bridge: import/export/3-way sync against MediaMonkey's columns (`COMM:Songs-DB_*` in MP3, `CUSTOMn`/`OCCASION`/… in MP4 and Ogg).

The primary consumer is **the reference-implementation DJ app**; "fit for the consumer" is a first-class acceptance target.

## 2. Functional requirements

| ID | Pri | Requirement | Acceptance criterion (verified by) |
|---|---|---|---|
| LIB-F-01 | MUST | The library loads the baseline vocabulary from compiled-in generated C# via `SocialDanceVocabulary.LoadDefault()` with **no network and no external-data access** at runtime. | A test loads the vocabulary offline and finds the expected dimensions/packs. *(Taxonomy tests)* |
| LIB-F-02 | MUST | A dimension resolves an alias or display code to its canonical term, validates membership, and normalises a multi-value list (alias→canonical, dedup, parent/child hierarchy collapse). | `Dimension.Resolve/Contains/Normalize` tests, incl. dance grade/`?` marker stripping. |
| LIB-F-03 | MUST | Every kind of identifier (field id, frame id, frame description, language, vocabulary code per dimension) is a distinct strong type, not a bare string; the literal values are defined once and generated from the YAML. | Build compiles with the typed ids; `git grep` finds no magic-string id literals at call sites in `.Id3`/`.MediaMonkey`. *(code-review gate)* |
| LIB-F-04 | MUST | The `.Id3` binding reads and writes the portable surface, genres (TCON), moods (TMOO), the canonical user comment, and `TXXX:SDTS_*` descriptions, via typed accessors. | `Id3TaxonomyExtensions` read/write round-trip tests. |
| LIB-F-05 | MUST | The `.MediaMonkey` bridge imports/exports/3-way-syncs the SDTS fields against the legacy `COMM:Songs-DB_*` columns, preserving values MediaMonkey wrote. | `.MediaMonkey` accessor + mirror tests; the consumer's `Audio.Tests` round-trip. |
| LIB-F-06 | MUST | The Sync engine performs a value-agnostic 3-way reconcile with per-field baseline change-detection and configurable conflict resolution (`ReportOnly` / `PreferCanonical` / `PreferMirror`) and direction/write-through policy. | `TagMirror` / `MirrorSyncEngine` tests covering each conflict mode + baseline change-detection. |
| LIB-F-07 | MUST | A downstream consumer can add its **own private fields** (extra `FieldMirror` rows via `MirrorMap.Compose`) and supply a custom `IValueTranslator`, and the engine never disturbs frames it was not mapped to. | `MirrorMap.Compose` rejects colliding id/key; an unmapped-frame-untouched test; the consumer's `FS_*` private tags survive a sync. |
| LIB-F-08 | MUST | The typed id/value members and the per-dimension term catalogs are **generated from the YAML** sources (`data/fields.yaml`, `data/vocabulary/`); no hand-maintained mirror of that data exists. | `scripts/gen_ids.py` + `gen_vocab_docs.py` regenerate byte-identically; the CI in-sync gate diffs `dotnet/src/*/Generated`. |
| LIB-F-09 | MUST | The reference library reproduces the standard's conformance vectors. | The test suite consumes `conformance/vectors/` and asserts the expected output. |
| LIB-F-10 | MUST NOT | The portable `.Id3`, `.Mp4` and `.Vorbis` packages contain no MediaMonkey/MM5-specific identifiers in executable code (those live in `.MediaMonkey`). | `git grep` of these packages finds `Songs-DB_`/`MusicMatch_`/MM5 frames only in doc-comments. *(code-review gate)* |
| LIB-F-11 | SHOULD | The library projects SDTS field values from a track's filename/path per a profile's `from_path` rules as a **read-only, pure** function (no I/O beyond the input string), reusing the `IngestMapper` map stage, and returns the unmapped-token report. | `PathParser`/`PathIngest` unit tests + the path-ingest conformance vector. |
| LIB-F-12 | MUST | The `.Id3` binding opens a **whole-record gateway** (`SdtsFile`, in the core since LIB-F-27) that reads/writes a complete SDTS record, SDTS `TXXX` fields + standard frames + audio properties + arbitrary TXXX, in one open→save cycle via typed per-field accessors, **without a consumer naming any `TagLib` type**. | `SdtsFileTests` round-trip; a consumer referencing only `SocialDanceTaggingStandard.Id3` (`SocialDanceTaggingStandard.ConsumerProbe`) compiles naming no `TagLib` type. |
| LIB-F-13 | MUST | The `.Mp4` binding reads and writes a complete SDTS record through `SdtsFile`: each field in its one home atom as one `data` atom, several `data` atoms read as further values, every foreign atom and the audio unchanged, and no `TagLib` type in its public API. A fragmented file is written with its absolute fragment offsets (`tfhd`, `tfra`) moved, or refused unchanged; the only other outcome, `InvalidOperationException` after TagLib changed a top-level box other than the movie box, is not known to be reachable with TagLib# 2.3.0 for a layout the checks accept. | `Mp4FileTests`, `Mp4FragmentedSaveTests`; `ConsumerProbe` compiles naming no `TagLib` type. |
| LIB-F-14 | MUST | The `.Vorbis` binding reads and writes a complete SDTS record in `.opus` and `.ogg` files through `SdtsFile`: `ARTIST`/`ALBUMARTIST`/`GENRE`/`MOOD` and the other multi-value standard fields as repeated fields, an `SDTS_*` value as one field, both forms accepted on read, the audio unchanged, the value of every foreign field unchanged (a field keeps its place, the spelling of its name and an empty value; a new field is written in upper case, LIB-F-34), and no `TagLib` type in its public API. | `OggFileTests`; `ConsumerProbe` compiles naming no `TagLib` type. |
| LIB-F-15 | MUST | `MediaMonkeyMirror` syncs the same SDTS fields with MediaMonkey's columns in MP4 and Ogg files as in MP3 files, under the column names MediaMonkey reads there. | `MediaMonkeyNamedColumnTests`. |
| LIB-F-16 | MUST | Every container reads and writes musician credits, production credits, composers, lyricists and labels through `ISdtsContainer`, and saving an MP3 file never loses a musician credit. | `MusicianCreditSaveTests`, `Mp4FileTests`, `OggFileTests`. |
| LIB-F-17 | MUST | A consumer opens, edits and saves any supported file without naming its format, and adds its own formats and its own record type without changing the library or affecting other users of it. | `AudioFileFormatsTests`. |
| LIB-F-18 | MUST | The `.Vorbis` binding reads and writes a complete SDTS record in `.flac` files as in `.ogg` files; audio, pictures and every foreign metadata block stay unchanged. | `FlacFileTests`. |
| LIB-F-19 | MUST | A consumer gets the audio byte range and a read-only stream of the audio of an opened MP3, MP4, FLAC or Ogg file (`ISdtsAudioData`), and an audio digest that a tag-only change leaves unchanged (`SdtsAudioDigest`), without naming a `TagLib` type. When the audio cannot be told apart from the metadata, range, stream and digest are unknown (null), never the whole file in place of the audio; an MP3 without any tag is all audio, so its range is the whole file. | `SdtsAudioDigestTests` (incl. equality with the consumer's own digest, `ConsumerAudioDigest`), `SdtsAudioRangeTests`. |
| LIB-F-20 | MUST | `.wav` and `.aif`/`.aiff` files open read-only through `AudioFileFormats.Default` (`WavFile`, `AiffFile`): the tag of the ID3 chunk, in WAV with the RIFF `INFO` values where it leaves a field empty, the audio properties, and the audio range and digest (`sha256-data:` over the WAV `data` payload, `sha256:` over the AIFF sound data). `Edit` refuses a read-only format before it opens the file, and `Save` throws. A damaged or missing format or sound chunk leaves the properties or the range unknown, but the file opens. | `WavFileTests`, `AiffFileTests`, `ReadOnlyFormatTests`. |
| LIB-F-21 | MUST | Every container reports the stream facts of its audio (`ISdtsStreamFacts`): codec, container, channels, bits per sample of a lossless codec, and a description, without naming a `TagLib` type; a codec it cannot tell is `Unknown`, never a guess from the file extension. | `StreamFactsTests`, `Mp4KeyLyricsAndFactsTests`, `VorbisKeyLyricsAndFactsTests`. |
| LIB-F-22 | MUST | A consumer reads, writes, copies and removes the frames of an ID3v2 tag (text, `TXXX`, `COMM`, `USLT`, `PRIV`, `POPM`) through `Id3Tag` and `ISdtsId3Tagged` in MP3, WAV, AIFF and FLAC files, with the taxonomy accessors of `Id3TaxonomyExtensions` as `Id3Tag` members, without referencing TagLibSharp. | `Id3TagTests`, `Id3FallbackTagTests`; `ConsumerTests` (`Id3FramesWithoutTagLibTests`) compiles without a TagLibSharp reference. |
| LIB-F-23 | MUST | Opening a file tells its outcome without a `TagLib` exception: `AudioFileFormats.Load` and `LoadTagsOnly` return opened, unsupported, missing, damaged or timed out within a parse budget; a locked or denied file throws its `IOException` or `UnauthorizedAccessException`; every container constructor throws `SdtsUnreadableFileException` for bytes that are not its format. `OpenTagsOnly` reads and saves the tags without parsing the audio, and an ID3v2.2 or ID3v2.3 tag reads the same in every container that carries ID3. | `AudioOpenTests`, `LegacyId3TextTests`. |
| LIB-F-24 | MUST | Saving an ID3v2 tag keeps what it did not change: a stored ID3v2.4 frame whose value is unchanged is written back byte for byte, a Latin-1 frame keeps Latin-1 while its text fits and is widened to UTF-8 instead of losing a letter, and a frame that cannot be parsed or has size 0 does not stop the save. | `Id3TagSaveTests`. |
| LIB-F-25 | MUST | Every container reads and writes the initial key and the lyrics and reads the ReplayGain track gain as a typed `Decibels` value (`ISdtsKeyAndGain`, `ISdtsLyrics`), each in the home a player reads it from; a FLAC file falls back to its ID3 tag field by field. | `Id3KeyAndLyricsTests`, `Mp4KeyLyricsAndFactsTests`, `VorbisKeyLyricsAndFactsTests`, `DecibelsTests`. |
| LIB-F-26 | MUST | The user-text source of an MP3, MP4, Ogg or FLAC file lists the keys it holds in file order (`ISdtsKeyedSource`), `Mp4File.IsFragmented` tells in advance that a file is fragmented, and `MmNamedColumns` names every MediaMonkey comment column, `CUSTOM8` and `CUSTOM10` included. | `Mp4FileTests`, `VorbisKeyLyricsAndFactsTests`, `Id3TagTests`, `MediaMonkeyNamedColumnTests`. |
| LIB-F-27 | MUST | The container contract is in the core package, namespace `SocialDanceTaggingStandard.Containers` (`ISdtsContainer`, `SdtsFile`, `SdtsRecord`, `ISdtsLyrics`, `ISdtsKeyAndGain`, `ISdtsAudioData`, `ISdtsStreamFacts`, `PopmOwner`, `SourceKey`, `RawTagEntry`), so a consumer that references only the core, `.Files` and `.MediaMonkey` packages reads and writes MP3, MP4, FLAC and Opus files without naming a type of `.Id3`, `.Mp4` or `.Vorbis`. | `ContainerOnlyTests`: `NamesNoBindingTypeTests` reads the metadata of the test assembly and the TestKit and finds no type, member or assembly reference of a binding; the other tests of the project run on all four formats. |
| LIB-F-28 | MUST | `MediaMonkeyColumns.Open` reads and writes the MediaMonkey columns (`MmNamedColumns`: Occasion, Custom1 to Custom10, Quality) over any `ISdtsContainer`, chosen by `ISdtsContainer.Format`: `COMM:Songs-DB_*` and `TXXX:Quality` in ID3, with the `MusicMatch_Situation` twin of Occasion; `----:com.apple.iTunes:<NAME>` in MP4; the field `<NAME>` in Vorbis comments. A column without a home in the format (Quality in Vorbis comments) is refused with `RefusalReason.NoHome`. `MediaMonkeyMirror` chooses its map by the format. | `MediaMonkeyColumnsTests`; `ContainerOnlyTests` (`MediaMonkeyColumnTests`: Custom10 and Occasion on MP3, M4A, FLAC and Opus). |
| LIB-F-29 | MUST | `ISdtsContainer.UserText` is an `ISdtsListSource`: it lists every key in file order (`Keys`, and `PresentKeys` with the keys present without a value), reads and writes a list of values per key (`GetValues`, `SetValues`) with `"; "` kept inside a value, keeps a key present with no value (`[]`), and removes a key (`null`). A consumer's private data (`SG_*`, `FS_*`) is a user-text key. | `Id3ContainerMembersTests`, `Mp4ContainerContractTests`, `VorbisContainerTests`; `ContainerOnlyTests` (`ContainerFieldTests`). |
| LIB-F-30 | MUST | Every container lists the rating of each owner it keeps (`ISdtsContainer.Ratings`, `OwnedRating`) and sets it by owner (`SetRating(PopmOwner, int?)`): ID3 `POPM:<owner>`, Vorbis `RATING` for `no@email` and `RATING:<owner>` as a fraction from 0.0 to 1.0 for another owner. MP4 keeps only `no@email` (`rate`) and refuses another owner with `RefusalReason.ValueNotRepresentable` (`ContainerCapabilities.HasRatingOwners`). | `Id3ContainerMembersTests`, `Mp4ContainerContractTests`, `VorbisContainerTests`; `ContainerOnlyTests` (`ContainerFieldTests`). |
| LIB-F-31 | MUST | Every container reads and writes the lyrics, the lyric languages, the lyricists, the involved people and musician credits, and the original artists, album and release date (`OriginalArtists`, `OriginalAlbum`, `OriginalReleaseDate`) in the homes of `data/fields.yaml`, and reads the aliases listed there (ID3v2.3 `TORY`; Vorbis `ORIGARTIST`, `ORIGALBUM`, `ORIGINALYEAR`, `ORIGYEAR`, `UNSYNCEDLYRICS`; MP4 names without a space, in any case). | `Id3ContainerMembersTests`, `Mp4ContainerContractTests`, `VorbisContainerTests`; `ContainerOnlyTests` (`ContainerFieldTests`). |
| LIB-F-32 | MUST | Every value names where the file stores it, as a `SourceKey` of its `TagFormat`: `FieldSources.Of(FieldId, TagFormat)` for a field of the standard (generated from `data/fields.yaml`), `SourceKey.ForUserText` and `SourceKey.ForComment` for a consumer's key, `MediaMonkeyColumns.KeyOf` for a MediaMonkey column, and `OwnedRating.Source` for a rating; each equals the key of the raw entry that holds the value after a write. | `ContainerOnlyTests` (`ContainerFieldTests`, `MediaMonkeyColumnTests`); `MediaMonkeyColumnsTests`. |
| LIB-F-33 | MUST | `ISdtsContainer.RawEntries` lists every ID3v2 frame (MP3, WAV, AIFF, and the ID3 chunk of FLAC), every MP4 `ilst` atom and every Vorbis comment field in file order, duplicates and empty values kept, with the key as the file spells it, the text values, the payload of a binary entry and the region a caller writes it through; a consumer finds a `PRIV` frame with `RawTagEntry.IsPrivate`. | `Id3ContainerMembersTests`, `Mp4ContainerContractTests`, `VorbisContainerTests`; `ContainerOnlyTests` (`RawViewAndSaveTests` against an independent parser of each format). |
| LIB-F-34 | MUST | Saving a change of one field keeps every other frame, atom or comment field and the audio: an MP3 whose tag is stored as ID3v2.4 keeps the bytes of every unchanged frame, an MP4 file the bytes of every unchanged atom, a Vorbis comment the spelling of its names and its empty fields; the audio digest stays the same. Ogg keeps the comment packet, not the page bytes. | `Id3ContainerMembersTests`, `Mp4ContainerContractTests`, `VorbisContainerTests`; `ContainerOnlyTests` (`RawViewAndSaveTests`). |
| LIB-F-35 | MUST | A container refuses a key or value that its format cannot hold with `SdtsFieldNotSupportedException` (`Format`, `Field`, `FieldId`, `Reason`) when it is set, before anything changes; a read-only format (WAV, AIFF) refuses at `Save` with `RefusalReason.ReadOnlyFormat`. `ISdtsContainer.Capabilities` tells in advance whether the container saves, keeps comment descriptions and keeps ratings of other owners. | `Id3ContainerMembersTests`, `Mp4ContainerContractTests`, `VorbisContainerTests`, `MediaMonkeyColumnsTests`; `ContainerOnlyTests` (`ContainerFieldTests`). |
| LIB-F-36 | MUST | `SongSelector` puts a song in the group that the selection rules of the standard give it for a dance (`Evaluate`), over the baseline or a customized vocabulary, lists the dances that have a rule (`Dances`), and returns no result for a dance without one. | `SelectionRuleConformanceTests`, `SongSelectorTests`. |

## 3. Non-functional requirements (ISO/IEC 25010)

| ID | Pri | Characteristic | Requirement | Acceptance criterion (verified by) |
|---|---|---|---|---|
| LIB-N-01 | MUST | Functional suitability | The library implements the standard exactly; the generated compile-time catalogs agree with the runtime-loaded vocabulary value-for-value. | The drift-gate test (`GeneratedVocabularyCatalogTests`) + conformance vectors pass. |
| LIB-N-02 | MUST | Compatibility | The packages target `net10.0` (the current LTS; apps on .NET 10 and newer can consume them), depend only on TagLibSharp (`.Id3`, `.Mp4`, `.Vorbis`) and YamlDotNet (`.Taxonomy`), and the standard's portable surface (core) pulls in neither a container nor YAML dependency. | `dotnet build` succeeds; core `.csproj` has no TagLibSharp/YamlDotNet reference. |
| LIB-N-03 | MUST | Compatibility: consumer | The consumer builds against the packages and its tag read/write/sync path passes end-to-end. | The consumer solution builds; its `Audio.Tests` green. *(release gate)* |
| LIB-N-04 | SHOULD | Performance efficiency | `LoadDefault()` returns in well under a second from compiled-in C# (no I/O or YAML parsing beyond the assembly), and per-file tag operations are linear in the file's frame count. | A timing test asserts `LoadDefault()` under a generous bound; no network/file access during load. |
| LIB-N-05 | MUST | Reliability | Tag read→write→read round-trips losslessly and a sync never silently drops a mapped value; behavior is deterministic. | Round-trip + sync no-data-loss tests; deterministic codegen (re-run produces no diff). |
| LIB-N-06 | MUST | Maintainability | The build is **0 warnings**, `dotnet format` clean, fully tested, and CI-gated (validate-data, generated-in-sync, build, format, test). | The CI dotnet + data jobs pass; `dotnet build` reports 0 warnings. |
| LIB-N-07 | SHOULD | Flexibility: portability | The code is OS-neutral (no platform-specific APIs beyond the cross-platform TagLibSharp); generated files and sources use LF; the `.editorconfig` mirrors the ecosystem root. | CI runs on Linux + Windows; `.gitattributes` enforces LF. |
| LIB-N-08 | MUST | Security | No secrets are committed; data is parsed, never executed; dependency licenses are compatible and documented (TagLibSharp LGPL-2.1 via dynamic NuGet linkage, YamlDotNet MIT). | `NOTICE.md` records deps + licenses; no `eval`/dynamic code from vocabulary data; secret-scan clean. |
| LIB-N-09 | MUST | Maintainability: versioning | The library declares a public API and follows SemVer: an additive API change is MINOR, a breaking change is MAJOR; breaking changes are not made within a major version. | `PackageId`/version set; a public-API diff review classifies each release; (recommended) a public-API analyzer/baseline. |
| LIB-N-10 | SHOULD | Maintainability: packaging | Each package ships as a NuGet package with description, license, and the standard metadata, restorable without private feeds. | `dotnet pack` produces packages with `Description`/license; restore works from public sources. |
| LIB-N-11 | MUST | Security: authoring | Profile authoring (incl. LLM-assisted generation) is external to the library; the library MUST NOT make network/LLM calls: it only validates a profile against the schema + invariants and reports unmapped tokens. | No network/HTTP/LLM client in any package; dependency audit + `dotnet build`. |

## 4. Out of scope (deliberately not required)

These do not apply to an offline reference library and are excluded so the document is not padded:

- **Audio analysis / beat-grid / key detection / playback**: the private `FS_*` analysis caches stay in
  the consumer; the library moves tags, it does not analyse audio. The audio digest of LIB-F-19 is not
  analysis: it hashes the stored bytes (or Ogg packets) of the audio and never decodes them. The stream facts of
  LIB-F-21 come from the container headers, and the key and ReplayGain gain of LIB-F-25 are read from tags, never
  computed.
- **UI / rendering**: the docs site is separate; the library is headless.
- **Server, multi-tenancy, authentication/authorization, high-availability/uptime SLAs, horizontal
  scaling, concurrency at scale**: there is no service; the library is a single-process dependency.
- **Telemetry / analytics**: none collected.

## 5. Acceptance / Definition of Done (first public release)

The release gate is the conjunction of these (all MUST hold; each is one of the requirements above):

- [ ] `dotnet build dotnet/SocialDanceTaggingStandard.slnx -c Release`: **0 warnings, 0 errors** (LIB-N-06)
- [ ] `dotnet test`: all green, including the codegen **drift-gate** (LIB-N-01, LIB-F-09)
- [ ] `dotnet format --verify-no-changes`: clean (LIB-N-06)
- [ ] `validate_data.py` + the generated-artifacts in-sync gate (`git diff --exit-code`): clean (LIB-F-08)
- [ ] `mkdocs build --strict`: clean (docs/usability)
- [ ] The **consumer solution** builds + its `Audio.Tests` green: consumer proven (LIB-N-03)
- [ ] `.Id3`, `.Mp4` and `.Vorbis` are **MM5-free** in executable code (LIB-F-10)
- [ ] A consumer referencing only `SocialDanceTaggingStandard.Id3` reads/writes a whole record and names no `TagLib` type: proven by `SocialDanceTaggingStandard.ConsumerProbe` (LIB-F-12)
- [ ] `NOTICE.md` / `LICENSE` / `LICENSE-SPEC` present and accurate (LIB-N-08, STD-N-09)
- [ ] Public API reviewed; version set per SemVer (LIB-N-09)

## 6. Traceability

| Requirement | Primary evidence |
|---|---|
| LIB-F-01..09, LIB-N-01/05 | `dotnet/tests/SocialDanceTaggingStandard.Tests` (vocab, sync, drift-gate, conformance) |
| LIB-F-04..07, LIB-N-03 | The consumer's `Audio.Tests` (round-trip / sync) |
| LIB-F-13..15 | `dotnet/tests/SocialDanceTaggingStandard.Mp4.Tests`, `.Vorbis.Tests`, `.MediaMonkey.Tests` |
| LIB-F-19 | `dotnet/tests/SocialDanceTaggingStandard.Files.Tests` (`SdtsAudioDigestTests`), `.Id3.Tests` (`SdtsAudioRangeTests`) |
| LIB-F-20..26 | `dotnet/tests/SocialDanceTaggingStandard.Id3.Tests`, `.Files.Tests`, `.Mp4.Tests`, `.Vorbis.Tests`, `.MediaMonkey.Tests`, `.ConsumerTests` (no TagLibSharp reference) |
| LIB-F-27..35 | `dotnet/tests/SocialDanceTaggingStandard.ContainerOnlyTests` (no binding type), `.Id3.Tests`, `.Mp4.Tests`, `.Vorbis.Tests`, `.MediaMonkey.Tests` |
| LIB-F-36 | `dotnet/tests/SocialDanceTaggingStandard.Taxonomy.Tests` |
| LIB-F-03/08/10, LIB-N-06 | CI dotnet + data jobs; `git grep` / code-review gate |
| LIB-N-02/07/10 | `*.csproj` (TFMs, deps, package metadata); CI matrix (Linux+Windows) |
| LIB-N-08, LIB-N-09 | `NOTICE.md`; public-API review at release |

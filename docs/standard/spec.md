# Specification

A field is one fact about a track, such as its energy. The standard says what the fact means, which values it can have
and under which name each kind of file stores it:

![One field, energy with the value 8, and its name in an MP3, a FLAC or Ogg, and an MP4 file](../images/one-field.svg)

To read what a single field means, open the [field reference](fields/README.md). The rest of this page is for people who
write software. Machine-readable companion: [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml).
Tool interoperability (how these fields compare to other taggers): [`../sync/tool-comparison.md`](../sync/tool-comparison.md).

> **Notational conventions.** The key words **MUST**, **MUST NOT**, **REQUIRED**, **SHOULD**, **SHOULD NOT**,
> **MAY** and **OPTIONAL** are to be interpreted as in [RFC 2119](https://www.rfc-editor.org/rfc/rfc2119) and
> [RFC 8174](https://www.rfc-editor.org/rfc/rfc8174) when, and only when, they appear in capitals.
> They appear only under [Conformance](#conformance); every other section is informative.

## Binding model (two layers)

1. **Taxonomy (format-neutral)**: what each field means and its allowed values. The values are hand-maintained in [`data/vocabulary/`](https://github.com/rokbjc/SocialDanceTaggingStandard/tree/HEAD/data/vocabulary), edited directly via PR, and dedicated to the public domain under CC0 (see `LICENSE-SPEC` for provenance).
2. **Serialization bindings**: how each field is stored. The same field name travels across containers via the cross-format triangle: ID3 `TXXX:NAME` = Vorbis `NAME` = MP4 `----:com.apple.iTunes:NAME`.

## Conformance

An implementation **conforms to SDTS** at a given spec version (see [versioning](versioning.md)) when it
satisfies all of the following:

- **Conformance vectors.** A conforming reader/writer MUST reproduce every applicable case in
  [`conformance/vectors/`](https://github.com/rokbjc/SocialDanceTaggingStandard/tree/HEAD/conformance): `hash.json`
  (StableHash), `reader/unknown-fields.json` (content a reader does not recognise), `selection/groups.json` ([selection rules](#selection-rules), only for an application that supports them), `sync/reconcile.json` (the 3-way reconcile matrix), and `validation/fields.json` (per-field
  value validation). These vectors are the cross-language contract; an implementation that diverges from them
  is non-conforming.
- **Binding triangle.** A portable field MUST use the same name across containers (the
  [binding model](#binding-model-two-layers) triangle). Where a real standard frame exists (`TCON`, `TMOO`,
  `TBPM`, `POPM`, `TLAN`, `TKEY`, `TSRC`), that frame is canonical and the `SDTS_*` tag MUST be treated as a
  mirror, not an independent source of truth.
- **Multi-value encoding.** A multi-value field MUST be encoded as a single `; ` (semicolon-space) delimited string,
  except where **ID3v2.4 text frames**, **Vorbis comments** or **Credits** below says otherwise. Readers MUST split on
  `; ` and SHOULD tolerate stray surrounding whitespace. A single value therefore MUST NOT contain `; `.
- **ID3v2.4 text frames.** In ID3v2.4, `TPE1`, `TPE2`, `TCON`, `TMOO`, `TCOM`, `TEXT` and `TLAN` hold one value per text string
  of the frame; a writer MUST NOT join values there. `TPUB` and every `TXXX:SDTS_*` hold one `; ` delimited string.
  ID3v2.3 has no separate text strings, so every multi-value frame is one delimited string there, except `TLAN`, whose
  lower-case codes follow each other without a separator (`engfra`). A reader MUST accept
  both forms, also mixed in one frame. A `/` does not separate values: `AC/DC` is one artist. A writer that turns an
  ID3v2.3 tag into ID3v2.4 MUST keep the credits of `IPLS`, the ID3v2.3 form of `TIPL`.
- **MP4 atoms.** In MP4, a field's home is the atom its `mp4` entry names in
  [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml); a writer
  MUST NOT write the field to a second MP4 atom, except a mirror for a specific tool. A writer MUST store the
  value in exactly one `data` atom, so a multi-value field is one `; ` delimited string there too, including in
  `©gen` and `MOOD`. Some tools keep only the first `data` atom: MediaMonkey 2024 reads the first one and deletes
  the others when it saves the file. A reader that finds several `data` atoms in a multi-value field SHOULD treat
  each as a further value, in file order.
- **Vorbis comments.** In Vorbis comments (Opus, Ogg Vorbis, FLAC), a field's home is the field name its `vorbis`
  entry gives in `data/fields.yaml`. `ARTIST`, `ALBUMARTIST`, `COMPOSER`, `LYRICIST`, `LANGUAGE`, `LABEL`, `GENRE`, `MOOD` and the
  credit fields hold one value per repeated field, as other tools write them; every `SDTS_*` value is one field, `; ` delimited. A reader MUST accept both forms for
  every multi-value field, because MediaMonkey 2024 splits some delimited values into repeated fields when it saves
  the file.
- **Credits.** In ID3, `TMCL` pairs an instrument with a person and `TIPL` pairs a role with a person; the `; ` rule does
  not apply to them. Vorbis comments and MP4 store the same credits under the names in `credit_tags` of
  [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml):

  | Credit | ID3 | Vorbis field and MP4 freeform name | Value |
  |---|---|---|---|
  | musician | `TMCL` | `PERFORMER` | `Person (instrument)` |
  | producer | `TIPL` `producer` | `PRODUCER` | `Person` |
  | arranger | `TIPL` `arranger` | `ARRANGER` | `Person` |
  | engineer | `TIPL` `engineer` | `ENGINEER` | `Person` |
  | mixing engineer | `TIPL` `mix` | `MIXER` | `Person` |
  | DJ mixer | `TIPL` `DJ-mix` | `DJMIXER` | `Person` |
  | any other role | `TIPL`, the role's own name | `INVOLVEDPEOPLE` | `Person (role)` |

  A role matches a row as a whole, ignoring case; `mixer` and `djmixer` also match. In Vorbis comments each credit is
  one repeated field, in MP4 all values of one name are one `; ` delimited atom; a reader MUST accept both forms. A
  `; ` inside the parentheses belongs to the instrument or role and does not split the value. A value without a trailing `(...)` after a space is a person without an instrument or role. A person's name that itself
  ends in `(...)` therefore reads back as a credit. Writers SHOULD NOT put instrument players in `TIPL`. MediaMonkey
  2024 deletes `PERFORMER` from `.opus` files when it saves them; in `.flac` files it joins the values into one field.
- **Record label.** The label is stored in `TPUB` (Vorbis `LABEL`, MP4 `LABEL`). A writer MUST NOT put it in `TALB`,
  which holds the album title.
- **Original release.** The original performer and album of the work and the date on which this recording was first
  released are stored in `TOPE`, `TOAL` and `TDOR` (in ID3v2.3 `TORY`, a year only), in Vorbis comments as `ORIGINALARTIST`, `ORIGINALALBUM` and
  `ORIGINALDATE`, and in MP4 as the freeform items `----:com.apple.iTunes:ORIGINAL ARTIST`, `ORIGINAL ALBUM` and
  `ORIGINAL DATE`, the names MediaMonkey 2024 writes. A writer MUST use these names. A reader MUST also accept the
  names in `read_aliases` of
  [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml): Vorbis
  `ORIGARTIST`, `ORIGALBUM`, `ORIGINALYEAR` and `ORIGYEAR`, MP4 `ORIGINALARTIST`, `ORIGINALALBUM` and `ORIGINALDATE`.
  It MUST match MP4 freeform names ignoring case. The date is a full date (`1956-03-12`) or a year. MediaMonkey writes
  the original *title* into `TOAL` and into MP4 `ORIGINAL ALBUM`; a reader cannot tell it from an album title, and a
  tool that copies such a value to another container carries the ambiguity with it. The original title has its own
  field, `original_title`.
- **Relation to the original.** `relation_to_original` describes the performance, so a writer MUST NOT change it because
  the recording is released again. A writer that sets `cover` SHOULD also fill `TOPE`; with `original` and
  `re-recording`, `TOPE` SHOULD stay empty. A validator SHOULD report a file that differs as a warning, and MUST NOT
  reject it. A program MAY suggest a value, but SHOULD NOT write `original` until a person has confirmed it.
- **AI involvement.** A reader MUST treat a file without `ai_involvement` as a file without information, and MUST NOT
  present it as made without AI. A program that detects AI MAY suggest a value, but SHOULD NOT write it until a person has
  confirmed it.
- **MusicBrainz work.** The id of the work is stored under the names that Picard uses: ID3 `TXXX:MusicBrainz Work Id`, Vorbis
  `MUSICBRAINZ_WORKID`, MP4 `----:com.apple.iTunes:MusicBrainz Work Id`. Two files with the same id perform the same work.
  A reader MUST NOT conclude from two different ids that the works differ.
- **Work title of other programs.** When `original_title` is empty and the file holds a `WORK` field, a program MAY offer
  that value, but MUST NOT copy it without the user.
- **Confirmation gates.** A writer MUST use field ids as the tokens of `confirmation_gates` (`bpm:1; genre:2`). A reader
  MUST also accept the tokens `BPM`, `Key`, `Genres`, `Moods` and `Occasions`, which older files carry, as `bpm`, `key`,
  `genre`, `mood` and `dance`; when both spellings of one field are present, the field id wins. Every other token MUST
  be kept as it is.
- **Time unit.** Every time-valued field MUST be an integer number of milliseconds.
- **Frozen frames.** An implementation MUST NOT rename a frame it does not own: the `COMM:Songs-DB_*` columns
  and any private frame of another tool. It reads and writes them under their existing names.
- **Private frames.** The owner of a private prefix MAY rename its own frames. Its reader MUST accept the new
  name and every older name; the first non-empty frame wins, newest name first. Its writer MUST write the new
  name and remove every older name of that frame in the same save. When two names hold different non-empty
  values, the implementation SHOULD report the value it drops. A frame that records applied migrations is the
  exception: the writer MUST store the union of the tokens of all names.
- **Version stamp.** A writer that normalizes a file MUST set `sdts_version` (`TXXX:SDTS_VERSION`) to the SDTS
  **spec version** it normalized under, a SemVer string equal to the `version` in
  [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml). A reader MUST
  treat a file whose `sdts_version` is lower than its own spec version as "needs migration", and SHOULD
  re-normalize before relying on derived fields.
- **Tempo.** A writer MUST NOT place more than one value in `TBPM`; variable tempo is signalled by
  `tempo_stability` and carried in the beat grid, never as a list or range in `TBPM`.
- **Artist country.** `artist_country` holds the country of each performer as an ISO 3166-1 alpha-2 code. Performers
  from several countries give several values: a writer MUST write each country once, in the order of the artists. A
  band counts as one performer, with the country it was formed or is based in. A search for a country MUST match a track
  when any of its values is that country.
- **Private fields.** The names `SDTS_*` belong to this standard: a tool MUST NOT write a name with that prefix that the
  standard does not define. A tool that needs its own field MUST use its own prefix, with one name in every container
  (`TXXX:NAME`, Vorbis `NAME`, `----:com.apple.iTunes:NAME`), and MUST NOT reuse the prefix of another tool or a
  `COMM:Songs-DB_*` column that the standard maps. A private field MUST NOT change the meaning of an SDTS field.
  One older private name has the prefix and stays: `SDTS_MM5_SYNC` of the reference implementation (Appendix B).
- **Unknown content.** A reader MUST ignore an `SDTS_*` field it does not recognise, and an unrecognised token, grade or
  trailing part inside a field it does recognise, and MUST still return every other field of the file. A writer MUST
  leave a field it does not recognise unchanged. `reader/unknown-fields.json` holds the cases.
- **Tempo bands.** A validator SHOULD report a track whose `bpm` is outside the
  [bands](#tempo-bands-genre-dance) of all its dances and genres as a warning, and MUST NOT reject the track for it. A
  consumer MUST NOT use a band to remove a dance from a track.
- **Selection rules.** Support for the [selection rules](#selection-rules) is optional. An application that supports
  them MUST put a song in the first group of the table there that applies. Inside a group, songs in the comfort band
  SHOULD come first, then songs in the wide band, then the rest; among equals, the song with more yes answers in
  `helps` SHOULD come first. The application SHOULD show how many songs it hides because they do not fit.
- **Ratings in Vorbis comments and MP4.** A `RATING` field without an owner holds the rating of the POPM owner
  `no@email` (`popm_owner` in `data/fields.yaml`) as an integer from 0 to 100. A `RATING` from 1 to 5 comes from a
  tool that counts whole stars; a reader SHOULD read it as that many stars. A `RATING` that contains a `.` is a
  fraction of five stars from 0.0 to 1.0; a reader SHOULD read it so. `RATING:<owner>` holds the rating of the POPM
  owner `<owner>` as a fraction from 0.0 to 1.0, the form of Quod Libet and Picard; a writer that keeps the rating of
  another owner MUST use that form and MUST NOT write it to the field without an owner. MP4 holds one rating, the
  `rate` atom of `no@email`; a writer MUST NOT store the rating of another owner in an MP4 file.
- **MediaMonkey columns.** MediaMonkey 5 sorts and filters on its columns Occasion, Custom1 to Custom10 and Quality
  (`mediamonkey_columns` in `data/fields.yaml`). In ID3 they are `COMM:Songs-DB_Occasion` and `COMM:Songs-DB_Custom1`
  to `COMM:Songs-DB_Custom10`, in the language `XXX`, and `TXXX:Quality`. In MP4 they are the freeform items
  `----:com.apple.iTunes:OCCASION`, `CUSTOM1` to `CUSTOM10` and `QUALITY`; MediaMonkey 2024 reads them only in upper
  case under that mean. A reader SHOULD read such an item in another case when none has the exact name; a writer MUST
  write the upper-case name and SHOULD remove the items of the same name in another case. In ID3 a reader SHOULD read
  the column from a `COMM` frame of another language when none is in `XXX`, and a writer SHOULD leave one frame of the
  description, in `XXX`. In Vorbis comments they are the fields `OCCASION` and `CUSTOM1` to `CUSTOM10`. The Vorbis name
  of Quality is not known, so a writer MUST NOT write Quality to Vorbis comments. A column is a mirror for MediaMonkey;
  a field that the standard maps to a column keeps its own home (see **Frozen frames** and **Private fields**).
- **The column Custom3 holds two fields.** MediaMonkey has no free column for `lead_vocal`, so Custom3 holds
  `vocality` and `lead_vocal` as one text: the canonical name of `vocality`, a space and the canonical name of
  `lead_vocal` (`Vocal Male`, `Feature Female`, `Scat Duet`), or the name of `vocality` alone when `lead_vocal` is
  absent. A writer of the column MUST write that form. A reader of the column SHOULD split it at the last space
  when the last word is a canonical name of `lead_vocal`, read such a name alone as `Vocal` with that lead, and
  SHOULD otherwise resolve the whole text in both dimensions, since a legacy form such as `Vocal Female (featured)`
  is an alias in each. The two `SDTS_*` fields
  stay separate; only the column joins them.
- **Vocality written before spec 0.3.0.** `vocality` once held who sings. A reader that finds `Male`, `Female`,
  `Duet` or `Group` in `vocality` SHOULD read it as `vocality` `Vocal` and that value of `lead_vocal`, unless the
  file has its own `lead_vocal`. A tool that rewrites the file SHOULD store both fields in the new form.
- **Scales.** A writer MUST store a [scale](#scales) field in `TXXX:SDTS_*` as its plain integer, never as a
  step count or a position. An application SHOULD show a unipolar scale as five steps filled in halves (steps = value / 2)
  and a bipolar scale as a position from -2 to +2 around a neutral middle (position = (value - 5) / 2), both with the
  [pictograms](#pictograms) of the field, and SHOULD NOT show them as stars, which belong to `rating`. An application that cannot draw a half step MUST show the number with it. A writer MUST NOT
  write `0` to a scale field: an absent tag means unknown.
- **Valence written before spec 0.3.0.** A tool that finds `valence` `10` SHOULD replace it with `9`, which has the
  same meaning on the 1-9 scale; values 1 to 9 keep their number.
- **Packs.** An implementation MAY support only a subset of dance packs (e.g. swing + blues), but MUST NOT
  emit dance values outside the packs it claims to support.

### Conformance levels

Every field carries a `status` (see [How to read each field](#how-to-read-each-field)). Conformance is defined
over **`active`** fields only:

- A conforming reader/writer MUST read and write every `active` field according to its constraints in
  `validation/fields.json`.
- A writer MUST NOT emit a `proposed` field under an `SDTS_*` name, because the name may still change. A `proposed`
  field whose home is a standard frame (`lyric_language` in `TLAN`) MAY be written there.
- Supporting a `proposed` field is OPTIONAL and experimental: it does not affect conformance, and the field
  MAY change or be dropped before it is promoted to `active` (see [versioning](versioning.md)).

### What conformance does not require

Conformance is about the SDTS fields and the standard frames: **not** any one implementation's internals. A
conforming implementation is NOT required to produce or understand:

- the reference implementation's private `FS_*` frames (Appendix B): the **Frozen frames** rule above only
  means you MUST NOT *rename* such a frame or a `COMM:Songs-DB_*` frame you find on a file, **not** that you
  must write one;
- the `Sync/` baseline `SyncState` codec, the MediaMonkey `COMM:Songs-DB_*` mirror map, or any .NET API surface,
  these are how the reference library is built, not what the standard mandates.

Conformance is defined per spec version. Adding a field or a vocabulary term is an additive (minor) change
that does not break a conforming implementation; removing or renaming one is breaking, see
[versioning](versioning.md).

## How to read each field

Each field's own document (see the catalog below) carries these facets:

- **Status**: `active` (written to files today; its name and shape are frozen) · `proposed` (new SDTS field; no `SDTS_*` tag is written for it yet) · `frozen-legacy`.
- **ID3 (now → proposed)**: the current frozen frame, then the portable `TXXX:SDTS_*` target. Frozen frames (`COMM:Songs-DB_*`) are NOT renamed on existing files; where a real standard frame exists it stays canonical and `SDTS_*` is only a mirror (see [Conformance](#conformance)).
- **Other tools**: how the concept maps across other taggers/players, and whether SDTS aligns with a de-facto name or is SDTS-specific. Full matrix in [`../sync/tool-comparison.md`](../sync/tool-comparison.md).
- **Authority**: the SDTS baseline vocabulary owns values · `sdts` owns schema/binding · `both` where they meet.

A tagged file also carries standard music frames and reference-implementation–private analysis frames: catalogued in **Appendix A** and **Appendix B** below (the private ones are not part of the portable standard).

## Field-id naming

A field id is a wire token (it keys the confirmation-gate ledger and every taxonomy-agnostic field map)
so it is spelled by rule, not by ear:

- **A field id names its dimension, in the SINGULAR.** `mood`, `genre`, `dance`, `theme`, `rhythmic_feel`.
- **Cardinality is declared, never spelled.** Every field record already carries `cardinality: single|multi`;
  putting it in the name too duplicates a fact, and duplicated facts drift. A plural id would also imply the
  cardinality is part of the field's identity, when it is a property that could be widened.
- **The plural is reserved for fields that are lists of composite RECORDS**, not repeated picks from a
  dimension: `confirmation_gates` (field·version·hash triples) and `regions` (typed spans). There is no
  singular dimension behind those, so the plural carries information rather than repeating it.
- **The C# property is plural where it is a collection** (`SdtsRecord.Dances`, `.Moods`, `.Themes`): the
  id names the concept, the member names the container. That split is declared once in `gen_ids.py`'s
  `ACCESSOR_OVERRIDE`, not spelled per call site.
- **Frames are frozen and out of scope.** `TXXX:SDTS_DANCES` stays plural after `dances` → `dance`: a frame
  description has no cardinality column, so on the wire the plural is the only signal that the value is a
  `; `-joined list. A field id and its frame are separate namespaces and may differ.
- **A field id may differ from the dimension it binds** when the two genuinely disagree: `instrument_led`
  binds the unified `instrument` dimension, and `dance` binds `dances`, plural there because that dimension
  is the cross-pack union of every pack's dance list, and it is a user-facing key in overlay files.

*History:* `dances` → `dance` and `routines` → `routine` were renamed under this rule while the SDTS ID3
write path was still unextracted, so no on-disk gate ledger carried the old tokens. Renaming later would
have required a migration: an unrecognised gate token is preserved verbatim as opaque, so a stale `dances:3`
would survive on disk while silently no longer matching the field.

## Field catalog

Each field has its own document, **split by origin** into `fields/id3/` (real ID3-standard frames: incl.
the **Original-\*** frames `TOPE`/`TOAL`/`TDOR` for covers & reissues and the source link `WOAS`, plus the SDTS fields that bind to
one) and `fields/sdts/` (SDTS-defined fields). Generated from
[`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) (valid + invalid examples; counter-examples in
`data/field-invalid-examples.yaml`):

**→ [Field catalog index](fields/README.md)**

Categories: Taxonomy: core (A) · Taxonomy: core (B) · Measured & confirmation ·
Tempo & structure · Proposed, dance semantics · Proposed, content & provenance.

Time unit: every time-valued field is **integer milliseconds** (matching `TLEN`, the beat grid, and `playback_start`/`playback_stop`); the unit lives in the field's type, not its name.

> The field docs and the catalog index are **generated artifacts**: edit
> [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) and run `scripts/gen_field_docs.py`;
> never hand-edit the files under `fields/`.

## Variable tempo (multiple BPMs)

There is **no portable standard** for multiple / variable BPM: ID3 `TBPM` (and MP4 `tmpo`, Vorbis `BPM`, …) are single-value by definition, "the BPM of the MAIN PART of the audio". ID3's `SYTC` (synchronised tempo codes) and `MLLT` frames *could* carry a tempo map but are **dead letters**: no mainstream tagger/player reads or writes them (TagLib keeps them only as opaque blobs). DJ tools (Rekordbox, Serato, Traktor) capture variable tempo only in **proprietary per-track beatgrids stored outside the file**, and every one of them still surfaces a single headline BPM.

SDTS therefore notates a tempo-changing track as:

1. **`bpm`** = the single dominant / main-section tempo: the value every tool and every sort relies on. Never a list or range inside `TBPM` (e.g. '120; 180' breaks every reader).
2. **`tempo_stability`** = `tempo-change` (or `accelerando` / `drift`): the explicit flag that the tempo varies. This is the heads-up a DJ needs before cueing it.
3. **Full fidelity** lives in the **beat grid** (`FS_BEATS` / `FS_BEAT_INFOS`): the complete tempo map; the instantaneous BPM at any point is derivable from beat spacing. This is exactly what DJ tools do with their proprietary grids; SDTS already carries its own.
4. *(optional, if you want it queryable)* **`bpm_min` / `bpm_max`**: a coarse range to find or avoid wide-span tracks. Net-new (no standard for it); not yet a field: add only if the query need is real.

Do **not** rely on `SYTC`/`MLLT` for interop (the single-value `TBPM` rule is normative under [Conformance](#conformance)).

## Tempo bands (genre & dance)

Each genre carries a `bpm_range` and each dance a `tempo_min`/`tempo_max` in the baseline vocabulary
(e.g. Lindy Hop 120–200, Balboa 160–220, the Blues genre 50–130). These are **advisory comfort bands**:
the tempo range at which the genre/dance typically works on a social floor, **not** hard limits and
**not** a corpus percentile. A `null` `bpm_range` means the genre is not floor music (tempo is not a
meaningful axis for it).

- A track whose `bpm` falls outside the union of its dances'/genres' bands is an outlier worth a human glance
  (e.g. a half/double-time detection), not an error: legitimate tracks (half/double-time, edge tempos, multi-genre) routinely
  sit outside a single band.
- **How a dance band is set.** The band holds the tempos at which ordinary social dancers dance a whole song in
  comfort at an ordinary social evening. One test sets both ends, so a band is never strict at one end and generous at
  the other. Extremes exist for every dance and stay outside: shows, contests, jam circles, the one very fast song at
  the end of a night, and slow practice music. Each end is the widest value that two independent sources (teachers, DJs,
  dance associations) give for social dancing, rounded to 5 BPM; a range that a source calls extended, advanced or
  exceptional does not count. The `tempo_note` names the sources, and says so when the band is an estimate.
- A dance band is a **typical social-floor band**, one per dance. Where a competition body codifies the
  dance (the ballroom pack: WDSF/WDC), the band is that competition tempo, recorded in the dance's
  `tempo_note`, and is narrower than social practice (a social Quickstep at 196 BPM is outside the
  200–208 band and still a Quickstep). A dance band serves to rank or to warn (the rule is
  in [Conformance](#conformance)), or to group search results by a
  [selection rule](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/vocabulary/selection_rules.yaml);
  it never changes the `dance` field. The wide band of such a dance holds the social tempos that a source gives for it.
- **The wide band.** A dance may also carry `tempo_wide_min`/`tempo_wide_max` (Balboa: 150–240): the tempos at which it
  can still be danced, though not in comfort for everyone. It holds the comfort band, and here a range that a source
  gives for beginners or for its top level does count. The `tempo_note` names the source; a dance without a source has
  no wide band. The warning in [Conformance](#conformance) reads the comfort band only.
- The bands are guidance owned by the SDTS baseline vocabulary; a deployment that wants a tighter or looser band
  applies a [vocabulary customization](../model/vocabulary/README.md), not a spec change. The only hard
  tempo bound is the global `bpm` envelope (`min`/`max`) in `validation/fields.json`.

## Selection rules

A selection rule tells an application which songs to offer for a dance. The rules and the answers of each field (yes,
no, unknown) are in
[`selection_rules.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/vocabulary/selection_rules.yaml).
The first group of this table that applies is the group of the song (the rule is in [Conformance](#conformance)):

| Group | When |
|---|---|
| `tagged` | The field `dance` of the song already names the dance. |
| `does_not_fit` | An entry of `decides` says no, or the song has a value from `rules_out`. |
| `fits` | Every entry of `decides` says yes, and the rhythm or the genre says yes. |
| `check` | The rhythm or the genre says yes, or the genre is related. A person has to look at the song. |
| `too_few_tags` | Every other song. |

Only the fields that `decides` and `helps` name count for `fits` and `check`. A genre is related when it has the same top
ancestor (`parent`) as a typical genre of the dance: Jazz is related to Big Band.

## Scales

A **scale** is a field whose value is a judgement on one axis: `rating`, `energy`, `valence` and `danceability`
(`scale_kind` in [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml)
for the three `SDTS_*` scales).
Every scale is thought of, defined and shown in **five steps with half steps between them**: five steps are few
enough that two taggings of one track land on the same value, and the half step keeps the finer choice.

| | Unipolar | Bipolar |
|---|---|---|
| Axis | from least to most | two opposite poles around a neutral middle |
| Fields | `energy`, `danceability` | `valence` |
| Stored | integer 1 to 10 | integer 1 to 9 |
| Anchors (defined steps) | 2, 4, 6, 8, 10 | 1, 3, 5, 7, 9 |
| Shown as | steps = value / 2 (up to 5) | position = (value - 5) / 2 (-2 to +2) |

- **Anchors.** A field defines its five anchors (`scale`, shown on the field's page and in
  `FieldMetadata.Scale`). An anchor says what a dancer does or feels at that step and names something a DJ can
  check by listening; `scale_note` says what to rate and where the choice stays a judgement. No anchor refers to
  BPM or to another scale.
- **Half steps.** A value between two anchors means "between the two". On a unipolar scale the value 1 is half a
  step, below the first anchor.
- **No zero.** A scale has no `0`. An absent tag means unknown, and a reader never invents a value for it.
- **`rating`** has the same five steps with half steps, shown as stars, but keeps the storage of its standard frames (below):
  its 0 means "unrated", which a reader treats as absent, and it has no `scale_kind`.
- **Kinds.** A unipolar scale says how much of something a track has, so its drawings fill up from
  the left. A bipolar scale has no
  better end: a low `valence` is a dark record, not a bad one, which is why it has a true neutral middle and it is
  shown as a place among five faces and not as an amount.
- **A new scale field** gives `scale_kind`, `pictogram`, the range of its kind in `data/field-constraints.yaml` and five
  anchors; `scripts/validate_data.py` checks all of them.
- **Applies only to numeric judgements.** Categorical ordinals stay enums (e.g. `tempo_stability`, and the inline
  `dances` purity / `routines` fitness grades).

### Pictograms

Each scale has its own drawing, so a reader sees at once which field a number belongs to. In plain text the emoji
stands for the drawing. A value between two steps fills half a drawing, or colours the
touching halves of the two neighbouring faces.

| Field | Drawing | Emoji | Example |
|---|---|---|---|
| `energy` | five lightning bolts | ⚡ | ![4 of 5](../images/scales/energy-8.svg) `8` |
| `danceability` | five pairs of footprints | 👣 | ![3 of 5](../images/scales/danceability-6.svg) `6` |
| `valence` | five faces, from sad to glad; the one at the value is coloured | 🙁 🙂 | ![+1 on a scale from -2 to +2](../images/scales/valence-7.svg) `7` |
| `rating` | five stars | ★ | ★★★★☆ |

A value in between: `energy` 7 is ![3.5 of 5](../images/scales/energy-7.svg), `valence` 8 is
![+1.5 on a scale from -2 to +2](../images/scales/valence-8.svg).

The coloured face shows the mood of the music, not its quality: a sad face is a dark record, not a bad one.

### Scale fields

- **`rating`** is the **standard 5-star rating in half-star steps**: 11 levels (`0, 0.5, 1.0, … 5.0`), where
  `0` = unrated. It is carried in the standard `POPM` frame (a single popularity byte on disk under owner
  `no@email`), **not** a `TXXX:SDTS_*` field: rating is `POPM`'s defined purpose, so re-minting a custom rating
  tag would shadow it and break every other tagger that reads `POPM`. Because a rating's value is a star
  count carried in `POPM` (not an SDTS field shape), `rating` is deliberately **not** in
  `data/field-constraints.yaml` or the validation vectors: the POPM-byte ↔ half-star mapping is its contract.
  In MP4 the same rating is the `rate` atom, and in Vorbis comments the `RATING` field: an integer 0-100 as text,
  10 per half-star (4 stars = `80`); the ratings of other POPM owners follow the rule **Ratings in Vorbis comments
  and MP4** in [Conformance](#conformance). The POPM byte of each half-star step, from 0 to 5 stars, is 0, 13, 1, 54,
  64, 118, 128, 186, 192, 242, 255; a reader takes the nearest step. Its stars are the DJ's own judgement of
  whether a track is worth playing, including how strongly it pulls dancers onto the floor; the standard
  defines no anchors for them.
- **`energy`, `valence` and `danceability`** are plain integers in `TXXX:SDTS_*`. Do **not** copy POPM's 0-255
  byte: that is a POPM serialization quirk (lossy, app-specific thresholds, over-granular). The free TXXX field
  stores the plain number (e.g. `8`), and the conformance vectors validate it as an integer in range.
- **`danceability`** rates only how clearly and predictably the music shows a dancer the beat and the phrase:
  4 steps means a beginner is never caught out, 5 steps that a class can drill a figure. It does not rate floor
  pull: groove research finds the strongest urge to move at moderate syncopation, which makes a track less
  predictable, so the two cannot share one number. Floor pull belongs to `rating`.
- **`energy` and `valence` are the two halves of one grid** and share the substrate of the mood vocabulary's
  own `energy` (1-10) and `valence` (1-9) axes, so a track's tagged coordinate and its moods' coordinates compare
  without rescaling. They stay **separate fields** rather than one packed value: a DJ tags, searches and sorts on
  drive and brightness independently, either half is meaningful with the other absent, and any combination
  occurs (a quiet, tender song is low energy and bright). Discretising the pair into a 3×3 or 5×5 grid is a
  **consumer** presentation choice: the standard stores the raw numbers.

## Alignment with public vocabularies

**→ [Vocabulary alignment](spec-alignment.md)**: how SDTS maps to Russell's affect model, the
Spotify/Essentia audio features, Discogs/MusicBrainz genre spellings, MusicBrainz release types, and the
recognised dance families (and where it deliberately diverges).

## Frame appendices

**→ [Frame appendices](spec-frames.md)**: Appendix A (standard music frames passed through unchanged) and
Appendix B (the reference-implementation–private `FS_*` frames a tagged file also carries).

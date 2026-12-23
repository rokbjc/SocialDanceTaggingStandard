# Changelog

All notable changes are documented here. Format follows
[Keep a Changelog](https://keepachangelog.com/); the project uses [SemVer](https://semver.org/)
(pre-1.0: the API is unstable and may change in minor releases).

## [Unreleased]

### Song form maps (documentation)

- Under the description of a song form, a recording with the map of its parts and a marker that follows the video. Two forms have a map so far (`data/form-maps.yaml`).

### Added
- The page "Social dancing and contests" compares the partner, the dancing, the music and the tempo of both, with links to the
  rules. Every dance with a source has a part "In contests" (`data/dance-contests.yaml`).
- A graph on the page of every dance and rhythmic feel, and in the description of every genre, song form, ensemble and
  instrument, shows the connected tags, why they are connected and which one came from the other.
- The site can count visits with Umami, without cookies. The page "What we count" says what is kept and has a button to opt out.
  It also counts moves in a graph, played rhythms and clicks on a video.
- Every line-up has videos near its beginnings and of our time, with the reason why each one stands for it
  (`data/line-up-pages.yaml`).
- GrooveCatch, a game on the page of every rhythmic feel: the reader catches the falling strokes of two instruments
  on a track with lines for the beats,
  with two fingers on a phone or the keys D and K, picks a level (Easy, Normal or Hot tempo, Easy first) and earns a star for every level passed with both hands. The first time, the game
  leads through listening, one hand, the other hand and both. No mouse is needed: T opens the game and Space confirms every
  next step. The help shows on the first visit and behind the question mark of the window. When it is too fast, the page slows down and practises one hand, the
  other and then both. The site counts the rounds, their success, the time until the rhythm is learned, how long the game is
  open and where it is left.
- The footer of every page shows the version of the standard and the day of the last update of the site.

### Changed
- The line-ups have five pages, one for each group, and an index by name and by size.
- The menu has the parts Dances, Music and Fields, and every kind of music value stands directly under Music.
- The genres have ten pages, one for each group, and an index by name and by dance (`data/genre-pages.yaml`). Old links to a
  genre still work.
- The rhythm player plays recordings of real instruments from public-domain libraries (CC0, listed in
  `scripts/rhythm-sounds.mts`). Guitars and banjo are computed as plucked strings, and Manouche Swing uses the low chord of
  la pompe.
- The pages of rhythmic feels, moods, song forms, ensembles and instruments start with an overview to scan, as the genre
  page does. The descriptions are closed until the reader selects a name.
- The page of a dance without a video asks dancers to suggest one, and "Help us get it right" says what a good video shows.

## [0.6.0-beta.1] - 2026-12-23

### Added
- The field `relation_to_original` (`SDTS_RELATION_TO_ORIGINAL`): original, re-recording or cover.
- The field `ai_involvement` (`SDTS_AI_INVOLVEMENT`): ai-generated or ai-assisted, with the meaning of the labels that the
  music industry announced in July 2026. No value means no information.
- The field `matrix_number` (`SDTS_MATRIX_NUMBER`): the matrix number of a 78 rpm side, with the take.
- The standard-library field `musicbrainz_work_id`, under the names that Picard uses.
- The page "A song through time" shows how these fields change when a song is covered, recorded again or released again.

### Removed
- The value `reissue` of the proposed field `recording_origin`: the release year beside the original release date shows it.

### Fixed
- The documentation site knows its own address (`site_url`), so `sitemap.xml` lists the pages and each page names its
  canonical address.

### Changed
- **The spec version is 0.4.0-draft** (it was 0.3.0-draft): new fields, a removed value and the meaning of `TDOR` below.
- `original_title` is active, so programs may write it.
- `TDOR` is the first release of this recording, as ID3v2.4 defines it, also for a cover. The old text gave it the date of the
  work.
- East Coast Swing is a current dance again, with a page, a selection rule, sources and the aliases `Eastern Swing` and
  `Triple Swing`. It was deprecated in favour of Boogie Woogie, which is a different, European dance.
- The drawing of a track with its choruses moved from the start page to the page of `song_form`, which says that the tag
  holds only the form and not where its parts begin. A field may have such a picture (`illustration` in
  `data/fields.yaml`).
- The field `bpm` is named BPM, no longer BPM (raw), and its description states one rule: it is the beat that dancers
  step to, so a detector value at half or double the beat is corrected. The old text called it the raw detector value and
  also asked for the danced beat. When the dances of a track count its beat at different speeds, the value belongs to the
  first dance.
- The pictograms of `valence` are five faces from sad to glad with the one at the value coloured, in place of one face
  and a number, so the place on the scale shows. A value between two faces colours half of each.
- "Danced at" on the page of a dance names all the usual kinds of event, the most usual first, for every dance. Each links
  to a web search for such events. `data/dance-evenings.yaml` lists them by dance, with the sources of each.

## [0.5.0-beta.2] - 2026-12-22

### Added
- The README of the repository opens with a picture of one record and its tags (`docs/images/banner.svg`, generated),
  compares three dances at one tempo (`docs/images/same-tempo.svg`, generated) and shows which dances the
  selection rules find for the record. The details of the packages moved to `dotnet/README.md`.
- Every scale has pictograms (`pictogram` in `data/fields.yaml`, spec: Pictograms): a lightning bolt for `energy`, a
  pair of footprints for `danceability`, one face from sad to glad for `valence`. The drawings of all values are in
  `docs/images/scales/`.
- `data/vocabulary/selection_rules.yaml`: which tags say that a song suits a dance, and how much each one counts. Every
  dance has a rule except Line Dance, whose songs follow the choreography. The spec
  defines the groups that follow from a rule (spec: Selection rules); `conformance/vectors/selection/groups.json` pins them.
- `SongSelector` in `SocialDanceTaggingStandard.Taxonomy.Selection` computes these groups in .NET.
- The optional wide tempo band of a dance, `tempo_wide_min`/`tempo_wide_max` (spec: Tempo bands), in .NET
  `Dance.TempoWide`. Balboa: 150–240 BPM. Seven ballroom dances have one for
  social tempos.
- Every dance page and the 29 genres people dance to most tell how they came about: a short recipe with years and sources
  (`data/origins.yaml`).
- The page of a dance names the kinds of event where people dance it, each with a source (`data/dance-evenings.yaml`).

### Security
- `SocialDanceTaggingStandard.Taxonomy` uses YamlDotNet 18.1.2: in 18.1.0 a crafted YAML file could end the program
  (GHSA-r5w3-c3gf-w53h).
- A personal vocabulary file with a list or a map as a key is refused with `SdtsVocabularyException`; before, the key was
  read as meaningless text.

### Fixed
- The C# examples in the documentation compile again: they pass `PackIds` and `DimensionIds` instead of strings.
- The samples and the documentation no longer use codes with `#` (`#LH`) as if the baseline knew them.
- The dance Son Cubano lists the genre Son Cubano among its typical genres.
- Charleston, Boogie Woogie, Rockabilly Jive, Electro Swing, Triple Two-Step, One-Step and five blues dances have their
  `meter`.
- Brazilian Zouk has the tempo range of its music, 80–100 BPM in place of 100–130.
- Bachata, Bolero, Cha-Cha-Chá, Mambo, Merengue, Rumba (Cuban) and Son Cubano have the parent genre `Latin`. `Latin` is
  no longer a typical genre of single dances.
- Laminu, Slow Balboa, Country Two-Step, Country Waltz and Chicago Triple have their core rhythmic feels. The list of feels no longer says
  that no dance uses `Two-step` and `Western Swing Shuffle`.
- The description of Country Cha-Cha no longer claims a straight backbeat, for which no source was found.

### Changed
- **Breaking:** the five International dances with a relative of the same name have shorter names, which fit a player:
  `Cha-Cha (Intl)`, `Samba (Intl)`, `Rumba (Intl)`, `Jive (Intl)` and `Tango (Intl)`. The old names
  (`Cha-Cha-Cha (Ballroom)`, `Tango (International)` and so on) are aliases, so tagged files still resolve; the ids
  and the constants in `Dances` do not change.
- **Breaking:** the packages target `net10.0` in place of `net8.0`, because .NET 8 left support on 2026-11-10. An
  application on .NET 8 or .NET 9 stays on `0.5.0-beta.1`.
- The page of a dance with a selection rule has one section "How to choose a song" in place of "How fast" and "Which
  music".
- An application shows `energy` and `danceability` with their pictograms, no longer as stars; stars belong to `rating`.
  The stored numbers do not change.
- The documentation site: a field page starts with what the field is for and how to rate it, a dance page has a short
  list of facts, the start page lists the dances by family, and tables and rhythm grids fit a phone. In the menu
  the name of a dance group opens the page of the group, and West Coast Swing and Carolina Shag stand beside Swing,
  because each has its own music and events; their tags still belong to the group `Swing`. The old addresses of the
  five renamed dance pages lead to the new pages.

## [0.5.0-beta.1] - 2026-12-19

### Changed
- **Breaking, spec `0.3.0-draft`: five-step scales.** Every scale field (`rating`, `energy`, `valence`, `danceability`)
  is defined and shown in five steps with half steps between them (spec: Scales). A unipolar scale stores 1 to 10
  and is shown as half stars (value / 2); a bipolar scale stores 1 to 9 around a neutral 5 and is shown as -2 to +2.
  A scale has no `0`: an absent tag means unknown.
- `energy`, `valence` and `danceability` define five anchors each, worded by what a dancer feels and what a DJ hears
  (`scale` in `data/fields.yaml`, shown on the field pages). The anchors of `energy` keep the meaning of its old
  even steps.
- **Breaking:** `valence` is bipolar and stores 1 to 9 with 5 neutral; values 1 to 9 keep their number and a `10`
  written before `0.3.0-draft` means `9`. The mood vocabulary's valence axis is 1 to 9 too (`Joyful` 10 → 9), and
  `ValenceLevel` covers 1 to 9.
- **Breaking:** `danceability` rates only how clearly and predictably the music shows a dancer the beat and the
  phrase (4 stars: a beginner is never caught out; 5 stars: a class can drill a figure). Floor pull belongs to
  `rating`. Tracks rated 8 to 10 for floor pull need a new value.

- **Breaking:** `vocality` holds only how much of the track is sung: `Instrumental`, `Feature` or `Vocal`, with `Scat`
  and `Spoken` as kinds of `Vocal`. Who sings is the new field `lead_vocal` (`SDTS_LEAD_VOCAL`: `Male`, `Female`,
  `Duet`, `Group`), so a big-band track with a male vocal chorus is `Feature` and `Male` at once. The old values
  and legacy forms (`Vocal Male`, `VXF`, `Vocal Female (featured)`) are aliases in both dimensions; a reader that
  finds `Male`, `Female`, `Duet` or `Group` in `vocality` reads it as `Vocal` with that lead vocal.
  `Vocalities.VocalMale`, `VocalFemale`, `VocalGroup` and `Duet` are removed; use `LeadVocals`.
- **MediaMonkey:** the column Custom3 holds both fields as one text (`Vocal Male`, `Feature Female`), because
  MediaMonkey has no free column. `MediaMonkeyMirror` joins them on export and splits them on import.
  A value translator sees each part in its own field, and `WriteCanonical` and `GetCanonical` take `lead_vocal` too.

### Added
- Dances Laminu and Slow Balboa in the swing pack. `Slow Bal` and `SBL` now name Slow Balboa (70-110 BPM), no longer
  Balboa, whose band stays 160-220.
- The pack `country` (Country Western): Country Two-Step, Triple Two-Step, Country Waltz, Country Cha-Cha, Country
  Swing, Nightclub Two-Step and Line Dance. Line Dance has no tempo band: a line dance's choreography goes into
  `routine`. Polka takes the aliases `Country Polka` and `Western Polka`. `DanceTradition.CountryWestern`.
- `lead_vocal`: the field, its vocabulary (`LeadVocals`, `Vocab.LeadVocal()`), `FieldIds.LeadVocal`,
  `SdtsKeys.LeadVocal` and `SdtsRecord.LeadVocal`.
- `VocalityColumn.Join` and `VocalityColumn.Split` for the text of MediaMonkey's column Custom3.
- `ScaleKind` (`Unipolar`, `Bipolar`), `FieldMetadata.ScaleKind`, and `ScaleKind.MaxValue` and
  `ScaleKind.Position(value)` for the stars or position a stored value is shown at.

## [0.4.0-beta.1] - 2026-12-19

Package version 0.4.0-beta.1. A consumer reads and writes MP3, MP4, FLAC and Opus files through `ISdtsContainer` alone,
without naming a type of `.Id3`, `.Mp4` or `.Vorbis`.

### Changed (breaking)
- **The spec version is 0.2.0-draft** (it was 0.1.0-draft): new standard fields `original_artist`, `original_album` and
  `original_release_date`, and the rules for rating owners and MediaMonkey columns. `SdtsStandard.Version`, the
  `sdts_version` stamp and every conformance vector's `suite_version` change with it, so a file stamped
  `sdts_version=0.1.0-draft` no longer compares as current.
- **The container contract moved to the core package**, namespace `SocialDanceTaggingStandard.Containers`:
  `ISdtsContainer`, `ISdtsLyrics`, `ISdtsKeyAndGain`, `ISdtsAudioData`, `ISdtsStreamFacts` and their value types,
  `SdtsRecord`, `SdtsFile`, `InvolvedPerson`, `MusicianCredit`, `PopmRating`, `PopmOwner`, `SdtsAudioRange`,
  `SdtsStreamFacts`, `Region` and `SdtsUnreadableFileException`. Replace `using SocialDanceTaggingStandard.Id3;` with
  `using SocialDanceTaggingStandard.Containers;` where only these types are used. `ISdtsId3Tagged` and `Id3Tag` stay
  in `.Id3`; `SdtsFile.OpenId3` and `EditId3` are now an extension block in `.Id3`, like `OpenMp4`, `OpenOgg`,
  `OpenFlac` and the `.Files` openers. The protected helpers of `SdtsRecord` take a `TagKey`.
- **`ISdtsContainer.UserText` is an `ISdtsListSource`** (it was an `ISdtsSource`): `GetValues(TagKey)` and
  `SetValues(TagKey, IReadOnlyList<string>?)` read and write one value per element, so `"; "` inside a value is kept;
  `[]` keeps a key present without a value, `null` removes it, and `PresentKeys` lists the present-empty keys that
  `Keys` leaves out. MP3 writes one `TXXX` with several strings, MP4 one `----` item with one `data` atom per value,
  Vorbis one field per value. An implementation of `ISdtsContainer` outside the library adds the new members below.
- `ISdtsContainer` gains `Format`, `Capabilities`, `Ratings`, `SetRating(PopmOwner, int?)`, `OriginalArtists`,
  `OriginalAlbum`, `OriginalReleaseDate` and `RawEntries`.
- A value a format cannot hold is refused with `SdtsFieldNotSupportedException` (a `NotSupportedException`, with
  `Format`, `Field`, `FieldId` and `Reason`) when it is set, before anything changes; the untyped
  `NotSupportedException` of a comment with a description in MP4 and Vorbis comments, and the `ArgumentException` of a
  Vorbis field name that cannot be written, are replaced by it. `Save` of WAV and AIFF throws it with
  `RefusalReason.ReadOnlyFormat`.
- `MediaMonkeyMirror` chooses its map by `ISdtsContainer.Format`: an Ogg file named `.mp3` mirrors to the Vorbis
  columns instead of throwing, and a WAV or AIFF file mirrors to the `COMM:Songs-DB_*` frames like an MP3.

### Added
- **MediaMonkey columns on every container.** `MediaMonkeyColumns.Open(ISdtsContainer)` reads and writes Occasion,
  Custom1 to Custom10 and Quality by `MmNamedColumns` id: `COMM:Songs-DB_*` and `TXXX:Quality` in ID3 (Occasion also
  writes its `MusicMatch_Situation` twin), `----:com.apple.iTunes:<NAME>` in MP4, the field `<NAME>` in Vorbis
  comments. Quality in Vorbis comments has no known home and is refused with `RefusalReason.NoHome`.
  `MediaMonkeyColumns.KeyOf(column, TagFormat)` names where a column is stored.
- **Ratings by owner.** `Ratings` lists `OwnedRating` (owner, POPM byte, source); `SetRating` writes ID3
  `POPM:<owner>` and Vorbis `RATING:<owner>` as a fraction from 0.0 to 1.0. A bare Vorbis `RATING` with a `.` reads as
  a fraction. MP4 keeps only the `no@email` rating and refuses another owner (`ContainerCapabilities.HasRatingOwners`).
- **Original release fields.** `original_artist`, `original_album` and `original_release_date` are standard-library
  fields: ID3 `TOPE`, `TOAL`, `TDOR` (`TORY` read in ID3v2.3), Vorbis `ORIGINALARTIST`, `ORIGINALALBUM`,
  `ORIGINALDATE` (also reading `ORIGARTIST`, `ORIGALBUM`, `ORIGINALYEAR`, `ORIGYEAR`), MP4
  `----:com.apple.iTunes:ORIGINAL ARTIST`, `ORIGINAL ALBUM`, `ORIGINAL DATE`, the names MediaMonkey 2024 writes (also
  reading the names without a space, in any case). MediaMonkey writes the original title into `TOAL`. Vorbis comments
  also read `UNSYNCEDLYRICS` when `LYRICS` is absent.
- **Provenance.** `TagFormat`, `SourceKey` (`ForUserText`, `ForComment`, `Id3Frame`, `Mp4Atom`, `Mp4Freeform`,
  `VorbisField`, `Matches`) and `FieldSources.Of(FieldId, TagFormat)`, generated from `data/fields.yaml`, name where a
  value is stored. `data/fields.yaml` now names the Vorbis and MP4 homes of `key` and `isrc`; `source_link` has none and
  says why.
- **Raw view.** `ISdtsContainer.RawEntries` lists every ID3v2 frame, MP4 `ilst` atom or Vorbis comment field (and the
  ID3 chunk frames of a FLAC file) in file order, duplicates and empty values kept, with the binary payload of a binary
  entry and the region it can be written through (`RawTagEntry`, `TagRegion`, `IsPrivate`, `IsUserText`,
  `IsComment`).
- `ContainerCapabilities` tells whether a container saves, keeps comment descriptions and keeps ratings of other
  owners. A file that TagLib# reads as possibly corrupt is not writable, and its `Save` throws
  `SdtsUnreadableFileException` before anything is written (it was TagLib's `InvalidOperationException`).
- `RawTagEntry.RegionKey`: the key of `UserText` or `Comments` that a writable raw entry is written through.
- `ISdtsContainer.StoredGenres`: the genres of the container's own tag, without the ID3v1, APEv2 or RIFF INFO genres
  that `Genres` falls back to in an ID3 container.
- `ISdtsContainer.TrackNumber` and `DiscNumber`, read-only: the number before the total of ID3 `TRCK`/`TPOS`, MP4
  `trkn`/`disk` and Vorbis `TRACKNUMBER`/`DISCNUMBER`; null when absent or 0.
- `dotnet/tests/SocialDanceTaggingStandard.ContainerOnlyTests`: a consumer of the core, `.Files` and `.MediaMonkey`
  only, whose tests run on MP3, M4A, FLAC and Opus and whose metadata names no binding type.

### Fixed
- **Saving keeps what it did not change.** An MP3 whose tag is stored as ID3v2.4 writes every unchanged frame back
  byte for byte, now also `APIC`, `POPM`, `UFID`, `GEOB`, `PCNT` and unknown frames; the tag is still saved as
  ID3v2.4, so a file stored as ID3v2.3 is rewritten. A Vorbis comment keeps the spelling of its field names, its empty
  fields and its vendor string; an Ogg file keeps the comment packet, while TagLib may lay out the header pages anew.
- Saving an MP3 through `Id3File` no longer appends an ID3v1 tag (or any tag) behind the audio of a file that had
  none; TagLib# 2.3.0 creates an ID3v1 tag in memory when it opens an MPEG file. An ID3v1 or APEv2 tag on disk stays
  byte for byte.
- The raw view of an MP3 gives the URL of a `WXXX` frame and the stored body as `Binary`, and the next save writes
  the frame back unchanged; TagLib# lost its description and URL once it parsed the frame.
- `UserText.SetValues(key, null)` and `SetValues(key, [])` remove a Vorbis field present only with empty values, and
  setting `Lyrics` to null removes an empty `UNSYNCEDLYRICS`.
- MP4 freeform items keep an empty value in a list as an empty `data` atom; a list of only empty values is refused
  with `SdtsFieldNotSupportedException` (`ValueNotRepresentable`), since it would read back as no values. A key reads
  an item named in another case when none has the exact name, and a write replaces every case variant with one item of
  the given name. Before, a variant in another case was a separate key and was left beside the written item.
- A FLAC file whose tags are only in an ID3v2 tag in front of the stream seeds the Vorbis comments also with the
  original artist, album and release date and with every rating that has an owner.
- `MediaMonkeyColumns` reads an ID3 column from a `COMM:Songs-DB_*` frame of any language, preferring the first
  non-empty one; a write leaves one frame of the description, in the language `XXX`.

## [0.3.0-beta.4] - 2026-12-18

### Changed
- **Fragmented MP4 is writable.** `Mp4File.Save` no longer throws `NotSupportedException` for a fragmented file. When the
  movie box changes size, it moves every absolute offset that TagLib leaves behind: the `base_data_offset` of each `tfhd`
  and the `moof_offset` of each `tfra` entry. A `moof_offset` moves by the shift of the top-level box it points into, a
  `base_data_offset` by the shift of the box its data lies in (the base plus the `trun` data offset). A file whose
  offsets a save could not keep is refused before anything is written: `SdtsUnreadableFileException` for boxes or
  offsets that do not fit the file, `NotSupportedException` for more or fewer than one movie box, a `sidx` before it, an
  offset or fragment data in it, the data of one track fragment on both sides of it, or a tag list in a `udta` outside
  it. A 32-bit `tfra` offset that cannot hold its moved value undoes the save and throws `NotSupportedException`, the
  file as it was. `InvalidOperationException` means that TagLib changed a top-level box other than the movie box: the
  tags are written and the fragment offsets are not; no layout that passes the checks is known to reach it with
  TagLib# 2.3.0. `Save` holds the file exclusively from the read of the offsets to the last write.
  `FindAudioRange` stays null for a fragmented file.
- The docs of the openers and of `ISdtsAudioData` say which lock makes an open throw `IOException`: on Windows another
  handle with write access or without read sharing, on Linux and macOS only an exclusive one (`FileShare.None`).

## [0.3.0-beta.3] - 2026-12-18

### Added
- **Audio range and audio digest.** `ISdtsAudioData` (`FindAudioRange()`, `OpenAudio()`) and `SdtsAudioRange` in
  `SocialDanceTaggingStandard.Id3`, implemented by `Id3File`, `Mp4File` and `VorbisCommentFile` (`OggFile`, `FlacFile`):
  the byte range of the audio without tags and a read-only stream of it. `SdtsAudioDigest.Compute(ISdtsContainer)` in
  `SocialDanceTaggingStandard.Files` returns a SHA-256 digest that a tag-only change leaves unchanged: `sha256:` over the
  audio range of MP3, MP4 and FLAC, `sha256-packets:` over the audio packets of Ogg (Opus and Vorbis), because a writer
  renumbers Ogg pages on a tag change. `ComputeWhole` and `ComputeSampled` (`sha256-sampled:`, for an uncompressed range
  over 16 MiB) serve a consumer's own containers. The result is null when the audio cannot be told apart from the
  metadata. An MP3 without any tag is all audio, so its digest covers the whole file and stays the same after a first
  save adds tags. A `sha256:` value on an Ogg file is the older form over the audio pages (`ComputeWhole` over
  `FindAudioRange()`), which a tag change can alter; a consumer checks it that way and replaces it with the
  `sha256-packets:` value. A FLAC file's trailing APEv2, ID3v2 and ID3v1 tags are found in any order and number, as
  TagLib finds them, and an APEv2 tag in front of the stream is skipped like an ID3v2 tag.
- The private frames `TXXX:FS_AUDIO_HASH` (the audio digest) and `TXXX:FS_DUPLICATE_GROUP` (duplicate grouping) in the
  catalog of private frames.
- **WAV and AIFF, read-only.** `WavFile` and `AiffFile` in `SocialDanceTaggingStandard.Id3` open `.wav` and `.aif`/`.aiff`
  files, and `AudioFileFormats.Default` opens them by extension. They read the tag of the ID3 chunk (`id3 `, `ID3 ` or
  `ID32`); in WAV, a field the chunk leaves empty falls back to the RIFF `INFO` list (`WavFile.Info`, `RiffInfo`,
  `RiffInfoId`). An ID3v2.2 or ID3v2.3 chunk is read with its legacy text restored, so "AC/DC" stays one artist.
  Duration, sample rate and bitrate come from the `fmt ` or `COMM` chunk; a missing one leaves them 0. A missing, empty or
  cut-short `data` or `SSND` chunk leaves the audio range null, but the file opens. A set changes only memory, and `Save`
  throws `NotSupportedException`. `SdtsAudioDigest.Compute` hashes the WAV `data` payload as `sha256-data:` (or
  `sha256-data-sampled:` over 16 MiB, constants `DataPrefix` and `DataSampledPrefix`) and the AIFF sound data as
  `sha256:` (or `sha256-sampled:`).
- **Format descriptor.** `AudioFileFormat` with the factories `ReadWrite` and `ReadOnly` (each with an optional tags-only
  opener), `AudioFileFormats.With(extensions, AudioFileFormat)` and `AudioFileFormats.TryGet`. `Edit` refuses a read-only
  format with `NotSupportedException` before it opens the file.
- **Tolerant open.** `AudioFileFormats.Load(file, parseBudget)` and `LoadTagsOnly` return an `AudioOpenResult`: `Opened`,
  `Unsupported`, `Missing`, `Damaged` (with the `SdtsUnreadableFileException`) or `TimedOut` (the parse goes on in the
  background; `Abandoned` completes when it ends and never faults). A locked or denied file still throws its
  `IOException` or `UnauthorizedAccessException`, because a retry can succeed. `Timeout.InfiniteTimeSpan` parses on the
  calling thread.
- **Tags-only open.** `OpenTagsOnly` on `Id3File`, `WavFile`, `AiffFile`, `Mp4File`, `FlacFile`, `OggFile`,
  `AudioFileFormat` and `AudioFileFormats` reads and saves the tags without parsing the audio; duration, bitrate, sample
  rate and codec are then unknown.
- **`SdtsUnreadableFileException`** (`File`, the TagLib exception as `InnerException`) in `SocialDanceTaggingStandard.Id3`.
  It derives from `Exception`, not `IOException`, so that a retry handler does not retry a damaged file.
- **Stream facts.** `ISdtsStreamFacts.StreamFacts` (`SdtsStreamFacts`: `SdtsAudioCodec`, `SdtsAudioContainer`, channels,
  bits per sample of a lossless codec, `CodecDescription`) on every container. MP4 tells AAC, MP3 and ALAC by the sample
  entry and its `esds` object type; WAV tells PCM and IEEE float, also inside `WAVE_FORMAT_EXTENSIBLE`; a codec it cannot
  tell is `Unknown`. The wording of `CodecDescription` is TagLib's and may change.
- **Key, lyrics and ReplayGain.** `ISdtsKeyAndGain` (`InitialKey`, `ReplayGainTrackGain`) and `ISdtsLyrics` (`Lyrics`) on
  every container: ID3 `TKEY`, `USLT` and `TXXX:REPLAYGAIN_TRACK_GAIN`; Vorbis `INITIALKEY`, `LYRICS` and
  `REPLAYGAIN_TRACK_GAIN`; MP4 `----:com.apple.iTunes:initialkey`, `©lyr` and the `REPLAYGAIN_TRACK_GAIN` freeform atom.
  The ReplayGain name and the MP4 key name match in any case. A FLAC file reads a value its Vorbis comments lack from its
  ID3 tag, field by field. `ReplayGainTrackGain` is a `Decibels` value (new in the core package: `TryParse` reads the
  invariant culture with an optional `dB` suffix; `ToString` gives `-6.50 dB`); a first value that does not parse reads
  as null. `VorbisCommentFile.CommentOrDescription` falls back from `COMMENT` to `DESCRIPTION`.
- **ID3 frames without TagLib.** `Id3Tag` lists, reads, writes, copies and removes the frames of an ID3v2 tag: text
  frames, `TXXX`, `COMM`, `USLT`, `PRIV` and `POPM` (`Id3Frame` and its sealed subclasses, `Id3TextEncoding`,
  `Id3PrivateOwner`), plus the taxonomy accessors of `Id3TaxonomyExtensions` as members. `ISdtsId3Tagged.Id3Tag` gives it
  for `Id3File`, `WavFile`, `AiffFile` (null without an ID3 chunk) and `FlacFile` (null without an ID3v2 tag).
  `Id3Tag.CreateDetached()` makes an empty ID3v2.4 tag. `Id3UserTextSource` and `Id3CommentSource.Over` also take an
  `Id3Tag`. A consumer needs no TagLibSharp reference for any of it.
- `Id3Frames.TKEY`, `Id3Frames.TDRC` and `Id3Frames.TSRC`, generated from the standard-library fields of
  `data/fields.yaml`.
- `ISdtsKeyedSource.Keys` in the core package lists the keys of a user-text source in file order; the TXXX source of an
  MP3, the freeform source of an MP4 file and the field source of an Ogg or FLAC file implement it.
- `Mp4File.IsFragmented` tells before a `Save` that the file is fragmented and cannot be written.
- `MmNamedColumns.Custom8` and `MmNamedColumns.Custom10`: every MediaMonkey comment column has a name, also when it is not
  mirrored.

### Changed
- **Breaking:** the constructors of `Id3File`, `Mp4File`, `OggFile` and `FlacFile`, and `AudioFileFormats.Open` and
  `SdtsFile.Open`, throw `SdtsUnreadableFileException` where they threw TagLib's `CorruptFileException`,
  `UnsupportedFormatException` or `EndOfStreamException`, which is now its `InnerException`. A catch of a TagLib
  exception no longer runs.
- **Breaking:** `Id3File` sets the tag version to 4 when it opens a file, so `Save` writes an ID3v2.3 tag as ID3v2.4.
  A host that sets TagLib's `Id3v2.Tag.ForceDefaultVersion` overrides this, and with ID3v2.3 the `TMCL` credits are lost.
- `AudioFileFormats.Default` supports `.wav`, `.aif` and `.aiff`; `Supports` and `Open` accepted none of them before.
  `Edit` and `SdtsFile.Edit` on them throw `NotSupportedException` without opening the file. A consumer that registered
  its own WAV or AIFF format with `With` keeps it. A WAV digest of the built-in container starts with `sha256-data:`
  and does not equal a `sha256:` or `sha256-sampled:` value a consumer computed over its own WAV range; an AIFF digest
  covers the same bytes as before.
- ID3 text is written with one encoding rule: an SDTS writer keeps a frame's encoding while the new text fits it and
  writes UTF-8 otherwise; a new frame is UTF-8. The `Title`, `Album`, `Grouping`, `Year` and `Bpm` setters and the `TXXX`
  and `COMM` sources no longer force UTF-8 on a Latin-1 frame.
- A save through `Id3File`, `FlacFile` or `SaveKeepingMusicianCredits` widens a Latin-1 frame whose text no longer fits
  to UTF-8, also one edited through the TagLib `Tag` (text, `TXXX`, `COMM`, `USLT`, `SYLT`, `USER`, `APIC`, `GEOB`);
  before, the letters became `?`. `WXXX` is left as it is, because TagLib# 2.3.0 loses its URL once its fields are read.
- A save writes every stored ID3v2.4 frame whose value did not change back byte for byte (text frames, `TXXX`, `COMM`,
  `USLT`, `PRIV`), when the tag on disk is ID3v2.4 without tag-level unsynchronisation. A frame of size 0 or one that
  cannot be parsed no longer makes the save throw; it is rendered from the tag, or dropped at size 0, as TagLib does.
- An MP3's `Title`, `Artists`, `Album`, `Year`, `Comment` and `Genres` fall back to an APE tag, then to ID3v1, when the
  ID3v2 value is empty, as TagLib's combined tag reads them. Once set, even to null, such a field reads only ID3v2.
  The fallback tags are never written.
- `SetCanonicalComment` keeps an existing empty-description `XXX` comment frame in place instead of replacing it.
- A `Year` above 9999 removes `TDRC`.
- Frame handles and the `Tag` stay valid after `Save`.
- A FLAC file with only an ID3 tag copies `TKEY` to `INITIALKEY` and `USLT` to `LYRICS` when it is saved.
- An MP4 `initialkey` atom is matched in any case; setting the key collapses `INITIALKEY` and `initialkey` atoms into one
  `initialkey`.

## [0.2.0-beta.2] - 2026-12-14

### Changed
- **Tempo bands** of 23 dances follow the rule in the spec: the tempos at which ordinary dancers dance a whole song in
  comfort. Every band names its sources in `tempo_note` and says when it is an estimate. Examples: `Balboa` 160–220 BPM
  (it was 180–300), `Salsa` 160–220 (it was 150–250), `Blues` 60–120 (it was 50–160).
- `Milonga` (dance and genre) is counted by the walking beat: 75–120 BPM (it was 110–138).
- `One-Step` (115–130), `Fox Trot` (120–185) and `Polka` (105–125) have a band for the first time.

## [0.2.0-beta.1] - 2026-12-14

### Added
- **Documentation.** Every dance has a page with what to listen for, its tempo and its Wikipedia article, most also with
  a video and example recordings. Every
  rhythmic feel has a page that draws and plays its pattern beside a recording. The page of a field lists its values. A
  trail at the top of every page leads back, and a bar opens a comment form for readers who do not program.
- **Pack `disco`** with the dances `Hustle` (100–130 BPM) and `Discofox` (110–130 BPM), and the dance
  `Rockabilly Jive` (140–200 BPM, an estimate) in the pack `swing`. New ids: `PackIds.Disco`, `DanceTradition.Disco`, `Dances.Swing.RockabillyJive`.
- The social `Cha-Cha-Cha` (110–130 BPM) in the pack `street-latin`. New id: `Dances.StreetLatin.ChaCha`.
- **Rule for tempo bands.** The spec says how the two ends of a dance band are set: comfortable social dancing, the same
  test for both ends, two independent sources.
- **Artist country.** `artist_country` is `active` and holds several countries, one ISO 3166-1 alpha-2 code for each
  (`US; GB`), in the order of the artists. The new **Artist country** rule says how to tag bands and collaborations.
- **Spec rules** for private fields, unknown content, tempo bands and the display of scales. The conformance vectors
  `reader/unknown-fields.json` say what a reader ignores and a writer keeps.
- `isrc` (`TSRC`) in `data/fields.yaml`.
- The constraint `unique` and the validation error `duplicate`.
- The build checks the public API against `PublicAPI.*.txt`, and CI scans the history for secrets.
- [Interop check](docs/sync/interop-check.md) with mutagen and FFmpeg.

### Changed
- **Breaking:** the name `Cha-Cha-Cha` (id `cha-cha`, code `CC`) now means the social dance. The competition dance is
  `Cha-Cha-Cha (Ballroom)` (id `cha-cha-ballroom`, code `CCB`, `Dances.Ballroom.ChaChaBallroom`), like the other ballroom
  dances with a social relative. Retag files of the competition dance.
- The tempo band of `Lindy Hop` is 120–200 BPM (it was 120–240).
- `Fox Trot` is described as the social foxtrot from 1914 to today, not only as a dance of the 1910s.
- **Breaking:** `SdtsRecord.ArtistCountry` (`string?`) is now `ArtistCountries` (`IReadOnlyList<string>`).
- **Breaking:** `lyric_language` is stored in the standard frame `TLAN` (`LANGUAGE` in Vorbis comments and MP4) with
  ISO 639-2 codes (`eng`, `zxx` for a track without words). `ISdtsContainer` has the new member `LyricLanguages`, and
  `SdtsRecord.LyricLanguages` is now `SdtsFile.LyricLanguage`. The field stays `proposed`.
- A reader MUST, not SHOULD, ignore an `SDTS_*` field it does not recognise.

### Deprecated
- The dance `Jive` in the pack `swing`, replaced by `Rockabilly Jive`. A file tagged `Jive` still resolves. Up to
  0.1.0-beta.3 `Jive` was described as the competition dance: retag such files `Jive (Ballroom)`.

### Removed
- **Breaking:** the four values of the dimension `routine` (`Routines.ShimSham`, `BigApple`, `TrankyDoo`,
  `JitterbugStroll`). There are too many choreographies to document. The field `routine` and its frame stay and take any
  name; stored names are kept as written, and an overlay can list the routines of a scene.
- The beat-grid pictures `docs/audio/rhythmic_feel/*.svg`; `docs/images/feels/` holds the new ones. The audio
  files beside them stay for the library, but the site no longer plays them.

### Fixed
- The tempo of `Son Cubano` reaches 210 BPM (it was 180), and `Zouk` is 60-90 BPM (it was 100-130).
- `Disco` and `House` name `Straight 4` as their typical feel.
- **Rhythmic feels**, checked against published teaching material. Every feel has an example recording that people dance to.
  - `subdivision` is `mixed` for `Boogie Shuffle`, `NOLA Shuffle` and `Second Line`; `pulse` is 4 for `Bossa Nova`.
  - `accent` is `on-beat` for `Habanera`, `Piedmont Shuffle`, `Delta Shuffle` and `Bachata (Derecho)`, and `off-beat` for
    `Zouk-Lambada` and `Bolero-Rumba`. `Kizomba` is in the cluster `latin`.
  - Tempo: `Two-step` 130-210 BPM, `Backbeat` from 80; new ranges for `Viennese Waltz` and `Paso Doble March`.
  - Aliases: `La Pompe` is new; `España Cañí` (a piece of music) and `Tango Staccato` (another technique) are gone.
  - Corrected descriptions, among them `Shuffle` (accent on beats 2 and 4), `Straight 4`, `Two-step` and `Tango Síncopa`.
- Path ingest reports an unrecognised token under `on_unknown_token: keep` too, and no longer reports short words
  inside the title.
- `Dimension.Resolve` finds the term of a value with an unknown grade (`Lindy Hop:strong`).
- A confirmation gate with further parts after the CRC keeps its CRC, and an unreadable entry of an unknown field
  survives a write.
- An ID3v2.3 `TLAN` frame with several codes (`engfra`) reads as several languages.

## [0.1.0-beta.3] - 2026-12-13

### Added
- **One way to open every file.** The package `SocialDanceTaggingStandard.Files` picks the format from the file
  extension: `SdtsFile.Open`, `SdtsFile.Edit`. `AudioFileFormats.With` adds a consumer's own formats, and
  `AudioFileFormats.Open<TRecord>` / `Edit<TRecord>` open a file as the consumer's own record type.
- **FLAC files.** `FlacFile`, `SdtsFile.OpenFlac` and `SdtsFile.EditFlac` in `SocialDanceTaggingStandard.Vorbis`. Audio,
  pictures and foreign metadata blocks stay unchanged.
- **Credits in every container.** `InvolvedPeople` and `MusicianCredits` are stored in MP4 and Vorbis comments too
  (`PERFORMER`, `PRODUCER`, `ARRANGER`, `ENGINEER`, `MIXER`, `DJMIXER`, `INVOLVEDPEOPLE`). The new **Credits** rule and
  `credit_tags` in `data/fields.yaml` define the mapping.
- **Composer, lyricist and record label.** `ISdtsContainer.Composers`, `Lyricists` and `Labels`; `composer`, `lyricist`,
  `label` and `album_artist` in `data/fields.yaml`. The label is `TPUB`, never `TALB`.
- **`SaveKeepingMusicianCredits()`** for code that saves through TagLib# itself, which drops the `TMCL` frame.
- **`RestoreLegacyId3Text()`** for code that opens ID3v2.2 and ID3v2.3 files through TagLib# itself.
- **Older gate tokens.** `BPM`, `Key`, `Genres`, `Moods` and `Occasions` in `confirmation_gates` read as field ids.
- **MP4 files.** The package `SocialDanceTaggingStandard.Mp4` reads and writes `.m4a`, `.m4b` and `.mp4` through the
  same gateway as MP3: `SdtsFile.OpenMp4`, `SdtsFile.EditMp4`, `Mp4File`. A fragmented file is read-only.
- **Opus and Ogg Vorbis files.** The package `SocialDanceTaggingStandard.Vorbis` does the same for `.opus` and `.ogg`:
  `SdtsFile.OpenOgg`, `SdtsFile.EditOgg`, `OggFile`. The new **Vorbis comments** rule in the spec says which fields
  are repeated and which are one delimited value.
- **MediaMonkey columns in MP4 and Opus files.** `MediaMonkeyMirror` bridges any `ISdtsContainer`; outside MP3 it uses
  the column names MediaMonkey reads there (`MmNamedColumns`, `MediaMonkeyNamedColumnMap`).
- **`PopmRating`** converts a POPM byte to half-star steps and back; `data/fields.yaml` holds the table (`popm_bytes`).
- `data/fields.yaml` names the MP4 atom and the Vorbis field of `title`, `artist`, `album`, `grouping` and `year`.

### Changed
- **Breaking:** `SdtsFile.Edit` is now `SdtsFile.EditId3`; `SdtsFile.Edit` of the `.Files` package handles every format.
- **Breaking:** `ISdtsContainer` has the new members `Composers`, `Lyricists` and `Labels`.
- **Six fields are `active`:** `energy`, `valence`, `intro_duration`, `fade_out_duration`, `playback_start` and
  `playback_stop`. 12 of the 33 fields stay `proposed`.
- **Several values in ID3v2.4.** Artists, album artists, composers, lyricists, genres and moods are written as separate
  text values of the frame; both forms are read. `TXXX:SDTS_*` and `TPUB` stay one delimited value.
- The constructor of `MediaMonkeyMirror` takes an `ISdtsContainer` instead of an `Id3File`. Existing source code compiles
  unchanged; an assembly compiled against an earlier version must be recompiled.
- **One MP4 home per field.** `rating` is the `rate` atom (0-100, 10 per half-star) and `bpm` is `tmpo`; the
  alternatives `RATING` and `BPM` are gone from `data/fields.yaml`. The new **MP4 atoms** rule requires one `data`
  atom per field, because MediaMonkey deletes every `data` atom after the first when it saves a file.

### Fixed
- Saving an MP3 file no longer deletes its musician credits (`TMCL`).
- Writing to an existing Latin-1 ID3 frame (`TXXX`, `COMM`) no longer loses letters that Latin-1 lacks.
- Saving an ID3v2.3 file no longer splits names at `/` (`AC/DC`) and no longer drops the names in `IPLS`, the credit frame
  of ID3v2.3. They are saved as `TIPL`. It also keeps `WXXX` links, no longer swaps day and month, and an ID3v2.2 file
  keeps its lyricist and the sort fields of iTunes.
- Several comments without a description, one per language, read as one joined comment instead of only the first, so a
  change of the comment no longer deletes the others. Clearing a `COMM:Songs-DB_*` column clears it in every language.

## [0.1.0-beta.2] - 2026-12-12

### Added
- **Scale steps.** `energy`, `valence` and `danceability` describe every step 1 to 10 by something a listener can check, plus
  a note on what to rate (`scale`, `scale_note` in `data/fields.yaml`, shown on the field pages).
  `FieldMetadata.Scale` (`ScaleStep`) and `FieldMetadata.ScaleNote` give them to a UI.
- **`FrameMigration.RemoveWhenTargetPresent`** removes the older name of a frame when the new one already has a
  value and reports the dropped value as `MigrationOutcome.RemovedTargetPresent`. Off by default.

### Changed
- **Private frames are `FS_*`.** The reference implementation's private frames, until now listed as `SB-*`, are
  named `FS_*` (`FS_BEATS`); `data/fields.yaml` lists the older names (`SG_*`, `SB-*`) of each. The new
  **Private frames** rule says how an owner renames its own frames. `COMM:Songs-DB_*` stays frozen.
- Clearing a `TXXX` key through `Id3UserTextSource` removes every frame with that description, not only the first.

## [0.1.0-beta.1] - 2026-11-01

### Added
- **Source link.** The standard field id `source_link` is the web page a file's audio was obtained from, stored in
  the standard ID3 frame `WOAS` (no `SDTS_*` copy): one absolute https URL in canonical form, at most one per
  file. `FieldIds.SourceLink`, `Id3Frames.WOAS`.
- **Dance `parent` and group values.** Every dance may name one `parent` (a single id, a strict tree; absent is
  the same as null). `Swing`, `Ballroom Standard`, `Ballroom Latin`, `Street Latin` and `Argentine Tango Family`
  are values a DJ can tag when a track suits the whole group; `Dimension.Normalize` drops such a group when a
  dance below it is also present. `Dimension.ChildrenOf(term)` lists the direct children.
- **Pack `early`**: One-Step, Polka and Fox Trot (alias Foxtrot, Social Foxtrot), the pre-swing social couple
  dances. `PackIds.Early`. Fox Trot is the social dance; the ballroom Slow Foxtrot stays in `ballroom`.
- **Closed groupings.** `Dimension.Grouping` (`TermGrouping`, `TermGroup`) names the term attribute that files a
  dimension's terms and lists its groups with a display label each: genre `family`, rhythmic_feel `cluster`,
  instrumentation `size`, theme `category`, and dances `family` (merged over the enabled packs). Mood,
  recording_context, recording_quality_era, credit_role, routine and song_form are flat by design; instrument
  and vocality are hierarchy-only (`parent`). `validate_data.py` gates every grouping (labels, filings, empty groups).
- **Dance colours are the dance's own**, unique across all packs and checked for 3:1 contrast against a dark
  background and a minimum OKLab distance by `validate_data.py`.
- **Rhythmic feels rank inside their cluster** by `tier`, or per scene in `feel_scenes.yaml`; a feel with neither
  fails validation.
- **Canonical-comment convention + `AppendCanonicalComment`.** The empty-description `COMM` frame (any
  language) is the user's free text: no label, prefix or schema. A tool that adds a note appends it after
  `"; "` and never rewrites, reorders or de-duplicates the existing text; structured data goes to its own
  field or a tool-private frame. `Id3TaxonomyExtensions.AppendCanonicalComment` implements the write side and
  skips a blank note or one already present, so a writer that runs twice does not stack it.
- **Blues idioms in the `blues` pack** (family `blues-idiom`): Struttin', Savoy Walk, Texas Shuffle, Chicago
  Triple, Piedmont Triple and Funky Butt, each described from blues-dance sources. None carries a tempo:
  no source gives an idiom a BPM range. Grind and Fishtail are **not** values: sources treat them as
  movement vocabulary inside jookin', with no music profile a DJ would program for.
- **Genre `West Coast Blues`**: 1940s Los Angeles / Bay Area blues by Texas and Oklahoma musicians (T-Bone
  Walker, Lowell Fulson, Charles Brown); the music Texas Shuffle is danced to.
- **Packs `west-coast-swing` and `carolina-shag`**: each its own opt-in pack because each is a separate
  scene: West Coast Swing 80–128 BPM, Carolina Shag 100–132 BPM (sources in each `tempo_note`). New ids:
  `PackIds.WestCoastSwing`, `PackIds.CarolinaShag`, `DanceTradition.WestCoastSwing` / `.CarolinaShag`.
- **Core dimension `routine`** (`DimensionIds.Routine`, typed `Routines`): Shim Sham, Big Apple, Tranky Doo,
  Jitterbug Stroll, each pointing at its dances through `typical_dances`; it backs the `routine` field. No
  tempo: no source gives routine BPM, and the tagged recording carries its own. A routine names a
  choreography, so this is a deliberate exception to the music/dance fault line (`data/vocabulary/README.md`).
- **Descriptions for the 21 ballroom, street-latin and tango dances**, which had none.
- **Personal profiles persist in `.sdvo` (schemaVersion 2).** `SocialDanceVocabulary.SaveProfile` /
  `LoadProfile` round-trip a full `PersonalProfile` (the vocabulary overlay plus the read-time rule
  sections `cross_dimension`, `colors` and `from_path`) beside the overlay-only `SaveOverlay` /
  `LoadOverlay`. A v0/v1 file loads as a profile with empty rule sections; gate-token aliases are not persisted.
- **`FieldCatalog`: runtime field metadata.** `gen_ids.py` emits `FieldId → FieldMetadata` (display name,
  description, `dj_use`, group, layer, backing dimension) from `data/fields.yaml`, so a consumer can show
  what SDTS says a field is without parsing YAML. `TaxonomyValueTranslator` reads the field→dimension
  mapping from it instead of a hand-written ternary.
- **`SdtsStandard.Version` + `IsCurrent`.** The standard-version constant (from `data/fields.yaml`
  `version`) that every consumer stamps into `sdts_version`, with an exact-match compare-on-load contract.
- **`original_title` field** (`TXXX:SDTS_ORIGINAL_TITLE`): completes the original-work cluster next to
  `TOPE` and `TDOR`; `TOAL` stays the original *album*.
- **Mirror-sync policies.** `MirrorSyncOptions.AbsentMirror` (`Cleared` default | `Unknown`: an absent
  mirror frame never imports as a deletion) and `SecondaryMirror` (`Realign` default | `Leave`: only the
  primary mirror key is written, so a legacy secondary is neither flattened nor minted).
- **`SdtsArtifactsPath` build property.** A consumer that builds SDTS from source passes
  `-p:SdtsArtifactsPath=<dir>` to move every SDTS output (bin and obj) under `<dir>`, so parallel builds
  sharing one checkout do not race. Unset, the build is unchanged.
- **Aliases for four library values:** mood `Cheerful` → Joyful and `Sassy` → Playful, rhythmic feel
  `Swinging` → Jazz Swing 8ths, genre `Funky` → Funk.
- **The `SdtsFile` typed record gateway**: whole-record ID3 read/write off a file in one open→save cycle
  (SDTS `TXXX` fields + standard TCON/TMOO/TBPM/POPM frames + audio + arbitrary TXXX) via typed per-field
  accessors, a **TagLib-free consumer surface** (a consumer referencing only `SocialDanceTaggingStandard.Id3` names no
  `TagLib` type). Plus the storage-axis `ISdtsContainer` abstraction (`Id3File` is the first
  implementation) over the existing `FieldId`-keyed confirmation-gate ledger.
- **Public-project scaffolding: governance, CI, validation, conformance, Python.**
  - **Governance:** `CONTRIBUTING.md` (two tracks: minimal-fix vs. taxonomy: + a source-vs-derived
    table), `.github/` issue + PR templates, and **file-level dual licensing**
    (`LICENSE-SPEC` = CC0-1.0 for `docs/` + `data/` + `conformance/`; Apache-2.0 for code).
  - **CI** (`.github/workflows/ci.yml`): a data+docs-in-sync gate (`validate_data.py` then
    `gen_field_docs.py` + `git diff --exit-code`) and .NET build+test (ubuntu + windows).
  - **Validation harness:** JSON Schemas for `data/fields.yaml` + `data/field-invalid-examples.yaml` and
    `scripts/validate_data.py` (schema + cross-checks; no external data needed).
  - **Cross-language conformance + validator:** `conformance/vectors/` (StableHash, the 3-way reconcile
    matrix, AND per-field value validation), the language-neutral contract any future port must satisfy,
    consumed by the .NET suite. Adds a
    cross-language **validator** (`FieldValidator` / `validate`) driven by a machine-checkable
    `data/field-constraints.yaml` (int range, enum membership, inline grade, regex) →
    `scripts/gen_conformance_vectors.py`. `StableHash` promoted to public with a normative spec
    (`docs/standard/stable-hash.md`).
  - **Docs site:** `mkdocs.yml` (Material) + `.github/workflows/docs.yml` (GitHub Pages). The doc
    generator now emits absolute GitHub URLs for out-of-`docs/` links, so the rendered site and GitHub
    both resolve.
  - **Hand-maintained baseline vocabulary:** `data/vocabulary/` is the normative source of truth for
    taxonomy values, edited directly via PR and compiled into the C# baseline by `scripts/gen_vocab_docs.py`.
    The private DJ Catalog value-source, the `scripts/import_taxonomy.py` importer, the
    `data/vocabulary/proposals/` overlay (+ its schema), and per-term `origin` provenance were dropped: a
    single hand-owned source replaces the import-and-overlay model. Contribute terms by editing
    `data/vocabulary/` directly (see `CONTRIBUTING.md` Track B).
- **.NET sync libraries: `Sync` core + ID3 sources + MediaMonkey bridge.** A format-neutral,
  value-agnostic **3-way reconcile engine** (`SocialDanceTaggingStandard`, `…Sync` namespace:
  `MirrorSyncEngine` / `TagMirror`) with baseline change-detection (compact `field=hash` `SyncState`),
  conflict resolution (`ReportOnly` default / `PreferCanonical` / `PreferMirror`), direction + write-through
  policies (`MirrorDirection`, `WriteThrough`), and an `IValueTranslator` seam defaulting to identity
  (no taxonomy yet). Plus ID3 `ISdtsSource`s over TXXX + COMM frames (`…Id3`, TagLibSharp) and
  `SocialDanceTaggingStandard.MediaMonkey`: import / export / sync of the canonical SDTS fields against
  MediaMonkey's legacy `COMM:Songs-DB_*` frames (structural mapping only). Builds on net8.0;
  engine **unit-tested** (xUnit: 45 tests in `dotnet/tests/SocialDanceTaggingStandard.Tests` covering the
  3-way matrix, direction + conflict + write-through policies, the `SyncState` codec, the MM5 frame map, and
  map composition). **Downstream-extensible:** a consumer (the reference implementation) builds its own lib on top and
  adds PRIVATE tags via composable `FieldMirror` maps (`MirrorMap.Compose`, collision-checked) +
  `MediaMonkeyMirror(additionalFields:)` + a custom `IValueTranslator`; the standard owns `SDTS_*`, private
  tags use a downstream prefix (`SB-*`), and the engine never touches frames it isn't mapped to.
- **`artist_country` field** (proposed): country of the artist's/music's ORIGIN, for country/region-themed
  sets ("only French", "US-only"). Genre model: canonical country name + ISO 3166-1 alpha-2 alias; value
  set is ISO (external standard, no catalog content). `TXXX:SDTS_ARTIST_COUNTRY`. Distinct from
  release-country / recording-location.
- **Cross-scene scope rule (scene-agnostic design).** New section in `field-demand-analysis.md`: SDTS
  carries no scene-specific tags, generalize the field *shape*, parameterize values per-dance
  (catalog-owned), don't mint per-scene fields. Backed by an adversarially-verified 9-scene audit (tango,
  salsa, bachata, kizomba, WCS, ballroom, forró, country, merengue): idiom-purity / style-variant /
  routine-song recur across scenes; `edit_provenance` deferred (trigger: a contemporary-music scene);
  tango (rhythm-family / cortina / orquesta-key) and ballroom (Paso grid) residue stays scene-scoped.
  Catalog ratification handoff: `socialdancetags-2026-06-22-cross-scene-axes`.
- **Field catalog split by origin + Original-\* frames + invalid examples.** The per-field docs now live in
  `docs/standard/fields/id3/` (real ID3-standard frames + the SDTS fields that bind to one) and
  `docs/standard/fields/sdts/` (SDTS-defined). Added documented **Original-\*** standard frames, `TOPE`
  (Original Artist), `TOAL` (Original Album), `TDOR` (Original Release Date), with when/how-to-use for
  covers / tributes / reissues. Every doc now shows **valid and invalid** examples; the counter-examples
  live in `data/field-invalid-examples.yaml` and are merged by the generator.
- **Per-field catalog generated from the registry.** Each SDTS field now has its own document under
  `docs/standard/fields/<id>.md`, grouped by category with an index (`docs/standard/fields/README.md`)
  and cross-links. They are **generated** from `data/fields.yaml` by `scripts/gen_field_docs.py`: the
  registry stays the single source of truth (no hand-maintained duplication). `spec.md` is slimmed to the
  conceptual overview (binding model, variable-tempo, rating-scale family, appendices) + a pointer to the
  catalog.
- **Docs organised in two parts** as **physical folders** (index: `docs/README.md`): **Part 1,
  the standards** in `docs/standard/` (spec.md, field-provenance.md, field-demand-analysis.md = what
  SDTS/SG define; the machine-readable `data/fields.yaml` stays at the repo root) and **Part 2,
  synchronization with other software** in `docs/sync/` (sync-strategy.md + tool-comparison.md +
  cross-app-field-matrix.md). All inter-doc links and the root README / CLAUDE.md pointers updated.
- `docs/sync-strategy.md`: the strategy for making SDTS tags usable in / synced with other apps:
  file as source of truth, canonical + projections (Songs-DB_* mirror for MM5 columns, standard frames
  for universal/DJ readers), per-tool sync recipe, read-side normalization via `sdts_version`,
  conflict resolution, and what deliberately does not sync (DJ cues/grid, library stats).
- **Review status in the .NET API.** `DancePack.ReviewStatus` and `Dimension.AttributeReview` expose the
  expert-review flags as the new `ReviewStatus` enum (`Unflagged`, `ExpertReviewPending`), so an app can
  mark unconfirmed packs and attributes the way the docs do. A vocabulary rebuilt by an overlay or a
  profile keeps them, and the drift gate compares them. **Breaking:** the `DancePack` constructor takes
  the status as a new last parameter.
- **Review flags for unconfirmed vocabulary attributes.** A core dimension file's top-level `validation:`
  map lists attributes a domain expert has not confirmed; `core/genre.yaml` lists `typical_rhythmic_feels`
  and `typical_song_forms`. The genre page opens with an "Expert review pending" note and puts a ⚠ link
  on every flagged line, so a reader who deep-links to one genre still sees it (STD-F-13).
  `scripts/validate_data.py` rejects a flag naming an attribute no term carries, an unknown status, or a
  flag in a pack's `dances.yaml`.
  - A pack marked `validation: expert-review-pending` in its `pack.yaml` (ballroom, carolina-shag,
    street-latin, tango, west-coast-swing) gets the same note on its page and a ⚠ link in the dances
    index; `validate_data.py` checks that status too.

### Changed
- **`tempo` is a social band**, not a competition tempo (spec §Fields, `dance`).
- **Genre `family` values reconciled** to one declared list of 22.
- `StableHash` lives in `SocialDanceTaggingStandard.Internal`; tests and samples import it.
- **Blues band widened 50–120 → 50–160 BPM.** The old ceiling excluded the fast blues the scene dances
  (120–160+, the consumer's dance-taxonomy research); recorded in the term's `tempo_note`.
- **Dance scope settled.** Any dance family may ship as an opt-in pack of coarse values (one value per
  dance, tempo, typical genres, description); scene *machinery*, scene-specific fields and sub-style
  granularity, stays out (`docs/standard/field-rationale.md`). Modern Jive stays documentation-only until a
  consumer DJs it.
- **The `#`-markers `#JAM`, `#BD`, `#BirthdayJam`, `#HDC`, `#C`, `#Z` stay out of the portable standard.**
  They are programming and status markers (jam song, birthday dance, Herräng suitability, challenging,
  popular/familiar), the excluded `status` namespace, like `#FC`/`#CP`/`#I`/`#NI`, not dances or themes.
  An intrinsic property they imply already has a field: `#HDC`'s period authenticity is `recording_origin`
  + `recording_quality_era` + `genre`; `#C` is `danceability` / `tempo_stability` / `meter`.
- **Legacy catalog pairs and name collisions checked.** `#CSH`/`#CS`, `#STLS`/`#STL`, `#SD`/`#SDG` each survive
  as one value (the `#`-form only in the legacy-hash overlay; the bare stubs exist nowhere); `#OS`/`#1S` is
  One Step, in the deferred `early` family. No status marker is a value in any dimension. "Stride" lives in
  genre (Stride Piano) and rhythmic feel, one per dimension. Struttin' takes no "Strut" alias (the New
  Orleans Strut is a separate idiom) and Chicago Triple no "Chicago Shuffle" alias (a rhythmic-feel canonical).
- **`dance` / `routine` field docs corrected:** `#`-prefixed codes resolve only through a personal overlay,
  never through the baseline (true since the `#`-code relocation, stale in the field text until now).
- **`.sdvo` schemaVersion 1 → 2 (breaking for older readers).** A reader that knows only v1 refuses a v2
  file instead of silently dropping its rule sections. The shipped example overlays are v2.
- **`#`-prefixed dance codes removed from the baseline (breaking).** `#LH`, `#BLB`, … were one DJ's
  personal shorthand. All 17 moved to `data/vocabulary/examples/legacy-hash-codes.sdvo.yaml`, which a
  library holding such values loads as an overlay. The MediaMonkey dance mirror writes the bare display
  code (`LH`, `BAL`, `SLS`) and falls back to the canonical name when an overlay rebound that code.
- **`Id3CommentSource` matches `COMM` frames across languages.** It prefers the configured language
  (`XXX`), reads the sole other-language frame when that one is absent, and on write reuses it in place
  with its language normalised instead of minting a duplicate. Two candidates stay unresolved.
- **Fixed: concurrent `SaveOverlay` writers could publish each other's half-written bytes.** Each write
  uses its own scratch file (`<target>.tmp<pid>-<n>`), retries the commit briefly under contention, and
  removes its scratch on failure.
- **Vocabulary token collisions now fail instead of silently resolving to the wrong term (breaking).**
  `Dimension` resolves canonicals, aliases, and display codes through one case-insensitive lookup and
  used to swallow every duplicate: `R&B Combo`'s code `RBC` collided with `Rockabilly Combo`'s `RbC`,
  leaving `R&B Combo` unreachable by its own code with no error anywhere.
  - `R&B Combo`'s display code is now **`RnB`**. `RBC` still resolves to `Rockabilly Combo`, which held
    that token before, so no stored value changes meaning.
  - The `Dimension` constructor throws `SdtsVocabularyException` when two terms claim the same token
    ignoring case, or when one id is defined twice. The single collision with a decidable winner stays
    legal: a display code YIELDS to another term's explicit canonical/alias, that is how a personal
    overlay rebinds a code it does not use (a DJ binding `SLS` to Salsa instead of St. Louis Shag).
    `LoadDefault(FileInfo)`, `With`, and `Customize().Build()` throw: they are programmatic calls, and
    an edit that could never resolve is a bug in the caller. The two configuration-driven paths stay
    total: `TryLoadDefault` reports a colliding overlay as `false` like an unparseable one, and
    `WithProfile` drops just the colliding edit, reports it as an error in the profile's
    `ValidationReport`, and applies the rest, the same treatment a dangling cross-dimension rule
    already got. `Dimension` remains the only judge of what collides; the profile path asks it rather
    than restating the rule.
  - Aliases that only repeated their own term's display code were dropped (`Arr`, `Eng`, `Mix`, `Perc`,
    `Son`): the bare code already resolves. The genre alias `LoFi` went too (`Lofi` already claims that
    token case-insensitively, so it was dead data).
  - `scripts/validate_data.py` now gates `data/vocabulary/`, which has no schema. It is stricter than the
    runtime: in the shipped baseline no token may repeat at all, the rebinding included, except a display
    code equal to its own canonical (`Pop` / `POP`).
- **`typical_genres` names genre canonicals only.** Every entry on dances, instrumentations and song
  forms now equals a `core/genre.yaml` canonical, and `scripts/validate_data.py` fails on an alias, an
  unknown genre, or a repeat, naming file, term and value.
  - 17 references through an alias moved to the canonical (`Stride` → `Stride Piano`, `NOLA Jazz` →
    `New Orleans Jazz`, `Rock'n'Roll` → `Early Rock 'n' Roll`, …), so renaming an alias cannot break them.
  - Of 16 references that resolved to nothing, those naming a real genre were mapped: `Early Rock n Roll`
    → `Early Rock 'n' Roll`; `Tin Pan Alley`, `Movie Standards`, `Jazz Standards` → `Adult Standards`;
    `Race Records` and `Vintage Blues` on Blues with Verse → `Classic Vaudeville Blues`; `Vintage Blues`
    on 8-bar Blues → `Country Blues` + `Delta Blues`; `Folk-influenced` → `Folk`; `Atypical Jazz` →
    `Jazz`. Free descriptors were dropped (`Hymn`, `Wagner Opera`, `Medieval German`, `Minor Blues`,
    `Vintage`, `Marching`, `Modern`); Bar Form's and ABAC's descriptions now carry the origin they implied.
- **Genre `typical_song_forms` names song-form canonicals only.** 66 of 159 entries used a `dsl_key`
  (`Blues12` → `12-bar Blues`, `Blues8` → `8-bar Blues`, `AABAWithVerse` → `AABA with Verse`,
  `BluesWithVerse`, `Blues16Minor`, `Double16`) or the case variant `Bar form` → `Bar Form`; they now
  equal the `core/song_form.yaml` canonical. `Genre.TypicalSongForms` returns the canonical, and the genre page's
  song-form links no longer point at anchors that do not exist.
  - `scripts/validate_data.py` holds `typical_song_forms` and `typical_rhythmic_feels` to the same rule as
    `typical_genres` (one check, `typical_reference_errors`): an alias, display code, `dsl_key`, case
    variant, unknown value or repeat fails, naming file, term and value and suggesting the canonical.
- **`data/vocabulary/` has one copy of each value.** The standalone `associations.yaml`, `audio.yaml`,
  `display.yaml` and `translations.en.yaml` are gone: their content is already on each term in `core/`
  and the packs, and nothing read them. They had drifted: no `west-coast-blues` in two of them, six
  themes removed from `core/` in June still listed, `instrument_led` for the renamed `instrument`
  dimension. Edit the term itself. The expert-review-pending marker for typical feels and song forms
  moved into `core/genre.yaml`, and the colour and `audio.youtube` authoring notes to
  `data/vocabulary/README.md`.
- **`ITagSource` renamed to `ISdtsSource`** (keyed by `TagKey`, with `Remove`/`Contains`); `genre`/`mood`
  now use the standard `TCON`/`TMOO` frames: the redundant `TXXX:SDTS_GENRE`/`SDTS_MOOD` mirrors were
  dropped (routing rule 1: a standard concept with a real ID3 frame uses the frame).
- **Validation results are strongly typed (breaking).** `FieldValidator.Validate` now returns
  `FieldValidationResult` (a `ValidationError?` enum, wire code via `ToWireCode()`) instead of a
  `(bool, string?)` tuple; `ProfileValidator.Validate` now returns a shared `ValidationReport`
  (severity-tagged `ValidationMessage` list) and `ProfileValidationReport` is removed. New vocabulary
  lives in `SocialDanceTaggingStandard.Validation`. Wire codes and validation behaviour are unchanged.
- **Renamed field `routine_song` → `routines`** (display name "Routine Song" → "Routines"; frame
  `TXXX:SDTS_ROUTINE_SONG` → `TXXX:SDTS_ROUTINES`, with the matching Vorbis `SDTS_ROUTINES` / MP4
  `----:com.apple.iTunes:SDTS_ROUTINES`). The old singular `routine_song` read like a boolean ("is this a
  routine song?"); the field is a plural `enum[]` naming WHICH choreographed routine(s) a track is the song
  for, parallel to `dances`. Normative field-id change: also updates the conformance vector
  `conformance/vectors/validation/fields.json`. No semantics changed.
- **Field docs reformatted + de-duplicated; standard stripped of catalog vocab + vendor impl.** The generated
  per-field docs now lead with a one-line use, a compact facts table (Type · Values · Tag · Status), then
  **Values** (the contract) · **Examples ✓ / Avoid** · **Notes** · **Related**: dropping the duplicate
  "DJ use", the "Other tools" wall, and the Vorbis/MP4 sprawl. Per the taxonomy-authority split,
  `allowed_values` no longer **enumerates** catalog vocabularies (genres / dances / forms / moods / feels /
  instruments / themes / routines): it states the value SHAPE + a "Value set: DJ Catalog → X" pointer; the
  concrete lists live in the DJ Catalog, not the standard. The canonical serialization shown is the `SDTS_*`
  tag (or the real standard frame TCON/TMOO/TBPM/POPM); legacy vendor frames (`COMM:Songs-DB_*`) are demoted
  to a one-line **Notes** → Part 2 sync. 16 bloated descriptions trimmed to concise definitions (e.g. `dances`
  1488 → 498 chars). No field semantics changed: registry contract + serialization are unchanged.
- **Removed `set_role`.** Not a real social-dance-DJ need: the night-arc concept exists in club DJing as
  an ENERGY scalar (Mixed In Key), but swing/blues DJs program reactively, and `set_role` heavily overlapped
  `energy` (peak/warm-up) + `rating` (opener-vs-best). The community-painpoint research never surfaced
  set-position tagging. The one distinct bit (first-dance/last-dance special slots) is better served as a
  personal playlist/filter than a per-track tag (same derive/filter-don't-store logic as `decade`).
- **`routine_song` adopts the dances model.** Values are now canonical routine names WITH spaces (`Shim
  Sham`, `Big Apple`, `Tranky Doo`, `Jitterbug Stroll`; spaceless / `#`-forms are aliases) carrying an
  inline FITNESS tier, `:original` (THE canonical recording) / `:alternative` (vetted substitute) /
  `:experimental` (fits but demands much more from dancers), plus the optional trailing `?`. Replaces the
  old `{routine_id}:{role}` with role ∈ primary/alternate/caller; the `caller` axis is **dropped** (it
  graded a called/jam VERSION, not fitness). No more `object[]` framing: it's a plain `; `-delimited
  `enum[]`, structurally identical to `dances`.
- **Removed `phrase_structure`.** It was a JSON-in-a-tag composite (`{phrase_bars, regularity, breaks}`)
  and only `proposed` (never active). All three parts are already covered: `phrase_bars` → `song_form`
  (bar count is form metadata), `regularity` → `song_form`'s `Irregular` value, break positions → the
  private SB-Beats/SB-Beatinfos caches (positional, not a portable tag). The Tranky Doo case (12-bar song,
  32-bar routine) is `routine_song`, not a music-property field. `song_form` stays.
- **`dances` canonical home clarified: `SDTS_DANCES` is authoritative; `Songs-DB_Occasion` is a mirror.**
  Unlike genre/mood/bpm/rating (which keep their real standard frame, TCON/TMOO/TBPM/POPM, as canonical),
  dances has NO standard ID3 frame, so the custom `TXXX:SDTS_DANCES` IS its canonical home, not a mirror of a
  vendor frame. The legacy MediaMonkey `COMM:Songs-DB_Occasion` is demoted to a Part-2 **sync mirror**
  (canonical-name ↔ `#`-code projection) kept only for MediaMonkey-column compatibility. This removes the
  'Occasion' misnomer from the standard itself: Part 1 now only ever names `SDTS_DANCES`.
- **Removed `primary_dance` and `dance_versatility`.** Both are now read straight off the `dances` list:
  it is ORDERED, so the FIRST dance is the primary/headline dance, and the COUNT of dances is the track's
  versatility. One ordered multi-value field carries which-dances + primary + breadth: no separate fields,
  and nothing is listed-but-undocumented anymore (`SKIP_DOCS` is empty).
- **Dropped `content_advisory`; split `intro_outro`; `meter` accepts both forms.** `content_advisory`
  removed (re-addable later if a real need appears: aligns with `ITUNESADVISORY` then; non-destructive).
  `intro_outro` (a JSON composite) split into three plain fields, `intro_duration` (ms), `outro_duration`
  (ms), `ending_type` (definitive/fade/cold-stop), no JSON in a tag, each independently queryable. `meter`
  now accepts EITHER a full time signature (4/4, 3/4, …) OR a bare beats-per-bar grouping (2/3/4): '3'
  covers the waltz family whether 3/4 or 3/8; subdivision (12/8 vs 4/4) lives in `rhythmic_feel`. Also: the
  rating-family half-star presentation is now documented (1-10 stored, ½★…5★ shown).
- **Removed `floor_profile`, `movement_space`, `felt_bpm`, `felt_tempo_relation`.** `floor_profile` /
  `movement_space` (spot vs traveling) are dance-derivable (`dances` + tempo + energy), not per-track.
  `felt_bpm` (+ companion `felt_tempo_relation`) modelled half/double-time, better handled by setting `bpm`
  to the danced pulse; the per-dancer "dances slower because it's too fast" case is out of scope.
  (`TXXX:SDTS_FLOOR_PROFILE` / `…_MOVEMENT_SPACE` / `…_FELT_BPM` / `…_FELT_TEMPO_RELATION` gone.)
- **Removed `decade` and `bpm_unit`.** `decade` is derivable from the year frame (`TDRC`): a smart-playlist
  filter, not a stored tag; `bpm_unit` (beats- vs bars-per-minute) is ballroom-only and `bpm` is always
  beats-per-minute for swing/blues. Both dropped (`TXXX:SDTS_DECADE` / `TXXX:SDTS_BPM_UNIT` gone); cross-field
  prose referencing them updated. The frozen `COMM:Songs-DB_Custom1` (legacy decade data) is unaffected.
- **`dances` follows the genre model: canonical names + aliases.** The stored form in `SDTS_DANCES` is the
  canonical dance NAME (`Lindy Hop`), like genre stores `Swing; Big Band`; the legacy `#`-codes (`#LH`, …)
  become **aliases** that resolve to the canonical name. The per-name `:core|edge|fusion` purity grade +
  trailing `?` (needs-validation) are retained. Display forms (abbreviation / colour / flag) are catalog
  per-term metadata (like genre's family/era/bpm_range), so **no separate presentation mechanism** is
  needed. Frozen `COMM:Songs-DB_Occasion` keeps the `#`-codes on existing files; `SDTS_DANCES` uses names.
- **Dropped `blues_idiom_purity`; idiom-purity is now per-dance, inline on `dances`.** Purity is
  per-(track×dance), so it can't be a track-level scalar; it now rides on each dance tag as an optional
  `:core`/`:edge`/`:fusion` grade (e.g. `Blues:fusion`, `Blues:edge?`): a 2nd per-dance axis, with the deviation *direction*
  (jazz/soul…) carried by genre. The legacy fitness suffix (`!`/`!!`) and the `!CC` AI marker are
  **dropped from the standard** (per-dance danceability → `danceability`/`tempo_stability`); a trailing
  `?` flags needs-validation. Scene-agnostic by design (blues
  core/fusion ≈ tango trad/nuevo ≈ salsa dura/timba), validated across 9 partner-dance scenes. The
  tag-syntax extension + per-dance value sets are pending DJ Catalog ratification (cross-scene-axes
  handoff); the `TXXX:SDTS_BLUES_PURITY` field is removed.
- **`Grouping` (`TIT1`) decomposed, not carried as a portable field.** Corrected the spec/provenance:
  `TIT1` is the catalog `workflow_tags` bag (6 categories: analytic/personal/recording-meta/
  classifier-meta/object-state), not the "object-state + `#HDC`" the old Appendix A claimed (`#HDC` is a
  dance-context Occasion tag). Per the decompose decision, `TIT1` stays a frozen pass-through frame and is
  **not** a portable SDTS field: intrinsic bits migrate (Medley→`song_form`, Cover/Tribute→`recording_origin`,
  recording-meta→a quality-flags field) and the library/personal/triage markers (Canonical/Duplicate, `#?`,
  `#FC`, `#CP`, `#I`, `#NI`) stay out of portable scope. Value-level migration is pending DJ Catalog
  ratification: handoff `socialdancetags-2026-06-22-grouping-decomposition`.
- **`theme` no longer holds dance-floor `#`-tags.** `theme` is now seasonal/event/listening occasions only
  (Christmas, Cocktail, Heartbreak …); the `#`-prefixed markers (`#JAM`, `#BD`, `#BirthdayJam`, `#HDC`,
  `#C`, `#Z`) leave `theme`. Their disposition is settled above: they stay out of the portable standard.
- **Time fields drop the unit from their name.** `fade_in_ms`/`fade_out_ms` → `fade_in_duration`/`fade_out_duration`
  (`TXXX:SDTS_FADE_IN_DURATION` / `…_OUT_DURATION`); the `intro_outro` keys `intro_ms`/`outro_ms` →
  `intro_duration`/`outro_duration`. The unit (integer ms: matching `TLEN`, the beat grid, and
  `playback_start`/`playback_stop`) lives in the type, not the name.
- **Spec de-coupled from MediaMonkey.** Part 1 (`docs/standard/spec.md`, `field-provenance.md`, and the
  `data/fields.yaml` registry) no longer names MediaMonkey's private tags/columns. The frozen
  `COMM:Songs-DB_*` frame names stay (documented as opaque on-disk storage, per the provenance
  reframing), but the MM5 column mapping (`Custom Field N+1`), the "MM5 mirror" language, and the
  MediaMonkey `Quality`/`Tempo`/`Occasion` false-friends moved to Part 2, a new **reused-slot ↔ MM5
  column map** in `docs/sync/tool-comparison.md`. Neutral standard-frame interop (MediaMonkey listed
  among the tools that read `TMOO`/`POPM`/`TLAN`) is kept: those are not MediaMonkey-private tags.
- **Named `rating` type:** `rating`, `energy`, `danceability` now carry the data type **`rating`**,
  a discrete 1-10 integer scale (1 lowest … 10 highest; `rating` adds 0 = unrated via POPM). `energy`
  and `danceability` moved 1-5 → 1-10. The TXXX fields store a plain integer, **not** POPM's 0-255 byte.
  Categorical ordinals (set_role, blues_idiom_purity, movement_space, floor_profile) stay enums.
- **Provenance reframed (`field-provenance.md`):** the `Songs-DB_Custom*` / `Songs-DB_Occasion` frames
  are now documented as **reused storage slots, not MediaMonkey features**, every value in those
  fields is **defined by the reference implementation / the DJ catalog**. The doc's buckets are now Standard ID3 (5+3),
  **reference-implementation-defined** (34: 11 in reused slots + 23 net-new `TXXX:SDTS_*`), and consumer-private (18);
  the misleading "recycled from MediaMonkey" framing is gone.
- Defined the `dances` **per-dance fitness suffix** as a single axis (kept by user decision):
  bare = fits; `!` = strongly suited; `!!` = a stretch (fits only with imagination); `?` = not yet
  classifiable; `!CC` = AI-suggested (separate marker). Marks are **non-monotonic** (`!` stronger
  than bare, `!!` weaker than bare). Consumers must strip the suffix to filter by dance. **Supersedes**
  the older catalog definition (`?`=low-confidence, `!!`=exemplar): the DJ Catalog must be updated to match.
- Renamed the dance field `occasion` → **`dances`** (it holds dances, not occasions: "Occasion" was
  a misnomer inherited from the repurposed MM frame). The listening-occasion / situation concept is
  the separate `theme` field. On-disk frame stays the frozen `COMM:Songs-DB_Occasion`; portable name
  is now `TXXX:SDTS_DANCES`.

### Added
- `docs/field-provenance.md`, classifies every tag by origin: **standard ID3** (5+3, use as-is),
  **recycled** (13, mostly MediaMonkey `Songs-DB_*` frames carrying catalog-defined values; + MusicMatch,
  Apple ITUNESADVISORY, MusicBrainz/Discogs concept-level), **new in SDTS** (21, the dance-DJ +
  measured/derived fields with fresh `TXXX:SDTS_*` names, the standard's real contribution), and
  **consumer-private** (18, `SB-*` analysis caches, not portable). Columns: type + note. Includes the
  time-stamped-markers convention (typed lanes; warnings + notes merge into one `SB-Markers` lane).
- `docs/cross-app-field-matrix.md`: emoji-coded matrix of **where** each app stores each field:
  📄 file tag · 🗄️ internal DB / library · 🔀 both · ➖ unsupported. **The reference implementation (SDTS)** is the
  reference first column in every table: file-first (📄) throughout, including the beatgrid + analysis
  cache that DJ tools keep DB-side. Surfaces what does NOT travel with the file (Apple Music Start/Stop
  & JRiver Playback Range/Bookmark DB-only; Rekordbox/Mixxx cues+grid DB-only; Roon/Plex library-first).
- **`sdts_version`** field (`TXXX:SDTS_VERSION`): the SDTS schema version a file was last normalized
  under. On load, compare to the current version: older → migrate + re-normalize, equal → skip. Makes
  normalization a cheap, idempotent one-line check (distinct from `SB-Migrations` one-shot tokens).
- **Variable tempo (multiple BPMs)** convention in `spec.md`: `bpm` = single dominant/main-section
  tempo, `tempo_stability=tempo-change` flags variability, the beat grid (`SB-Beats`) carries full
  fidelity, optional `bpm_min`/`bpm_max` for queryable range. Research confirmed there is no portable
  multi-BPM standard (TBPM/tmpo/Vorbis BPM are single-value; ID3 SYTC/MLLT are dead; DJ-tool beatgrids
  are proprietary + out-of-file and still surface one headline BPM). Don't overload TBPM; don't rely on SYTC.
- Per-field precise **data type** (`type`) in `spec.md` / `fields.yaml`: a language-neutral signature
  with units, ranges and shapes (e.g. `int (ms)`, `int (1-5)`, `enum[]`, `object ({routine_id, role})`),
  refining the coarse `data_type` + `cardinality`.
- Per-field **DJ use** note (`dj_use`) in `spec.md` / `fields.yaml`: what each tag lets a dance DJ
  actually do (e.g. occasion → "build for the room in front of you"; felt_bpm → "sort by the tempo
  dancers actually move to").
- `docs/field-demand-analysis.md`: demand × worth tiering (core 7 / recommended 16 / optional 9 /
  marginal 6) from a DJ + dancer community and dance-domain audit. Flags the AI-slop-risk **marginal**
  fields (instrument_led, song_form, lyric_language, bpm_unit, phrase_structure, movement_space),
  upgrades `content_advisory` + `recording_quality_era` to recommended, validates the SDTS dimensions
  against how the dance world categorizes music, and surfaces candidate new fields (familiarity /
  canon-status, teachability / dancer-level, energy-arc) plus MIR groove signals (syncopation,
  low-frequency energy). Confirms musical-key/Camelot should stay out.
- Full cross-tool audit: **every** portable field now has a researched `other_tools` note (no field
  left on the generic "SDTS-specific" placeholder). Covers vocality / instrumentation / instrument-led /
  recording context-quality-origin and the remaining fields (decade, theme, song_form, rhythmic_feel,
  set_role, tempo_stability, phrase_structure, meter, bpm_unit, intro_outro, routine_song,
  blues_idiom_purity, movement_space, floor_profile, primary_dance, dance_versatility,
  felt_tempo_relation, confirmation_gates). Notable findings: `recording_quality_era` must NOT be
  conflated with MediaMonkey/MusicBee "Quality" (a fidelity grade); `theme` aligns with the MusicMatch
  "Situation"/MM "Occasion" concept (SG stores it in Custom9 since Songs-DB_Occasion is repurposed for
  dance); `intro_outro` has positional prior art (ID3 ETCO, BWF cart); several have relational prior
  art in MusicBrainz/Discogs (performer/instrument/ensemble credits) rather than a flat field.
- Complete tag inventory: `spec.md` / `fields.yaml` now document **every** frame on a reference-implementation-tagged
  file, the portable fields plus **Appendix A** (standard music frames: TIT2/TPE1/TALB/COMM/TIT1, with
  SG's overloads) and **Appendix B** (20 consumer-private `SB-*` / `PRIV:Moodbar Cache` analysis
  frames, marked non-portable, they live in the reference implementation's private audio-tools library). Replaces the single
  audio-caches placeholder note.
- `playback_start` / `playback_stop` (cue-in / cue-out, milliseconds): portable per-track playback
  range. JRiver `[Playback Range]` and iTunes Start/Stop Time offer this but keep it library-DB-only
  (it does not travel with the file) and there is no ID3 standard for it; SDTS carries it in
  `TXXX:SDTS_PLAYBACK_START` / `TXXX:SDTS_PLAYBACK_STOP`. (Nearest ID3 standard is the ETCO event-marker
  frame, descriptive, rarely populated, noted for future interop.)
- `fade_in_ms` / `fade_out_ms` (milliseconds): fade ramps at the cue-in / cue-out, as separate
  scalars (cleaner than a `200000+2000` composite that reads as arithmetic). `0` = hard in / cold
  stop. Net-new: no container stores fade duration anywhere, not ID3, not the BWF `cart` chunk, not
  DJ tools (they fade at runtime). Curve is not stored; the player picks it (default equal-power).
  (38 portable fields total.)
- Initial scaffold under the standard `dotnet/` layout: `SocialDanceTaggingStandard` (format-neutral
  SDTS model) and `SocialDanceTaggingStandard.Id3` (ID3v2.4 binding via TagLibSharp).
- Apache-2.0 license, ecosystem `.editorconfig` mirror, `Directory.Build.props`, `global.json`.
- Field catalog: `docs/spec.md` (prose, one section per field) + `data/fields.yaml` (machine-readable
  registry), 35 fields described across taxonomy, measured, confirmation, and proposed groups.
- `docs/tool-comparison.md`: interoperability of the custom fields across **32 tools** (taggers:
  Picard, Mp3tag, Kid3, MusicBee, beets, TagScanner, Yate, dBpoweramp, EasyTAG, Quod Libet;
  players/servers: MediaMonkey, JRiver, foobar2000, Apple Music, WMP, Winamp, AIMP, Roon, Plex,
  Jellyfin, Emby, Navidrome; DJ: Serato, Traktor, Rekordbox, VirtualDJ, Mixxx, Mixed In Key, Lexicon,
  beaTunes, djay) + a concept×tool matrix, the casing footgun, collisions and reserved namespaces.
- Per-field **Other tools** note in `spec.md` / `fields.yaml` (`other_tools`): each field's cross-tool
  equivalent, or "SDTS-specific". Surfaced alignment recommendations: `lyric_language`→`TLAN`,
  `content_advisory`→`TXXX:ITUNESADVISORY`, `energy`↔`ENERGYLEVEL` read alias.

### Removed
- **Instrument `covers`** on the generic instrument terms; `parent` is the one hierarchy.

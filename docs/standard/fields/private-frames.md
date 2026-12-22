# Private frames

Frames of the reference implementation that a tagged file may carry. They are **not part of SDTS**; the [spec](../spec.md#conformance) says how their owner renames them. Older names are listed newest first.

| Frame | Older names | Purpose |
|---|---|---|
| `TXXX:SDTS_MM5_SYNC` | none | Sync state of the MediaMonkey mirror: what each column held at the last sync. The name is frozen; it is the only SDTS_* name outside the field list. |
| `TXXX:FS_BEATS` | `TXXX:SG_BEATS` · `TXXX:SB-Beats` | Beat positions (ms array), the beat grid. |
| `TXXX:FS_BEAT_INFOS` | `TXXX:SG_BEAT_INFOS` · `TXXX:SB-Beatinfos` | Per-beat annotations (BeatInfoDto; tuple-row JSON). |
| `TXXX:FS_BEAT_LOCKS` | `TXXX:SG_BEAT_LOCKS` · `TXXX:SB-BeatLocks` | Beat indices the user manually verified (anchors for shift / redistribute). |
| `TXXX:FS_DOWNBEATS` | `TXXX:SG_DOWNBEATS` · `TXXX:SB-Downbeats` | Downbeat positions (ms array). |
| `TXXX:SB-SongForm` | none | Structural form, read-only; the portable home is TXXX:SDTS_SONG_FORM. _Retired: read, never written._ |
| `TXXX:FS_VERIFIED` | `TXXX:SG_VERIFIED` · `TXXX:SB-Verified` | Per-category verification booleans (JSON object). |
| `TXXX:FS_STEMS` | `TXXX:SG_STEMS` · `TXXX:SB-Stems` | Demucs per-section / per-bar RMS profile + fingerprint (tuple-row JSON v1). |
| `TXXX:FS_WORD_BY_WORD_LYRICS` | `TXXX:SG_WORD_BY_WORD_LYRICS` · `TXXX:SB-WordByWordLyrics` | Whisper word-by-word timings + language + segment boundaries (JSON v1). |
| `TXXX:FS_QUALITY` | `TXXX:SG_QUALITY` · `TXXX:SB-Quality` | Audio-quality analysis JSON (score / cutoff / DR14 / source). Distinct from the recording_quality_era enum. |
| `TXXX:FS_MIGRATIONS` | `TXXX:SG_MIGRATIONS` · `TXXX:SB-Migrations` | Applied one-shot migration tokens ('; '-joined) so a track is not re-migrated each load. |
| `TXXX:FS_DANCE_STEPS` | `TXXX:SG_DANCE_STEPS` · `TXXX:SB-DanceSteps` | Choreography step list (tuple-row JSON v1). Candidate to graduate into a portable SDTS field. |
| `TXXX:FS_CHOREOGRAPHY` | `TXXX:SG_CHOREOGRAPHY` · `TXXX:SB-Choreography` | Track-level choreography metadata: name / era / formation (JSON). Candidate to graduate. |
| `TXXX:FS_ESSENTIA_RESULT` | `TXXX:SG_ESSENTIA_RESULT` · `TXXX:SB-EssentiaResult` | Cached Essentia high-level analysis (genres / moods / danceability / tempo / instruments) + schema version. |
| `TXXX:FS_CHROMA` | `TXXX:SG_CHROMA` · `TXXX:SB-Chroma` | Cached per-beat 12-bin chroma vectors, pinned to the beat-grid fingerprint. |
| `TXXX:FS_WARNINGS` | `TXXX:SG_WARNINGS` · `TXXX:SB-Warnings` | User-flagged unusual moments (odd ending / break / genre shift; tuple-row JSON). Candidate to graduate. |
| `TXXX:FS_CHROMAPRINT` | `TXXX:SG_CHROMAPRINT` · `TXXX:SB-Chromaprint` | fpcalc acoustic fingerprint (base64url) for duplicate detection / AcoustID. |
| `TXXX:FS_CHROMAPRINT_DURATION` | `TXXX:SG_CHROMAPRINT_DURATION` · `TXXX:SB-ChromaprintDuration` | fpcalc-measured duration (s, float), paired with the fingerprint for AcoustID. |
| `TXXX:FS_INSTRUMENTS` | `TXXX:SG_INSTRUMENTS` · `TXXX:SB-Instruments` | Hand-set instrument overrides (JSON object). |
| `PRIV:Moodbar Cache` | none | Binary moodbar (PNG / WAV) cache. |
| `TXXX:SB-BaseStructureSize` | none | Superseded by the song form; read-only. _Retired: read, never written._ |
| `TXXX:SB-BarSize` | none | Superseded by the song form; read-only. _Retired: read, never written._ |
| `TXXX:FS_COLOR` | `TXXX:SG_COLOR` | Colour flag the DJ paints on a track (a lowercase palette token). |
| `TXXX:FS_MANUAL_GAIN` | `TXXX:SG_MANUAL_GAIN` | Playback gain trim the DJ sets for a track, in dB; separate from the measured ReplayGain. |
| `TXXX:FS_AUDIO_HASH` | none | Digest of the audio bytes without tags, computed by SdtsAudioDigest.Compute (package SocialDanceTaggingStandard.Files). 'sha256:<64 lowercase hex>': SHA-256 over the whole audio byte range of an MP3, MP4 or FLAC file, or over the sound data of an AIFF file (its SSND chunk after the offset). 'sha256-data:<64 lowercase hex>': SHA-256 over the payload of the data chunk of a WAV file. 'sha256-sampled:<64 lowercase hex>' and 'sha256-data-sampled:<64 lowercase hex>': an AIFF or WAV range over 16 MiB (SdtsAudioDigest.ComputeSampled for a consumer's own container); SHA-256 over the range length (8-byte little-endian) and 32 evenly spaced 64 KiB blocks, block i at start + (length - 65536) * i / 31. 'sha256-packets:<64 lowercase hex>': an Ogg file; SHA-256 over its audio packets, each preceded by its length (4-byte little-endian), because a writer renumbers Ogg pages on a tag change. A 'sha256:' value on an Ogg file is the older form over its audio pages (SdtsAudioDigest.ComputeWhole over the range of ISdtsAudioData.FindAudioRange), which a tag change can alter; it is checked by computing it that way and replaced by the 'sha256-packets:' value. Absent when the audio cannot be told apart from the metadata; never the whole file in place of the audio (an MP3 without any tag is all audio, so its range is the whole file). |
| `TXXX:FS_DUPLICATE_GROUP` | none | Duplicate grouping of a track (JSON object {"group", "recording", "transfer", "primary", "proposed"}): group, recording and transfer are GUIDs in the 'D' format (lowercase, hyphenated, 36 characters); primary and proposed are booleans. A missing key means unknown. |

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

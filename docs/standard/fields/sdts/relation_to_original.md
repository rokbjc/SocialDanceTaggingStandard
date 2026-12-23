# Relation to Original

**What it is for:** Find the original of a song, play a cover beside it, or avoid the same song twice in one night.

How this performance relates to the first recording of the work: it is that recording, the same performer recorded the work again, or another performer covers it. The value belongs to the performance, so every release of one recording has the same value. The original performer of a cover stands in TOPE, and a different title of the work in `original_title`.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`original` · `re-recording` · `cover`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_RELATION_TO_ORIGINAL`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `tribute`: an imitation of the original is a `cover` too
- `original` because the recording is old: a cover from 1936 is a `cover`
- `re-recording` when a band records its own cover again: the work is still somebody else's, so `cover`
- another value for a new release: a CD of an old cover stays a `cover`

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `relation_to_original`
- **Type:** `enum`
- **Values:** controlled enum (SDTS controlled vocabulary); a person sets it
- **Status:** active · Recording character · SDTS-defined

3-value enum: original | re-recording | cover. original = the first recording of the work, checked by a person; re-recording = the performer of the original recorded the work again; cover = another performer plays the work, also when the performance imitates the original. Unset = unknown. An alternate take of the original stays unset, because none of the values fits it; an alternate take of a cover is a cover.

</details>

**With an example:** [A song through time](../../../model/song-through-time.md)

**Related:** [Original Title](original_title.md) · [Recording Origin](recording_origin.md) · [Matrix and Take](matrix_number.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

# Recording Origin

**What it is for:** Choose period originals or modern revivals: Herräng wants vintage, a modern crowd may prefer a clean revival.

⚠ This field is proposed, not final: programs must not write its `SDTS_` tag yet.

Whether a recording comes from the music's own era or from a modern band that plays the idiom period-correctly. Deliberately orthogonal to the axes it is easily confused with: relation to original (whether this is the first performance of the work or a later one), release year, recording quality / quality-era (how it sounds, e.g. Acoustic vs Digital Era), and recording context (the capture setting, Studio/Live/Broadcast). A 1936 cover is a period original and a cover at the same time, which is why the two are separate fields.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`period-original` · `faithful-revival`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_RECORDING_ORIGIN`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `original`: use the canonical `period-original`
- `reissue`: a re-release is the same recording; TDRC and TDOR show it
- `Digital Era`: that's recording_quality_era, a different axis

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `recording_origin`
- **Type:** `enum`
- **Values:** controlled enum (SDTS controlled vocabulary; new field, not yet in the baseline vocabulary; proposed).
- **Status:** proposed · Recording character · SDTS-defined

2-value enum: period-original | faithful-revival (proposed). period-original = recorded in the music's own era, whatever release the file comes from; faithful-revival = a modern band playing the idiom period-correctly (e.g. NOLA Jazz Revival, Modern Swing Revival). A re-release or remaster is not a value: it is the same recording, and the release year (TDRC) beside the original release date (TDOR) shows it. Unset = unknown.

</details>

**With an example:** [A song through time](../../../model/song-through-time.md)

**Related:** [Relation to Original](relation_to_original.md) · [Recording Quality Era](recording_quality_era.md) · [Recording Context](recording_context.md) · [Artist Country](artist_country.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

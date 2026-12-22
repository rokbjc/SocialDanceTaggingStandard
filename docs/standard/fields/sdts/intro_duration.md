# Intro Duration

**What it is for:** Spot tracks with an uncomfortably long intro before the groove.

How long the intro runs before the danceable groove lands, in ms. DESCRIPTIVE, not a trim instruction (that is playback_start), so the editor/player can flag a long talky/rubato/count-in intro. The value marks the first beat of the groove, not an earlier downbeat of a rubato or sung introduction; a beat grid can only suggest it.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`0` · `4200` · `12000`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_INTRO_DURATION`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `8s` / `4.2`: integer milliseconds only (e.g. `8000`)
- using it to TRIM the intro: that's `playback_start`; `intro_duration` only DESCRIBES the length

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `intro_duration`
- **Type:** `int (ms)`
- **Values:** milliseconds from the start of the file to the first beat of the danceable groove (derived from FS_BEATS/segments, human-confirmable)
- **Status:** active · Structure & cueing · SDTS-defined

non-negative integer milliseconds, counted from the start of the file: leading silence counts, and playback_start does not shift the value. 0 = the groove starts at once. Absent = unknown. The player MAY flag an 'uncomfortably long' intro above a threshold.

</details>

**Related:** [Outro Duration](outro_duration.md) · [Ending Type](ending_type.md) · [Playback Start (cue-in)](playback_start.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

# Outro Duration

**What it is for:** Spot tracks with a long fade / applause tail.

⚠ This field is proposed, not final: programs must not write its `SDTS_` tag yet.

How long the outro/tail runs after the last danceable groove, in ms. DESCRIPTIVE, not a trim instruction (that is playback_stop), so the editor/player can flag a long fade or applause tail. Pairs with ending_type. Auto-derivable from the beat grid and segment boundaries.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`0` · `3000` · `11000`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_OUTRO_DURATION`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `3s`: integer milliseconds (e.g. `3000`)
- using it to TRIM: that's `playback_stop`; `outro_duration` only DESCRIBES the length

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `outro_duration`
- **Type:** `int (ms)`
- **Values:** milliseconds, length of the outro/tail after the last groove (derived from FS_BEATS/segments, human-confirmable)
- **Status:** proposed · Structure & cueing · SDTS-defined

non-negative integer milliseconds, how long the outro/tail runs. 0 = ends on the groove. The player MAY flag a long fade / applause tail above a threshold.

</details>

**Related:** [Intro Duration](intro_duration.md) · [Ending Type](ending_type.md) · [Playback Stop (cue-out)](playback_stop.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

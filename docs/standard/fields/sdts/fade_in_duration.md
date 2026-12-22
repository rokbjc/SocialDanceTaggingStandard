# Fade-in

**What it is for:** Ease a track in from its cue-in instead of a hard entry.

⚠ This field is proposed, not final: programs must not write its `SDTS_` tag yet.

Length of a fade-in ramp applied from playback_start (the cue-in). 0 or absent = hard entry (no fade). Lets a track ease in from its chosen cue point instead of jumping in. The fade CURVE is not stored: the player picks it (default equal-power); add a fade_curve field only if some track needs a non-default shape.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`0` · `1500` · `2000`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_FADE_IN_DURATION`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `2s` or `2.0`: integer milliseconds (`2000`)
- a curve name like `equal-power`: the curve isn't stored; this is only a duration
- a negative value: 0 = hard in (no fade)

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `fade_in_duration`
- **Type:** `int (ms)`
- **Values:** milliseconds, fade-in ramp length starting at playback_start (0 or absent = hard/instant entry)
- **Status:** proposed · Structure & cueing · SDTS-defined

non-negative integer milliseconds; 0 = no fade (hard in). Typically 0-4000.

</details>

**Related:** [Fade-out](fade_out_duration.md) · [Playback Start (cue-in)](playback_start.md) · [Intro Duration](intro_duration.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

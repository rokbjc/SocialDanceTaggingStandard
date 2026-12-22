# Fade-out

**What it is for:** Tame a fade-ending or applause-tailed record with a clean fade.

Length of the fade-out that the player applies, ending at playback_stop (the cue-out) or, without one, at the end of the file. 0 or absent = the player applies no fade. To end at 200 s with a 2 s fade, set playback_stop=200000 and fade_out_duration=2000. An instruction, unlike ending_type, which describes how the recording itself ends. Curve not stored; player default equal-power.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`0` · `2000` · `4000`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_FADE_OUT_DURATION`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `200000+2000`: don't encode a composite; set playback_stop=200000 and fade_out_duration=2000 separately
- `4s`: integer ms (`4000`)
- a negative value: 0 = cold stop

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `fade_out_duration`
- **Type:** `int (ms)`
- **Values:** milliseconds, fade-out ramp length ending at playback_stop, or at the end of the file when playback_stop is absent (0 or absent = no fade applied)
- **Status:** active · Structure & cueing · SDTS-defined

non-negative integer milliseconds; 0 = no fade applied. Not longer than the played part (playback_start to playback_stop). Typically 0-8000.

</details>

**Related:** [Fade-in](fade_in_duration.md) · [Playback Stop (cue-out)](playback_stop.md) · [Ending Type](ending_type.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

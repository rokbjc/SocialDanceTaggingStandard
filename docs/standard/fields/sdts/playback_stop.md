# Playback Stop (cue-out)

**What it is for:** Cut a fade-out or applause tail so the next track comes in tight.

The point (ms) where playback should stop, the cue-out. Cuts a long fade-out, an applause tail, or hidden-track silence so the next track comes in cleanly. Absent means play to the end. Pairs with playback_start as the portable equivalent of JRiver [Playback Range] / iTunes Stop Time.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`195000` · `201500`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_PLAYBACK_STOP`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `195`: that's seconds; use ms (`195000`)
- a value ≤ playback_start: the cue-out must come after the cue-in
- using it as a resume/bookmark: it's a fixed cue-out, not a moving position

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `playback_stop`
- **Type:** `int (ms)`
- **Values:** milliseconds from the file start (absent = play to the end)
- **Status:** active · Structure & cueing · SDTS-defined

positive integer milliseconds; must be > playback_start and <= track length. Absent = play to the end. Valid without playback_start.

</details>

**Related:** [Playback Start (cue-in)](playback_start.md) · [Fade-out](fade_out_duration.md) · [Outro Duration](outro_duration.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

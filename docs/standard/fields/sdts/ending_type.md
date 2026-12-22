# Ending Type

**What it is for:** Know the ending (definitive / fade / cold-stop) for tight transitions.

⚠ This field is proposed, not final: programs must not write its `SDTS_` tag yet.

How the track ends, a definitive resolved ending, a fade-out, or a cold stop. The genuinely distinct part of the old intro_outro composite: lets the editor flag fade/cold-stop endings that hurt social-dance flow and the player time transitions.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`definitive` · `fade` · `cold-stop`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_ENDING_TYPE`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `fade-out`: the value is `fade` (one of definitive|fade|cold-stop)
- `big-finish`: use `definitive`

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `ending_type`
- **Type:** `enum`
- **Values:** enum (controlled vocab), how the track ends; derived from segments then human-confirmed
- **Status:** proposed · Structure & cueing · SDTS-defined

One of: definitive (clear resolved ending) | fade (volume fade-out) | cold-stop (abrupt cut). Unset = unknown.

</details>

**Related:** [Outro Duration](outro_duration.md) · [Fade-out](fade_out_duration.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

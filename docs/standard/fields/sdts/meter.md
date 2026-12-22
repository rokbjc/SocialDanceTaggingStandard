# Meter

**What it is for:** Gate 3/4 waltz-family material apart from 4/4.

⚠ This field is proposed, not final: programs must not write its `SDTS_` tag yet.

The meter of the track, either the full time signature OR just the beats-per-bar grouping (2/3/4) when you do not know or do not care about the denominator. Makes it a hard gate: only a 3-feel (3, 3/4, 3/8) qualifies for Waltz (#WLZ) / Tango-Vals (#TGW); the rest is a 2- or 4-feel. Triplet vs straight (e.g. 12/8 vs 4/4) is rhythmic_feel's job.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`4/4` · `3` · `3/4` · `12/8`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_METER`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `4`: write the full signature `4/4`
- `4/4; 3/4`: single-valued; the '/' is part of the value, not a delimiter
- `common` or `C`: use `4/4`

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `meter`
- **Type:** `enum (2 | 3 | 4 | 2/4 | 3/4 | 4/4 | 6/8 | 12/8)`
- **Values:** controlled enum, a full time signature OR a bare beats-per-bar grouping; owned by the SDTS baseline vocabulary; derivable from beat grouping then human-confirmed
- **Status:** proposed · Tempo & groove · SDTS-defined

Either a full time signature (4/4 | 3/4 | 6/8 | 12/8 | 2/4) OR, when the denominator is unknown or irrelevant for dancing, just the beats-per-bar GROUPING (2 | 3 | 4). Both forms are valid and both are accepted; '3' covers the waltz family whether it is notated 3/4 or 3/8. The slash, where present, is literal (NOT a multi-value delimiter). Triplet/compound SUBDIVISION (e.g. 12/8 vs straight 4/4) is captured by rhythmic_feel, not here.

</details>

**Related:** [Song Form](song_form.md) · [Rhythmic Feel](rhythmic_feel.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

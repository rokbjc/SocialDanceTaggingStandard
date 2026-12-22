# Tempo Stability

**What it is for:** Avoid rubato / tempo-change tracks when you need a steady, beatmatchable floor.

⚠ This field is proposed, not final: programs must not write its `SDTS_` tag yet.

A one-word summary of how steady the pulse is across the track, derived from the variance of the FS_BEATS inter-beat intervals. 'stable' tracks are safe for back-to-back mixing; 'rubato'/'accelerando'/'tempo-change' warn the DJ of a moving target that may strand dancers or break a transition.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`stable` · `rubato` · `accelerando`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_TEMPO_STABILITY`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `fast`: that's a speed (a 'Tempo' false friend), not stability; use `stable`/`drift`/…
- `stable; drift`: single-valued
- `steady`: use the canonical `stable`

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `tempo_stability`
- **Type:** `enum`
- **Values:** derived-from-audio (variance of FS_BEATS inter-beat intervals) then human-confirmed
- **Status:** proposed · Tempo & groove · SDTS-defined

stable | drift | rubato | accelerando | tempo-change (closed enum). stable = tight grid; drift = slow human wander; rubato = expressive free time; accelerando = sustained speed-up; tempo-change = one or more abrupt section tempo shifts.

</details>

**Related:** [BPM (raw)](../id3/bpm.md) · [Song Form](song_form.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

# BPM

**What it is for:** The primary set-building filter, find tracks inside the dance's tempo window.

The tempo of the track in beats per minute: the beat that dancers step to, written as an integer to the standard TBPM frame. A detector gives a first value, but it can lock on half or double the beat; then write the danced beat. Example: a detector reads 125 for a fast swing record that dancers count at 250, so the value is 250. When the dances of a track count its beat at different speeds, write the tempo of the first dance in `dance`. The value describes the recording, not a dancer who steps at half speed because the song is too fast. Once a user confirms it the BPM confirmation gate (Custom10) protects it.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`120` · `186` · `250`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TBPM` (ID3 standard frame, canonical home)</span>

</div>

**Avoid**

- `120.5`: fractional BPM is non-conformant in `TBPM`; store an integer
- `120; 180`, never multi-value in `TBPM` (it breaks every reader); use bpm + tempo_stability + the beat grid
- `fast`: `TBPM` is a number, not a word

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `bpm`
- **Type:** `int (BPM, integer)`
- **Values:** derived-from-audio (beat-grid / Essentia) then human-confirmable; numeric range
- **Status:** active · Tempo & groove · ID3 standard

positive integer, ~40-330 (from slow blues at ~40 to Bebop at ~320); stored as a whole number

</details>

**Related:** [Tempo Stability](../sdts/tempo_stability.md) · [Meter](../sdts/meter.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

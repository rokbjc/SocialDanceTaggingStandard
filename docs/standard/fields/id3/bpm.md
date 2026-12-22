# BPM (raw)

**What it is for:** The primary set-building filter, find tracks inside the dance's tempo window.

The raw machine-measured beats-per-minute of the track, written as an integer to the standard TBPM frame. It is the literal pulse rate from the beat grid, NOT the tempo a dancer perceives: half/double-time tracks carry their raw value here (set it to the danced pulse if your detector mis-locks on a subdivision). Auto-derivable from the FS_BEATS cache; once a user confirms it the BPM confirmation gate (Custom10) protects it.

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

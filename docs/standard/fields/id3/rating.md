# Rating

**What it is for:** Your fastest trust signal mid-set, 'which of my 150-BPM tracks is actually a killer'.

The DJ's quality/usability rating of the track on a 0-5 scale in half-star increments. Internally carried as half-stars; on disk it is a single POPM popularity byte under owner 'no@email' so MediaMonkey and JRiver read the same stars. It is a workflow judgement (is this track worth playing), distinct from danceability or energy, and it is where a DJ records how strongly a track pulls dancers onto the floor, which danceability does not rate. Its stars are the DJ's own judgement: the standard defines no anchors for them.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`5 (=POPM 255)` · `3.5` · `0 (unrated)`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`POPM with email/owner 'no@email'` (ID3 standard frame, canonical home)</span>

</div>

**Avoid**

- `6` stars: the max is 5 (10 half-stars)
- `★★★`: store the `POPM` byte, not glyphs
- minting `TXXX:SDTS_RATING`, use the standard `POPM` frame; don't shadow it

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `rating`
- **Type:** `rating`
- **Values:** user judgement; half-star scale stored as a POPM popularity byte
- **Status:** active · Workflow & trust · ID3 standard

0-5 stars in half-star steps internally (0, 0.5 … 5.0 → 11 levels); on disk a single POPM popularimeter byte 0-255 (the canonical MM-compatible mapping in `popm_bytes`: a writer uses that byte, a reader takes the nearest one; byte 32 reads as 1.5 stars)

</details>

**Related:** [Danceability](../sdts/danceability.md) · [Energy](../sdts/energy.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

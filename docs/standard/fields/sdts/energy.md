# Energy

**What it is for:** Build the night's energy arc and contrast, pull an opener, a builder, a peak, a cool-down.

A standalone five-step rating (1 to 5 stars in half steps) of how hard the record is played, independent of both BPM and the mood's valence. That is the part of floor-drive a listener can check: a slow grinding blues can be energy 8 at 70 BPM; a bright mid-tempo novelty can be energy 3. Decouples the 'how much does this lift the floor' lever from the energy×valence mood grid, which is too coarse (only high/medium/low and always tied to brightness).

## How to rate it

Rate how hard the record is played over most of its length; a short intro or ending does not count. Listen for how much of the track is played hard and where the rests fall. Judge the playing, not the loudness of the transfer, above all on old recordings. Where normal playing becomes hard playing stays a judgement.

<div class="sdts-scale" markdown="1">

- ![0.5 of 5](../../../images/scales/energy-1.svg) <span>Less than the first step.</span> <span>write `1`</span>
- ![1 of 5](../../../images/scales/energy-2.svg) <span>Soft from start to end, nothing rises; dancers move small, with almost no push.</span> <span>write `2`</span>
- ![1.5 of 5](../../../images/scales/energy-3.svg) <span>Between the two.</span> <span>write `3`</span>
- ![2 of 5](../../../images/scales/energy-4.svg) <span>Mostly held back with a few gentle accents; dancers mark them but stay small.</span> <span>write `4`</span>
- ![2.5 of 5](../../../images/scales/energy-5.svg) <span>Between the two.</span> <span>write `5`</span>
- ![3 of 5](../../../images/scales/energy-6.svg) <span>Medium force with one or two harder sections where dancers can go bigger.</span> <span>write `6`</span>
- ![3.5 of 5](../../../images/scales/energy-7.svg) <span>Between the two.</span> <span>write `7`</span>
- ![4 of 5](../../../images/scales/energy-8.svg) <span>Hard for most of the track, with short rests; dancers move big and grounded.</span> <span>write `8`</span>
- ![4.5 of 5](../../../images/scales/energy-9.svg) <span>Between the two.</span> <span>write `9`</span>
- ![5 of 5](../../../images/scales/energy-10.svg) <span>Full force throughout, nothing could be played harder; dancers never settle.</span> <span>write `10`</span>

</div>

[How scales work](../../spec.md#scales).

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`3` · `5` · `8`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_ENERGY`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `0` or `11`: out of range; energy is 1 to 10, and an absent tag means unknown
- `200`: don't copy POPM's 0–255 byte; store the plain integer
- `high`: it's a number; the qualitative axis lives in mood

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `energy`
- **Type:** `rating`
- **Values:** numeric range (1-10, shown as half steps); human-set, optionally seeded from audio energy estimate
- **Status:** active · Mood & energy · SDTS-defined

discrete integer 1-10 on a unipolar five-step scale (spec: Scales): steps = value / 2, so 2 = 1 step, 10 = 5 steps and 1 = half a step. The anchors are 2, 4, 6, 8 and 10; an odd value lies between its two neighbours. Stored as a plain integer in TXXX:SDTS_ENERGY, NOT a 0-255 byte. There is no 0: an absent tag means unknown.

</details>

**Related:** [Valence](valence.md) · [Danceability](danceability.md) · [Mood](../id3/mood.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

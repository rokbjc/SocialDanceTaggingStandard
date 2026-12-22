# Danceability

**What it is for:** Separate floor tracks from listening music, and find the tracks a beginner or a class can dance without being caught out.

⚠ This field is proposed, not final: programs must not write its `SDTS_` tag yet.

A five-step score (1 to 5 stars in half steps) of how clearly and predictably the music shows a dancer the beat and the phrase, answering "is this a listening track, and can a beginner or a class dance it without being caught out?". It is not how strongly the track pulls people onto the floor: groove research finds the strongest pull at moderate syncopation, which makes a track less predictable, so one number cannot hold both. Floor pull belongs to the DJ's rating. A beloved floor-filler full of breaks can be 3 stars, an average steady tune 4. Auto-derivable as a first pass from beat-grid pulse strength in the FS_BEATS cache, then human-confirmed (gate-able).

## How to rate it

Rate how clearly and predictably the music shows a dancer the beat and the phrase over most of the track; a short intro or ending does not count. Count along or step to the track. Do not rate how strongly the track pulls people onto the floor. What counts as a break the band sets up stays a judgement.

<div class="sdts-scale" markdown="1">

- ![0.5 of 5](../../../images/scales/danceability-1.svg) <span>Less than the first step.</span> <span>write `1`</span>
- ![1 of 5](../../../images/scales/danceability-2.svg) <span>Most of the track has no beat to clap, so dancers stand or guess.</span> <span>write `2`</span>
- ![1.5 of 5](../../../images/scales/danceability-3.svg) <span>Between the two.</span> <span>write `3`</span>
- ![2 of 5](../../../images/scales/danceability-4.svg) <span>A clear beat mostly, but stops, tempo changes or beatless passages lose dancers.</span> <span>write `4`</span>
- ![2.5 of 5](../../../images/scales/danceability-5.svg) <span>Between the two.</span> <span>write `5`</span>
- ![3 of 5](../../../images/scales/danceability-6.svg) <span>Steady beat throughout; experienced dancers predict every break or odd phrase, beginners miss some.</span> <span>write `6`</span>
- ![3.5 of 5](../../../images/scales/danceability-7.svg) <span>Between the two.</span> <span>write `7`</span>
- ![4 of 5](../../../images/scales/danceability-8.svg) <span>Beginners never lose beat or phrase; few breaks, each set up at a phrase end.</span> <span>write `8`</span>
- ![4.5 of 5](../../../images/scales/danceability-9.svg) <span>Between the two.</span> <span>write `9`</span>
- ![5 of 5](../../../images/scales/danceability-10.svg) <span>A class can drill a figure throughout: one phrase length, no breaks or stops.</span> <span>write `10`</span>

</div>

[How scales work](../../spec.md#scales).

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`10` · `5` · `2`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_DANCEABILITY`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `0` or `11`: out of range; 1 to 10, and an absent tag means unknown
- `200`: a plain integer, not a POPM byte
- `danceable`: it's a number, not a word
- a high number for a floor-filler full of breaks: danceability rates how predictable the beat and phrase are; floor pull is `rating`

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `danceability`
- **Type:** `rating`
- **Values:** numeric range 1-10, shown as half steps; human-set, optionally seeded from beat clarity in FS_BEATS analysis then human-confirmed
- **Status:** proposed · Mood & energy · SDTS-defined

discrete integer 1-10 on a unipolar five-step scale (spec: Scales): steps = value / 2, so 2 = 1 step (listening music), 8 = 4 steps (a beginner is never caught out), 10 = 5 steps (a class can drill a figure) and 1 = half a step. The anchors are 2, 4, 6, 8 and 10; an odd value lies between its two neighbours. Plain integer in TXXX:SDTS_DANCEABILITY. There is no 0: an absent tag means unknown.

</details>

**Related:** [Energy](energy.md) · [Rating](../id3/rating.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

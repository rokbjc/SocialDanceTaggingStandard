# Valence

**What it is for:** Pick by brightness independently of drive (a dark peak, a bright cool-down) and avoid jarring valence jumps between records.

A standalone dark-to-bright scale with a neutral middle, the valence half of the energy × valence pair, carried as its own field exactly as energy is. Captures how dark or bright the record reads: a driving minor-key stomp can be energy 8 / valence 3, a gentle sunny ballad energy 3 / valence 8. Independent of BPM and of which moods are tagged.

## How to rate it

Rate how dark or bright the record sounds over most of its length: its melody, harmony and tone of voice; a short intro or ending does not count. What the lyrics say, how hard the band plays and the tempo do not count, so a quiet song can be as dark or as bright as a loud one. A low value means a dark record, not a bad one. Where one colour stops prevailing stays a judgement.

<div class="sdts-scale" markdown="1">

- ![-2 on a scale from -2 to +2](../../../images/scales/valence-1.svg) <span>Dark throughout: minor or brooding harmony, sad or bitter melody; dancers feel the ache.</span> <span>write `1`</span>
- ![-1.5 on a scale from -2 to +2](../../../images/scales/valence-2.svg) <span>Between the two.</span> <span>write `2`</span>
- ![-1 on a scale from -2 to +2](../../../images/scales/valence-3.svg) <span>Mostly dark: brighter passages occur, but it keeps returning to dark; dancers stay serious.</span> <span>write `3`</span>
- ![-0.5 on a scale from -2 to +2](../../../images/scales/valence-4.svg) <span>Between the two.</span> <span>write `4`</span>
- ![0, neutral, on a scale from -2 to +2](../../../images/scales/valence-5.svg) <span>Dark and bright balance, or the mood stays plain; neither colour prevails.</span> <span>write `5`</span>
- ![+0.5 on a scale from -2 to +2](../../../images/scales/valence-6.svg) <span>Between the two.</span> <span>write `6`</span>
- ![+1 on a scale from -2 to +2](../../../images/scales/valence-7.svg) <span>Mostly bright: darker passages occur, but it keeps returning to bright; dancers feel good.</span> <span>write `7`</span>
- ![+1.5 on a scale from -2 to +2](../../../images/scales/valence-8.svg) <span>Between the two.</span> <span>write `8`</span>
- ![+2 on a scale from -2 to +2](../../../images/scales/valence-9.svg) <span>Bright throughout: major harmony, a warm or smiling melody; dancers feel glad.</span> <span>write `9`</span>

</div>

[How scales work](../../spec.md#scales).

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`3` · `6` · `9`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_VALENCE`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `0` or `10`: out of range; valence is 1 to 9 with 5 neutral (a 10 from before spec 0.3.0 means 9)
- `bright`: it's a number; the named affect lives in mood
- a low number to mean 'a weak track': valence is dark↔bright, not bad↔good; quality is `rating`
- `8` copied from the mood's own valence: the field is the TRACK's coordinate, not a mood echo

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `valence`
- **Type:** `rating`
- **Values:** numeric range (1-9, centred on 5); human-set, optionally seeded from the track's moods or an audio valence estimate
- **Status:** active · Mood & energy · SDTS-defined

discrete integer 1-9 on a bipolar five-step scale (spec: Scales): 1 = darkest, 5 = neutral, 9 = brightest, shown as -2 to +2 in half steps (position = (value - 5) / 2). The anchors are 1, 3, 5, 7 and 9; an even value lies between its two neighbours. The same substrate as the mood dimension's valence axis. Stored as a plain integer in TXXX:SDTS_VALENCE, NOT a 0-255 byte. There is no 0: an absent tag means unknown. A file tagged before spec 0.3.0 may hold 10, which means 9.

</details>

**Related:** [Energy](energy.md) · [Mood](../id3/mood.md) · [Rhythmic Feel](rhythmic_feel.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

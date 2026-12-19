# Energy &nbsp;·&nbsp; `energy`

> Build the night's energy arc and contrast, pull an opener, a builder, a peak, a cool-down.

| | |
|---|---|
| **Type** | `rating` · single |
| **Values** | numeric range (1-10, shown as half stars); human-set, optionally seeded from audio energy estimate |
| **Tag** | `TXXX:SDTS_ENERGY`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4 |
| **Status** | active · Mood & energy · SDTS-defined |

A standalone five-step rating (1 to 5 stars in half steps) of how hard the record is played, independent of both BPM and the mood's valence. That is the part of floor-drive a listener can check: a slow grinding blues can be energy 8 at 70 BPM; a bright mid-tempo novelty can be energy 3. Decouples the 'how much does this lift the floor' lever from the energy×valence mood grid, which is too coarse (only high/medium/low and always tied to brightness).

**Rules.** discrete integer 1-10 on a unipolar five-step scale (spec: Scales): stars = value / 2, so 2 = 1 star, 10 = 5 stars and 1 = half a star. The anchors are 2, 4, 6, 8 and 10; an odd value lies between its two neighbours. Stored as a plain integer in TXXX:SDTS_ENERGY, NOT a 0-255 byte. There is no 0: an absent tag means unknown.

**Examples.** ✓ `3` · `5` · `8`

**Scale.** Rate how hard the record is played over most of its length; a short intro or ending does not count. Listen for how much of the track is played hard and where the rests fall. Judge the playing, not the loudness of the transfer, above all on old recordings. Where normal playing becomes hard playing stays a judgement.

| Stars | Value | Meaning |
|---|---|---|
| 1 | 2 | Soft from start to end, nothing rises; dancers move small, with almost no push. |
| 2 | 4 | Mostly held back with a few gentle accents; dancers mark them but stay small. |
| 3 | 6 | Medium force with one or two harder sections where dancers can go bigger. |
| 4 | 8 | Hard for most of the track, with short rests; dancers move big and grounded. |
| 5 | 10 | Full force throughout, nothing could be played harder; dancers never settle. |

An odd value lies between its two neighbours; 1 is half a star, below the first anchor. [How scales work](../../spec.md#scales).

**Avoid.**
- `0` or `11`: out of range; energy is 1 to 10, and an absent tag means unknown
- `200`: don't copy POPM's 0–255 byte; store the plain integer
- `high`: it's a number; the qualitative axis lives in mood

**Related.** [Valence](valence.md) · [Danceability](danceability.md) · [Mood](../id3/mood.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

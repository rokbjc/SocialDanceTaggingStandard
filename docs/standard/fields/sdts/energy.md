# Energy &nbsp;·&nbsp; `energy`

> Build the night's energy arc and contrast — pull an opener, a builder, a peak, a cool-down.

[← Field catalog](../README.md) · [Spec](../../spec.md) · [Registry](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) · [Interop](../../../sync/tool-comparison.md)

| | |
|---|---|
| **Type** | `rating` · single |
| **Values** | numeric range (1-10); human-set, optionally seeded from audio energy estimate |
| **Tag** | `TXXX:SDTS_ENERGY` — same `SDTS_` name across ID3 TXXX · Vorbis · MP4 |
| **Status** | active · Mood & energy · SDTS-defined |

A standalone 1-10 rating of how hard the record is played, independent of both BPM and the mood's valence. That is the part of floor-drive a listener can check: a slow grinding blues can be energy 8 at 70 BPM; a bright mid-tempo novelty can be energy 3. Decouples the 'how much does this lift the floor' lever from the energy×valence mood grid, which is too coarse (only high/medium/low and always tied to brightness).

**Values.** discrete integer 1-10 (1 = softest playing, 10 = full force; ~5-6 typical). Part of the 1-10 rating-scale family. Stored as a plain integer in TXXX:SDTS_ENERGY — NOT a 0-255 byte.

**Examples.** ✓ `3` · `5` · `8`

**Scale.** Rate how hard the record is played over most of its length; a short intro or ending does not count. Where normal playing becomes hard playing stays a judgement, above all on old recordings: judge the playing, not the loudness of the transfer.

| Step | Meaning |
|---|---|
| 1 | Soft throughout; one or two parts, with gaps of silence. |
| 2 | Soft throughout; several parts, no gaps. |
| 3 | Held back throughout; no accent stands out. |
| 4 | Held back, with a few gentle accents or one small lift. |
| 5 | Normal force throughout; no section rises above the rest. |
| 6 | Normal force, with one or two sections clearly above the rest. |
| 7 | Hard playing for about half of the track. |
| 8 | Hard playing for most of the track, with short rests. |
| 9 | Hard playing throughout, and it keeps building. |
| 10 | Full force from the first bars to the last; no section could be played harder. |

**Avoid.**
- `0` or `11` — out of range; energy is 1–10
- `200` — don't copy POPM's 0–255 byte; store the plain integer
- `high` — it's a number; the qualitative axis lives in mood

**Related.** [Valence](valence.md) · [Danceability](danceability.md) · [Mood](../id3/mood.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py` — do not hand-edit; edit the registry and re-run._

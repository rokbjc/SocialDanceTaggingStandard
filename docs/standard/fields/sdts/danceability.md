# Danceability &nbsp;·&nbsp; `danceability`

> Separate genuine floor tracks from listening-only music.

[← Field catalog](../README.md) · [Spec](../../spec.md) · [Registry](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) · [Interop](../../../sync/tool-comparison.md)

| | |
|---|---|
| **Type** | `rating` · single |
| **Values** | numeric range 1–10; human-set, optionally seeded from beat-clarity in FS_BEATS analysis then human-confirmed |
| **Tag** | `TXXX:SDTS_DANCEABILITY` — same `SDTS_` name across ID3 TXXX · Vorbis · MP4 |
| **Status** | proposed · Mood & energy · SDTS-defined |

A 1–10 beat-clarity / floor-readiness score answering "is this danceable, or is it a listening track?" — the single dimension DJ guides rank above genre and BPM. It decouples "good music" from "good FLOOR music": a beloved torch ballad can be a 2, an average jump tune a 7. Auto-derivable as a first pass from beat-grid pulse strength in the FS_BEATS cache, then human-confirmed (gate-able).

**Values.** discrete integer 1-10 (1 = barely danceable / listening-only, 10 = irresistible floor track). Part of the 1-10 rating-scale family. Plain integer in TXXX:SDTS_DANCEABILITY.

**Examples.** ✓ `10` · `5` · `2`

**Scale.** Rate how easily a dancer finds the beat and stays with it over most of the track; a short intro or ending does not count. Steps 1 to 7 can be checked by stepping to the track; 8 to 10 stay a judgement.

| Step | Meaning |
|---|---|
| 1 | No steady pulse to step to. |
| 2 | A pulse in some passages only; most of the track cannot be stepped to. |
| 3 | A pulse is there, but it takes several bars to find and gets lost again. |
| 4 | The beat is easy to find, but stops, tempo changes or long passages without rhythm interrupt it. |
| 5 | A clear beat from start to end, with some irregular phrases or breaks that catch a dancer out. |
| 6 | A clear beat and regular phrases; an experienced dancer predicts every change. |
| 7 | As 6, and a beginner keeps the beat without help. |
| 8 | As 7, and the groove holds and pulls you along throughout. |
| 9 | As 8, and the breaks and accents invite a dancer to play with them. |
| 10 | As 9, and people get up to dance within the first phrase. |

**Avoid.**
- `0` or `11` — out of range; 1–10
- `200` — a plain integer, not a POPM byte
- `danceable` — it's a number, not a word

**Related.** [Energy](energy.md) · [Rating](../id3/rating.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py` — do not hand-edit; edit the registry and re-run._

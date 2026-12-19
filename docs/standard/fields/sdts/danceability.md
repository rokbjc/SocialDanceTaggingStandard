# Danceability &nbsp;·&nbsp; `danceability`

> Separate floor tracks from listening music, and find the tracks a beginner or a class can dance without being caught out.

| | |
|---|---|
| **Type** | `rating` · single |
| **Values** | numeric range 1-10, shown as half stars; human-set, optionally seeded from beat clarity in FS_BEATS analysis then human-confirmed |
| **Tag** | `TXXX:SDTS_DANCEABILITY`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4 |
| **Status** | proposed · Mood & energy · SDTS-defined |

A five-step score (1 to 5 stars in half steps) of how clearly and predictably the music shows a dancer the beat and the phrase, answering "is this a listening track, and can a beginner or a class dance it without being caught out?". It is not how strongly the track pulls people onto the floor: groove research finds the strongest pull at moderate syncopation, which makes a track less predictable, so one number cannot hold both. Floor pull belongs to the DJ's rating. A beloved floor-filler full of breaks can be 3 stars, an average steady tune 4. Auto-derivable as a first pass from beat-grid pulse strength in the FS_BEATS cache, then human-confirmed (gate-able).

**Rules.** discrete integer 1-10 on a unipolar five-step scale (spec: Scales): stars = value / 2, so 2 = 1 star (listening music), 8 = 4 stars (a beginner is never caught out), 10 = 5 stars (a class can drill a figure) and 1 = half a star. The anchors are 2, 4, 6, 8 and 10; an odd value lies between its two neighbours. Plain integer in TXXX:SDTS_DANCEABILITY. There is no 0: an absent tag means unknown.

**Examples.** ✓ `10` · `5` · `2`

**Scale.** Rate how clearly and predictably the music shows a dancer the beat and the phrase over most of the track; a short intro or ending does not count. Count along or step to the track. Do not rate how strongly the track pulls people onto the floor. What counts as a break the band sets up stays a judgement.

| Stars | Value | Meaning |
|---|---|---|
| 1 | 2 | Most of the track has no beat to clap, so dancers stand or guess. |
| 2 | 4 | A clear beat mostly, but stops, tempo changes or beatless passages lose dancers. |
| 3 | 6 | Steady beat throughout; experienced dancers predict every break or odd phrase, beginners miss some. |
| 4 | 8 | Beginners never lose beat or phrase; few breaks, each set up at a phrase end. |
| 5 | 10 | A class can drill a figure throughout: one phrase length, no breaks or stops. |

An odd value lies between its two neighbours; 1 is half a star, below the first anchor. [How scales work](../../spec.md#scales).

**Avoid.**
- `0` or `11`: out of range; 1 to 10, and an absent tag means unknown
- `200`: a plain integer, not a POPM byte
- `danceable`: it's a number, not a word
- a high number for a floor-filler full of breaks: danceability rates how predictable the beat and phrase are; floor pull is `rating`

**Related.** [Energy](energy.md) · [Rating](../id3/rating.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

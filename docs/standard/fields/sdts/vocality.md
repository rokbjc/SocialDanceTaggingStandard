# Vocality

**What it is for:** Alternate instrumental and vocal tracks; pull instrumentals for classes and jams, or vocals to draw the crowd.

How much of the track is sung and how: instrumental, a mostly instrumental track with one sung part (Feature), or a vocal track, sung, scatted or spoken. It does not say who sings (lead_vocal) or in which language (lyric_language).

## Values

5 values. Select one to read what it means, or open [all of them on one page](../../../model/vocabulary/vocality.md).

[Instrumental](../../../model/vocabulary/vocality.md#instrumental "No one sings or speaks through the track.") · [Vocal](../../../model/vocabulary/vocality.md#vocal "Sung lyrics carry most of the track; instrumental choruses between the verses do not change that.") · [Feature](../../../model/vocabulary/vocality.md#feature "A mostly instrumental track with one sung part, such as a vocal chorus in a big-band arrangement.") · [Scat](../../../model/vocabulary/vocality.md#scat "Vocal, sung mostly in scat syllables instead of lyrics.") · [Spoken](../../../model/vocabulary/vocality.md#spoken "Vocal, with the words mostly spoken instead of sung.")

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`Instrumental` · `Vocal` · `Feature` · `Scat`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_VOCALITY`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `Instrumental; Vocal`: single-valued; pick the one that holds for most of the track
- `Male`: who sings is `lead_vocal`; write `Vocal` here and `Male` there
- `Vocals`, not canonical; use `Vocal`

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `vocality`
- **Type:** `enum`
- **Values:** SDTS baseline vocabulary -> Vocality (canonical names + aliases)
- **Status:** active · Sound & ensemble · SDTS-defined

Single canonical value per track (enum, cardinality single): Instrumental, Feature or Vocal, with Scat and Spoken as kinds of Vocal. Who sings is the separate field lead_vocal. The values Male, Female, Duet and Group written before spec 0.3.0 are aliases of Vocal; a reader that finds one also reads it as that lead_vocal value (spec: Conformance). Legacy comment-tag forms (e.g. 'Vocal Male' / 'VM') resolve via aliases in both fields.

Legacy on-disk mirror `COMM:Songs-DB_Custom3`, kept for backward compatibility (see [Part 2 sync](../../../sync/tool-comparison.md)); NOT the canonical home.

</details>

**Related:** [Lead Vocal](lead_vocal.md) · [Lyric Language](../id3/lyric_language.md) · [Instrument-Led](instrument_led.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

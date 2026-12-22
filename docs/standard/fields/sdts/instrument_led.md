# Instrument-Led

**What it is for:** Spot or avoid clustering similar-sounding lead instruments across a block.

The instrument(s) that carry or feature on the track, the lead voice(s), not the full instrument roster. Name a specific instrument when one dominates, or a generic family when no single instrument leads.

## Values

25 values. Select one to read what it means, or open [all of them on one page](../../../model/vocabulary/instrument.md).

[Piano](../../../model/vocabulary/instrument.md#piano "Piano carries the melody and harmonic drive of the track, from stride and boogie left-hand pumps to single-note bop lines.") · [Clarinet](../../../model/vocabulary/instrument.md#clarinet "Clarinet leads with a fluid, woody upper-register voice that soars over the band, the signature solo instrument of the swing era.") · [Saxophone](../../../model/vocabulary/instrument.md#saxophone "Saxophone leads with a warm, breathy reed tone, from Hawkins&#x27; big tenor to Parker&#x27;s fast alto lines.") · [Trumpet](../../../model/vocabulary/instrument.md#trumpet "Trumpet (or cornet) leads with a bright, piercing brass voice that cuts through the band, equally at home on hot-jazz breaks and bop.") · [Trombone](../../../model/vocabulary/instrument.md#trombone "Trombone leads with a smooth, sliding brass voice in the lower-middle register, capable of growls, glissandos, and singing ballads.") · [Guitar](../../../model/vocabulary/instrument.md#guitar "Guitar takes the lead line, from acoustic Gypsy-swing runs to amplified single-string solos.") · [Violin](../../../model/vocabulary/instrument.md#violin "Violin (or fiddle) leads with a singing, bowed string voice, swinging in Gypsy jazz and sawing in Western Swing.") · [Banjo](../../../model/vocabulary/instrument.md#banjo "Banjo leads with a bright, percussive, fast-decaying string tone central to early hot jazz and trad bands.") · [Harmonica](../../../model/vocabulary/instrument.md#harmonica "Harmonica (harp) leads with a reedy, vocal, bent-note voice, most at home in blues.") · [Organ](../../../model/vocabulary/instrument.md#organ "Organ leads with the sustained, drawbar-rich voice of the Hammond B-3, often grooving over its own bass pedals in soul-jazz and jump blues.") · [Vibraphone](../../../model/vocabulary/instrument.md#vibraphone "Vibraphone (vibes) leads with a shimmering, metallic, mallet-struck tone, often with a slow tremolo.") · [Accordion](../../../model/vocabulary/instrument.md#accordion "Accordion leads with a reedy, bellows-driven voice that can sustain and swell, prominent in zydeco, musette, and tango.") · [Drums](../../../model/vocabulary/instrument.md#drums "Drums take the lead through extended kit features, solos, and tom-tom hooks rather than just keeping time.") · [Bass](../../../model/vocabulary/instrument.md#bass "Bass takes the lead through walking features, solos, and prominent bass lines, on double bass or bass guitar.") · [Reed](../../../model/vocabulary/instrument.md#reed "Generic family covering clarinet- and saxophone-led tracks, including reed-section features.") · [Brass](../../../model/vocabulary/instrument.md#brass "Generic family covering trumpet- and trombone-led tracks, including brass-section shouts and features.") · [String](../../../model/vocabulary/instrument.md#string "Generic family covering guitar-, violin-, and banjo-led tracks.") · [Vocal](../../../model/vocabulary/instrument.md#vocal "Generic family for vocal-led tracks where the voice is the lead instrument.") · [Rhythm](../../../model/vocabulary/instrument.md#rhythm "Generic family covering drums- and bass-led tracks where the rhythm section is the feature.") · [Novelty](../../../model/vocabulary/instrument.md#novelty "Generic catch-all family for less-common lead instruments: harmonica, organ, vibraphone, accordion, and banjo.") · [Tuba](../../../model/vocabulary/instrument.md#tuba "Tuba (or sousaphone) supplies the walking bass line in a brass band or early-jazz rhythm section.") · [Cello](../../../model/vocabulary/instrument.md#cello "Cello adds a warm low-string voice, occasionally bowed or plucked as a solo colour but usually a section/credit instrument.") · [Flute](../../../model/vocabulary/instrument.md#flute "Flute contributes a light, airy woodwind colour, most often a section or credit voice in swing and blues rather than the lead.") · [Washboard](../../../model/vocabulary/instrument.md#washboard "Washboard provides scraped hand-percussion in jug bands and early hot jazz.") · [Percussion](../../../model/vocabulary/instrument.md#percussion "Percussion covers hand and auxiliary percussion (congas, bongos, timbales, shakers) beyond the drum kit.")

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`Piano` · `Saxophone` · `Clarinet` · `Reed` · `Trumpet; Trombone`</span>
- <span>How many</span> <span markdown="span">one or more values, separated by `; `</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_INSTRUMENT_LED`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `Piano Led`: store it BARE: `Piano` (the ' Led' suffix is stripped on read)
- `Saxophone, Trumpet`: wrong delimiter; `Saxophone; Trumpet`
- `Keys`, not a catalog value (use `Piano`, or the family `Novelty`)

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `instrument_led`
- **Type:** `enum[]`
- **Values:** SDTS baseline vocabulary -> Instrument-Led (canonical names + aliases)
- **Status:** active · Sound & ensemble · SDTS-defined

Multi-value enum; multiple canonical values joined with '; '. Each value sits on a two-tier axis, specific instruments and generic instrument-family groupings, and must resolve to a canonical vocabulary name (aliases accepted). Stored BARE: any ' Led' suffix is stripped on read (e.g. 'Piano Led' -> 'Piano').

Legacy on-disk mirror `COMM:Songs-DB_Custom7`, kept for backward compatibility (see [Part 2 sync](../../../sync/tool-comparison.md)); NOT the canonical home.

</details>

**Related:** [Instrumentation (Ensemble)](instrumentation.md) · [Vocality](vocality.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

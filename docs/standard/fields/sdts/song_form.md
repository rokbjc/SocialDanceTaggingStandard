# Song Form

**What it is for:** Know the harmonic form (AABA / 12-bar) for routine matching and musicality cueing.

The harmonic/structural form of a single chorus (12-bar blues, 32-bar AABA, multi-strain ragtime, etc.). This is the repeating chord-and-section template only: it does not capture where individual breaks or phrases land in this particular recording, nor any positional beat-by-beat annotation; those positional details are a separate, private concern.

## Values

17 values. Select one to read what it means, or open [all of them on one page](../../../model/vocabulary/song_form.md).

[12-bar Blues](../../../model/vocabulary/song_form.md#12-bar-blues "A 12-bar blues chorus built on a I-IV-V progression, split into three 4-bar phrases following an A-A&#x27;-B (statement, varied repeat, answer) pattern that repeats throughout the song.") · [Bar Form](../../../model/vocabulary/song_form.md#bar-form "A section-level AAB structure (Stollen-Stollen-Abgesang): two similar verses followed by a contrasting closing chorus, the whole pattern often repeating across the song.") · [AABA](../../../model/vocabulary/song_form.md#aaba "The classic Tin Pan Alley / Great American Songbook form: 32 bars in four 8-bar sections (A-A-B-A), where the B &#x27;bridge&#x27; contrasts harmonically and melodically and the final A recapitulates the opening.") · [ABAC](../../../model/vocabulary/song_form.md#abac "A 32-bar form in four 8-bar sections (A-B-A-C) where, unlike AABA, the final section (C) introduces new material rather than recapitulating the opening A.") · [Double 16](../../../model/vocabulary/song_form.md#double-16 "A 32-bar form built as two equal 16-bar sections (A16+B16) with no internal 8-bar subdivisions; the melodic phrase runs a full 16 bars without repeating, giving a &#x27;long-flow&#x27; feel.") · [Ragtime](../../../model/vocabulary/song_form.md#ragtime "A multi-strain march-derived form with several distinct 16-bar themes (&#x27;strains&#x27;), typically AABBACCDD or AABBCCDD, often with an intro and transition bridges and a &#x27;trio&#x27; strain modulating to the subdominant.") · [8-bar Blues](../../../model/vocabulary/song_form.md#8-bar-blues "A compressed 8-bar blues that keeps the I-IV-V harmonic basis of 12-bar blues in just 8 bars, common in early country/Delta blues.") · [16-bar Blues](../../../model/vocabulary/song_form.md#16-bar-blues "An extended major-key blues of 16 bars, usually heard as a 12-bar progression with an added 4-bar section or as an AAAB structure (three repeats plus an answer).") · [16-bar Minor Blues](../../../model/vocabulary/song_form.md#16-bar-minor-blues "A 16-bar form in a minor key using an i-iv-V7 cycle, most iconic in gypsy jazz / manouche (Django Reinhardt&#x27;s &#x27;Minor Swing&#x27; is the prototype), often in four 4-bar sections.") · [AB](../../../model/vocabulary/song_form.md#ab "A short 16-bar form of two contrasting 8-bar sections (A8+B8) with no recapitulation, common in folk, hymns and children&#x27;s songs but rare in jazz.") · [AABB](../../../model/vocabulary/song_form.md#aabb "A 32-bar double-strain form (A8+A8+B8+B8): two themes, each repeated, with no bridge or recapitulation, rooted in marching-band, folk, Celtic and western-swing traditions.") · [Rhythm Changes](../../../model/vocabulary/song_form.md#rhythm-changes "A variant of 32-bar AABA fixed to the harmony of Gershwin&#x27;s &#x27;I Got Rhythm&#x27; (I-vi-ii-V turnarounds in the A sections, a cycle-of-fifths bridge), used by the bebop era as the basis for countless contrafacts.") · [AABA with Verse](../../../model/vocabulary/song_form.md#aaba-with-verse "An older Tin Pan Alley convention: a 16-bar narrative &#x27;introductory verse&#x27; (often rubato, played only once) preceding a standard 32-bar AABA refrain, for roughly 48 bars total.") · [Blues with Verse](../../../model/vocabulary/song_form.md#blues-with-verse "A compound race-records form: a 16-bar introductory verse played once, followed by a repeating 12-bar AAB blues chorus (roughly 28 bars across the opening).") · [24-bar Blues](../../../model/vocabulary/song_form.md#24-bar-blues "A rare, largely theoretical extended blues of 24 bars, understood either as a doubled/expanded 12-bar cycle (bebop-style, with secondary dominants) or as two 12-bar choruses joined into one macro-chorus.") · [ABCD](../../../model/vocabulary/song_form.md#abcd "A through-composed 32-bar form of four distinct, non-repeating 8-bar sections (A-B-C-D), often modulating without returning to the home key.") · [Irregular](../../../model/vocabulary/song_form.md#irregular "A sentinel catch-all for songs that fit no standard pattern, odd chorus lengths (28, 36, 40 bars), through-composed structures, or odd meters like 5/4, 7/4 and 9/8 (e.g.")

## One track, drawn

![The track as a line of bars: a piano intro, three choruses in the form AABA, the second and third with a trumpet solo, and a fading ending](../../../images/track.svg)

This is Duke Ellington's *Take the "A" Train*. One pass through the form is a **chorus**. **AABA** is a chorus of 32 bars: the theme A twice, a bridge B, then A again. The chorus in which the band plays the theme is the **head**; in the next ones a soloist improvises over the same form. The tag holds only `AABA`: it does not say where a chorus, a part or a solo begins. The wave is a drawing, not a measurement.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`12-bar Blues` · `AABA` · `ABAC` · `Ragtime` · `Rhythm Changes`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_SONG_FORM`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `12-bar`: use the canonical `12-bar Blues`
- `AABA; 12-bar Blues`: single-valued; one harmonic form
- `Verse-Chorus`, not a catalog form value

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `song_form`
- **Type:** `enum`
- **Values:** SDTS baseline vocabulary -> Song Forms (canonical names; each value carries bars/pattern/meter/tier)
- **Status:** active · Structure & cueing · SDTS-defined

Single harmonic-form value (cardinality single; the '-' delimiter is irrelevant here as no multi-value lists are stored). Must be a canonical form name resolved against the vocabulary, which carries each value's bar count, section pattern, and implied meter; an 'Irregular' sentinel flags irregular phrasing. Harmonic form only: macro phrasing/breaks and section-by-section beat annotations live in the reference implementation's private FS_BEAT_INFOS frame, not here.

Legacy on-disk mirror `COMM:Songs-DB_Custom6`, kept for backward compatibility (see [Part 2 sync](../../../sync/tool-comparison.md)); NOT the canonical home.

</details>

**Related:** [Meter](meter.md) · [Rhythmic Feel](rhythmic_feel.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

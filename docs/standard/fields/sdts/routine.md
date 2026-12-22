# Routine

**What it is for:** Pull the track of a routine, with its alternatives behind it.

⚠ This field is proposed, not final: programs must not write its `SDTS_` tag yet.

Names the choreographed routines that are danced to this exact recording, and how well it fits each. Genre, mood, BPM and the dance tag say that a track fits a style; this field says that THIS recording is the one for the routine. The standard does not list routines: every scene has its own, and any name is valid.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`Shim Sham:original` · `Shim Sham:alternative; Big Apple:experimental` · `Shim Sham`</span>
- <span>How many</span> <span markdown="span">one or more values, separated by `; `</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_ROUTINES`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `Shim Sham:primary`, the tier is one of original, alternative and experimental
- `#ShimSham`: that's the dance tag in SDTS_DANCES; this field declares THE recording (`Shim Sham:original`)

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `routine`
- **Type:** `enum[]`
- **Values:** free text: the common name of the choreography; the baseline vocabulary lists none, an overlay can
- **Status:** proposed · Which dance, and when · SDTS-defined

Multi-value, '; '-delimited list of routine names. A name is free text without ':', ';' or a trailing '?'. Use one spelling for one routine. An optional inline fitness tier follows the name: ':original' (the recording the routine is danced to), ':alternative' (an accepted substitute) or ':experimental' (fits, but demands more of the dancers). An optional trailing '?' means needs validation. Consumers strip ':tier' and the '?' to filter by routine. Pairs with the matching dance tag rather than replacing it.

</details>

**Related:** [Dance](dance.md) · [Song Form](song_form.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

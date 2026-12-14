# Routine &nbsp;·&nbsp; `routine`

> Pull the track of a routine, with its alternatives behind it.

| | |
|---|---|
| **Type** | `enum[]` · multi · delimiter `;` |
| **Values** | free text: the common name of the choreography; the baseline vocabulary lists none, an overlay can |
| **Tag** | `TXXX:SDTS_ROUTINES`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4 |
| **Status** | proposed · Which dance, and when · SDTS-defined |

Names the choreographed routines that are danced to this exact recording, and how well it fits each. Genre, mood, BPM and the dance tag say that a track fits a style; this field says that THIS recording is the one for the routine. The standard does not list routines: every scene has its own, and any name is valid.

**Rules.** Multi-value, '; '-delimited list of routine names. A name is free text without ':', ';' or a trailing '?'. Use one spelling for one routine. An optional inline fitness tier follows the name: ':original' (the recording the routine is danced to), ':alternative' (an accepted substitute) or ':experimental' (fits, but demands more of the dancers). An optional trailing '?' means needs validation. Consumers strip ':tier' and the '?' to filter by routine. Pairs with the matching dance tag rather than replacing it.

**Examples.** ✓ `Shim Sham:original` · `Shim Sham:alternative; Big Apple:experimental` · `Shim Sham`

**Avoid.**
- `Shim Sham:primary`, the tier is one of original, alternative and experimental
- `#ShimSham`: that's the dance tag in SDTS_DANCES; this field declares THE recording (`Shim Sham:original`)

**Related.** [Dance](dance.md) · [Song Form](song_form.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

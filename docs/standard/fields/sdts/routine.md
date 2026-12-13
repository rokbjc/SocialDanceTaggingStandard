# Routine &nbsp;·&nbsp; `routine`

> Pull THE Shim Sham / Big Apple / Tranky Doo track (original), with vetted alternatives and experimental options behind it.

| | |
|---|---|
| **Type** | `enum[]` · multi · delimiter `;` |
| **Values** | SDTS baseline vocabulary -> Routines (canonical names + aliases) |
| **Tag** | `TXXX:SDTS_ROUTINES` — same `SDTS_` name across ID3 TXXX · Vorbis · MP4 |
| **Status** | proposed · Which dance, and when · SDTS-defined |

Names the choreographed line routines (Shim Sham, Tranky Doo, Big Apple, Jitterbug Stroll) that this exact recording serves, and how well it fits each. Genre, mood, BPM, and even the dance tag only say a track fits the style; this field says THIS specific recording is the one the routine is actually danced to — whether the original accompaniment, an accepted substitute, or an experimental stretch.

## Values

4 values. Select one to read what it means, or open [all of them on one page](../../../model/vocabulary/routine.md).

[Shim Sham](../../../model/vocabulary/routine.md#shim-sham "A tap routine created by Leonard Reed and Willie Bryant in the late 1920s (first as &#x27;Goofus&#x27;, called the Shim Sham by 1931) and now danced at swing events as a line routine, usually in Frankie Manning&#x27;s version: one 32-bar chorus of steps with breaks, repeated with freezes, then boogie and Shorty George phrases before the dancers break into Lindy Hop.") · [Big Apple](../../../model/vocabulary/routine.md#big-apple "A group circle dance from the Big Apple Club, a Black juke joint in Columbia, South Carolina, in the early-to-mid 1930s, where a caller shouted the figures; it became a national craze in 1937.") · [Tranky Doo](../../../model/vocabulary/routine.md#tranky-doo "A 32-bar jazz line routine from the Savoy era.") · [Jitterbug Stroll](../../../model/vocabulary/routine.md#jitterbug-stroll "A line dance created by Ryan Francois in 1992 and choreographed to Woody Herman&#x27;s &#x27;Woodchopper&#x27;s Ball&#x27;: each 48-beat phrase (one 12-bar blues chorus, six 8-counts) ends with a quarter turn.")

**Rules.** Multi-value, '; '-delimited list of canonical routine names stored as plain canonical text with spaces; spaceless forms are aliases that resolve to the canonical name ('#'-prefixed forms are personal shorthand for a personal overlay, not baseline aliases). Each name carries an inline fitness tier ':original' / ':alternative' / ':experimental' (original = the canonical recording the routine is danced to; alternative = an accepted substitute; experimental = fits but demands more of the dancers) plus an optional trailing '?' meaning needs validation. One track may be the original for one routine and an alternative/experimental for another; consumers strip ':tier' and a trailing '?' to filter by routine. Pairs with the matching dance tag rather than replacing it.

**Examples.** ✓ `Shim Sham:original` · `Shim Sham:alternative; Big Apple:experimental` · `Tranky Doo:original`

**Avoid.**
- `ShimSham:original` — write the canonical name WITH spaces: `Shim Sham:original` (spaceless / #-forms are aliases)
- `Shim Sham:primary` — the tier is one of original|alternative|experimental (the old primary/alternate/caller vocab is gone)
- `Shim Sham` — needs a fitness tier: `Shim Sham:original`
- `#ShimSham` — that's the dance tag in SDTS_DANCES; this field declares THE recording (`Shim Sham:original`)

**Related.** [Dance](dance.md) · [Song Form](song_form.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py` — do not hand-edit; edit the registry and re-run._

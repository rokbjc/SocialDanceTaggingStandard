# Theme (Listening / Event Context)

**What it is for:** Pull a holiday / Valentine / Halloween / event set on demand.

The listening, event, or seasonal occasion a track suits (Christmas, Cocktail, Heartbreak, Late Night), the situation a DJ programs for, beyond the track's musical identity. Distinct from Mood, which is the emotional feel: Theme=Love is the lyric topic while Mood=Tender is the feel; Theme=Driving is in-car listening while Mood=Driving is rhythmic motor. Also distinct from the dance/occasion side: listening-context themes are not dance-floor markers.

## Values

16 values. Select one to read what it means, or open [all of them on one page](../../../model/vocabulary/theme.md).

- **Seasonal:** [Christmas](../../../model/vocabulary/theme.md#christmas "December holiday season, Christmas songs.") · [Summer](../../../model/vocabulary/theme.md#summer "Summer vibes, beach, warm weather, summer events.") · [Winter](../../../model/vocabulary/theme.md#winter "Winter mood (excluding Christmas, see the Christmas value).") · [Spring](../../../model/vocabulary/theme.md#spring "Spring vibes.") · [Autumn](../../../model/vocabulary/theme.md#autumn "Autumn vibes.") · [Holiday](../../../model/vocabulary/theme.md#holiday "Generic holiday season, not Christmas-specific.") · [Halloween](../../../model/vocabulary/theme.md#halloween "Halloween season, spooky/haunting repertoire (October).")
- **Event:** [Wedding](../../../model/vocabulary/theme.md#wedding "Wedding event repertoire.") · [Party](../../../model/vocabulary/theme.md#party "Generic party / upbeat event context.") · [Cocktail](../../../model/vocabulary/theme.md#cocktail "Cocktail-hour ambient, pre-event background.")
- **Context:** [Love](../../../model/vocabulary/theme.md#love "Love-themed / romantic songs.") · [Heartbreak](../../../model/vocabulary/theme.md#heartbreak "Heartbreak / breakup / lost-love lyric topic.") · [Chillout](../../../model/vocabulary/theme.md#chillout "Relaxation listening context (background, cocktail hour, lounge).") · [Driving](../../../model/vocabulary/theme.md#driving "In-car / road-trip listening context.") · [Workout](../../../model/vocabulary/theme.md#workout "Gym / exercise / running listening context.") · [Late Night](../../../model/vocabulary/theme.md#late-night "Late-night listening, intimate, low-energy, smoky.")

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`Christmas` · `Cocktail; Late Night` · `Wedding` · `Heartbreak`</span>
- <span>How many</span> <span markdown="span">one or more values, separated by `; `</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_THEME`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `#JAM`: dance-floor `#`-markers moved off `theme` to the dance/occasion side
- `Xmas`: use the canonical `Christmas`
- `Tender`: that's a Mood, not a Theme

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `theme`
- **Type:** `enum[]`
- **Values:** SDTS baseline vocabulary -> Themes (canonical bare-word values)
- **Status:** active · Which dance, and when · SDTS-defined

Multi-value enum, '; '-separated; resolved to canonical theme names. Bare words only (seasonal / listening / event context): #-prefixed dance-floor markers are NOT themes and belong to the dance/occasion side. Distinct from Mood (TMOO emotional fingerprint): theme is the listening/event situation, not the feel.

Legacy on-disk mirror `COMM:Songs-DB_Custom9`, kept for backward compatibility (see [Part 2 sync](../../../sync/tool-comparison.md)); NOT the canonical home.

</details>

**Related:** [Dance](dance.md) · [Mood](../id3/mood.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

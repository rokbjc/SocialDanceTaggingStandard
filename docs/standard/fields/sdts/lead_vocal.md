# Lead Vocal

**What it is for:** Alternate male and female leads for variety, and spread duets and vocal groups through a set.

Who sings the lead: one male singer, one female singer, two equal leads (Duet), or several singers together (Group). Backing singers behind one lead do not make a group. It is a category, not a name: the singers' names are credits (TMCL).

## Values

4 values. Select one to read what it means, or open [all of them on one page](../../../model/vocabulary/lead_vocal.md).

[Male](../../../model/vocabulary/lead_vocal.md#male "One male singer carries the lead.") · [Female](../../../model/vocabulary/lead_vocal.md#female "One female singer carries the lead.") · [Duet](../../../model/vocabulary/lead_vocal.md#duet "Two singers share the lead as equals, in any combination of voices.") · [Group](../../../model/vocabulary/lead_vocal.md#group "Several singers carry the lead together in harmony or in unison (doo-wop, a harmony trio or quartet, a gospel choir).")

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`Female` · `Male` · `Duet` · `Group`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_LEAD_VOCAL`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `Male; Female`: single-valued; two equal leads are `Duet`
- `Group` for one lead with backing singers: the lead decides, e.g. `Female`
- `Ella Fitzgerald`: a singer's name is a credit (TMCL), not a lead-vocal category
- any value on an instrumental track: leave the field absent

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `lead_vocal`
- **Type:** `enum`
- **Values:** SDTS baseline vocabulary -> Lead Vocal (canonical names + aliases)
- **Status:** active · Sound & ensemble · SDTS-defined

Single canonical value per track (enum, cardinality single): Male, Female, Duet or Group. Absent on an instrumental track. Legacy comment-tag forms (e.g. 'Vocal Male' / 'VM' / 'Vocal Trio (Female)') resolve via aliases.

Legacy on-disk mirror `COMM:Songs-DB_Custom3`, kept for backward compatibility (see [Part 2 sync](../../../sync/tool-comparison.md)); NOT the canonical home.

</details>

**Related:** [Vocality](vocality.md) · [Lyric Language](../id3/lyric_language.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

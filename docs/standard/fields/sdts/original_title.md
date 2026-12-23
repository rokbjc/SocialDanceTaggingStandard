# Original Title

**What it is for:** Group performances of one work, pull every version of 'Stormy Monday', or avoid programming the same work twice in a set.

The title of the WORK this recording performs, when it differs from this recording's own title (TIT2). It belongs to the original-work cluster: TOPE carries the original performer and TOAL the original album, and this field the original TITLE. Absent on the original recording of the work, exactly like TOPE; a cover has it whatever its age, when the titles differ.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`Stormy Monday` · `Sing Sing Sing`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_ORIGINAL_TITLE`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- the same string as TIT2: leave it EMPTY when this recording IS the work; a consumer falls back to TIT2
- `Stormy Monday (T-Bone Walker)`: the performer goes in TOPE, not in the title
- `Call It Stormy Monday (cover)`: no decorations; the work's title only
- the original ALBUM: that is TOAL, a different frame and a different fact
- filling it on the original recording of the work: like TOPE, it stays empty unless this performs someone else's work

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `original_title`
- **Type:** `string`
- **Values:** free text, the title of the WORK this recording is a performance of; human-set, or imported from a MediaMonkey library's Original Title column
- **Status:** active · Recording character · SDTS-defined

Free text: the original work's title as commonly known, written like a title (no '(cover)' decorations, no artist). Absent means this recording IS the original, or the work title equals TIT2: a consumer needing a work key falls back to TIT2.

</details>

**With an example:** [A song through time](../../../model/song-through-time.md)

**Related:** [Relation to Original](relation_to_original.md) · [Recording Origin](recording_origin.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

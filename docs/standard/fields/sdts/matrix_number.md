# Matrix and Take

**What it is for:** Tell an alternate take from a second copy of the same recording.

The matrix number of a 78 rpm side, with the take. It tells two performances apart that share performer, title and year: the same matrix number with another take is another performance. The same number and take on two releases point to one recording. A different number proves nothing, because record companies also gave one recording a new number.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`W 152740-2` · `W 152740`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_MATRIX_NUMBER`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `Columbia 2926-D`: the catalogue number names the release
- `take 2`: the take alone names no recording

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `matrix_number`
- **Type:** `string`
- **Values:** free text, from the record itself or from a discography
- **Status:** active · Recording character · SDTS-defined

Free text: the matrix number as the record or the discography writes it, then a hyphen and the take when it is known (`W 152740-2`). Without a known take, the matrix number alone. Not the catalogue number, which names the release. Absent means unknown.

</details>

**With an example:** [A song through time](../../../model/song-through-time.md)

**Related:** [Relation to Original](relation_to_original.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

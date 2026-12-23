# Original Release Date &nbsp;·&nbsp; `TDOR`

`ID3 standard frame` · Standard music frames · origin: **ID3 standard**

> Set on reissues and remasters so the first date survives.

| | |
|---|---|
| **Frame** | `TDOR` |
| **Concept** | Original Release Date |
| **Origin** | ID3 standard (pass-through; SDTS does not redefine it) |

The date on which THIS RECORDING was first released (ID3v2.4; v2.3 used TORY, year-only). Distinct from TDRC, which is THIS release's date. For a cover it is the first release of the cover: the year of the original is read from the original.

**When to use.** Set on reissues and remasters so the first date survives. Feeds the 'is this period-original?' judgement (see recording_origin). A full date or a bare year both work.

**Examples (valid).** `1938` · `1938-08-16`

**Invalid (don't do this).**
- this reissue's date: that's TDRC; TDOR is the ORIGINAL date
- a decade like `30s`: TDOR is a date/year; SDTS has no decade field (derive the era from the year)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

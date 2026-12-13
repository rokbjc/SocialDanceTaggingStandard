# Album &nbsp;·&nbsp; `TALB`

`ID3 standard frame` · Standard music frames · origin: **ID3 standard**

[← Field catalog](../README.md) · [Spec overview](../../spec.md) · [Registry (fields.yaml)](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) · [Cross-tool interop](../../../sync/tool-comparison.md)

> Write the album title and nothing else; leave the frame out when the album is unknown.

| | |
|---|---|
| **Frame** | `TALB` |
| **Concept** | Album |
| **Origin** | ID3 standard (pass-through; SDTS does not redefine it) |

The title of the album this recording was released on. Existing files of the reference implementation may hold record labels here; a reader cannot tell those from an album title.

**When to use.** Write the album title and nothing else; leave the frame out when the album is unknown. The record label goes in TPUB, the track's ORIGINAL album (for a reissue or cover) in TOAL.

**Examples (valid).** `Ella and Louis`

**Invalid (don't do this).**
- the ORIGINAL album of a reissue — that goes in TOAL, not TALB

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py` — do not hand-edit; edit the registry and re-run._

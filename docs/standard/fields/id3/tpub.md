# Record Label &nbsp;·&nbsp; `TPUB`

`ID3 standard frame` · Standard music frames · origin: **ID3 standard**

[← Field catalog](../README.md) · [Spec overview](../../spec.md) · [Registry (fields.yaml)](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) · [Cross-tool interop](../../../sync/tool-comparison.md)

> Whenever the label is known, also when the album title is known.

| | |
|---|---|
| **Frame** | `TPUB` |
| **Concept** | Record Label |
| **Origin** | ID3 standard (pass-through; SDTS does not redefine it) |

The record label that released this recording. Several labels are one '; '-joined text value, unlike the other multi-value text frames: MediaMonkey joins separate values of this frame without the space.

**When to use.** Whenever the label is known, also when the album title is known. Never put the label in TALB.

**Examples (valid).** `Decca` · `Columbia; OKeh`

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py` — do not hand-edit; edit the registry and re-run._

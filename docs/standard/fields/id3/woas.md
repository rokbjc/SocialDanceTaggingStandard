# Source Link &nbsp;·&nbsp; `WOAS`

`ID3 standard frame` · Standard music frames · origin: **ID3 standard**

[← Field catalog](../README.md) · [Spec overview](../../spec.md) · [Registry (fields.yaml)](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) · [Cross-tool interop](../../../sync/tool-comparison.md)

> Set when a tool creates the file from a web source, so another tool can tie the file back to that source.

| | |
|---|---|
| **Frame** | `WOAS` |
| **Concept** | Source Link |
| **Origin** | ID3 standard (pass-through; SDTS does not redefine it) |

The official audio source web page of THIS file: the page the audio was obtained from, such as the video or release page it was extracted from. ID3v2.4 URL link frame (ISO-8859-1, no encoding byte). SDTS reads and writes it under the field id `source_link` and defines no `SDTS_*` copy, because a real standard frame exists (see the Conformance rule on standard frames). Cardinality 1: a writer emits at most one WOAS, a reader takes the first.

**When to use.** Set when a tool creates the file from a web source, so another tool can tie the file back to that source. The value is one absolute https URL in canonical form: lowercase scheme and host, no fragment and no tracking parameters, and for a video page only the parameters that identify the video. Leave EMPTY when the file did not come from a web page; never write a search or playlist URL. Not the artist's website (WOAR) and not the file's own location.

**Examples (valid).** `https://www.youtube.com/watch?v=dQw4w9WgXcQ`

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py` — do not hand-edit; edit the registry and re-run._

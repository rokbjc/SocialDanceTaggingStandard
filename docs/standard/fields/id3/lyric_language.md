# Lyric Language &nbsp;·&nbsp; `lyric_language`

> Filter by sung language for language-specific rooms or sing-along sets.

[← Field catalog](../README.md) · [Spec](../../spec.md) · [Registry](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) · [Interop](../../../sync/tool-comparison.md)

| | |
|---|---|
| **Type** | `enum[]` · multi · delimiter `;` |
| **Values** | ISO 639-2 three-letter language codes (external standard, not an SDTS vocabulary) |
| **Tag** | `TLAN` (ID3 standard frame — canonical home) |
| **Status** | proposed · Recording character · ID3 standard |

The language(s) of the sung or spoken words, the lyric language a DJ screens for crowd comprehension and sing-along sets. This is the content language of the words themselves, not the language tagged on the recording's metadata. Where Vocality captures the presence and type of voice, this captures what tongue that voice is in.

**Values.** ISO 639-2 codes in lower case, e.g. eng, fra, deu, ita, spa, slv; the code zxx (no linguistic content) marks a track without words (cross-check against Vocality=Instrumental). Where ISO 639-2 has two codes for a language, use the terminology code (fra, deu); a reader also meets the bibliographic one (fre, ger) in files of other tools. Multi-value for multilingual tracks. Unset = unknown.

**Examples.** ✓ `eng` · `eng; fra` · `slv` · `zxx`

**Avoid.**
- `English` or `en` — use the ISO 639-2 code `eng`
- `eng, fra` — wrong delimiter; `eng; fra`
- `eng` on an instrumental — use `zxx` (and it must agree with Vocality=Instrumental)

**Related.** [Vocality](../sdts/vocality.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py` — do not hand-edit; edit the registry and re-run._

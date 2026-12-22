# Lyric Language

**What it is for:** Filter by sung language for language-specific rooms or sing-along sets.

⚠ This field is proposed, not final: a program may write it to its standard frame, but does not have to.

The language(s) of the sung or spoken words, the lyric language a DJ screens for crowd comprehension and sing-along sets. This is the content language of the words themselves, not the language tagged on the recording's metadata. Where Vocality captures the presence and type of voice, this captures what tongue that voice is in.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`eng` · `eng; fra` · `slv` · `zxx`</span>
- <span>How many</span> <span markdown="span">one or more values, separated by `; `</span>
- <span>Stored in</span> <span markdown="span">`TLAN` (ID3 standard frame, canonical home)</span>

</div>

**Avoid**

- `English` or `en`: use the ISO 639-2 code `eng`
- `eng, fra`: wrong delimiter; `eng; fra`
- `eng` on an instrumental: use `zxx` (and it must agree with Vocality=Instrumental)

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `lyric_language`
- **Type:** `enum[]`
- **Values:** ISO 639-2 three-letter language codes (external standard, not an SDTS vocabulary)
- **Status:** proposed · Recording character · ID3 standard

ISO 639-2 codes in lower case, e.g. eng, fra, deu, ita, spa, slv; the code zxx (no linguistic content) marks a track without words (cross-check against vocality Instrumental). Where ISO 639-2 has two codes for a language, use the terminology code (fra, deu); a reader also meets the bibliographic one (fre, ger) in files of other tools. Multi-value for multilingual tracks. Unset = unknown.

</details>

**Related:** [Vocality](../sdts/vocality.md) · [Lead Vocal](../sdts/lead_vocal.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

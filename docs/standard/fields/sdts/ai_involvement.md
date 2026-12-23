# AI Involvement

**What it is for:** Leave AI recordings out of a set, or find them for a second listen.

Whether generative AI made the recording or a part of it. The field is about the sound recording only: AI that wrote the lyrics or the composition, made the cover art or the video does not count, when people perform the music. Processing of a human performance does not count either: noise removal, separation of tracks, pitch correction, mixing and mastering, so a restored record from 1936 has no value here. An absent tag means that there is no information, and a program MUST NOT show it as 'no AI'.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`ai-generated` · `ai-assisted`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_AI_INVOLVEMENT`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `none` or `human`: there is no such value; leave the field out when you have no information
- `ai-assisted` for an old record that AI cleaned of noise: processing does not count
- `ai-assisted` for a real band with an AI lead vocal: the lead vocal is a primary part, so `ai-generated`
- a value from a detector that nobody checked: a program may suggest, a person decides

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `ai_involvement`
- **Type:** `enum`
- **Values:** controlled enum, with the meaning of the labels AI-Generated and AI-Assisted that IFPI, RIAA and other music organisations announced on 2026-07-10; a person sets it
- **Status:** active · Recording character · SDTS-defined

2-value enum: ai-generated | ai-assisted. ai-generated = generative AI made the whole recording or its primary part, such as the lead vocal or a key instrumental performance; ai-assisted = people made most of the recording, with the lead vocal and the primary instruments, and generative AI made some expressive elements. Unset = no information; it does not say that no AI was used.

</details>

**Related:** [Recording Origin](recording_origin.md) · [Recording Context](recording_context.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

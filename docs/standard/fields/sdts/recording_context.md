# Recording Context &nbsp;·&nbsp; `recording_context`

> Avoid dropping a talky live/applause track where you need a tight transition; choose studio vs live deliberately.

| | |
|---|---|
| **Type** | `enum` · single |
| **Values** | SDTS baseline vocabulary -> Recording Context (canonical names) |
| **Tag** | `TXXX:SDTS_RECORDING_CONTEXT` — same `SDTS_` name across ID3 TXXX · Vorbis · MP4 |
| **Status** | active · Recording character · SDTS-defined |

How the recording was captured — its performance setting and provenance (studio session, live concert, radio/broadcast, film soundtrack, bootleg, jam, transcription disc). Distinct from recording_quality_era, which is the technology/fidelity window, and from TDRC, which is the precise release year.

## Values

8 values. Select one to read what it means, or open [all of them on one page](../../../model/vocabulary/recording_context.md).

[Studio](../../../model/vocabulary/recording_context.md#studio "Standard studio recording — the most polished; most commercial singles, 1925 onward.") · [Live](../../../model/vocabulary/recording_context.md#live "Live recording (concert/hall) — audible crowd reaction and band interaction.") · [Live Club](../../../model/vocabulary/recording_context.md#live-club "Smaller, intimate setting — more intimate than a (concert) Live recording.") · [Radio Broadcast](../../../model/vocabulary/recording_context.md#radio-broadcast "AM/FM radio broadcast (often preserved as a transcription disc).") · [Film Soundtrack](../../../model/vocabulary/recording_context.md#film-soundtrack "A recording taken from a film.") · [Bootleg](../../../model/vocabulary/recording_context.md#bootleg "Unauthorized live recording — often lower quality.") · [Jam Session](../../../model/vocabulary/recording_context.md#jam-session "Informal jam — often after-hours, not a formal concert.") · [Transcription Disc](../../../model/vocabulary/recording_context.md#transcription-disc "Radio transcription disc — high quality, used for broadcast.")

**Rules.** Single enum value (cardinality: single) drawn from the vocabulary's recording-context vocabulary; resolve to the canonical name. Captures how the recording was captured (performance setting + provenance), kept separate from the technology window (recording_quality_era) and the precise release year (TDRC).

**Examples.** ✓ `Studio` · `Live` · `Radio Broadcast` · `Jam Session`

**Avoid.**
- `Studio; Live` — single-valued; pick the dominant context
- `Concert` — not a catalog value (use `Live`)
- `Remastered` — that's a recording-meta flag, not a capture context

**Notes.** Legacy on-disk mirror `COMM:Songs-DB_Custom8` — kept for backward compatibility (see [Part 2 sync](../../../sync/tool-comparison.md)); NOT the canonical home.

**Related.** [Recording Quality Era](recording_quality_era.md) · [Recording Origin](recording_origin.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py` — do not hand-edit; edit the registry and re-run._

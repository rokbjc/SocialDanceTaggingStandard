# Vocality &nbsp;·&nbsp; `vocality`

> Alternate instrumental vs vocal and male vs female leads for variety; pull instrumentals for classes/jams or vocals to draw the crowd.

| | |
|---|---|
| **Type** | `enum` · single |
| **Values** | SDTS baseline vocabulary -> Vocality (canonical names + aliases) |
| **Tag** | `TXXX:SDTS_VOCALITY` — same `SDTS_` name across ID3 TXXX · Vorbis · MP4 |
| **Status** | active · Sound & ensemble · SDTS-defined |

Captures whether anyone sings and in what role — instrumental versus a lead singer, an ensemble vocal, an occasional vocal feature over an otherwise instrumental track, or non-lyric voice like scat or spoken word — including the singer's gender where it applies. It describes the presence and character of the voice, not the words sung (lyric language is a separate field).

## Values

9 values. Select one to read what it means, or open [all of them on one page](../../../model/vocabulary/vocality.md).

[Instrumental](../../../model/vocabulary/vocality.md#instrumental "No vocals.") · [Male](../../../model/vocabulary/vocality.md#male "Male vocal-led — a male singer is the main voice through most of the track.") · [Female](../../../model/vocabulary/vocality.md#female "Female vocal-led — a female singer is the lead.") · [Group](../../../model/vocabulary/vocality.md#group "Several singers at once (doo-wop, harmony trio/quartet, gospel choir).") · [Duet](../../../model/vocabulary/vocality.md#duet "Two singers — M+F, M+M, or F+F — both equal vocal leads.") · [Feature](../../../model/vocabulary/vocality.md#feature "A largely instrumental track with a vocal part (verse/chorus) but mostly instrumental.") · [Scat](../../../model/vocabulary/vocality.md#scat "The singer uses scat instead of lyrics through the main part of the track.") · [Spoken](../../../model/vocabulary/vocality.md#spoken "The performer speaks the lyrics rather than singing them.") · [Vocal](../../../model/vocabulary/vocality.md#vocal "Generic vocal — use when the specific form (Male/Female/Group/Feature/Scat/Spoken) is unknown or unspecified, or when vocality is mixed/uncertain.")

**Rules.** Single canonical value per track (enum, cardinality single). Must resolve to a canonical Vocality name; one designated generic value serves as the fallback for mixed/uncertain tracks. Legacy free-text comment-tag forms (e.g. 'Vocal Male' / 'VM' / '(vm)') resolve to canonical values via aliases.

**Examples.** ✓ `Instrumental` · `Female` · `Male` · `Group` · `Feature`

**Avoid.**
- `Instrumental; Male` — single-valued; pick the one dominant vocality
- `(vm)` — legacy comment form; it resolves to `Male`, don't store the raw token
- `Vocals` — not canonical; use `Vocal` as the generic fallback

**Notes.** Legacy on-disk mirror `COMM:Songs-DB_Custom3` — kept for backward compatibility (see [Part 2 sync](../../../sync/tool-comparison.md)); NOT the canonical home.

**Related.** [Lyric Language](../id3/lyric_language.md) · [Instrument-Led](instrument_led.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py` — do not hand-edit; edit the registry and re-run._

# Confirmation gates (Custom10)

**What it is for:** Lock human-verified fields so auto-suggestions / re-analysis don't overwrite your confirmed calls.

Per-category ledger of which logical fields the user has hand-verified, forming the trust boundary that protects curated values from automated overwrites. The reference implementation reads it before touching a gated field: heuristic auto-corrections (BPM half-time fix, alias normalization) must refuse the write unless the caller explicitly forces a re-analyze, and a merge/bulk edit that genuinely changes a field clears that field's gate (audio-derived gates are preserved since their inputs aren't merged).

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`bpm:1:a3f2; genre:1; mood:2` · `dance:1; rhythmic_feel:2:00ff` · `key:1`</span>
- <span>How many</span> <span markdown="span">one or more values, separated by `; `</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_CONFIRMATION_GATES`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `bpm`: a gate needs a version: `bpm:1`
- `bpm:1, mood:2`, wrong delimiter; `; ` → `bpm:1; mood:2`
- `Genres:1` in a new file, write the field id, `genre:1`; the older token is only read

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `confirmation_gates`
- **Type:** `object[] (field-id:version[:crc])`
- **Values:** user confirmation actions + 3-state content-CRC tamper detection; open field-id-keyed gate vocabulary with per-gate integer version
- **Status:** active · Workflow & trust · SDTS-defined

semicolon-separated '<field-id>:<version>[:<crc>]' entries, a writer uses the confirmed field's id as the token (e.g. bpm:1, genre:2); a reader also accepts the older tokens in `legacy_tokens`. Version is a positive integer ≥1 (increments on re-confirmation, bpm:1 → bpm:2). The OPTIONAL 3rd part is a 4-char hex content checksum (compact CRC) for tamper detection. The gate vocabulary is OPEN: any field is gate-able (a core field or a consumer's extension field); a token that is neither a canonical field id nor a profile alias is preserved verbatim and flagged for remediation. 3-state per gate: absent=ungated, version≥1=verified, tamper-flagged when the stored 4-char checksum mismatches the recomputed content checksum.

Legacy on-disk mirror `COMM:Songs-DB_Custom10`, kept for backward compatibility (see [Part 2 sync](../../../sync/tool-comparison.md)); NOT the canonical home.

</details>

**Related:** [SDTS schema version](sdts_version.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

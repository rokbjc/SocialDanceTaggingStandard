# SDTS schema version

**What it is for:** Skip files already at the current standard and migrate only older ones, fast, idempotent normalization.

The SDTS schema version the file was last written / normalized under. On load the toolkit compares it to the current version: older -> run the relevant migrations and re-normalize; equal -> skip. Makes normalization cheap and idempotent. Distinct from FS_MIGRATIONS (one-shot per-migration tokens): this is the single 'where is this file at' watermark.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`0.1.0` · `0.2.0`</span>
- <span>How many</span> <span markdown="span">one value</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_VERSION`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `v0.1`: use a bare semver: `0.1.0`
- `latest`: must be a concrete version string

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `sdts_version`
- **Type:** `string`
- **Values:** the SDTS schema/spec version this file was last normalized to (semver, e.g. 0.1.0)
- **Status:** active · Workflow & trust · SDTS-defined

semver string (e.g. '0.1.0'); compared on load to decide whether to migrate / re-normalize

</details>

**Related:** [Confirmation gates (Custom10)](confirmation_gates.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._

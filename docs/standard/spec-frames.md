# Frame appendices

The frames a tagged file carries beyond the portable SDTS fields. ([Back to the spec](spec.md).)

## Appendix A — standard music frames

SDTS does not redefine universal music metadata. The standard music frames a conforming writer emits
(`TIT2`/`TPE1`/`TALB`/`COMM`/`TIT1`) and the **Original-\*** frames (`TOPE`/`TOAL`/`TDOR`, for covers &
reissues) are documented — with when/how to use plus valid/invalid examples — in the **`id3/`** folder of
the field catalog: [fields/README.md](fields/README.md). `TIT1` (Grouping) is the catalog `workflow_tags`
bag and stays a frozen pass-through (not a portable SDTS field — see [field rationale](field-rationale.md)).

Other standard library frames (`TLEN`, `TRCK`, `TPOS`, `TDRC`, `TPE2`, `APIC`) are read and passed through unchanged.

## Appendix B — reference-implementation–private frames (not part of SDTS)

These are present on tagged files but are **private analysis / cache data**, not portable SDTS fields. They
belong to the reference implementation, use its `FS_` prefix, and are listed only so implementers know what
else is in the file. Files written earlier carry the same frames under an older prefix (`SG_` or `SB-`); the
**Private frames** rule in the [spec](spec.md#conformance) defines how the owner migrates them. A few (dance
steps, choreography, warnings) are candidates to graduate into portable SDTS fields later.

**→ [Private frames](fields/private-frames.md)** — every frame with its older names and purpose.

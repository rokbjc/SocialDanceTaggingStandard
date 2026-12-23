#!/usr/bin/env python3
"""Generate the per-field SDTS docs + grouped index from data/fields.yaml.

Single source of truth = data/fields.yaml (field registry) + data/standard-frames
(inside the same file) + data/field-invalid-examples.yaml (doc-only counter-examples).
The markdown under docs/standard/fields/ is a DERIVED ARTIFACT: do not hand-edit;
edit the data and re-run:

    python scripts/gen_field_docs.py

Layout: docs are split by ORIGIN into two folders the user asked for:
    docs/standard/fields/id3/    ID3-standard frames + the SDTS fields that bind to one
    docs/standard/fields/sdts/   SDTS-defined fields (TXXX:SDTS_* / reused Songs-DB_* slots)
plus docs/standard/fields/README.md (grouped catalog index) and private-frames.md (frames that are not SDTS).

Rationale: keeps human docs in sync with the registry with zero drift
(the repo rule is "as few redundancies as possible").
"""
from __future__ import annotations
import pathlib
import re
import shutil
import sys

try:
    import yaml
except ImportError:
    sys.exit("PyYAML required: pip install pyyaml")

from _binding_picture import binding_picture
from _field_dimensions import backing_dimension
from _scale_picture import scale_picture, scale_position, scale_values
from _vocabulary import dimension_file, link, value_groups, value_page

ROOT = pathlib.Path(__file__).resolve().parent.parent
FIELDS_YAML = ROOT / "data" / "fields.yaml"
INVALID_YAML = ROOT / "data" / "field-invalid-examples.yaml"
OUT_DIR = ROOT / "docs" / "standard" / "fields"
PICTURES = ROOT / "docs" / "images"

# Derived fields the user marked "won't be saved": listed in the index, no detail doc.
SKIP_DOCS = set()

# The SDTS fields whose canonical home IS a real standard ID3 frame (→ id3/ folder).
# Everything else in `fields` is SDTS-defined (TXXX:SDTS_* / reused slots) → sdts/ folder.
ID3_STANDARD_FIELDS = {"genre", "mood", "bpm", "rating", "lyric_language"}

CATEGORIES = [
    ("taxonomy-core-a", "Taxonomy: core (A)"),
    ("taxonomy-core-b", "Taxonomy, core (B)"),
    ("measured-confirmation", "Measured & confirmation"),
    ("tempo-structure", "Tempo & structure"),
    ("proposed-dance-semantic", "Proposed, dance semantics"),
    ("proposed-content-provenance", "Proposed, content & provenance"),
]
CAT_DISPLAY = dict(CATEGORIES)

# Reader-facing grouping: by the musical/dance QUESTION a field answers, not by storage origin.
# This is the index's spine: a DJ/dancer scans by question; the frame is a per-field detail.
QUESTION_GROUPS = [
    ("Which dance, and when", ["dance", "theme", "routine"]),
    ("Tempo & groove", ["bpm", "rhythmic_feel", "meter", "tempo_stability"]),
    ("Mood & energy", ["mood", "energy", "valence", "danceability"]),
    ("Sound & ensemble", ["genre", "vocality", "lead_vocal", "instrumentation", "instrument_led"]),
    ("Recording character",
     ["recording_context", "recording_quality_era", "recording_origin", "relation_to_original",
      "original_title", "matrix_number", "ai_involvement", "lyric_language",
      "artist_country"]),
    ("Structure & cueing",
     ["song_form", "intro_duration", "outro_duration", "ending_type",
      "playback_start", "playback_stop", "fade_in_duration", "fade_out_duration", "regions"]),
    ("Workflow & trust", ["rating", "confirmation_gates", "sdts_version"]),
]
QGROUP_OF = {fid: label for label, ids in QUESTION_GROUPS for fid in ids}

RELATED = {
    "dance": ["theme", "routine"],
    "genre": ["mood", "rhythmic_feel"],
    "mood": ["energy", "valence", "genre"],
    "vocality": ["lead_vocal", "lyric_language", "instrument_led"],
    "lead_vocal": ["vocality", "lyric_language"],
    "rhythmic_feel": ["genre", "song_form", "tempo_stability"],
    "instrumentation": ["instrument_led", "vocality"],
    "instrument_led": ["instrumentation", "vocality"],
    "recording_context": ["recording_quality_era", "recording_origin"],
    "theme": ["dance", "mood"],
    "recording_quality_era": ["recording_origin", "recording_context"],
    "song_form": ["meter", "rhythmic_feel"],
    "bpm": ["tempo_stability", "meter"],
    "rating": ["danceability", "energy"],
    "confirmation_gates": ["sdts_version"],
    "sdts_version": ["confirmation_gates"],
    "energy": ["valence", "danceability", "mood"],
    "valence": ["energy", "mood", "rhythmic_feel"],
    "tempo_stability": ["bpm", "song_form"],
    "meter": ["song_form", "rhythmic_feel"],
    "intro_duration": ["outro_duration", "ending_type", "playback_start"],
    "outro_duration": ["intro_duration", "ending_type", "playback_stop"],
    "ending_type": ["outro_duration", "fade_out_duration"],
    "playback_start": ["playback_stop", "fade_in_duration", "intro_duration"],
    "playback_stop": ["playback_start", "fade_out_duration", "outro_duration"],
    "fade_in_duration": ["fade_out_duration", "playback_start", "intro_duration"],
    "fade_out_duration": ["fade_in_duration", "playback_stop", "ending_type"],
    "regions": ["playback_start", "playback_stop", "intro_duration"],
    "routine": ["dance", "song_form"],
    "danceability": ["energy", "rating"],
    "lyric_language": ["vocality", "lead_vocal"],
    "recording_origin": ["relation_to_original", "recording_quality_era", "recording_context", "artist_country"],
    "relation_to_original": ["original_title", "recording_origin", "matrix_number"],
    "original_title": ["relation_to_original", "recording_origin"],
    "ai_involvement": ["recording_origin", "recording_context"],
    "matrix_number": ["relation_to_original"],
    "artist_country": ["recording_origin"],
}

# A page that explains a field together with its neighbours, relative to docs/standard/fields/<folder>/.
GUIDES = dict.fromkeys(
    ("relation_to_original", "original_title", "matrix_number", "recording_origin"),
    "[A song through time](../../../model/song-through-time.md)")

HOW_MANY = {"single": "one value", "multi": "one or more values, separated by `; `"}

# Relative path from a doc in docs/standard/fields/<folder>/ back to the repo.
NAV = {
    "registry": "https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml",
    "sync": "../../../sync/tool-comparison.md",
}

def value_list(fid: str) -> list[str]:
    """Every value the vocabulary offers for a field, each linked to its explanation."""
    dimension = backing_dimension(fid)
    if dimension is None:
        return []
    model = "../../../model/"
    groups = value_groups(dimension)
    if not any(values for _, values in groups):
        return []
    out = ["## Values", "",
           f"{sum(len(values) for _, values in groups)} values. Select one to read what it means, or open "
           f"[all of them on one page]({model}vocabulary/{dimension_file(dimension)}).", ""]
    for label, values in groups:
        names = " · ".join(link(cell(v["canonical"]), model + value_page(dimension, v),
                                first_sentence(v.get("description") or v.get("character"))) for v in values)
        out.append(f"- **{label}:** {names}" if label else names)
    return [*out, ""]


def cell(v) -> str:
    return str(v or "").replace("|", "\\|").strip()


def slug(label: str) -> str:
    """Stable anchor that resolves identically on GitHub and the mkdocs site (`&` -> `and`)."""
    s = re.sub(r"[^\w\s-]", "", label.lower().replace("&", "and"))
    return re.sub(r"[-\s]+", "-", s).strip("-")


def folder_for(fid: str) -> str:
    return "id3" if fid in ID3_STANDARD_FIELDS else "sdts"


def clean_frame(s) -> str:
    s = str(s or "")
    for sep in (" (", ": ", " →", " --"):
        i = s.find(sep)
        if i > 0:
            s = s[:i]
    return s.strip()


def first_sentence(s) -> str:
    s = str(s or "").strip()
    end = re.search(r"(?<!\bSt)(?<!\bvs)\. ", s)
    return s[: end.start() + 1] if end else s


def canonical_tag(f: dict) -> str:
    if f["id"] in ID3_STANDARD_FIELDS:
        return clean_frame(f.get("id3_current", ""))
    return clean_frame(f.get("id3_proposed", ""))


def frame_slug(frame: str) -> str:
    return frame.split()[0].lower().strip("()") if frame else "frame"


def invalid_block(items: list) -> list:
    if not items:
        return []
    return ["", "**Invalid (don't do this).**"] + [f"- {it}" for it in items]


def scale_image(f: dict, value: int, docs_root: str) -> str:
    """The value of a scale field as its pictograms."""
    kind = f["scale_kind"]
    if value not in scale_values(kind):
        raise ValueError(f"field '{f['id']}': {value} is not on the {kind} scale")
    return f"![{scale_position(kind, value)}]({docs_root}images/scales/{f['id']}-{value}.svg)"


def scale_steps(f: dict) -> list[str]:
    """The five anchors of a scale field with their pictograms and meaning."""
    rows = [f"- <span markdown=\"span\">{scale_image(f, step['value'], '../../../')}</span> "
            f"<span>{step['description'].strip()}</span> <span>write `{step['value']}`</span>" for step in f["scale"]]
    return ['<div class="sdts-scale" markdown="1">', "", *rows, "", "</div>", "",
            "<small>Values in between are allowed: [how scales work](../../spec.md#scales).</small>"]


def field_doc(f: dict, by_id: dict, invalid: dict) -> str:
    fid = f["id"]
    name = f.get("display_name", fid)
    cat = QGROUP_OF.get(fid, CAT_DISPLAY.get(f.get("group", ""), f.get("group", "")))
    is_std = fid in ID3_STANDARD_FIELDS
    origin = "ID3 standard" if is_std else "SDTS-defined"
    my_folder = folder_for(fid)

    if is_std:
        tag = f"`{clean_frame(f.get('id3_current',''))}` (ID3 standard frame, canonical home)"
    else:
        tag = (f"`{clean_frame(f.get('id3_proposed',''))}`, same `SDTS_` name "
               "across ID3 TXXX · Vorbis · MP4")

    legacy = f.get("id3_current", "")
    legacy_note = ""
    if not is_std and legacy and not legacy.strip().lower().startswith("n/a"):
        legacy_note = (f"Legacy on-disk mirror `{clean_frame(legacy)}`, kept for backward "
                       f"compatibility (see [Part 2 sync]({NAV['sync']})); NOT the canonical home.")

    rel = []
    for r in RELATED.get(fid, []):
        if r in SKIP_DOCS or r not in by_id:
            continue
        rf = folder_for(r)
        path = f"{r}.md" if rf == my_folder else f"../{rf}/{r}.md"
        rel.append(f"[{by_id[r].get('display_name', r)}]({path})")
    rel_md = " · ".join(rel)

    card = f["cardinality"]
    if card not in HOW_MANY:
        raise ValueError(f"field '{fid}': unknown cardinality {card!r}")

    lines = [f"# {name}", "", f"**What it is for:** {f['dj_use'].strip()}", ""]
    if f["status"] == "proposed":
        rule = ("a program may write it to its standard frame, but does not have to" if is_std
                else "programs must not write its `SDTS_` tag yet")
        lines += [f"⚠ This field is proposed, not final: {rule}.", ""]
    lines += [f["description"].strip(), "", *value_list(fid)]
    if f.get("scale"):
        lines += ["## How to rate it", "", f["scale_note"].strip(), "", *scale_steps(f), ""]
    if picture := f.get("illustration"):
        lines += [f"## {picture['heading']}", "", f"![{picture['alt']}](../../../images/{picture['image']})", "",
                  picture["text"].strip(), ""]
    lines += [
        "## In the tag", "",
        '<div class="sdts-facts" markdown="1">', "",
        f'- <span>For example</span> <span markdown="span">{" · ".join(f"`{e}`" for e in f["examples"])}</span>',
        f'- <span>How many</span> <span markdown="span">{HOW_MANY[card]}</span>',
        f'- <span>Stored in</span> <span markdown="span">{tag}</span>',
        "", "</div>", "",
    ]
    if invs := invalid.get(fid, []):
        lines += ["**Avoid**", "", *(f"- {it}" for it in invs), ""]
    lines += [
        '<details class="sdts-term" markdown="1">', "<summary>Exact rules, for programmers</summary>", "",
        f"- **Field id:** `{fid}`",
        f"- **Type:** `{f['type']}`",
        f"- **Values:** {f['value_source'].strip()}",
        f"- **Status:** {f['status']} · {cat} · {origin}",
        "", f["allowed_values"].strip(), "",
        *([legacy_note, ""] if legacy_note else []),
        "</details>",
    ]
    if guide := GUIDES.get(fid):
        lines += ["", f"**With an example:** {guide}"]
    if rel_md:
        lines += ["", f"**Related:** {rel_md}"]
    lines += [
        "",
        "---",
        f"_Generated from [`data/fields.yaml`]({NAV['registry']}) by "
        "`scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._",
        "",
    ]
    return "\n".join(lines)


def frame_doc(sf: dict, invalid: dict) -> str:
    frame = sf["frame"]
    name = sf.get("field", frame)
    examples = " · ".join(f"`{e}`" for e in sf.get("examples", []))
    lines = [
        f"# {name} &nbsp;·&nbsp; `{frame}`",
        "",
        "`ID3 standard frame` · Standard music frames · origin: **ID3 standard**",
        "",
        f"> {sf.get('when_to_use','').strip().split('. ')[0]}.",
        "",
        "| | |",
        "|---|---|",
        f"| **Frame** | `{cell(frame)}` |",
        f"| **Concept** | {cell(name)} |",
        "| **Origin** | ID3 standard (pass-through; SDTS does not redefine it) |",
        "",
        f"{sf.get('description','').strip()}",
        "",
        f"**When to use.** {sf.get('when_to_use','').strip()}",
        "",
        f"**Examples (valid).** {examples}",
    ]
    lines += invalid_block(invalid.get(frame_slug(frame), []) or invalid.get(frame, []))
    lines += [
        "",
        "---",
        f"_Generated from [`data/fields.yaml`]({NAV['registry']}) by "
        "`scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._",
        "",
    ]
    return "\n".join(lines)


def private_frames_doc(frames: list[dict]) -> str:
    """The reference implementation's private frames with their older names (spec Appendix B)."""
    out = [
        "# Private frames",
        "",
        "Frames of the reference implementation that a tagged file may carry. They are **not part of SDTS**; the "
        "[spec](../spec.md#conformance) says how their owner renames them. Older names are listed newest first.",
        "",
        "| Frame | Older names | Purpose |",
        "|---|---|---|",
    ]
    for frame in frames:
        older = " · ".join(f"`{cell(name)}`" for name in frame.get("legacy", [])) or "none"
        retired = " _Retired: read, never written._" if frame.get("retired") else ""
        out.append(f"| `{cell(frame['frame'])}` | {older} | {cell(frame['purpose'])}{retired} |")
    out += [
        "",
        "---",
        f"_Generated from [`data/fields.yaml`]({NAV['registry']}) by "
        "`scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._",
        "",
    ]
    return "\n".join(out)


def index_doc(fields: list, std_frames: list, by_id: dict) -> str:
    out = [
        "# Field reference",
        "",
        "What a track can be tagged with, **grouped by the question each field answers** on the floor. "
        "Each row links to a one-page detail (meaning, values, examples, binding). The actual value "
        "sets live in the [vocabulary](../../model/vocabulary/README.md); this is about the fields.",
        "",
        "Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml): the single source of truth. "
        "Conceptual spec: [`../spec.md`](../spec.md). Cross-tool interop: "
        "[`../../sync/tool-comparison.md`](../../sync/tool-comparison.md).",
        "",
    ]

    def field_row(fid: str) -> str:
        f = by_id[fid]
        name = f.get("display_name", fid)
        summary = cell(first_sentence(f.get("dj_use", "") or f.get("description", "")))
        status = cell(f.get("status", ""))
        tag = "_derived, not stored_" if fid in SKIP_DOCS else f"`{cell(canonical_tag(f))}`"
        link = name if fid in SKIP_DOCS else f"[{name}]({folder_for(fid)}/{fid}.md)"
        flag = " · _proposed_" if status == "proposed" else ""
        return f"| {link} `{fid}` | {tag} | {summary}{flag} |"

    covered = set()
    for label, ids in QUESTION_GROUPS:
        present = [fid for fid in ids if fid in by_id]
        if not present:
            continue
        out += [f'<a id="{slug(label)}"></a>', "", f"## {label}", "",
                "| Field | Tag | What it does |", "|---|---|---|"]
        out += [field_row(fid) for fid in present]
        out.append("")
        covered.update(present)

    leftover = [f["id"] for f in fields if f["id"] not in covered]
    if leftover:
        out += ["## More", "", "| Field | Tag | What it does |", "|---|---|---|"]
        out += [field_row(fid) for fid in leftover]
        out.append("")
        print(f"WARN: fields not in a QUESTION_GROUP (shown under 'More'): {', '.join(leftover)}")

    out += [
        "## Identity, origin & credit frames (ID3 pass-through)",
        "",
        "Universal frames SDTS does **not** redefine: title, artist, album, comment, grouping, the "
        "**Original-\\*** frames (`TOPE`/`TOAL`/`TDOR`) for covers & reissues, and the paired credit-list "
        "frames (`TIPL`/`TMCL`).",
        "",
        "| Frame | Concept | Doc |",
        "|---|---|---|",
    ]
    for sf in std_frames:
        out.append(f"| `{cell(sf['frame'])}` | {cell(sf.get('field',''))} | [id3/{frame_slug(sf['frame'])}.md](id3/{frame_slug(sf['frame'])}.md) |")
    out.append("")
    return "\n".join(out)


def write_pictures(by_id: dict[str, dict]) -> None:
    """The pictograms of every scale value, and the picture at the top of the spec."""
    scales = PICTURES / "scales"
    if scales.exists():
        shutil.rmtree(scales)
    scales.mkdir(parents=True)
    for f in by_id.values():
        if "scale" in f:
            for value in scale_values(f["scale_kind"]):
                (scales / f"{f['id']}-{value}.svg").write_text(
                    scale_picture(f["scale_kind"], f["pictogram"], value), encoding="utf-8", newline="\n")
    shown = by_id["energy"]
    names = [("MP3 (ID3 tag)", canonical_tag(shown)), ("FLAC, Ogg, Opus (Vorbis comment)", shown["vorbis"]),
             ("MP4, M4A (atom)", shown["mp4"])]
    (PICTURES / "one-field.svg").write_text(
        binding_picture(shown["display_name"], "8", names), encoding="utf-8", newline="\n")


def main() -> None:
    data = yaml.safe_load(FIELDS_YAML.read_text(encoding="utf-8"))
    fields = data["fields"]
    std_frames = data.get("standard_frames", [])
    by_id = {f["id"]: f for f in fields}
    invalid = {}
    if INVALID_YAML.exists():
        invalid = yaml.safe_load(INVALID_YAML.read_text(encoding="utf-8")) or {}

    # Clean regenerate (everything under fields/ is generated).
    if OUT_DIR.exists():
        shutil.rmtree(OUT_DIR)
    (OUT_DIR / "id3").mkdir(parents=True, exist_ok=True)
    (OUT_DIR / "sdts").mkdir(parents=True, exist_ok=True)

    written = 0
    for f in fields:
        if f["id"] in SKIP_DOCS:
            continue
        (OUT_DIR / folder_for(f["id"]) / f"{f['id']}.md").write_text(field_doc(f, by_id, invalid), encoding="utf-8", newline="\n")
        written += 1
    for sf in std_frames:
        (OUT_DIR / "id3" / f"{frame_slug(sf['frame'])}.md").write_text(frame_doc(sf, invalid), encoding="utf-8", newline="\n")

    write_pictures(by_id)
    (OUT_DIR / "README.md").write_text(index_doc(fields, std_frames, by_id), encoding="utf-8", newline="\n")
    (OUT_DIR / "private-frames.md").write_text(
        private_frames_doc(data.get("reference_impl_private", [])), encoding="utf-8", newline="\n")
    print(f"Wrote {written} field docs + {len(std_frames)} standard-frame docs + README.md")
    print(f"  id3/: {len(list((OUT_DIR/'id3').glob('*.md')))}  sdts/: {len(list((OUT_DIR/'sdts').glob('*.md')))}")
    print(f"Skipped (derived, no doc): {', '.join(sorted(SKIP_DOCS))}")
    missing = [f['id'] for f in fields if f['id'] not in SKIP_DOCS and f['id'] not in invalid]
    if missing:
        print(f"WARN: no invalid-examples for: {', '.join(missing)}")


if __name__ == "__main__":
    main()

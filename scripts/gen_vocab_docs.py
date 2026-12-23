#!/usr/bin/env python3
"""Generate the reader-facing Vocabulary browser from data/vocabulary/.

Single source of truth = data/vocabulary/ (the hand-maintained normative value sets). The markdown
under docs/model/vocabulary/ is a DERIVED ARTIFACT: do not hand-edit; edit data/vocabulary/, then:

    python scripts/gen_vocab_docs.py

Purpose: surface the actual value sets a dancer / DJ / domain expert cares about. Reads cleanly as
raw markdown on GitHub; the mkdocs Material site adds search and a TOC sidebar.

Layout: a dimension whose values carry rich, sibling-comparing descriptions (genre, mood, rhythmic_feel, song_form,
instrumentation, instrument) starts with overview tables, one per group, that a reader can scan. The descriptions follow
as closed entries (<details>) in alphabetical order: a `·`-joined axis "chip" line, the description with its
"Distinguishing trait:" clause bolded, the link to the page of a rhythmic feel, and an aliases line. Short dimensions
(vocality, theme, recording_context, recording_quality_era) keep one compact table with the description in it.
"""
from __future__ import annotations
import functools
import html
import itertools
import pathlib
import re
import shutil
import sys
from urllib.parse import quote

try:
    import yaml
except ImportError:
    sys.exit("PyYAML required: pip install pyyaml")

from _csharp_emit import cs_string, header, pascal_case, write_cs, xml_escape, xmldoc
from _field_dimensions import backing_field
from _form_maps import form_map_section
from _line_ups import video_section
from _origins import TITLE as ORIGIN_TITLE
from _origins import origin_section
from _relations import graph, write_relations
from _vocabulary import (
    VOCAB,
    GenrePage,
    LineUpPage,
    dimension_file,
    genre_page,
    genre_pages,
    is_current_dance,
    line_up_pages,
    load,
    pack_file,
    slug,
    value_page,
)
from gen_field_docs import first_sentence, folder_for

ROOT = pathlib.Path(__file__).resolve().parent.parent
DANCE_LINKS = ROOT / "data" / "dance-links.yaml"
OUT = ROOT / "docs" / "model" / "vocabulary"
SRC = ROOT / "dotnet" / "src"

GEN_NOTE = ("_Generated from [`data/vocabulary/`]"
            "(https://github.com/rokbjc/SocialDanceTaggingStandard/tree/HEAD/data/vocabulary) by "
            "`scripts/gen_vocab_docs.py`: do not hand-edit; edit `data/vocabulary/`, then re-run this._")

# Dimensions rendered as per-value ENTRIES (rich, sibling-comparing descriptions); the rest are tables.
ENTRY_DIMS = {"genre", "mood", "rhythmic_feel", "song_form", "instrumentation", "instrument"}

# Axis "chips" shown on a value's entry (a value's full fingerprint; empty axes are omitted).
CHIP_AXES = {
    "genre": ["family", "era", "dance_relevance", "bpm_range"],
    "mood": ["energy", "valence"],
    "rhythmic_feel": ["pulse", "subdivision", "accent"],   # no global tier, ranking is scene-relative
    "song_form": ["bars", "pattern", "meter", "tier"],
    "instrumentation": ["size"],
    "instrument": ["tier"],
}
CHIP_LABEL = {"dance_relevance": "dance", "bpm_range": "bpm", "subdivision": "subdiv"}

# Columns for the TABLE-layout (short) dimensions: between Code and Description.
COLS = {
    "vocality": ["aliases"],
    "lead_vocal": ["aliases"],
    "theme": ["aliases"],
    "recording_context": ["aliases"],
    "recording_quality_era": ["era", "aliases"],
    "routine": ["aliases", "typical_dances"],
}
COL_HEADER = {"era": "Era", "aliases": "Aliases", "typical_dances": "Dances"}

# The columns of the overview tables, between the code and the end. The moods have a grid in place of tables.
OVERVIEW_COLUMNS = {
    "genre": (("era", "Era"), ("bpm_range", "BPM"), ("family", "Family"), ("dance_relevance", "Danced")),
    "rhythmic_feel": (("pulse", "Pulse"), ("subdivision", "Subdivision"), ("accent", "Accent"), ("page", "Listen")),
    "song_form": (("bars", "Bars"), ("pattern", "Pattern"), ("meter", "Meter")),
    "instrumentation": (("aliases", "Also called"),),
    "instrument": (("aliases", "Also called"),),
}

# The axis that groups the overview tables, with the title of each group in order. Genres and feels are grouped by scene.
OVERVIEW_GROUPS = {
    "song_form": ("tier", {1: "Foundational", 2: "Extended and variant", 3: "Rare"}),
    "instrumentation": ("size", {"solo": "Solo ensembles", "duo": "Duo ensembles", "trio": "Trio ensembles",
                                 "small": "Small ensembles", "medium": "Medium ensembles", "large": "Large ensembles"}),
    "instrument": ("tier", {"specific": "Specific instruments", "generic": "Generic families"}),
}

# Optional per-dimension explanatory note rendered under the axes legend.
DIM_NOTE = {
    "vocality": "Codes read as `V` (vocal) + an optional **kind** (`X` featured · `S` scat · `W` spoken); "
                "`INS` is instrumental. Who sings is the separate dimension "
                "[Lead vocal](lead_vocal.md). The combined codes of earlier versions (`VM` male lead, `VXF` "
                "featured female, `VSM` scat male) resolve in both dimensions.",
    "lead_vocal": "Split from [Vocality](vocality.md) in spec 0.3.0. A combined value of earlier versions such as "
                  "`Vocal Male` or `VXF` resolves here to who sings and in Vocality to how much is sung.",
}


def humanize(s: str) -> str:
    return str(s).replace("-", " ").replace("_", " ").strip().title()


def cell(v) -> str:
    if isinstance(v, list):
        v = ", ".join(str(x) for x in v)
    return str(v if v is not None else "").replace("|", "\\|").replace("\n", " ").strip()


def aliases(v: dict) -> str:
    al = v.get("aliases") or []
    return " · ".join(f"`{a}`" for a in al)


def code(v: dict) -> str:
    """The short stable per-term code (display.code, e.g. LH / JOY)."""
    c = (v.get("display") or {}).get("code")
    return f"`{c}`" if c else ""


def written_in(dim: str) -> list[str]:
    """The sentence that leads from the values of a dimension to the field that stores them, if one does."""
    field = backing_field(dim)
    if field is None:
        return []
    return [f"A track stores them in the field [{humanize(field)}](../../standard/fields/{folder_for(field)}/{field}.md).", ""]


def col_cell(v: dict, key: str) -> str:
    """Render one value's cell/chip value for a given axis key."""
    if key == "aliases":
        return aliases(v)
    if key == "era":
        s, e = v.get("era_start"), v.get("era_end")
        if not (s or e):
            return ""
        return f"{cell(s) or '?'}–{cell(e)}" if e else f"{cell(s)}–"
    if key == "bpm_range":
        val = v.get("bpm_range")
        if isinstance(val, list) and len(val) == 2:
            return f"{val[0]}–{val[1]}"
        return cell(val)
    return cell(v.get(key))


GLOSSARY = VOCAB / "glossary.en.yaml"
_GLOSS: dict | None = None


def gloss() -> dict:
    """Hand-authored axis-value + genre-family glossary (see glossary.en.yaml)."""
    global _GLOSS
    if _GLOSS is None:
        _GLOSS = (yaml.safe_load(GLOSSARY.read_text(encoding="utf-8")) if GLOSSARY.is_file() else {}) or {}
    return _GLOSS


REVIEW_PENDING = "expert-review-pending"
_REVIEW: dict[str, frozenset[str]] = {}


def review_pending(dim: str) -> frozenset[str]:
    """Attributes a core dimension's top-level `validation:` map lists as expert-review-pending."""
    if dim not in _REVIEW:
        is_core = (VOCAB / "core" / f"{dim}.yaml").is_file()
        marks = (load(f"core/{dim}.yaml").get("validation") if is_core else None) or {}
        _REVIEW[dim] = frozenset(key for key, status in marks.items() if status == REVIEW_PENDING)
    return _REVIEW[dim]


# (attribute, label on the page, page its canonical references link to)
TYPICAL_LINKS = (("typical_rhythmic_feels", "Typical feels", "rhythmic_feel"),
                 ("typical_song_forms", "Typical song forms", "song_form"))


def review_banner(subject: str) -> list[str]:
    """The page-level expert-review flag; flags elsewhere link to its anchor. `subject` ends in "are"."""
    return [f'<a id="{slug(REVIEW_PENDING)}"></a>', "",
            f"> ⚠ **Expert review pending**: {subject} SDTS-authored drafts that a domain expert has not "
            f"confirmed yet; treat them as a starting point, not as authoritative.", ""]


def review_note(dim: str) -> list[str]:
    """The page-level flag for a dimension's review-pending attributes."""
    label_for = {key: label for key, label, _ in TYPICAL_LINKS}
    names = [f"**{label_for.get(key, humanize(key))}**" for key in sorted(review_pending(dim))]
    if not names:
        return []
    listed = names[0] if len(names) == 1 else ", ".join(names[:-1]) + " and " + names[-1]
    return review_banner(f"{listed} on this page are")


def ax_anchor(axis: str, value) -> str:
    return f"ax-{axis}-{slug(str(value))}"


def chip_md(v: dict, dim: str, k: str) -> str:
    """One axis chip; links its value to a definition where one exists, family → its section on
    this page, other axes → the page's Axis reference appendix."""
    val = col_cell(v, k)
    if not val:
        return ""
    label = CHIP_LABEL.get(k, k.replace("_", " "))
    if k == "family":
        return f"{label}: [{val}](#fam-{slug(val)})"
    if str(val) in gloss().get("axes", {}).get(k, {}):
        return f"{label}: [{val}](#{ax_anchor(k, val)})"
    return f"{label}: {val}"


def axis_reference(dim: str) -> list[str]:
    """An 'Axis reference' appendix defining every glossary-backed axis value the dimension uses
    (each an anchor target the chips and the axes legend link to). No-op for dims with no such axes."""
    g = gloss().get("axes", {})
    axes = [k for k in CHIP_AXES.get(dim, []) if k in g]
    if not axes:
        return []
    out = ["## Axis reference", ""]
    for ax in axes:
        out += [f"**{humanize(ax)}**", ""]
        for val, desc in g[ax].items():
            out.append(f'- <a id="{ax_anchor(ax, val)}"></a>`{val}`, {desc}')
        out.append("")
    return out


# Parse a "Distinguishing trait" clause written in the leading "vs <Sibling> <difference>" style into
# rows. Only that style (common in rhythmic_feel): the parenthetical "(vs X)" style (genre/mood) is
# left as prose, since splitting on its in-sentence "vs" would mangle it.
_QUAL = r"(?:(?:the|a|an|plain|generic|classic|early|modern|social|competition)\s+)*"
_VS_SPLIT = re.compile(r"\s*[;,]?\s*(?:and\s+)?\bvs\.?\s+(?=" + _QUAL + r"[A-Z])", re.IGNORECASE)
_SIB = re.compile(r"^(" + _QUAL + r"[A-Z][\w'’.\-]*(?:\s+(?:[A-Z][\w'’.\-]*|\d[\w'’.\-]*))*)\s*(.*)$", re.S)


def trait_table(trait: str) -> tuple[str, list]:
    """(lead_text, [(sibling, difference), …]); rows empty if it is not the leading-'vs' style."""
    if "(vs" in trait or not _VS_SPLIT.search(trait):
        return trait, []
    parts = _VS_SPLIT.split(trait)
    rows = []
    for part in parts[1:]:
        part = re.sub(r"[;,]?\s*(?:and)?\s*$", "", part.strip()).strip()
        m = _SIB.match(part)
        if not m:
            return trait, []
        sib = re.sub(r"^(?:the|a|an)\s+", "", m.group(1).strip(), flags=re.IGNORECASE)
        diff = m.group(2).strip().lstrip(",").strip()
        if not sib or len(sib.split()) > 6 or not diff:
            return trait, []
        rows.append((sib, diff))
    return parts[0].strip().rstrip(",;").strip(), rows


# ── Entry layout (rich dimensions) ──────────────────────────────────────────────────────────────
def entry_body(v: dict, dim: str) -> list[str]:
    """What a closed description shows once it is open."""
    out = [] if v.get("deprecated") or dim == "rhythmic_feel" else graph(dim, v)
    chips = [c for c in (chip_md(v, dim, k) for k in CHIP_AXES.get(dim, [])) if c]
    if chips:
        out += [" · ".join(chips), ""]

    if v.get("deprecated"):
        repl = v.get("replaced_by")
        out += [f"_⚠ Deprecated{f' → use {repl}' if repl else ''}._", ""]

    desc = v.get("description")
    if desc:
        lead, sep, trait = str(desc).partition("Distinguishing trait:")
        out += [lead.strip(), ""]
        if sep:
            t_lead, rows = trait_table(trait.strip())
            if rows:   # render the "vs X / how it differs" comparisons as a table
                out += [f"**Distinguishing trait**, {t_lead}" if t_lead else "**Distinguishing trait:**", ""]
                out += ["| vs | how it differs |", "|---|---|"]
                out += [f"| **{cell(sib)}** | {cell(diff)} |" for sib, diff in rows]
                out += [""]
            else:
                out += [f"**Distinguishing trait:** {trait.strip()}", ""]

    if dim == "genre" and (origin := origin_section(dim, v["canonical"])):
        out += [f"**{ORIGIN_TITLE}:** {origin[0]}", *origin[1:]]

    # Typical rhythmic feels / song forms (genres only), each deep-linked to its entry on the feel / form
    # page (canonical name → the slug anchor term_details emits).
    for key, label, target in TYPICAL_LINKS:
        references = v.get(key) or []
        if references:
            out += [f"**{label}:** "
                    + " · ".join(f"[{cell(x)}]({dimension_file(target)}#{slug(x)})" for x in references), ""]

    if dim == "rhythmic_feel":
        out += [f"🔊 [Hear and see {cell(v['canonical'])}](../{value_page(dim, v)})", ""]

    if dim == "instrumentation":
        out += video_section(v["canonical"])

    if dim == "song_form":
        out += form_map_section(v["id"])

    if v.get("aliases"):
        out += [f"<sub>Aliases: {' · '.join(cell(a) for a in v['aliases'])}</sub>", ""]
    return out


# ── Table layout (short dimensions) ─────────────────────────────────────────────────────────────
def col_header(key: str) -> str:
    return COL_HEADER.get(key, humanize(key))


def value_table(values: list, dim: str) -> list[str]:
    cols = COLS.get(dim, ["aliases"])
    out = ["| Value | Code | " + "".join(f"{col_header(c)} | " for c in cols) + "Description |",
           "|---|---|" + "---|" * len(cols) + "---|"]
    for v in values:
        dep = " ⚠" if v.get("deprecated") else ""
        desc = cell(v.get("description"))
        if v.get("deprecated"):
            repl = v.get("replaced_by")
            desc = (f"⚠ deprecated{f' → use {repl}' if repl else ''}. " + desc).strip()
        cells = "".join(f"{col_cell(v, c)} | " for c in cols)
        name = v.get("canonical", v.get("id"))
        out.append(f'| <a id="{slug(name)}"></a>**{cell(name)}**{dep} | {code(v)} | {cells}{desc} |')
    return out


# ── Dances: per-pack pages under a "Dances" section (presentation grouping; SDTS docs authority) ──
# The dance dimension is emitted as one landing page (dances/index.md, the section index) plus one page per
# pack (dances/<pack>/index.md), so the left nav and each page's TOC surface the pack→family hierarchy instead
# of one 100+-line flat dump. Pure presentation: family membership and pack assignment are catalog-owned
# (data/vocabulary/packs/**) and untouched: this only decides how families are SHOWN within a pack.
#
# PACK_PRESENTATION groups a pack's families into a primary partner-dance flow and a de-emphasised
# secondary group, and lets a thin 1-member family fold into a sibling (no standalone heading peer):
#   fold:      {family: into_family}, family's members are merged into into_family's section (the family
#              heading is dropped). Used to fold the 1-member "boogie-rocknroll" under Swing partner.
#   secondary: [family, …]: rendered last, under a "Beyond the partner floor" heading with an
#              out-of-primary-scope note. Used to de-emphasise solo-rhythmic (solo jazz / Charleston / tap):
#              still valid and taggable, just not a prominent peer of the partner families.
PACK_PRESENTATION = {
    "swing": {
        "fold": {"boogie-rocknroll": "swing-partner"},
        "secondary": ["solo-rhythmic"],
    },
}
SECONDARY_NOTE = ("These styles are valid and taggable but sit **outside the primary partner-dance "
                  "scope**, they are mostly solo / rhythmic, so they are grouped here rather than as "
                  "peers of the partner dances above.")


GROUPS_SECTION = "groups"
GROUPS_NOTE = ("The name of a group is a tag value too, but not a dance with steps of its own. "
               "Write it when a track suits the whole group and not one dance in particular.")


def group_list(groups: list) -> list[str]:
    """Each group with its code and the dances of every pack that belong to it."""
    dances = [v for pack in load("manifest.yaml")["packs"] for v in load(f"packs/{pack}/dances.yaml")["values"]
              if is_current_dance(v)]
    out = []
    for group in groups:
        members = ", ".join(dance_name(v) for v in dances if v.get("parent") == group["id"])
        also = f" (also {aliases(group)})" if group.get("aliases") else ""
        out.append(f'- <a id="dance-{slug(group["canonical"])}"></a>**{cell(group["canonical"])}** '
                   f"{code(group)}{also}: {members}")
    return [*out, "", *deprecation_notes(groups)]


def deprecation_notes(vals: list) -> list[str]:
    out = []
    for v in [x for x in vals if x.get("deprecated")]:
        repl = v.get("replaced_by")
        suffix = f" → use {repl}" if repl else ""
        out += [f"> ⚠ **{cell(v.get('canonical'))}** is deprecated{suffix}.", ""]
    return out


def dance_name(v: dict) -> str:
    name = cell(v["canonical"])
    return f"[{name}](../dances/{slug(v['canonical'])}.md)" if is_current_dance(v) else name


def cross_pack_parent_names(pack_name: str) -> dict:
    """Canonical names of the parents that live in another pack (West Coast Swing -> Swing), so a pack
    page can name a group it does not itself define."""
    names: dict = {}
    for other in load("manifest.yaml").get("packs", []):
        if other != pack_name:
            names.update({v["id"]: v["canonical"] for v in load(f"packs/{other}/dances.yaml").get("values", [])})
    return names


@functools.cache
def wikipedia_articles() -> dict[str, str]:
    """Dance -> title of its article; every current dance has one."""
    articles = yaml.safe_load(DANCE_LINKS.read_text(encoding="utf-8"))
    dances = {v["canonical"] for pack in load("manifest.yaml")["packs"]
              for v in load(f"packs/{pack}/dances.yaml")["values"] if is_current_dance(v)}
    if wrong := dances ^ articles.keys():
        sys.exit(f"{DANCE_LINKS.name}: unknown dance or dance without an article: {', '.join(sorted(wrong))}")
    return articles


def wikipedia_link(dance: str) -> str:
    title = wikipedia_articles()[dance]
    return f"[{title}](https://en.wikipedia.org/wiki/{quote(title.replace(' ', '_'), safe='')})"


def dance_table(vals: list, parent_names: dict) -> list[str]:
    """The Dance | Code | Aliases | Group | Tempo | Typical genres table for one family section, plus any
    deprecation callouts. `parent_names` maps a parent id to its canonical name. (Used by both the
    primary-family and secondary-group renderers.)"""
    out = ["| Dance | Code | Aliases | Group | Tempo (BPM) | Typical genres |", "|---|---|---|---|---|---|"]
    for v in vals:
        tempo = (f"{v['tempo_min']}–{v['tempo_max']}"
                 if v.get("tempo_min") and v.get("tempo_max") else "")
        dep = " ⚠" if v.get("deprecated") else ""
        out.append(f'| <a id="dance-{slug(v["canonical"])}"></a>**{dance_name(v)}**{dep} | '
                   f"{code(v)} | {aliases(v)} | "
                   f"{cell(parent_names.get(v.get('parent')))} | {tempo} | "
                   f"{cell(v.get('typical_genres'))} |")
    return [*out, "", *deprecation_notes(vals)]


def dance_pack_page(pack_name: str) -> str:
    """One page per dance pack (dances/<pack>/index.md): families as H2 sections so the nav + per-page TOC
    show the pack→family hierarchy. Presentation grouping per PACK_PRESENTATION (fold / secondary)."""
    meta = load(f"packs/{pack_name}/pack.yaml")
    doc = load(f"packs/{pack_name}/dances.yaml")
    pres = PACK_PRESENTATION.get(pack_name, {})
    fold = pres.get("fold", {})           # thin family -> sibling family it folds into
    secondary = pres.get("secondary", []) # families shown last, de-emphasised

    parent_names = {v["id"]: v["canonical"] for v in doc.get("values", [])}
    parent_names.update(cross_pack_parent_names(pack_name))
    by_fam: dict[str, list] = {}
    for v in doc.get("values", []):
        family = v.get("family", GROUPS_SECTION)   # a group value has no family of its own
        by_fam.setdefault(fold.get(family, family), []).append(v)
    declared = [GROUPS_SECTION] + [f for f in meta.get("families", []) if f not in fold]
    fam_order = declared + [f for f in by_fam if f not in declared]
    primary = [f for f in fam_order if f not in secondary]
    secondary = [f for f in fam_order if f in secondary]

    title = meta.get("display_name", humanize(pack_name))
    out = [f"# {title} dances", ""]
    if meta.get("description"):
        out += [cell(meta["description"]), ""]
    out += written_in("dances")
    if meta.get("validation") == REVIEW_PENDING:
        out += review_banner("the dances in this pack are")

    for fam in primary:
        vals = by_fam.get(fam)
        if not vals:
            continue
        out += [f"## {humanize(fam)}", ""]
        if fam == GROUPS_SECTION:
            out += [GROUPS_NOTE, "", *group_list(vals)]
        else:
            out += dance_table(vals, parent_names)

    sec_present = [f for f in secondary if by_fam.get(f)]
    if sec_present:
        out += ["## Beyond the partner floor", "", SECONDARY_NOTE, ""]
        for fam in sec_present:
            out += [f"### {humanize(fam)}", ""]
            out += dance_table(by_fam[fam], parent_names)

    out += [GEN_NOTE, ""]
    return "\n".join(out)


def dances_index_page(manifest: dict) -> str:
    """The Dances landing page (dances/index.md), the "Dances" nav section index. Explains the pack/family
    model and the tempo/genre patterns, then links out to one page per pack."""
    packs = manifest.get("packs", [])
    out = ["# Dances",
           "",
           "Which social dances each track serves: the danceability axis. Tempo bands are the "
           "DJ's first filter; a track fits a dance only inside its band **and** with the right feel.",
           "",
           *written_in("dances"),
           "## How the dance vocabulary is organised",
           "",
           "Dances are partitioned into **packs**, one per dance scene (Swing, Blues, …), so a "
           "library only loads the floors it actually plays. Within a pack, dances are grouped into "
           "**families** of close relatives (e.g. the swing-partner family holds Lindy Hop, Balboa, "
           "the Shags). A dance carries a **tempo band** (its danceable BPM range) and its **typical "
           "genres**, the two filters a DJ reaches for first: a track fits a dance only inside its "
           "band *and* with the right feel and genre.",
           "",
           "## Packs",
           ""]
    for pack_name in packs:
        meta = load(f"packs/{pack_name}/pack.yaml")
        title = meta.get("display_name", humanize(pack_name))
        desc = cell(meta.get("description")) or ""
        line = f"- **[{title}]({pack_file(pack_name)})**"
        if meta.get("validation") == REVIEW_PENDING:
            line += f" [⚠]({pack_file(pack_name)}#{slug(REVIEW_PENDING)} \"Expert review pending\")"
        out.append(f"{line}, {desc}" if desc else line)
    deferred = manifest.get("deferred_dance_families", [])
    if deferred:
        out += ["",
                "Deferred dance families (not yet built): "
                + ", ".join(humanize(f) for f in deferred) + "."]
    out += ["", GEN_NOTE, ""]
    return "\n".join(out)


def _band3(n, axis):
    """Fold a mood axis coordinate to its 3-bucket band ([1-4]/[5-6]/[7-hi]) for the docs grid. Valence 4 is
    half a step to the dark side and stays dark, as the moods placed there read dark.
    The stored value is the number; 3×3 and 5×5 are non-normative consumer discretisations."""
    if n is None:
        return None
    n = int(n)
    lo, mid, hi = ("dark", "neutral", "bright") if axis == "valence" else ("low", "medium", "high")
    return lo if n <= 4 else mid if n <= 6 else hi


def mood_grid(values: list) -> list[str]:
    energy = ["high", "medium", "low"]
    valence = ["bright", "neutral", "dark"]
    cellmap: dict[tuple, list] = {}
    for v in values:
        key = (_band3(v.get("energy"), "energy"), _band3(v.get("valence"), "valence"))
        cellmap.setdefault(key, []).append(f"[{cell(v['canonical'])}](#{slug(v['canonical'])})")
    out = ["| energy ↓ / valence → | " + " | ".join(humanize(x) for x in valence) + " |",
           "|---|" + "---|" * len(valence)]
    for e in energy:
        row = [humanize(e)] + [", ".join(cellmap.get((e, val), [])) for val in valence]
        out.append("| " + " | ".join(row) + " |")
    return [*out, "",
            "The numbers are coordinates on the "
            "[Russell circumplex](https://en.wikipedia.org/wiki/Emotion_classification#Circumplex_model). The grid folds "
            "them to 3×3; a program may show finer steps of the same numbers.", ""]


SCENE_ORDER = ["swing", "blues", "tango", "ballroom", "street-latin", "country"]
SCENE_TITLE = {"swing": "Swing", "blues": "Blues", "tango": "Tango (Argentine)",
               "ballroom": "Ballroom (International)", "street-latin": "Street Latin", "country": "Country"}
_FEEL_SCENES: dict | None = None


def feel_scenes() -> dict:
    """Scene-relative feel ranking overlay (feel_scenes.yaml): id → {scenes: {scene: tier}, anchors}."""
    global _FEEL_SCENES
    if _FEEL_SCENES is None:
        p = VOCAB / "feel_scenes.yaml"
        _FEEL_SCENES = ((yaml.safe_load(p.read_text(encoding="utf-8")) if p.is_file() else {}) or {}).get("feels", {})
    return _FEEL_SCENES


def feel_by_scene(values: list) -> list[str]:
    """One overview table per dance scene, the core feels of the scene first; a feel stands in each scene that uses it."""
    scenes = {v["id"]: (feel_scenes().get(v["id"]) or {}).get("scenes") or {} for v in values}
    out: list[str] = []
    for scene in SCENE_ORDER:
        members = sorted((v for v in values if scene in scenes[v["id"]]),
                         key=lambda v: (scenes[v["id"]][scene], v["canonical"]))
        if members:
            out += [*scene_heading(scene), *overview_table(members, "rhythmic_feel")]
    extra = sorted((v for v in values if not scenes[v["id"]]), key=lambda v: v["canonical"])
    if extra:
        out += [f"## {NO_SCENE}", "", "No dance in the current packs has one of these feels as its core.", "",
                *overview_table(extra, "rhythmic_feel")]
    return out


_GENRE_SCENES: dict | None = None
_DR_RANK = {"high": 0, "medium": 1, "low": 2, "none": 3}


def genre_scenes() -> dict:
    """Genre → dance-scene overlay (genre_scenes.yaml): id → {scenes: [...], primary: scene}."""
    global _GENRE_SCENES
    if _GENRE_SCENES is None:
        p = VOCAB / "genre_scenes.yaml"
        _GENRE_SCENES = ((yaml.safe_load(p.read_text(encoding="utf-8")) if p.is_file() else {}) or {}).get("genres", {})
    return _GENRE_SCENES


NO_SCENE = "Cross-genre & listening"
DESCRIPTIONS = "Descriptions"
BPM_SCALE = (40, 320)


def tempo_bar(low: int, high: int, where: str) -> str:
    """The BPM range as text, with the bar positions for the site's style sheet."""
    scale_low, scale_high = BPM_SCALE
    if not scale_low <= low <= high <= scale_high:
        sys.exit(f"{where}: the tempo {low}-{high} is outside the scale {scale_low}-{scale_high}")

    def percent(bpm: int) -> int:
        return round(100 * (bpm - scale_low) / (scale_high - scale_low))

    return f'<span class="sdts-range" style="--from:{percent(low)}%;--to:{percent(high)}%">{low}–{high}</span>'


def overview_cell(v: dict, dim: str, key: str) -> str:
    if key == "bpm_range":
        return tempo_bar(*v[key], f"{dim} {v['id']}") if v.get(key) else ""
    if key == "page":
        return f"[🔊 Listen](../{value_page(dim, v)})"
    return col_cell(v, key)


def overview_table(values: list[dict], dim: str, *, is_index: bool = False) -> list[str]:
    """The names lead to the descriptions below, or on an index to the page that has them."""
    columns = OVERVIEW_COLUMNS[dim]
    out = [f"| {humanize(dim)} | Code | " + " | ".join(label for _, label in columns) + " |",
           "|---|---|" + "---|" * len(columns)]
    for v in values:
        name = cell(v["canonical"]) + (" (deprecated)" if v.get("deprecated") else "")
        cells = " | ".join(overview_cell(v, dim, key) for key, _ in columns)
        target = value_page(dim, v).removeprefix("vocabulary/") if is_index else f"#{slug(v['canonical'])}"
        out.append(f"| [{name}]({target}) | {code(v)} | {cells} |")
    return [*out, ""]


def overview_by_group(values: list[dict], dim: str, *, is_index: bool = False) -> list[str]:
    axis, titles = OVERVIEW_GROUPS[dim]
    if unknown := {v.get(axis) for v in values} - titles.keys():
        sys.exit(f"{dim}: no title for the {axis} {', '.join(map(str, unknown))}")
    out: list[str] = []
    for key, title in titles.items():
        if members := [v for v in values if v[axis] == key]:
            out += [f"## {title}", "", *overview_table(members, dim, is_index=is_index)]
    return out


def term_details(v: dict, dim: str) -> list[str]:
    """A value's entry, closed until the reader opens it. The heading inside the summary lets the site search find the
    value by name."""
    emoji = (v.get("display") or {}).get("emoji")
    title = html.escape(f"{emoji} {v['canonical']}" if emoji else v["canonical"])
    return ['<details class="sdts-term" markdown="1">',
            f'<summary markdown="0"><h3 id="{slug(v["canonical"])}">{title}</h3></summary>', "",
            *entry_body(v, dim),
            "</details>", ""]


def descriptions(values: list[dict], dim: str) -> list[str]:
    out = [f"## {DESCRIPTIONS}", "", "Select a name to open it.", ""]
    for v in sorted(values, key=lambda v: v["canonical"].casefold()):
        out += term_details(v, dim)
    return out


def scene_heading(scene: str) -> list[str]:
    """With its own anchor: the heading "Swing" and the genre "Swing" share the slug."""
    return [f"## {SCENE_TITLE[scene]} {{#scene-{scene}}}", ""]


def scene_links(present: list[str], *others: str) -> list[str]:
    return [" · ".join([*(f"[{SCENE_TITLE[s]}](#scene-{s})" for s in present),
                        *(f"[{other}](#{slug(other)})" for other in (NO_SCENE, *others))]), ""]


def genre_by_scene(values: list) -> list[str]:
    """One overview table per dance scene, the genres danced most first."""
    scenes = genre_scenes()

    def scenes_of(v: dict) -> list[str]:
        return (scenes.get(v["id"]) or {}).get("scenes") or []

    def by_relevance(v: dict) -> tuple:
        return (_DR_RANK.get(v.get("dance_relevance"), 4), v["canonical"])

    out: list[str] = []
    for scene in SCENE_ORDER:
        members = sorted((v for v in values if scene in scenes_of(v)), key=by_relevance)
        if members:
            out += [*scene_heading(scene), *overview_table(members, "genre", is_index=True)]
    extra = sorted((v for v in values if not scenes_of(v)), key=lambda v: (v.get("family", "~"), by_relevance(v)))
    if extra:
        out += [f"## {NO_SCENE}", "", "Genres that belong to no dance scene, ordered by family.", "",
                *overview_table(extra, "genre", is_index=True)]
    return out


def family_reference(values: list) -> list[str]:
    """A 'Genre families' appendix defining each musical family the page uses, the `#fam-*` anchors
    the family chips link to (scene grouping replaced the old per-family sections)."""
    fams = gloss().get("families", {})
    present: list[str] = []
    for v in values:
        f = v.get("family")
        if f and f not in present:
            present.append(f)
    if not present:
        return []
    out = ["## Genre families", "", "What each `family` chip groups.", ""]
    for f in sorted(present):
        out.append(f'- <a id="fam-{slug(f)}"></a>**{humanize(f)}**, {fams.get(f, humanize(f))}')
    out.append("")
    return out


INTRO = {
    "rhythmic_feel": "{count} rhythmic feels, listed by the dance scene whose dances use them, the core ones of the scene "
                     "first. Select a name to read what sets it apart, or listen to it. The "
                     "[axis reference](#axis-reference) explains the words in the columns.",
    "mood": "{count} moods, placed by their energy (1 lowest, 10 highest) and valence (1 darkest, 5 neutral, 9 brightest). "
            "Select a name to read its description.",
    "song_form": "{count} song forms, the most common first. Select a name to read its description.",
    "instrument": "{count} instruments and families of instruments. Select a name to read its description.",
}


def overview(values: list[dict], dim: str) -> list[str]:
    """The part above the closed descriptions."""
    match dim:
        case "rhythmic_feel":
            present = [s for s in SCENE_ORDER
                       if any(s in ((feel_scenes().get(v["id"]) or {}).get("scenes") or {}) for v in values)]
            return [*scene_links(present, DESCRIPTIONS), *feel_by_scene(values)]
        case "mood":
            return mood_grid(values)
        case _:
            return overview_by_group(values, dim)


def axes_legend(axes: list[dict]) -> list[str]:
    defined = gloss().get("axes", {})
    parts = []
    for a in axes:
        name = a["name"]
        if a.get("values"):
            shown = ", ".join(f"[{x}](#{ax_anchor(name, x)})" if str(x) in defined.get(name, {}) else str(x)
                              for x in a["values"])
            parts.append(f"**{name}** ({shown})")
    return [f"Axes, {'; '.join(parts)}.", ""] if parts else []


TEMPO_BAR_NOTE = f"The bar under a tempo shows the range on a scale from {BPM_SCALE[0]} to {BPM_SCALE[1]} BPM."


def a_to_z(values: list[dict], dim: str) -> list[str]:
    """Every value by name. An old link to a value on this page finds its new place here (docs/javascripts/sdts-details.js)."""
    ordered = sorted(values, key=lambda v: v["canonical"].casefold())
    out = ["## A to Z", "", '<div class="sdts-index" markdown="1">', ""]
    for letter, members in itertools.groupby(ordered, key=lambda v: v["canonical"][0].upper()):
        names = " · ".join(f"[{cell(v['canonical'])}]({value_page(dim, v).removeprefix('vocabulary/')})" for v in members)
        out += [f"**{letter}** {names}", ""]
    return [*out, "</div>", ""]


def genre_index_page(values: list[dict]) -> str:
    scenes = genre_scenes()
    present = [s for s in SCENE_ORDER if any(s in ((scenes.get(v["id"]) or {}).get("scenes") or []) for v in values)]
    groups = [f"| [{page.title}](genre/{page.page}.md) | {sum(v['family'] in page.families for v in values)} |"
              for page in genre_pages()]
    return "\n".join([
        "# Genres", "",
        f"{len(values)} genres. Choose a group, find a name in the list, or look at what people play for a dance.", "",
        *written_in("genre"),
        "| Group | Genres |", "|---|---|", *groups, "",
        *a_to_z(values, "genre"),
        "## By dance", "", TEMPO_BAR_NOTE, "",
        *scene_links(present), *genre_by_scene(values), GEN_NOTE, ""])


def genre_group_page(page: GenrePage, values: list[dict]) -> str:
    members = [v for v in values if v["family"] in page.families]
    members.sort(key=lambda v: (_DR_RANK.get(v.get("dance_relevance"), 4), v["canonical"].casefold()))
    return "\n".join([
        f"# {page.title} genres", "",
        f"{len(members)} genres, the ones danced most first. Select a name to read its description. {TEMPO_BAR_NOTE}", "",
        *review_note("genre"), *overview_table(members, "genre"), *descriptions(members, "genre"),
        *family_reference(members), *axis_reference("genre"), GEN_NOTE, ""])


def line_up_index_page(values: list[dict]) -> str:
    groups = [f"| [{page.title}](instrumentation/{page.page}.md) | {len(page.line_ups)} |" for page in line_up_pages()]
    return "\n".join([
        "# Line-ups", "",
        f"{len(values)} kinds of ensemble, from one player to a large band. Choose a group to see and hear them, find a name in "
        "the list, or compare them by size.", "",
        *written_in("instrumentation"),
        "| Group | Line-ups |", "|---|---|", *groups, "",
        *a_to_z(values, "instrumentation"),
        *overview_by_group(values, "instrumentation", is_index=True), GEN_NOTE, ""])


def line_up_group_page(page: LineUpPage, values: list[dict]) -> str:
    members = sorted((v for v in values if v["canonical"] in page.line_ups), key=lambda v: page.line_ups.index(v["canonical"]))
    return "\n".join([
        f"# {page.title}: line-ups", "",
        f"{len(members)} line-ups. Select a name to read who plays and to watch it, near its beginnings and today.", "",
        *overview_table(members, "instrumentation"), *descriptions(members, "instrumentation"),
        *axis_reference("instrumentation"), GEN_NOTE, ""])


def dimension_page(dim: str, doc: dict) -> str:
    """One page per shared music dimension (mood, song form, …)."""
    name = humanize(dim)
    values = doc.get("values", [])
    if dim in ENTRY_DIMS:
        out = [f"# {name}", "", INTRO[dim].format(count=len(values)), "", *written_in(dim), *review_note(dim),
               *overview(values, dim), *descriptions(values, dim)]
    else:
        out = [f"# {name}", "",
               f"The **{name.lower()}** vocabulary: each value's canonical name (what is stored), the "
               f"aliases that resolve to it, and the axes that make it queryable.", "",
               *written_in(dim), *axes_legend(doc.get("axes") or []), *review_note(dim)]
        if dim in DIM_NOTE:
            out += [DIM_NOTE[dim], ""]
        out += [*value_table(values, dim), ""]
    return "\n".join([*out, *axis_reference(dim), GEN_NOTE, ""])


def listed_dimensions(manifest: dict) -> list[str]:
    """The core dimensions with at least one baseline value: an open dimension without values gets no page."""
    return [d for d in manifest.get("core", {}).get("dimensions", []) if load(f"core/{d}.yaml")["values"]]


def index_page(manifest: dict) -> str:
    version = manifest.get("vocabulary_version", "")
    packs = manifest.get("packs", [])
    dims = listed_dimensions(manifest)
    out = ["# Vocabulary",
           "",
           f"The normative value sets a track is tagged with (baseline `{version}`). "
           "This is a generated, browsable view of the hand-maintained value sets in `data/vocabulary/`.",
           "",
           "- **[Dances](dances/index.md)**, the dance packs (" + ", ".join(humanize(p) for p in packs)
           + "): each dance with its tempo band, aliases, and typical genres.",
           "- **Music**, the values that describe a track itself:",
           "  " + " · ".join(f"[{humanize(d)}]({dimension_file(d)})" for d in dims),
           "",
           "Deferred dance families (not yet built): "
           + ", ".join(humanize(f) for f in manifest.get("deferred_dance_families", [])) + ".",
           "",
           "How a value is used and stored is the [field reference](../../standard/fields/README.md); "
           "this page is about the values themselves.",
           "",
           GEN_NOTE, ""]
    return "\n".join(out)


def _pack_members(pack_cls: str, values: list[dict]) -> list[str]:
    """Member names inside a pack's nested catalog class. A member may not share the enclosing class's name
    (CS0542), a one-dance pack named after its dance (`west-coast-swing`) would, so it takes a `Dance` suffix."""
    names = [pascal_case(v.get("id") or v.get("canonical") or "") for v in values]
    return _dedup([f"{n}Dance" if n == pack_cls else n for n in names])


def _dedup(names: list[str]) -> list[str]:
    """Make member names unique within a class (PascalCase can collide); suffix + warn."""
    seen: dict[str, int] = {}
    out = []
    for raw in names:
        if raw in seen:
            seen[raw] += 1
            out.append(f"{raw}_{seen[raw]}")
            print(f"  WARN: duplicate generated member {raw} -> {raw}_{seen[raw]}")
        else:
            seen[raw] = 1
            out.append(raw)
    return out


# Per-dimension C# type names (record type, catalog class). The dimension set is fixed, so these
# canonical domain type names are a generator-config decision; the term DATA still comes wholly from YAML.
DIM_TYPES = {
    "genre": ("Genre", "Genres"),
    "mood": ("Mood", "Moods"),
    "rhythmic_feel": ("RhythmicFeel", "RhythmicFeels"),
    "vocality": ("Vocality", "Vocalities"),
    "lead_vocal": ("LeadVocal", "LeadVocals"),
    "instrumentation": ("Instrumentation", "Instrumentations"),
    "instrument": ("Instrument", "Instruments"),
    "recording_context": ("RecordingContext", "RecordingContexts"),
    "recording_quality_era": ("RecordingQualityEra", "RecordingQualityEras"),
    "theme": ("Theme", "Themes"),
    "song_form": ("SongForm", "SongForms"),
    "credit_role": ("CreditRole", "CreditRoles"),
    "routine": ("Routine", "Routines"),
}


def _aliases_expr(v: dict) -> str:
    """A C# collection expression for a term's aliases (empty -> `[]`)."""
    return "[" + ", ".join(cs_string(a) for a in (v.get("aliases") or [])) + "]"


def _term_ctor(v: dict, code_type: str, schema: list = ()) -> str:
    """The `new(...)` initializer for one term record: code, canonical, aliases, description, plus the
    `{ Prop = … }` object-initializer carrying this value's typed attributes."""
    code = (v.get("display") or {}).get("code") or ""
    canonical = v.get("canonical", v.get("id", ""))
    return (f"new(new {code_type}({cs_string(code)}), {cs_string(canonical)}, "
            f"{_aliases_expr(v)}, {cs_string(v.get('description') or '')})"
            f"{_attr_initializer(v, schema)}")


def _term_summary(v: dict) -> str:
    """The XML <summary> body for a term member: `Canonical (CODE), first sentence`."""
    canonical = xml_escape(str(v.get("canonical", v.get("id", ""))))
    c = (v.get("display") or {}).get("code")
    sent = xml_escape(first_sentence(str(v.get("description", ""))).strip())
    return canonical + (f" (<c>{xml_escape(c)}</c>)" if c else "") + (f": {sent}" if sent else "")


def _term_types(record: str, code_type: str, noun: str, src: str, schema: list = ()) -> list[str]:
    """The shared preamble for a dimension's generated file: its <Dim>Code struct + <Dim> record
    (the record carries the dimension's typed attributes as init-only members)."""
    return [
        header("gen_vocab_docs.py", src),
        "using System.Collections.Generic;\n\n",
        "namespace SocialDanceTaggingStandard.Taxonomy;\n\n",
        f'/// <summary>The display code of a <see cref="{record}"/> term, its own type, so a {code_type}\n',
        "/// can't be passed where another dimension's code is expected (CLAUDE.md coding guideline 1).</summary>\n",
        f"public readonly record struct {code_type}(string Value)\n{{\n",
        "    /// <summary>The raw display-code string.</summary>\n",
        "    public override string ToString() => Value;\n}\n\n",
        f'/// <summary>A {noun} vocabulary term, its <see cref="{code_type}"/>, canonical value, aliases,\n',
        "/// description and the dimension's typed attributes. Its own type so terms of different dimensions\n",
        "/// never mix (CLAUDE.md guideline 1).</summary>\n",
        f"public sealed record {record}({code_type} Code, string Canonical, "
        "IReadOnlyList<string> Aliases, string Description)\n{\n",
        *_attr_members(schema),
        "    /// <summary>The canonical value as stored on a track.</summary>\n",
        "    public override string ToString() => Canonical;\n}\n\n",
    ]


def _value_types(record: str, code_type: str, catalog: str, noun: str) -> list[str]:
    """The per-dimension occurrence type (<Dim>Value) + frame reading (<Dim>Field). Strongly typed so
    values of different dimensions never mix (CLAUDE.md guideline 1)."""
    return [
        f'/// <summary>A parsed {noun} occurrence: a catalog <see cref="{record}"/> (or '
        f'<see cref="{catalog}.Generic"/>) plus the exact text it was\n',
        f"/// read from, tagged with how it entered the field. Its own type so a {record}Value can't be used\n",
        "/// where another dimension's value is expected (CLAUDE.md guideline 1).</summary>\n",
        f"public readonly record struct {record}Value({record} Term, string StoredValue, "
        "ValueOrigin Origin = ValueOrigin.Stored)\n{\n",
        f"    /// <summary>False when the value did not match the catalog (Term == {catalog}.Generic).</summary>\n",
        f"    public bool IsKnown => !ReferenceEquals(Term, {catalog}.Generic);\n",
        "    /// <summary>The catalog form; equals StoredValue for an unknown (Generic has no canonical).</summary>\n",
        "    public string Canonical => IsKnown ? Term.Canonical : StoredValue;\n}\n\n",
        f"/// <summary>A {noun} field reading: the parsed values plus the exact original frame string\n",
        "/// (preserved for byte-for-byte write-back).</summary>\n",
        f"public sealed record {record}Field(IReadOnlyList<{record}Value> Values, string RawFrame);\n\n",
    ]


def _catalog_resolution_members(record: str, code_type: str, members: list[str], values: list[dict]) -> list[str]:
    """The Generic null-object term, the id->constant lookup, and the runtime-term projection, appended
    inside the <Dim>s catalog class."""
    out = [
        f"    /// <summary>The generic representative for a {record.lower()} not in the catalog "
        "(null-object term).</summary>\n",
        f'    public static readonly {record} Generic = new(new {code_type}(""), "", [], "");\n\n',
        "    /// <summary>Catalog terms by stable id: resolves a runtime VocabularyTerm to its constant.</summary>\n",
        f"    public static readonly IReadOnlyDictionary<string, {record}> ById =\n"
        f"        new Dictionary<string, {record}>(System.StringComparer.OrdinalIgnoreCase)\n        {{\n",
    ]
    for member, v in zip(members, values):
        out.append(f"            [{cs_string(v.get('id') or v.get('canonical') or '')}] = {member},\n")
    out += [
        "        };\n\n",
        "    /// <summary>Project a runtime term (e.g. a custom/overlay term absent from this baseline\n",
        f"    /// catalog) to a {record}. Used by the typed view when ById has no entry.</summary>\n",
        f"    public static {record} FromTerm(VocabularyTerm t) =>\n"
        f'        new(new {code_type}(t.Display?.Code ?? ""), t.Canonical, t.Aliases, "");\n',
    ]
    return out


def _view_type(record: str, catalog: str, noun: str) -> list[str]:
    """The per-dimension typed resolver bound to a runtime Dimension (the matching engine stays
    Dimension.Resolve; this is a thin typed projection)."""
    return [
        f"/// <summary>Typed resolver for the {noun} dimension over a loaded (possibly customized)\n",
        "/// vocabulary: the matching engine stays Dimension.Resolve; this is a thin typed projection.</summary>\n",
        f"public sealed class {record}View\n{{\n",
        "    private readonly Dimension _dim;\n",
        "    private readonly string _delimiter;\n\n",
        '    /// <summary>Wrap a runtime dimension; <paramref name="delimiter"/> is the multi-value separator.</summary>\n',
        f'    public {record}View(Dimension dimension, string delimiter = "; ")\n',
        '    {\n        _dim = dimension;\n        _delimiter = string.IsNullOrEmpty(delimiter) ? "; " : delimiter;\n    }\n\n',
        f"    /// <summary>The generic (not-in-catalog) {noun} term.</summary>\n",
        f"    public {record} Generic => {catalog}.Generic;\n\n",
        "    /// <summary>Resolve one token; a miss returns the generic carrying the raw text. Never null.</summary>\n",
        f"    public {record}Value Resolve(string token)\n    {{\n",
        "        var term = _dim.Resolve(token);\n",
        f"        if (term is null) return new {record}Value({catalog}.Generic, token);\n",
        f"        var hit = {catalog}.ById.TryGetValue(term.Id, out var c) ? c : {catalog}.FromTerm(term);\n",
        f"        return new {record}Value(hit, token);\n    }}\n\n",
        "    /// <summary>Read a whole (multi-value) frame: per-value occurrences + the exact original frame.</summary>\n",
        f"    public {record}Field Read(string? rawFrame)\n    {{\n",
        '        var frame = rawFrame ?? "";\n',
        f"        var values = new List<{record}Value>();\n",
        "        foreach (var part in frame.Split([_delimiter], System.StringSplitOptions.None))\n",
        "        {\n            var token = part.Trim();\n            if (token.Length == 0) continue;\n",
        "            values.Add(Resolve(token));\n        }\n",
        f"        return new {record}Field(values, frame);\n    }}\n}}\n\n",
    ]


def emit_vocab_views(dims: list[str], packs: list[str]) -> None:
    """Generated vocab.<Dim>() accessors (C# extension members) so resolution is instance-bound and
    honors per-developer customization."""
    tax = SRC / "SocialDanceTaggingStandard.Taxonomy" / "Generated"
    body = [header("gen_vocab_docs.py", "data/vocabulary/"),
            "namespace SocialDanceTaggingStandard.Taxonomy;\n\n",
            "/// <summary>Typed, instance-bound resolution views, vocab.Genre(), vocab.Mood(), …, so a\n",
            "/// loaded (possibly customized) vocabulary resolves tokens to strongly-typed values.</summary>\n",
            "public static class VocabularyViews\n{\n",
            "    extension(SocialDanceVocabulary vocab)\n    {\n"]
    for dim in dims:
        record, _ = DIM_TYPES[dim]
        body.append(f"        /// <summary>Typed resolver for the {humanize(dim).lower()} dimension.</summary>\n")
        body.append(f"        public {record}View {record}() =>\n")
        body.append(f"            new(vocab.Dimension(DimensionIds.{record}) ?? throw new System.InvalidOperationException(\n")
        body.append(f'                "vocabulary has no \'{dim}\' dimension"));\n')
    body.append("\n        /// <summary>Typed resolver for the dances across the named packs (default: all enabled packs).</summary>\n")
    body.append("        public DanceView Dance(params PackId[] packs) =>\n")
    body.append("            new(vocab.Dances(packs.Length > 0 ? packs : System.Linq.Enumerable.ToArray(vocab.Packs.Keys)));\n")
    body.append("    }\n}\n")
    write_cs(tax / "VocabularyViews.g.cs", "".join(body))


def emit_vocab_ids(manifest: dict) -> tuple[int, int, int]:
    """Generate the typed vocabulary surface (CLAUDE.md guidelines 1 + 2) into
    SocialDanceTaggingStandard.Taxonomy/Generated/: DimensionIds, PackIds, and one strongly-typed term catalog per
    dimension (Genre/Mood/…/Dance, each with its own <Dim>Code) carrying Code, Canonical, Aliases and
    Description. A drift-gate test keeps the catalogs in step with the runtime SocialDanceVocabulary."""
    dims = manifest.get("core", {}).get("dimensions", [])
    packs = manifest.get("packs", [])
    tax = SRC / "SocialDanceTaggingStandard.Taxonomy" / "Generated"
    src = "data/vocabulary/"

    def simple(cls: str, summary: str, struct: str, ids: list[str], fname: str) -> None:
        rows = list(zip(_dedup([pascal_case(i) for i in ids]), ids))
        body = [header("gen_vocab_docs.py", src),
                "namespace SocialDanceTaggingStandard.Taxonomy;\n\n",
                f"/// <summary>{summary}</summary>\n",
                f"public static class {cls}\n{{\n"]
        body += [f"    public static readonly {struct} {m} = new({cs_string(v)});\n" for m, v in rows]
        body.append("}\n")
        write_cs(tax / fname, "".join(body))

    simple("DimensionIds", "Canonical DimensionId for every core vocabulary dimension (data/vocabulary/manifest.yaml).",
           "DimensionId", dims, "DimensionIds.g.cs")
    simple("PackIds", "Canonical PackId for every dance pack (data/vocabulary/manifest.yaml).",
           "PackId", packs, "PackIds.g.cs")

    n_terms = 0
    for dim in dims:
        record, catalog = DIM_TYPES[dim]
        code_type = f"{record}Code"
        noun = humanize(dim).lower()
        values = load(f"core/{dim}.yaml").get("values") or []
        members = _dedup([pascal_case(v.get("id") or v.get("canonical") or "") for v in values])
        schema = ATTR_SCHEMA.get(dim, [])
        body = _term_types(record, code_type, noun, src, schema)
        body += [f"/// <summary>The generated {record} catalog (data/vocabulary/core/{dim}.yaml), drift-gated\n",
                 '/// against the runtime <see cref="SocialDanceVocabulary"/>.</summary>\n',
                 f"public static class {catalog}\n{{\n"]
        for member, v in zip(members, values):
            body.append(xmldoc(_term_summary(v)))
            body.append(f"    public static readonly {record} {member} = {_term_ctor(v, code_type, schema)};\n")
        body.append(f"\n    /// <summary>All {len(members)} {noun} terms, in catalog order.</summary>\n")
        body.append(f"    public static readonly IReadOnlyList<{record}> All =\n    [\n")
        body += [f"        {m},\n" for m in members]
        body.append("    ];\n\n")
        body += _catalog_resolution_members(record, code_type, members, values)
        body.append("}\n\n")
        body += _value_types(record, code_type, catalog, noun)
        body += _view_type(record, catalog, noun)
        write_cs(tax / f"{record}.g.cs", "".join(body))
        n_terms += len(members)

    # The dances dimension: one Dance type, catalog nested by pack (two packs can share a dance name).
    dance_schema = ATTR_SCHEMA["dances"]
    body = _term_types("Dance", "DanceCode", "dance", src, dance_schema)
    body += ['/// <summary>The generated dance catalog grouped by pack (data/vocabulary/packs/), drift-gated\n',
             '/// against the runtime <see cref="SocialDanceVocabulary"/>.</summary>\n',
             "public static class Dances\n{\n"]
    all_refs: list[str] = []
    for pack in packs:
        values = load(f"packs/{pack}/dances.yaml").get("values") or []
        pcls = pascal_case(pack)
        members = _pack_members(pcls, values)
        body.append(f"    /// <summary>The <c>{pack}</c> pack's dances.</summary>\n")
        body.append(f"    public static class {pcls}\n    {{\n")
        for member, v in zip(members, values):
            body.append(xmldoc(_term_summary(v), indent=8))
            body.append(f"        public static readonly Dance {member} = {_term_ctor(v, 'DanceCode', dance_schema)};\n")
        body.append(f"\n        /// <summary>All {len(members)} {pack} dances, in catalog order.</summary>\n")
        body.append("        public static readonly IReadOnlyList<Dance> All =\n        [\n")
        body += [f"            {m},\n" for m in members]
        body.append("        ];\n    }\n\n")
        all_refs += [f"{pcls}.{m}" for m in members]
        n_terms += len(members)
    body.append("    /// <summary>Every dance across all packs (a dance shared by packs appears once per pack).</summary>\n")
    body.append("    public static readonly IReadOnlyList<Dance> All =\n    [\n")
    body += [f"        {r},\n" for r in all_refs]
    body.append("    ];\n\n")
    body.append("    /// <summary>The generic representative for a dance not in the catalog (null-object term).</summary>\n")
    body.append('    public static readonly Dance Generic = new(new DanceCode(""), "", [], "");\n\n')
    body.append("    /// <summary>Dance terms by stable id (first pack wins on a shared id).</summary>\n")
    body.append("    public static readonly IReadOnlyDictionary<string, Dance> ById =\n")
    body.append("        new Dictionary<string, Dance>(System.StringComparer.OrdinalIgnoreCase)\n        {\n")
    _seen_ids: set[str] = set()
    for pack in packs:
        pcls = pascal_case(pack)
        pvals = load(f"packs/{pack}/dances.yaml").get("values") or []
        pmem = _pack_members(pcls, pvals)
        for member, v in zip(pmem, pvals):
            key = v.get("id") or v.get("canonical") or ""
            if key in _seen_ids:
                continue
            _seen_ids.add(key)
            body.append(f"            [{cs_string(key)}] = {pcls}.{member},\n")
    body.append("        };\n\n")
    body.append("    /// <summary>Project a runtime dance term (e.g. a custom pack term) to a Dance.</summary>\n")
    body.append("    public static Dance FromTerm(VocabularyTerm t) =>\n")
    body.append('        new(new DanceCode(t.Display?.Code ?? ""), t.Canonical, t.Aliases, "");\n')
    body.append("}\n\n")
    body += _value_types("Dance", "DanceCode", "Dances", "dance")
    body += _view_type("Dance", "Dances", "dance")
    write_cs(tax / "Dance.g.cs", "".join(body))

    emit_vocab_views(dims, packs)
    emit_vocab_enums()
    emit_catalog_attribute_drift(dims, packs)
    return len(dims), len(packs), n_terms


# ── Full runtime baseline (compiled C#, replaces the embedded YAML) ──────────────────────────────
# Emit SocialDanceVocabulary.LoadDefault()'s entire data as compiled C# so the baseline ships as code,
# not as embedded resources read+parsed at runtime (AOT/trim-safe, no reflection, no resource lookup).
# YamlDotNet still ships for user OVERLAYS; only the baseline stops being parsed at load. The on-disk
# YAML stays the source of truth: BaselineVocabularyDriftTests re-parses it and gates this file.

_TERM_SKIP = {"id", "canonical", "aliases", "deprecated", "display"}  # carried as dedicated members, not Attributes


def _cs_scalar(v) -> str:
    """A YAML scalar as the runtime sees it: YamlDotNet's untyped reader yields every scalar as a
    string, so we emit one too (bools lower-cased to match; the loader never sees non-string scalars)."""
    if v is None:
        return "null"
    if isinstance(v, bool):
        return cs_string("true" if v else "false")
    return cs_string(str(v))


def _cs_attr(v) -> str:
    """A C# `object?` expression reproducing one attribute value exactly as the YAML loader yields it:
    scalars -> string, sequences -> object?[], mappings -> string-keyed maps (arbitrary nesting)."""
    if isinstance(v, dict):
        inner = ", ".join(f"[{cs_string(str(k))}] = {_cs_attr(val)}" for k, val in v.items())
        base = "new Dictionary<string, object?>(System.StringComparer.Ordinal)"
        return f"{base} {{ {inner} }}" if inner else base
    if isinstance(v, list):
        inner = ", ".join(_cs_attr(x) for x in v)
        return f"new object?[] {{ {inner} }}" if inner else "new object?[] { }"
    return _cs_scalar(v)


def _attrs_expr(v: dict) -> str:
    """The dimension-specific Attributes map for a term (every per-value key except the dedicated ones)."""
    base = "new Dictionary<string, object?>(System.StringComparer.Ordinal)"
    items = [(k, val) for k, val in v.items() if k not in _TERM_SKIP]
    if not items:
        return base
    inner = ", ".join(f"[{cs_string(str(k))}] = {_cs_attr(val)}" for k, val in items)
    return f"{base} {{ {inner} }}"


def _display_expr(v: dict) -> str:
    """The `TermDisplay` initializer (or `null`); empty fields collapse to null, as the loader does."""
    d = v.get("display")
    if not isinstance(d, dict):
        return "null"

    def fld(key: str) -> str:
        val = d.get(key)
        return cs_string(str(val)) if (val is not None and str(val) != "") else "null"

    args = [fld("code"), fld("emoji"), fld("icon"), fld("color")]
    label = fld("label")
    if label != "null":
        args.append(label)
    return "new TermDisplay(" + ", ".join(args) + ")"


def _baseline_term(v: dict, indent: int) -> str:
    """One `new VocabularyTerm(...)` initializer across three lines (id/canonical/aliases/deprecated,
    then Attributes, then Display)."""
    pad = " " * indent
    aliases = "[" + ", ".join(cs_string(a) for a in (v.get("aliases") or [])) + "]"
    deprecated = "true" if v.get("deprecated") else "false"
    return (f"{pad}new VocabularyTerm({cs_string(v.get('id') or '')}, {cs_string(v.get('canonical') or '')}, "
            f"{aliases}, {deprecated},\n"
            f"{pad}    {_attrs_expr(v)},\n"
            f"{pad}    {_display_expr(v)})")


REVIEW_STATUS_CS = {REVIEW_PENDING: "ReviewStatus.ExpertReviewPending"}


def _review_status_cs(token, source: str) -> str:
    """The C# ReviewStatus member for a `validation` token; an absent token is Unflagged."""
    if token is None:
        return "ReviewStatus.Unflagged"
    if token not in REVIEW_STATUS_CS:
        raise SystemExit(f"gen_vocab_docs: {source} validation {token!r} is not a ReviewStatus, "
                         f"add it to REVIEW_STATUS_CS and the enum")
    return REVIEW_STATUS_CS[token]


def _attribute_review_cs(doc: dict, source: str) -> str:
    """The Dimension constructor's attributeReview argument for a core file's `validation:` map, or ""."""
    review = doc.get("validation") or {}
    if not isinstance(review, dict):
        raise SystemExit(f"gen_vocab_docs: {source} validation must map attribute to status")
    if not review:
        return ""
    entries = ", ".join(f"[{cs_string(key)}] = {_review_status_cs(status, source)}" for key, status in review.items())
    return f",\n    new Dictionary<string, ReviewStatus>(System.StringComparer.Ordinal) {{ {entries} }}"


def _grouping_cs(attribute: str, groups: list, labels: dict, source: str) -> str:
    """A `new TermGrouping(...)` expression: the closed, ordered group keys of one term attribute, each with its label."""
    unlabelled = [g for g in groups if g not in labels]
    if unlabelled:
        raise SystemExit(f"gen_vocab_docs: {source} grouping on '{attribute}' has no label for {unlabelled}")
    entries = ", ".join(f"new({cs_string(str(g))}, {cs_string(labels[g])})" for g in groups)
    return f"new TermGrouping({cs_string(attribute)}, [{entries}])"


def _core_grouping_arg(doc: dict, source: str) -> str:
    """The Dimension constructor's grouping argument for the one axis a core file marks `grouping: true`, or ""."""
    marked = [axis for axis in doc.get("axes") or [] if axis.get("grouping")]
    if len(marked) > 1:
        raise SystemExit(f"gen_vocab_docs: {source} marks {len(marked)} axes as grouping; a dimension has one")
    if not marked:
        return ""
    axis = marked[0]
    return f",\n    grouping: {_grouping_cs(axis['name'], axis.get('values') or [], axis.get('labels') or {}, source)}"


def emit_baseline_vocabulary(manifest: dict) -> int:
    """Emit Generated/BaselineVocabulary.g.cs, the entire runtime vocabulary as compiled C#."""
    dims = manifest.get("core", {}).get("dimensions", [])
    packs = manifest.get("packs", [])
    tax = SRC / "SocialDanceTaggingStandard.Taxonomy" / "Generated"
    n_terms = 0

    body = [header("gen_vocab_docs.py", "data/vocabulary/"),
            "using System.Collections.Generic;\n\n",
            "namespace SocialDanceTaggingStandard.Taxonomy;\n\n",
            "/// <summary>The SDTS baseline vocabulary as compiled C#: the data behind\n",
            '/// <see cref="SocialDanceVocabulary.LoadDefault()"/>, so the baseline ships as code rather than\n',
            "/// embedded YAML (AOT/trim-safe, no resource lookup). Drift-gated against data/vocabulary/ by\n",
            "/// BaselineVocabularyDriftTests.</summary>\n",
            "internal static class BaselineVocabulary\n{\n",
            "    /// <summary>The baseline vocabulary (core music dimensions + dance packs).</summary>\n",
            "    public static SocialDanceVocabulary Build() => new(\n",
            f"        {cs_string(manifest.get('vocabulary_version') or '')},\n",
            "        new Dictionary<DimensionId, Dimension>\n        {\n"]
    for dim in dims:
        record = DIM_TYPES[dim][0]
        body.append(f"            [DimensionIds.{record}] = Build{record}(),\n")
    body.append("        },\n")
    body.append("        new Dictionary<PackId, DancePack>\n        {\n")
    for pack in packs:
        body.append(f"            [PackIds.{pascal_case(pack)}] = Build{pascal_case(pack)}(),\n")
    body.append("        });\n\n")

    for dim in dims:
        record = DIM_TYPES[dim][0]
        doc = load(f"core/{dim}.yaml")
        values = doc.get("values") or []
        n_terms += len(values)
        body.append(f"    private static Dimension Build{record}() => new(DimensionIds.{record}, \"core\",\n    [\n")
        body.append(",\n".join(_baseline_term(v, 8) for v in values))
        source = f"core/{dim}.yaml"
        body.append(f"\n    ]{_attribute_review_cs(doc, source)}{_core_grouping_arg(doc, source)});\n\n")

    for pack in packs:
        meta = load(f"packs/{pack}/pack.yaml")
        values = load(f"packs/{pack}/dances.yaml").get("values") or []
        n_terms += len(values)
        method = pascal_case(pack)
        families = "[" + ", ".join(cs_string(f) for f in (meta.get("families") or [])) + "]"
        body.append(f"    private static DancePack Build{method}() => new(PackIds.{method},\n")
        body.append(f"        {cs_string(meta.get('display_name') or '')}, {cs_string(meta.get('description') or '')},\n")
        body.append(f"        {families},\n")
        body.append('        new Dimension(SocialDanceVocabulary.DancesDimension, "pack",\n        [\n')
        body.append(",\n".join(_baseline_term(v, 12) for v in values))
        grouping = _grouping_cs("family", meta.get("families") or [], meta.get("family_labels") or {},
                                f"packs/{pack}/pack.yaml")
        body.append(f"\n        ],\n        grouping: {grouping}), "
                    f"{_review_status_cs(meta.get('validation'), f'packs/{pack}/pack.yaml')});\n\n")

    body.append("}\n")
    write_cs(tax / "BaselineVocabulary.g.cs", "".join(body))
    return n_terms


def emit_selection_rules() -> int:
    """Emit Generated/BaselineSelectionRules.g.cs: selection_rules.yaml, with the core rhythmic feels of each dance."""
    rules = load("selection_rules.yaml")["rules"]
    feel_ids = {v["canonical"]: v["id"] for v in load("core/rhythmic_feel.yaml")["values"]}
    core_feels = {dance: [feel for feel, scene in feel_scenes().items() if dance in (scene.get("anchors") or [])]
                  for dance in rules}

    def fields(names: list) -> str:
        return "[" + ", ".join(f"FieldIds.{pascal_case(n)}" for n in names) + "]"

    def strings(values: list) -> str:
        return "[" + ", ".join(cs_string(v) for v in values) + "]"

    body = [header("gen_vocab_docs.py", "data/vocabulary/"),
            "using System.Collections.Frozen;\nusing System.Collections.Generic;\n\n",
            "namespace SocialDanceTaggingStandard.Taxonomy.Selection;\n\n",
            "/// <summary>The selection rules of the baseline (data/vocabulary/selection_rules.yaml), by dance id.</summary>\n",
            "internal static class BaselineSelectionRules\n{\n",
            "    public static readonly FrozenDictionary<string, SelectionRule> ByDance = new Dictionary<string, SelectionRule>\n",
            "    {\n"]
    for dance, rule in rules.items():
        decides = ", ".join(fields([entry] if isinstance(entry, str) else entry["first_of"]) for entry in rule["decides"])
        ruled_out = [feel_ids[name] for name in (rule.get("rules_out") or {}).get("rhythmic_feel", [])]
        body.append(f"        [{cs_string(dance)}] = new([{decides}], {fields(rule.get('helps') or [])}, "
                    f"{strings(core_feels[dance])}, {strings(ruled_out)}),\n")
    body.append("    }.ToFrozenDictionary(System.StringComparer.Ordinal);\n}\n")
    write_cs(SRC / "SocialDanceTaggingStandard.Taxonomy" / "Generated" / "BaselineSelectionRules.g.cs", "".join(body))
    return len(rules)


# ── Typed per-term attributes (Phase D) ──────────────────────────────────────────────────────────
# Each dimension's attributes become typed members on its catalog record, generated from the SAME YAML
# as the runtime bag and drift-gated against it (CatalogAttributeDrift). WHICH key maps to which
# type/enum is generator config (like DIM_TYPES); the VALUES come wholly from YAML.

# enum name -> ordered [(member, token)]. token is the YAML scalar, stringified; the set is asserted
# against the data at generation time (a new catalog value fails loudly instead of dropping silently).
# Enum'd only where the axis is a CLEAN, closed set in the actual data. Deliberately NOT enums (kept as
# typed string/int): genre `family` (21 inconsistent values, rnb vs r-and-b, electro vs electronic, misc),
# `meter` (carries the meta-value "varies"), `pulse` (data is purely 2/3/4 → int). The data, not the
# aspirational axis declaration, decides, see ENUM key dump in the Phase D work.
ENUM_DEFS = {
    "DanceRelevance": [("High", "high"), ("Medium", "medium"), ("Low", "low"), ("None", "none")],
    "Subdivision": [("Straight", "straight"), ("Triplet", "triplet"), ("BassFeel", "bass-feel"), ("Mixed", "mixed")],
    "Accent": [("OnBeat", "on-beat"), ("OffBeat", "off-beat"), ("Backbeat", "backbeat"), ("Clave", "clave"), ("None", "none")],
    "EnsembleSize": [("Solo", "solo"), ("Duo", "duo"), ("Trio", "trio"), ("Small", "small"), ("Medium", "medium"), ("Large", "large")],
    "InstrumentScope": [("Specific", "specific"), ("Generic", "generic")],
    "ThemeCategory": [("Seasonal", "seasonal"), ("Event", "event"), ("Context", "context")],
    "DanceTradition": [("ArgentineTango", "argentine-tango"), ("BallroomInternationalLatin", "ballroom-international-latin"),
                       ("BallroomInternationalStandard", "ballroom-international-standard"), ("BluesVernacular", "blues-vernacular"),
                       ("CarolinaShag", "carolina-shag"), ("EarlySocial", "early-social"), ("StreetLatin", "street-latin"),
                       ("SwingVernacular", "swing-vernacular"), ("WestCoastSwing", "west-coast-swing"),
                       ("Disco", "disco"), ("CountryWestern", "country-western")],
}

# ordinal 1..N axis levels (a data/vocabulary/ axis declared with `range: [lo, hi]` instead of `values`):
# a typed int wrapper, its own type so an EnergyLevel is never assignable where a ValenceLevel is expected
# (guideline 1). Range is enforced at generation time: a value outside [lo, hi] fails loudly. The stored
# value is the raw 1..N number; 3×3 / 5×5 grids are non-normative CONSUMER discretisations, not in the type.
# name -> (dimension, yaml_axis); the range and orientation come from that axis in core/<dimension>.yaml.
LEVEL_AXES = {
    "EnergyLevel": ("mood", "energy"),
    "ValenceLevel": ("mood", "valence"),
}


@functools.cache
def level_def(name: str) -> tuple[int, int, str, str]:
    """(lo, hi, axis, orientation) of a level type, read from the `range` axis that declares it."""
    dim, axis = LEVEL_AXES[name]
    declared = next((a for a in load(f"core/{dim}.yaml").get("axes") or [] if a.get("name") == axis), None)
    if declared is None or len(declared.get("range") or []) != 2:
        raise SystemExit(f"gen_vocab_docs: core/{dim}.yaml declares no `range: [lo, hi]` axis '{axis}' for {name}")
    lo, hi = (int(x) for x in declared["range"])
    return lo, hi, axis, str(declared.get("orientation", ""))

# dimension -> [(yaml_key, cs_property, kind)]; kind: str|int|double|list|bpm|audio|enum:<Name>|level:<Name>.
ATTR_SCHEMA = {
    "genre": [("parent", "Parent", "str"), ("family", "Family", "str"),
              ("era_start", "EraStart", "int"), ("era_end", "EraEnd", "int"),
              ("dance_relevance", "DanceRelevance", "enum:DanceRelevance"),
              ("typical_rhythmic_feels", "TypicalRhythmicFeels", "list"),
              ("typical_song_forms", "TypicalSongForms", "list"), ("bpm_range", "BpmRange", "bpm"),
              ("source", "Source", "str")],
    "mood": [("energy", "Energy", "level:EnergyLevel"), ("valence", "Valence", "level:ValenceLevel"),
             ("tags", "Tags", "list"), ("source", "Source", "str")],
    "rhythmic_feel": [("cluster", "Cluster", "str"), ("dsl_key", "DslKey", "str"), ("pulse", "Pulse", "int"),
                      ("subdivision", "Subdivision", "enum:Subdivision"), ("accent", "Accent", "enum:Accent"),
                      ("tier", "Tier", "int"), ("bpm_range", "BpmRange", "bpm"), ("audio", "Audio", "audio"),
                      ("source", "Source", "str")],
    "vocality": [("parent", "Parent", "str"), ("examples", "Examples", "list")],
    "lead_vocal": [("examples", "Examples", "list")],
    "instrumentation": [("size", "Size", "enum:EnsembleSize"), ("typical_genres", "TypicalGenres", "list")],
    "instrument": [("tier", "Scope", "enum:InstrumentScope"), ("parent", "Parent", "str"),
                       ("typical_examples", "TypicalExamples", "list"),
                       ("lead_capable", "LeadCapable", "bool")],
    "recording_context": [("musicbrainz_type", "MusicbrainzType", "str"), ("examples", "Examples", "list")],
    "recording_quality_era": [("era_start", "EraStart", "int"), ("era_end", "EraEnd", "int"),
                              ("technology", "Technology", "str"), ("frequency_range", "FrequencyRange", "str"),
                              ("character", "Character", "str")],
    "theme": [("category", "Category", "enum:ThemeCategory")],
    "song_form": [("dsl_key", "DslKey", "str"), ("bars", "Bars", "int"), ("pattern", "Pattern", "str"),
                  ("meter", "Meter", "str"), ("tier", "Tier", "int"),
                  ("typical_genres", "TypicalGenres", "list"), ("typical_share", "TypicalShare", "double")],
    "credit_role": [],  # flat SDTS-authored TIPL role vocabulary, no typed attributes
    "routine": [("typical_dances", "TypicalDances", "list")],  # no tempo: the tagged recording carries its own
    "dances": [("tradition", "Tradition", "enum:DanceTradition"), ("family", "Family", "str"),
               ("parent", "Parent", "str"),
               (("tempo_min", "tempo_max"), "Tempo", "tempo"),  # one tempo band, like genre/feel BpmRange
               (("tempo_wide_min", "tempo_wide_max"), "TempoWide", "tempo"),
               ("typical_genres", "TypicalGenres", "list"), ("meter", "Meter", "str"),
               ("disambiguation", "Disambiguation", "str"), ("tempo_note", "TempoNote", "str"),
               ("replaced_by", "ReplacedBy", "str")],
}

_SCALAR_CS = {"str": "string?", "int": "int?", "double": "double?", "bool": "bool?",
              "list": "IReadOnlyList<string>", "bpm": "BpmRange?", "audio": "TermAudio?", "tempo": "BpmRange?"}


def _enum_member(enum: str, token) -> str:
    tok = str(token)
    for member, t in ENUM_DEFS[enum]:
        if t == tok:
            return member
    raise SystemExit(f"gen_vocab_docs: value {token!r} not in enum {enum}, add it to ENUM_DEFS")


def _attr_cs_type(kind: str) -> str:
    if kind.startswith("enum:"):
        return f"{kind[5:]}?"
    if kind.startswith("level:"):
        return f"{kind[6:]}?"
    return _SCALAR_CS[kind]


def _attr_value_expr(kind: str, v) -> str:
    if kind.startswith("enum:"):
        return f"{kind[5:]}.{_enum_member(kind[5:], v)}"
    if kind.startswith("level:"):
        name = kind[6:]
        iv, (lo, hi, *_rest) = int(v), level_def(name)
        if not lo <= iv <= hi:
            raise SystemExit(f"gen_vocab_docs: {name} value {v!r} out of range {lo}..{hi}")
        return f"new {name}({iv})"
    if kind == "bool":
        return "true" if v else "false"
    if kind == "int":
        return str(int(v))
    if kind == "double":
        s = str(float(v))
        if "e" in s or "E" in s:  # the drift gate compares ToString(Invariant); an exponent would diverge
            raise SystemExit(f"gen_vocab_docs: double {v!r} emits exponent notation {s!r}, add a fixed-format path")
        return s
    if kind == "list":
        return "[" + ", ".join(cs_string(str(x)) for x in v) + "]"
    if kind == "bpm":
        return f"new BpmRange({int(v[0])}, {int(v[1])})"
    if kind == "audio":
        def fld(k):
            val = v.get(k)
            return cs_string(str(val)) if (val is not None and str(val) != "") else "null"
        return f"new TermAudio({fld('clip')}, {fld('youtube')}, {fld('youtube_label')})"
    return cs_string(str(v))


def _attr_initializer(v: dict, schema: list) -> str:
    """The `{ Prop = expr, … }` object-initializer for the typed attributes a value actually carries."""
    parts = []
    for key, prop, kind in schema:
        if kind == "tempo":  # a paired (min, max) -> one BpmRange
            lo, hi = v.get(key[0]), v.get(key[1])
            if lo is not None and hi is not None:
                parts.append(f"{prop} = new BpmRange({int(lo)}, {int(hi)})")
            continue
        val = v.get(key)
        if val is None or (kind == "list" and not val):
            continue
        parts.append(f"{prop} = {_attr_value_expr(kind, val)}")
    return (" { " + ", ".join(parts) + " }") if parts else ""


def _attr_members(schema: list) -> list[str]:
    """The init-only typed attribute members for a dimension's catalog record."""
    out = []
    for key, prop, kind in schema:
        t = _attr_cs_type(kind)
        default = " = [];" if kind == "list" else ""
        key_doc = "/".join(key) if isinstance(key, tuple) else key
        out.append(f"    /// <summary>The <c>{key_doc}</c> attribute (data/vocabulary/), or its default.</summary>\n")
        out.append(f"    public {t} {prop} {{ get; init; }}{default}\n")
    return out


def emit_vocab_enums() -> int:
    """Generate Generated/VocabularyEnums.g.cs: the closed categorical axes as enums, each with a
    ToToken()/Parse() round-trip to its YAML token (the enum MEMBERS come from ENUM_DEFS, validated
    against the data; the per-term value still comes wholly from YAML)."""
    tax = SRC / "SocialDanceTaggingStandard.Taxonomy" / "Generated"
    body = [header("gen_vocab_docs.py", "data/vocabulary/"),
            "namespace SocialDanceTaggingStandard.Taxonomy;\n\n"]
    for enum, members in ENUM_DEFS.items():
        body.append(f"/// <summary>The closed <c>{enum}</c> axis (data/vocabulary/); see {enum}Tokens for the\n")
        body.append("/// YAML token round-trip. Its own type so axis values never mix (CLAUDE.md guideline 1).</summary>\n")
        body.append(f"public enum {enum}\n{{\n")
        body += [f"    /// <summary><c>{tok}</c></summary>\n    {m},\n" for m, tok in members]
        body.append("}\n\n")
        body.append(f"/// <summary>YAML-token round-trip for <see cref=\"{enum}\"/>.</summary>\n")
        body.append(f"public static class {enum}Tokens\n{{\n")
        body.append(f"    /// <summary>The canonical YAML token for an <see cref=\"{enum}\"/> value.</summary>\n")
        body.append(f"    public static string ToToken(this {enum} value) => value switch\n    {{\n")
        body += [f"        {enum}.{m} => {cs_string(tok)},\n" for m, tok in members]
        body.append("        _ => throw new System.ArgumentOutOfRangeException(nameof(value)),\n    };\n\n")
        body.append(f"    /// <summary>Parse a YAML token to its <see cref=\"{enum}\"/>, or null if unknown.</summary>\n")
        body.append(f"    public static {enum}? Parse(string? token) => token switch\n    {{\n")
        body += [f"        {cs_string(tok)} => {enum}.{m},\n" for m, tok in members]
        body.append("        _ => null,\n    };\n}\n\n")
    for name in LEVEL_AXES:
        lo, hi, axis, orientation = level_def(name)
        body.append(f"/// <summary>An ordinal <c>{axis}</c> level {lo}–{hi} (data/vocabulary/), {xml_escape(orientation)}. Its own\n")
        body.append(f"/// type so a {name} is never assignable where another axis level is expected (CLAUDE.md guideline 1).</summary>\n")
        body.append(f"public readonly record struct {name}(int Value) : System.IComparable<{name}>\n{{\n")
        body.append("    /// <summary>Ordinal comparison by <see cref=\"Value\"/>.</summary>\n")
        body.append(f"    public int CompareTo({name} other) => Value.CompareTo(other.Value);\n")
        body.append("    /// <summary>The raw ordinal as a string, e.g. <c>\"8\"</c>.</summary>\n")
        body.append("    public override string ToString() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);\n")
        body.append("}\n\n")
    write_cs(tax / "VocabularyEnums.g.cs", "".join(body))
    return len(ENUM_DEFS) + len(LEVEL_AXES)


def _drift_checks(schema: list) -> list[str]:
    """The per-attribute drift comparisons for one dimension's Check method body."""
    out = []
    for key, prop, kind in schema:
        if kind == "tempo":  # one BpmRange projected back to the two bag scalars
            out.append(f"        foreach (var m in Scalar(t, {cs_string(key[0])}, c.{prop}?.Min.ToString())) yield return m;\n")
            out.append(f"        foreach (var m in Scalar(t, {cs_string(key[1])}, c.{prop}?.Max.ToString())) yield return m;\n")
            continue
        k = cs_string(key)
        if kind.startswith("enum:"):
            out.append(f"        foreach (var m in Scalar(t, {k}, c.{prop}?.ToToken())) yield return m;\n")
        elif kind.startswith("level:"):
            out.append(f"        foreach (var m in Scalar(t, {k}, c.{prop}?.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))) yield return m;\n")
        elif kind == "int":
            out.append(f"        foreach (var m in Scalar(t, {k}, c.{prop}?.ToString())) yield return m;\n")
        elif kind == "double":
            out.append(f"        foreach (var m in Scalar(t, {k}, c.{prop}?.ToString(System.Globalization.CultureInfo.InvariantCulture))) yield return m;\n")
        elif kind == "str":
            out.append(f"        foreach (var m in Scalar(t, {k}, c.{prop})) yield return m;\n")
        elif kind == "bool":  # runtime bag stores the YAML bool lower-cased; match it (bool.ToString() is "True")
            out.append(f"        foreach (var m in Scalar(t, {k}, c.{prop} is null ? null : (c.{prop}.Value ? \"true\" : \"false\"))) yield return m;\n")
        elif kind == "list":
            out.append(f"        foreach (var m in List(t, {k}, c.{prop})) yield return m;\n")
        elif kind == "bpm":
            out.append(f"        foreach (var m in Bpm(t, {k}, c.{prop})) yield return m;\n")
        elif kind == "audio":
            out.append(f"        foreach (var m in Audio(t, {k}, c.{prop})) yield return m;\n")
    known = []  # description stays in the bag, typed as Description; a paired tempo covers both bag keys
    for key, _prop, _kind in schema:
        known.extend(key if isinstance(key, tuple) else [key])
    known.append("description")
    out.append("        foreach (var m in Unexpected(t, new HashSet<string> { "
               + ", ".join(cs_string(k) for k in known) + " })) yield return m;\n")
    return out


def emit_catalog_attribute_drift(dims: list, packs: list) -> None:
    """Generate Generated/CatalogAttributeDrift.g.cs: per-dimension Check(record, runtimeTerm) that
    projects the typed catalog attributes back to their YAML token and yields any mismatch against the
    runtime VocabularyTerm.Attributes bag. The drift-gate test asserts every Check yields nothing."""
    tax = SRC / "SocialDanceTaggingStandard.Taxonomy" / "Generated"
    body = [header("gen_vocab_docs.py", "data/vocabulary/"),
            "using System;\nusing System.Collections;\nusing System.Collections.Generic;\nusing System.Linq;\n\n",
            "namespace SocialDanceTaggingStandard.Taxonomy;\n\n",
            "/// <summary>Drift-gate helper: projects each typed catalog attribute back to its YAML token and\n",
            "/// compares it to the runtime <see cref=\"VocabularyTerm.Attributes\"/> bag. A generator bug in the\n",
            "/// typed catalog surfaces as a non-empty mismatch list. Consumed by the catalog drift-gate test.</summary>\n",
            "public static class CatalogAttributeDrift\n{\n"]
    # shared comparison helpers (generated boilerplate; the runtime bag is string scalars + object?[] + maps)
    body.append("""    private static IEnumerable<string> Scalar(VocabularyTerm t, string key, string? expected)
    {
        // A present-but-null bag value and an absent key both mean "no value": Convert.ToString(null)
        // would otherwise yield "" and spuriously differ from the catalog's null.
        var actual = t.Attributes.TryGetValue(key, out var v) && v is not null ? Convert.ToString(v) : null;
        if (!string.Equals(actual, expected, StringComparison.Ordinal))
            yield return $"{t.Id}.{key}: catalog='{expected ?? "<null>"}' runtime='{actual ?? "<null>"}'";
    }

    private static IEnumerable<string> List(VocabularyTerm t, string key, IReadOnlyList<string> expected)
    {
        var actual = t.Attributes.TryGetValue(key, out var v) && v is IEnumerable e and not string
            ? e.Cast<object?>().Select(x => Convert.ToString(x) ?? "").ToList()
            : new List<string>();
        if (!actual.SequenceEqual(expected, StringComparer.Ordinal))
            yield return $"{t.Id}.{key}: catalog=[{string.Join(",", expected)}] runtime=[{string.Join(",", actual)}]";
    }

    private static IEnumerable<string> Bpm(VocabularyTerm t, string key, BpmRange? expected)
    {
        var exp = expected is { } b ? $"{b.Min},{b.Max}" : null;
        var act = t.Attributes.TryGetValue(key, out var v) && v is IEnumerable e and not string
            ? string.Join(",", e.Cast<object?>().Select(x => Convert.ToString(x)))
            : null;
        if (!string.Equals(exp, act, StringComparison.Ordinal))
            yield return $"{t.Id}.{key}: catalog='{exp ?? "<null>"}' runtime='{act ?? "<null>"}'";
    }

    private static IEnumerable<string> Audio(VocabularyTerm t, string key, TermAudio? expected)
    {
        var bag = t.Attributes.TryGetValue(key, out var v) && v is IDictionary d ? d : null;
        string? Get(string k)
        {
            if (bag is null) return null;
            foreach (var dk in bag.Keys)
                if (Convert.ToString(dk) == k) return Convert.ToString(bag[dk]);
            return null;
        }
        if (bag is null != (expected is null)
            || (expected is { } a && (Get("clip") != a.Clip || Get("youtube") != a.Youtube || Get("youtube_label") != a.YoutubeLabel)))
            yield return $"{t.Id}.{key}: audio mismatch";
    }

    // Completeness: every runtime bag attribute must be represented by a typed catalog member, so a new
    // YAML attribute can't be silently dropped from the typed surface.
    private static IEnumerable<string> Unexpected(VocabularyTerm t, HashSet<string> known)
    {
        foreach (var key in t.Attributes.Keys)
            if (!known.Contains(key))
                yield return $"{t.Id}.{key}: runtime attribute has no typed catalog member (add it to ATTR_SCHEMA)";
    }

""")
    for dim in dims:
        record = DIM_TYPES[dim][0]
        body.append(f"    /// <summary>Drift-check one {record} catalog term against its runtime term.</summary>\n")
        body.append(f"    public static IEnumerable<string> Check(this {record} c, VocabularyTerm t)\n    {{\n")
        body += _drift_checks(ATTR_SCHEMA.get(dim, []))
        body.append("    }\n\n")
    body.append("    /// <summary>Drift-check one Dance catalog term against its runtime term.</summary>\n")
    body.append("    public static IEnumerable<string> Check(this Dance c, VocabularyTerm t)\n    {\n")
    body += _drift_checks(ATTR_SCHEMA.get("dances", []))
    body.append("    }\n")
    body.append("}\n")
    write_cs(tax / "CatalogAttributeDrift.g.cs", "".join(body))


def write_page(name: str, page: str) -> None:
    """Writes a page of the vocabulary browser. The page is written for the top folder, so in a deeper one its links go up."""
    path = OUT / name
    path.parent.mkdir(parents=True, exist_ok=True)
    up = "../" * name.count("/")
    page = re.sub(r'(\]\(|(?:href|src)=")(?![a-z]+:|#|/)', lambda link: link[1] + up, page)
    path.write_text(page, encoding="utf-8", newline="\n")


def main() -> None:
    manifest = load("manifest.yaml")
    if OUT.exists():
        shutil.rmtree(OUT)
    OUT.mkdir(parents=True, exist_ok=True)
    write_page("README.md", index_page(manifest))
    write_page(dimension_file("dances"), dances_index_page(manifest))
    for pack_name in manifest.get("packs", []):
        write_page(pack_file(pack_name), dance_pack_page(pack_name))
    for dim in listed_dimensions(manifest):
        doc = load(f"core/{dim}.yaml")
        if dim == "genre":
            write_page(dimension_file(dim), genre_index_page(doc["values"]))
            for page in genre_pages():
                write_page(f"genre/{page.page}.md", genre_group_page(page, doc["values"]))
        elif dim == "instrumentation":
            write_page(dimension_file(dim), line_up_index_page(doc["values"]))
            for page in line_up_pages():
                write_page(f"instrumentation/{page.page}.md", line_up_group_page(page, doc["values"]))
        else:
            write_page(dimension_file(dim), dimension_page(dim, doc))
    nd, npk, nc = emit_vocab_ids(manifest)
    print(f"Wrote typed vocab ids: DimensionIds ({nd}), PackIds ({npk}), term catalogs ({nc} terms)")
    nb = emit_baseline_vocabulary(manifest)
    print(f"Wrote compiled baseline vocabulary: BaselineVocabulary.g.cs ({nb} terms)")
    print(f"Wrote compiled selection rules: BaselineSelectionRules.g.cs ({emit_selection_rules()} dances)")
    print(f"Wrote the graph of connected tags ({write_relations()} connections)")
    print(f"Wrote vocabulary browser to {OUT.relative_to(ROOT)} "
          f"({len(manifest.get('packs', []))} packs, "
          f"{len(manifest.get('core', {}).get('dimensions', []))} dimensions)")


if __name__ == "__main__":
    main()

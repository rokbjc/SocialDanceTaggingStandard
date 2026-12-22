"""Reading data/vocabulary/ and linking to its values, shared by the documentation generators."""
from __future__ import annotations

import functools
import html
import pathlib
import re
import unicodedata

import yaml

VOCAB = pathlib.Path(__file__).resolve().parent.parent / "data" / "vocabulary"


def load(rel: str) -> dict:
    return yaml.safe_load((VOCAB / rel).read_text(encoding="utf-8")) or {}


def slug(name: str) -> str:
    plain = unicodedata.normalize("NFKD", name).encode("ascii", "ignore").decode()
    return re.sub(r"[^a-z0-9]+", "-", plain.lower()).strip("-")


def link(text: str, target: str, tooltip: str) -> str:
    title = html.escape(" ".join(tooltip.split())).replace("|", "&#124;")
    return f'[{text}]({target} "{title}")'


def is_current_dance(value: dict) -> bool:
    """A dance with steps of its own that is not deprecated; each of them has a page in docs/model/dances/."""
    return bool(value.get("family")) and not value.get("deprecated")


@functools.cache
def page_pack(pack: str) -> str:
    """The pack whose page shows this pack: a pack whose dances all have their parent in one other pack joins that one."""
    packs = {name: load(f"packs/{name}/dances.yaml")["values"] for name in load("manifest.yaml")["packs"]}
    home = {v["id"]: name for name, values in packs.items() for v in values}
    parents = {home.get(v.get("parent")) for v in packs[pack]}
    return next(iter(parents)) or pack if len(parents) == 1 else pack


def guest_packs(pack: str) -> list[str]:
    """The packs that the page of this pack shows besides its own dances."""
    return [name for name in load("manifest.yaml")["packs"] if name != pack and page_pack(name) == pack]


@functools.cache
def value_groups(dimension: str) -> list[tuple[str, list[dict]]]:
    """The current values of a dimension under the label of their group; one group without a label if it has none."""
    if dimension == "dances":
        return [(load(f"packs/{pack}/pack.yaml")["display_name"],
                 [v for shown in (pack, *guest_packs(pack)) for v in load(f"packs/{shown}/dances.yaml")["values"]
                  if is_current_dance(v)])
                for pack in load("manifest.yaml")["packs"] if page_pack(pack) == pack]
    doc = load(f"core/{dimension}.yaml")
    current = [v for v in doc["values"] if not v.get("deprecated")]
    axis = next((a for a in doc.get("axes", []) if a.get("grouping")), None)
    if axis is None:
        return [("", current)]
    groups = [(label, [v for v in current if v.get(axis["name"]) == key]) for key, label in axis["labels"].items()]
    return [(label, values) for label, values in groups if values]


def value_page(dimension: str, value: dict) -> str:
    """The place that explains a value, relative to docs/model/."""
    if dimension == "dances":
        return f"dances/{slug(value['canonical'])}.md"
    if dimension == "rhythmic_feel":
        return f"feels/{slug(value['canonical'])}.md"
    return f"vocabulary/{dimension}.md#{slug(value['canonical'])}"


def dimension_file(dimension: str) -> str:
    """The page of a dimension under vocabulary/. A menu section opens its page only when the file is an index."""
    return f"{dimension}/index.md" if dimension in ("dances", "rhythmic_feel") else f"{dimension}.md"


def pack_file(pack: str) -> str:
    """The page of a dance pack under vocabulary/."""
    return f"dances/{pack}/index.md"

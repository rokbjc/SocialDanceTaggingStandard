"""Reading data/vocabulary/ and linking to its values, shared by the documentation generators."""
from __future__ import annotations

import functools
import html
import pathlib
import re
import sys
import unicodedata
from typing import NamedTuple

import yaml

VOCAB = pathlib.Path(__file__).resolve().parent.parent / "data" / "vocabulary"
GENRE_PAGES = VOCAB.parent / "genre-pages.yaml"
LINE_UP_PAGES = VOCAB.parent / "line-up-pages.yaml"


class GenrePage(NamedTuple):
    page: str
    title: str
    families: list[str]


class LineUpPage(NamedTuple):
    page: str
    title: str
    line_ups: list[str]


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
def value_groups(dimension: str) -> list[tuple[str, list[dict]]]:
    """The current values of a dimension under the label of their group; one group without a label if it has none."""
    if dimension == "dances":
        return [(load(f"packs/{pack}/pack.yaml")["display_name"],
                 [v for v in load(f"packs/{pack}/dances.yaml")["values"] if is_current_dance(v)])
                for pack in load("manifest.yaml")["packs"]]
    doc = load(f"core/{dimension}.yaml")
    current = [v for v in doc["values"] if not v.get("deprecated")]
    axis = next((a for a in doc.get("axes", []) if a.get("grouping")), None)
    if axis is None:
        return [("", current)]
    groups = [(label, [v for v in current if v.get(axis["name"]) == key]) for key, label in axis["labels"].items()]
    return [(label, values) for label, values in groups if values]


def _require_each_once(listed: list[str], expected: set[str], file: str) -> None:
    twice = {name for name in listed if listed.count(name) > 1}
    if wrong := twice | (set(listed) ^ expected):
        sys.exit(f"{file}: unknown, missing or repeated: {', '.join(sorted(wrong))}")


@functools.cache
def genre_pages() -> list[GenrePage]:
    pages = [GenrePage(**entry) for entry in yaml.safe_load(GENRE_PAGES.read_text(encoding="utf-8"))]
    _require_each_once([family for page in pages for family in page.families],
                       {genre["family"] for genre in load("core/genre.yaml")["values"]}, GENRE_PAGES.name)
    return pages


def genre_page(genre: dict) -> GenrePage:
    return next(page for page in genre_pages() if genre["family"] in page.families)


@functools.cache
def line_up_pages() -> list[LineUpPage]:
    pages = [LineUpPage(**entry) for entry in yaml.safe_load(LINE_UP_PAGES.read_text(encoding="utf-8"))["pages"]]
    _require_each_once([line_up for page in pages for line_up in page.line_ups],
                       {v["canonical"] for v in load("core/instrumentation.yaml")["values"]}, LINE_UP_PAGES.name)
    return pages


def line_up_page(line_up: dict) -> LineUpPage:
    return next(page for page in line_up_pages() if line_up["canonical"] in page.line_ups)


def value_page(dimension: str, value: dict) -> str:
    """The place that explains a value, relative to docs/model/."""
    if dimension == "dances":
        return f"dances/{slug(value['canonical'])}.md"
    if dimension == "rhythmic_feel":
        return f"feels/{slug(value['canonical'])}.md"
    if dimension == "genre":
        return f"vocabulary/genre/{genre_page(value).page}.md#{slug(value['canonical'])}"
    if dimension == "instrumentation":
        return f"vocabulary/instrumentation/{line_up_page(value).page}.md#{slug(value['canonical'])}"
    return f"vocabulary/{dimension}.md#{slug(value['canonical'])}"


def dimension_file(dimension: str) -> str:
    """The page of a dimension under vocabulary/. A menu section opens its page only when the file is an index."""
    with_index = ("dances", "genre", "instrumentation", "rhythmic_feel")
    return f"{dimension}/index.md" if dimension in with_index else f"{dimension}.md"


def pack_file(pack: str) -> str:
    """The page of a dance pack under vocabulary/."""
    return f"dances/{pack}/index.md"

"""How the values of the vocabulary are connected: the data of the graph on their pages (docs/javascripts/sdts-graph.js).
Every connection comes from a file under data/; this module adds none of its own."""
from __future__ import annotations

import functools
import json
from pathlib import Path
from typing import NamedTuple

import yaml
from _contests import is_estimate
from _origins import kind_of, origins
from _vocabulary import load, value_groups, value_page

ROOT = Path(__file__).resolve().parent.parent
RELATIONS = ROOT / "docs" / "javascripts" / "sdts-relations.json"
DIMENSIONS = ("dances", "genre", "rhythmic_feel", "song_form", "instrumentation", "instrument")
ORIGIN_DIMENSIONS = {"dance": "dances", "genre": "genre"}


class Tag(NamedTuple):
    dimension: str
    name: str


class Reason(NamedTuple):
    """Why two tags are connected. An arrow starts at `source`; None means that neither comes from the other."""
    sentence: str
    source: Tag | None


class Connections:
    """Two tags -> kind of connection -> its reason. A pair keeps the first reason of each kind."""

    def __init__(self, known: dict[Tag, dict]) -> None:
        self._known = known
        self.pairs: dict[tuple[Tag, Tag], dict[str, Reason]] = {}

    def add(self, one: Tag, other: Tag, kind: str, sentence: str, source: Tag | None = None) -> None:
        """A deprecated value or a group of dances has no page, so it is left out."""
        if one != other and one in self._known and other in self._known:
            pair = (one, other) if one < other else (other, one)
            self.pairs.setdefault(pair, {}).setdefault(kind, Reason(sentence, source))


def facts(dimension: str, value: dict) -> str:
    """The few properties that define a value, for the second line of the tag in the middle."""
    out = []
    if "tempo_min" in value:
        about = "about " if is_estimate(value) else ""
        contest = " in contests" if value["tradition"].startswith("ballroom-") else ""
        out.append(f"{about}{value['tempo_min']}–{value['tempo_max']} BPM{contest}")
    if tempo := value.get("bpm_range"):
        out.append(f"{tempo[0]}–{tempo[1]} BPM")
    if start := value.get("era_start"):
        out.append(f"{start}–{value['era_end']}" if value.get("era_end") else f"since {start}")
    match dimension:
        case "dances" if "meter" in value:
            out.append(value["meter"])
        case "rhythmic_feel":
            out += [value["subdivision"], value["accent"]]
        case "song_form":
            out += [f"{value['bars']} bars"] if value.get("bars") else []
            out += [value["pattern"]] if value.get("pattern") else []
        case "instrumentation" if value.get("size"):
            out.append(value["size"])
    return " · ".join(dict.fromkeys(out))


@functools.cache
def values() -> dict[Tag, dict]:
    return {Tag(dimension, value["canonical"]): value
            for dimension in DIMENSIONS for _, group in value_groups(dimension) for value in group}


def add_vocabulary(found: Connections, by_id: dict[tuple[str, str], Tag]) -> None:
    for tag, value in values().items():
        genres = [Tag("genre", name) for name in value.get("typical_genres") or []]
        match tag.dimension:
            case "dances":
                for genre in genres:
                    found.add(tag, genre, "typical music", f"{tag.name} is often danced to {genre.name}.")
            case "song_form" | "instrumentation":
                kind = "typical form" if tag.dimension == "song_form" else "typical line-up"
                for genre in genres:
                    found.add(tag, genre, kind, f"{tag.name} is typical of {genre.name}.")
            case "genre":
                for feel in value.get("typical_rhythmic_feels") or []:
                    found.add(tag, Tag("rhythmic_feel", feel), "typical rhythm", f"{tag.name} often has the rhythm {feel}.")
                for form in value.get("typical_song_forms") or []:
                    found.add(tag, Tag("song_form", form), "typical form", f"{tag.name} often has the form {form}.")
        if tag.dimension in ("genre", "instrument") and (parent := by_id.get((tag.dimension, value.get("parent") or ""))):
            found.add(tag, parent, "group", f"{tag.name} belongs to {parent.name}.")


def add_pages(found: Connections, by_id: dict[tuple[str, str], Tag]) -> None:
    for feel_id, entry in load("feel_scenes.yaml")["feels"].items():
        for anchor in entry.get("anchors") or []:
            feel, dance = by_id.get(("rhythmic_feel", feel_id)), by_id.get(("dances", anchor))
            if feel and dance:
                found.add(feel, dance, "core rhythm", f"{feel.name} is a core rhythm of {dance.name}.")
    for page in yaml.safe_load((ROOT / "data" / "feel-pages.yaml").read_text(encoding="utf-8")):
        for other in page["unlike"]:
            found.add(Tag("rhythmic_feel", page["feel"]), Tag("rhythmic_feel", other["feel"]), "not the same",
                      f"{other['feel']} beside {page['feel']}: {other['how']}.")
    for page in yaml.safe_load((ROOT / "data" / "dance-pages.yaml").read_text(encoding="utf-8")):
        for other in page["beside"]:
            found.add(Tag("dances", page["dance"]), Tag("dances", other), "tempo", "The two are compared by tempo.")


def add_origins(found: Connections) -> None:
    for (kind, name), entry in origins().items():
        start = entry["start"]
        role = "a possible source" if "maybe" in start else "a source"
        steps = [(item, f"is {role} of {name}", start["text"]) for item in start.get("what", [])]
        steps += [(step["add"], f"is added to {name}", step["text"]) for step in entry.get("then", []) if "add" in step]
        for item, how, text in steps:
            if (item_kind := kind_of(item)) in ORIGIN_DIMENSIONS:
                source = Tag(ORIGIN_DIMENSIONS[item_kind], item[item_kind])
                found.add(source, Tag(ORIGIN_DIMENSIONS[kind], name), "origin", f"{source.name} {how}. {text}", source)


@functools.cache
def connections() -> dict[tuple[Tag, Tag], dict[str, Reason]]:
    found = Connections(values())
    by_id = {(tag.dimension, value["id"]): tag for tag, value in values().items()}
    add_vocabulary(found, by_id)
    add_pages(found, by_id)
    add_origins(found)
    return found.pairs


@functools.cache
def connected() -> frozenset[Tag]:
    return frozenset(tag for pair in connections() for tag in pair)


def graph(dimension: str, value: dict) -> list[str]:
    """The place of the graph on a page; empty for a value without a connection."""
    if Tag(dimension, value["canonical"]) not in connected():
        return []
    return [f'<div class="sdts-graph" data-tag="{dimension}:{value["id"]}"></div>', ""]


def address(dimension: str, value: dict) -> str:
    """The address of the place that explains a value, relative to the root of the site."""
    return "model/" + value_page(dimension, value).replace(".md", "/")


def write_relations() -> int:
    """Write the data of the graph and return the number of connected pairs."""
    used = {tag: value for tag, value in values().items() if tag in connected()}
    number = {tag: index for index, tag in enumerate(used)}
    tags = [[f"{tag.dimension}:{value['id']}", tag.name, facts(tag.dimension, value), address(tag.dimension, value)]
            for tag, value in used.items()]
    links = [[number[one], number[other], [[kind, reason.sentence, number[reason.source] if reason.source else -1]
                                           for kind, reason in reasons.items()]]
             for (one, other), reasons in connections().items()]
    parts = [f'"{name}": [\n' + ",\n".join(json.dumps(row, ensure_ascii=False) for row in rows) + "\n]"
             for name, rows in (("tags", tags), ("links", links))]
    RELATIONS.write_text("{" + ",\n".join(parts) + "}\n", encoding="utf-8", newline="\n")
    return len(links)

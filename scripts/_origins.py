"""How a dance or a music genre came about (data/origins.yaml): the recipe on its page and the checks on the data."""
from __future__ import annotations

import functools
import html
import re
from collections import Counter
from collections.abc import Iterator
from graphlib import CycleError, TopologicalSorter
from pathlib import Path

import yaml
from _vocabulary import is_current_dance
from gen_start_page import value_link

ORIGINS = Path(__file__).resolve().parent.parent / "data" / "origins.yaml"
TITLE = "How it came about"
DOCS_ROOT = "../../"
KIND_WORDS = {"dance": "dance", "genre": "music"}
DIMENSIONS = {"dance": "dances", "genre": "genre"}
# Vocabulary files whose values may still lack an entry; a complete file leaves the set.
UNFINISHED = {*(f"packs/{pack}/dances.yaml" for pack in (
    "tango", "ballroom", "street-latin", "west-coast-swing", "carolina-shag", "disco", "country", "early")),
    "core/genre.yaml"}
HISTORY = re.compile(r"\b(?:1[5-9]|20)\d\d|\bcentur(?:y|ies)\b", re.IGNORECASE)


def kind_of(item: dict) -> str:
    """`dance`, `genre` or `outside`: the key that names an entry or an ingredient."""
    return next(kind for kind in ("dance", "genre", "outside") if kind in item)


@functools.cache
def origins() -> dict[tuple[str, str], dict]:
    entries = yaml.safe_load(ORIGINS.read_text(encoding="utf-8"))
    return {(kind_of(e), e[kind_of(e)]): e for e in entries}


# ── The recipe on a page ────────────────────────────────────────────────────────────────────────
def ingredient_chip(item: dict, page_name: str) -> str:
    kind = kind_of(item)
    name = item[kind]
    if kind == "outside":
        return f'<span class="sdts-recipe__outside">{html.escape(name, quote=False)}</span>'
    chip = value_link(kind, name, DOCS_ROOT)
    return chip.replace(f"[{name}]", f"[{name} ({KIND_WORDS[kind]})]", 1) if name == page_name else chip


def recipe_row(label: str, chips: list[str], step: dict) -> str:
    when = f'<span class="sdts-recipe__when">{html.escape(step["when"], quote=False)}</span>' if "when" in step else ""
    head = " ".join([*chips, *([when] if when else [])])
    text = html.escape(step["text"], quote=False)
    return f"- **{label}** <span>{head}{'<br>' if head else ''}{text}</span>"


def origin_section(kind: str, name: str) -> list[str]:
    """The place, the recipe and its notes, without a heading; empty when the value has no entry."""
    entry = origins().get((kind, name))
    if entry is None:
        return []
    start = entry["start"]
    candidates = [ingredient_chip(i, name) for i in start.get("what", [])] + (["**?**"] if "maybe" in start else [])
    rows = [recipe_row("Start with", candidates, start)]
    for step in entry.get("then", []):
        rows.append(recipe_row("Add", [ingredient_chip(step["add"], name)], step) if "add" in step
                    else recipe_row("Mix", [], step))
    subject = f'<span class="sdts-recipe__result">{html.escape(name)}</span>'
    rows.append(recipe_row("Result", [subject], entry["result"]))
    out = [entry["place"], "", '<div class="sdts-recipe" markdown="1">', "", *rows, "", "</div>", ""]
    for label, key in (("Did you know?", "fact"), ("Not settled:", "unsettled")):
        if key in entry:
            out += [f"**{label}** {html.escape(entry[key]['text'], quote=False)}", ""]
    links = " · ".join(f"[{s['title']}]({s['url']})" for s in entry["sources"].values())
    return [*out, f"<small>Sources: {links}</small>", ""]


# ── Checks that the schema cannot express ───────────────────────────────────────────────────────
def ingredients(entry: dict, certain_only: bool = False) -> Iterator[dict]:
    if not (certain_only and "maybe" in entry["start"]):
        yield from entry["start"].get("what", [])
    yield from (step["add"] for step in entry.get("then", []) if "add" in step)


def source_errors(where: str, entry: dict) -> list[str]:
    statements = [entry["start"], *entry.get("then", []), entry["result"],
                  *(entry[key] for key in ("fact", "unsettled") if key in entry)]
    used = {key for statement in statements for key in statement["source"]}
    return ([f"{where}: source '{key}' is not listed" for key in sorted(used - entry["sources"].keys())]
            + [f"{where}: source '{key}' is listed but not used" for key in sorted(entry["sources"].keys() - used)])


def coverage_errors(entries: list[dict], vocabulary_terms: list[tuple]) -> list[str]:
    """Every current dance needs an entry, and so does every genre that people often dance to and a dance names."""
    dances = {term["canonical"]: (source, term) for source, dimension, term in vocabulary_terms
              if dimension == "dances" and is_current_dance(term)}
    danced = {genre for _, dance in dances.values() for genre in dance.get("typical_genres") or []}
    needed = {("dance", name): source for name, (source, _) in dances.items()}
    needed |= {("genre", term["canonical"]): source for source, dimension, term in vocabulary_terms
               if dimension == "genre" and term["canonical"] in danced and term.get("dance_relevance") == "high"
               and not term.get("deprecated")}
    present = {(kind_of(e), e[kind_of(e)]) for e in entries}
    missing = {key: source for key, source in needed.items() if key not in present}
    return ([f"origins.yaml: {kind} '{name}' has no entry" for (kind, name), source in missing.items()
             if source not in UNFINISHED]
            + [f"_origins.py: {source} is complete, so it leaves UNFINISHED"
               for source in sorted(UNFINISHED - set(missing.values()))])


def origin_errors(entries: list[dict], vocabulary_terms: list[tuple], dance_pages: list[dict]) -> list[str]:
    """Problems in entries that fit the schema. `vocabulary_terms` holds (source, dimension id, term)."""
    current: dict[str, set[str]] = {"dance": set(), "genre": set()}
    taken: dict[str, set[str]] = {"dance": set(), "genre": set()}
    for kind, dimension in DIMENSIONS.items():
        for _, term_dimension, term in vocabulary_terms:
            is_current = is_current_dance(term) if kind == "dance" else not term.get("deprecated")
            if term_dimension != dimension or not is_current:
                continue
            current[kind].add(term["canonical"])
            taken[kind] |= {name.casefold() for name in (term["canonical"], *(term.get("aliases") or []))}

    errors = coverage_errors(entries, vocabulary_terms)
    subjects = Counter((kind_of(e), e[kind_of(e)]) for e in entries)
    errors += [f"origins.yaml: {kind} '{name}' is listed more than once"
               for (kind, name), count in subjects.items() if count > 1]
    ancestors: dict[tuple[str, str], set[tuple[str, str]]] = {}
    for entry in entries:
        kind = kind_of(entry)
        name = entry[kind]
        where = f"origins.yaml: {kind} '{name}'"
        if name not in current[kind]:
            errors.append(f"{where} is not a current canonical name")
        for item in ingredients(entry):
            item_kind = kind_of(item)
            item_name = item[item_kind]
            if item_kind == "outside":
                if item["kind"] in taken and item_name.casefold() in taken[item["kind"]]:
                    errors.append(f"{where}: '{item_name}' is a {item['kind']} of the standard, so it must be a link")
            elif item_name not in current[item_kind]:
                errors.append(f"{where}: {item_kind} '{item_name}' is not a current canonical name")
        ancestors[(kind, name)] = {(kind, item[kind]) for item in ingredients(entry, certain_only=True) if kind in item}
        errors += source_errors(where, entry)
    try:
        TopologicalSorter(ancestors).prepare()
    except CycleError as loop:
        errors.append(f"origins.yaml: the origins form a loop: {' <- '.join(name for _, name in loop.args[1])}")
    errors += [f"dance-pages.yaml: the intro of {page['dance']} tells a date, which belongs to origins.yaml"
               for page in dance_pages if ("dance", page["dance"]) in subjects and HISTORY.search(page["intro"])]
    return errors

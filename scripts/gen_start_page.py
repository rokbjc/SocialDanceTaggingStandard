#!/usr/bin/env python3
"""Generate the marked parts of the start page (docs/README.md) and its picture (docs/images/track.svg).

Sources: data/example-tracks.yaml, data/fields.yaml and data/vocabulary/. The text outside the marker
comments is written by hand.
"""
from __future__ import annotations

import functools
import html
import re
import sys

import yaml
from _field_dimensions import backing_dimension
from _track_picture import track_picture
from gen_field_docs import FIELDS_YAML, QUESTION_GROUPS, ROOT, first_sentence, folder_for
from gen_field_docs import slug as group_slug
from gen_vocab_docs import load
from gen_vocab_docs import slug as term_slug

START_PAGE = ROOT / "docs" / "README.md"
TRACK_PICTURE = ROOT / "docs" / "images" / "track.svg"
EXAMPLES = ROOT / "data" / "example-tracks.yaml"
TYPICAL_FIELDS = ("dance", "genre", "rhythmic_feel")

GROUP_QUESTIONS = {
    "Which dance, and when": "What do I play it for?",
    "Tempo & groove": "How fast is it, and how does it move?",
    "Mood & energy": "What does it do to the room?",
    "Sound & ensemble": "What is it, and who plays?",
    "Recording character": "Where and when does it come from?",
    "Structure & cueing": "Where does it start, change and stop?",
    "Workflow & trust": "How good is it, and who checked the tags?",
}


@functools.cache
def fields() -> dict[str, dict]:
    return {f["id"]: f for f in yaml.safe_load(FIELDS_YAML.read_text(encoding="utf-8"))["fields"]}


def link(text: str, target: str, tooltip: str) -> str:
    title = html.escape(" ".join(tooltip.split())).replace("|", "&#124;")
    return f'[{text}]({target} "{title}")'


def field_link(field_id: str) -> str:
    field = fields()[field_id]
    name = re.sub(r"\s*\(.*?\)", "", field["display_name"])
    return link(name, f"standard/fields/{folder_for(field_id)}/{field_id}.md",
                first_sentence(field.get("dj_use") or field["description"]))


@functools.cache
def terms(dimension: str) -> dict[str, tuple[str, str]]:
    """Canonical name -> (page with anchor, description) of every value of a dimension."""
    if dimension != "dances":
        return {v["canonical"]: (f"{dimension}.md#{term_slug(v['canonical'])}", v["description"])
                for v in load(f"core/{dimension}.yaml")["values"]}
    found = {}
    for pack in load("manifest.yaml")["packs"]:
        for v in load(f"packs/{pack}/dances.yaml")["values"]:
            tempo = f"{v['tempo_min']} to {v['tempo_max']} BPM" if v.get("tempo_min") and v.get("tempo_max") else ""
            found[v["canonical"]] = (f"dances/{pack}.md#dance-{term_slug(v['canonical'])}",
                                     v.get("description") or f"A dance. {tempo}".strip())
    return found


def value_link(field_id: str, value: str) -> str:
    dimension = backing_dimension(field_id)
    if dimension is None or value not in terms(dimension):
        sys.exit(f"{EXAMPLES.name}: {value!r} is not a canonical value of the field {field_id}")
    page, description = terms(dimension)[value]
    return link(value, f"model/vocabulary/{page}", first_sentence(description))


def featured_track(track: dict) -> str:
    rows = [f"| {field_link(field_id)} | {track['ordinary'].get(field_id, '')} | {value_link(field_id, value)} |"
            for field_id, value in track["tags"].items()]
    return "\n".join([f"**[{track['artist']}: {track['title']}]({track['link']})** ({track['year']})", "",
                      "| | Ordinary tags | With SDTS |", "|---|---|---|", *rows])


def typical_tracks(tracks: list[dict]) -> str:
    rows = [f"| [{t['artist']}: {t['title']}]({t['link']}) | "
            + " | ".join(value_link(field_id, t["tags"][field_id]) for field_id in TYPICAL_FIELDS) + " |"
            for t in tracks]
    return "\n".join(["| Track | " + " | ".join(field_link(f) for f in TYPICAL_FIELDS) + " |",
                      "|---|" + "---|" * len(TYPICAL_FIELDS), *rows])


def field_overview() -> str:
    """One card per question group: the question and the names of its fields."""
    out = ['<div class="grid cards" markdown="1">', ""]
    for label, ids in QUESTION_GROUPS:
        links = [f"*{field_link(i)}*" if fields()[i]["status"] == "proposed" else field_link(i) for i in ids]
        out += [f"-   **[{label}](standard/fields/README.md#{group_slug(label)})**", "",
                f"    {GROUP_QUESTIONS[label]}", "",
                f"    {' · '.join(links)}", ""]
    return "\n".join([*out, "</div>"])


def replace_part(text: str, name: str, content: str) -> str:
    pattern = re.compile(rf"(<!-- {name}:begin[^>]*-->\n).*?(<!-- {name}:end -->)", re.S)
    replaced, count = pattern.subn(lambda m: f"{m[1]}\n{content}\n\n{m[2]}", text)
    if count != 1:
        sys.exit(f"{START_PAGE}: expected one pair of {name} markers, found {count}")
    return replaced


def main() -> None:
    examples = yaml.safe_load(EXAMPLES.read_text(encoding="utf-8"))
    text = START_PAGE.read_text(encoding="utf-8")
    for name, content in (("featured-track", featured_track(examples["featured"])),
                          ("field-overview", field_overview()),
                          ("typical-tracks", typical_tracks(examples["typical"]))):
        text = replace_part(text, name, content)
    START_PAGE.write_text(text, encoding="utf-8", newline="\n")
    TRACK_PICTURE.parent.mkdir(exist_ok=True)
    TRACK_PICTURE.write_text(track_picture(examples["featured"]["sections"]), encoding="utf-8", newline="\n")
    print(f"Wrote the start page ({len(examples['typical'])} typical tracks) and {TRACK_PICTURE.name}")


if __name__ == "__main__":
    main()

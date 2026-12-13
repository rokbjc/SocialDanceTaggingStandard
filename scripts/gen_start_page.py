#!/usr/bin/env python3
"""Generate the marked parts of the start page (docs/README.md) and its pictures (docs/images/).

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
from _track_picture import record_picture, track_picture
from gen_field_docs import FIELDS_YAML, QUESTION_GROUPS, ROOT, first_sentence, folder_for
from gen_field_docs import slug as group_slug
from gen_vocab_docs import load
from gen_vocab_docs import slug as term_slug

START_PAGE = ROOT / "docs" / "README.md"
PICTURES = ROOT / "docs" / "images"
EXAMPLES = ROOT / "data" / "example-tracks.yaml"
TYPICAL_FIELDS = ("dance", "genre", "rhythmic_feel")

FIELD_QUESTIONS = {
    "dance": "Which dance is it for?",
    "rhythmic_feel": "How does it move?",
    "genre": "What is it?",
    "instrument_led": "Who leads?",
    "vocality": "Does anyone sing?",
    "song_form": "How is it built?",
}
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


def field_page(field_id: str) -> str:
    return f"standard/fields/{folder_for(field_id)}/{field_id}.md"


def field_summary(field_id: str) -> str:
    field = fields()[field_id]
    return first_sentence(field.get("dj_use") or field["description"])


def field_link(field_id: str) -> str:
    name = re.sub(r"\s*\(.*?\)", "", fields()[field_id]["display_name"])
    return link(name, field_page(field_id), field_summary(field_id))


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
    """The record beside the questions of a DJ and the answers in its tags."""
    answers = []
    for field_id, value in track["tags"].items():
        question = link(FIELD_QUESTIONS[field_id], field_page(field_id), field_summary(field_id))
        answers.append(f"- {question} **{value_link(field_id, value)}**")
    return "\n".join(['<div class="sdts-hero" markdown="1">', '<div class="sdts-hero__record" markdown="1">', "",
                      f"[![{track['artist']}: {html.escape(track['title'])} ({track['year']})](images/record.svg)]"
                      f"({track['link']})", "",
                      f"An ordinary tag only says: {track['ordinary']['genre']}", "",
                      "</div>", '<div class="sdts-hero__answers" markdown="1">', "",
                      *answers, "",
                      "</div>", "</div>"])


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
    featured = examples["featured"]
    PICTURES.mkdir(exist_ok=True)
    for name, picture in (("record.svg", record_picture(featured["artist"], featured["title"], featured["year"])),
                          ("track.svg", track_picture(featured["sections"]))):
        (PICTURES / name).write_text(picture, encoding="utf-8", newline="\n")
    print(f"Wrote the start page ({len(examples['typical'])} typical tracks) and its pictures")


if __name__ == "__main__":
    main()

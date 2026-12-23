#!/usr/bin/env python3
"""Generate the marked parts of the start page (docs/README.md), the pictures of the featured track (docs/images/,
banner.svg for the root README) and the page of typical tracks (docs/model/typical-tracks.md).

Sources: data/example-tracks.yaml, data/fields.yaml and data/vocabulary/. The text of the start page outside
the marker comments is written by hand.
"""
from __future__ import annotations

import functools
import html
import re
import sys
from urllib.parse import urlsplit

import yaml
from _field_dimensions import backing_dimension
from _track_picture import banner_picture, record_picture, track_picture
from _vocabulary import is_current_dance, link, load, pack_file, value_groups, value_page
from _vocabulary import slug as term_slug
from gen_field_docs import FIELDS_YAML, QGROUP_OF, QUESTION_GROUPS, ROOT, first_sentence, folder_for, scale_image
from gen_field_docs import slug as group_slug

START_PAGE = ROOT / "docs" / "README.md"
PICTURES = ROOT / "docs" / "images"
EXAMPLES = ROOT / "data" / "example-tracks.yaml"
TRACKS_PAGE = ROOT / "docs" / "model" / "typical-tracks.md"
# Site -> (name, attributes of the link); docs/javascripts/sdts-player.js opens the YouTube window.
SITES = {"www.youtube.com": ("YouTube", 'target="sdts-youtube"'),
         "adp.library.ucsb.edu": ("Discography", 'target="_blank" rel="noopener"')}

FIELD_QUESTIONS = {
    "dance": "Which dance is it for?",
    "rhythmic_feel": "How does it move?",
    "genre": "What is it?",
    "instrument_led": "Who leads?",
    "vocality": "Does anyone sing?",
    "lead_vocal": "Who sings?",
    "song_form": "How is it built?",
}

BANNER_LABELS = {"dance": "Dance", "rhythmic_feel": "Rhythmic feel", "bpm": "Tempo", "genre": "Genre", "mood": "Mood",
                 "energy": "Energy"}

# Most useful to a dance DJ first: the order is an editorial choice, and a group stands where its first field stands.
OVERVIEW_ORDER = (
    "bpm rhythmic_feel meter tempo_stability "
    "genre vocality lead_vocal instrument_led instrumentation "
    "energy mood danceability valence "
    "theme routine "
    "song_form intro_duration ending_type playback_start playback_stop fade_out_duration outro_duration "
    "fade_in_duration regions "
    "artist_country lyric_language recording_origin recording_quality_era recording_context "
    "relation_to_original original_title matrix_number ai_involvement "
    "rating confirmation_gates sdts_version").split()


@functools.cache
def fields() -> dict[str, dict]:
    return {f["id"]: f for f in yaml.safe_load(FIELDS_YAML.read_text(encoding="utf-8"))["fields"]}


def field_page(field_id: str) -> str:
    return f"standard/fields/{folder_for(field_id)}/{field_id}.md"


def field_summary(field_id: str) -> str:
    field = fields()[field_id]
    return first_sentence(field.get("dj_use") or field["description"])


def field_link(field_id: str, docs_root: str = "") -> str:
    name = re.sub(r"\s*\(.*?\)", "", fields()[field_id]["display_name"])
    return link(name, docs_root + field_page(field_id), field_summary(field_id))


def listen_links(track: dict) -> str:
    """One link per source, named after the site and opened outside the page."""
    out = []
    for url in track["links"]:
        site = SITES.get(urlsplit(url).hostname)
        if site is None:
            sys.exit(f"{EXAMPLES.name}: no name for the site of {url}")
        name, attributes = site
        out.append(f'<a href="{html.escape(url)}" {attributes}>{name}&nbsp;↗</a>')
    return " · ".join(out)


@functools.cache
def terms(dimension: str) -> dict[str, tuple[str, str]]:
    """Canonical name -> (page relative to docs/model/, description) of every value of a dimension."""
    if dimension != "dances":
        return {v["canonical"]: (value_page(dimension, v), v.get("description") or v["character"])
                for v in load(f"core/{dimension}.yaml")["values"]}
    found = {}
    for pack in load("manifest.yaml")["packs"]:
        for v in load(f"packs/{pack}/dances.yaml")["values"]:
            tempo = f"{v['tempo_min']} to {v['tempo_max']} BPM" if v.get("tempo_min") and v.get("tempo_max") else ""
            page = value_page(dimension, v) if is_current_dance(v) else (
                f"vocabulary/{pack_file(pack)}#dance-{term_slug(v['canonical'])}")
            found[v["canonical"]] = (page, v.get("description") or f"A dance. {tempo}".strip())
    return found


def value_link(field_id: str, value: str, docs_root: str = "") -> str:
    dimension = backing_dimension(field_id)
    if dimension is None or value not in terms(dimension):
        sys.exit(f"{EXAMPLES.name}: {value!r} is not a canonical value of the field {field_id}")
    page, description = terms(dimension)[value]
    return link(value, f"{docs_root}model/{page}", first_sentence(description))


def tag_overview() -> str:
    """Every field except the dance, which the cloud above it shows, in one row per question group."""
    if wrong := set(OVERVIEW_ORDER) ^ (fields().keys() - {"dance"}):
        sys.exit(f"OVERVIEW_ORDER must hold every field except dance; check {', '.join(sorted(wrong))}")
    names: dict[str, list[str]] = {}
    for i in OVERVIEW_ORDER:
        name = f"*{field_link(i)}*" if fields()[i]["status"] == "proposed" else field_link(i)
        names.setdefault(QGROUP_OF[i], []).append(name)
    rows = [f"| **[{label}](standard/fields/README.md#{group_slug(label)})** | {' · '.join(linked)} |"
            for label, linked in names.items()]
    return "\n".join(["## What else a tag can say", "",
                      "The dance is one tag. The others answer the rest of a DJ's questions, the most useful first. "
                      "Those in *italics* are proposed, not final.", "",
                      "| About | Tags |", "|---|---|", *rows])


def featured_track(track: dict) -> str:
    """The record beside the questions of a DJ, the answers in its tags and the rest of its tags."""
    answers = []
    for field_id, value in track["tags"].items():
        question = link(FIELD_QUESTIONS[field_id], field_page(field_id), field_summary(field_id))
        answers.append(f"- {question} **{value_link(field_id, value)}**")
    example = (f"{track['artist']}'s recording of *{track['title']}* serves as the example here: the questions of a DJ, "
               "and the answers in its tags. Every record in your library gets answers of its own.")
    return "\n".join(["## An example: one record and its tags", "", example, "",
                      '<div class="sdts-hero" markdown="1">', '<div class="sdts-hero__record" markdown="1">', "",
                      f"![{track['artist']}: {html.escape(track['title'])} ({track['year']})](images/record.svg)", "",
                      listen_links(track), "",
                      f"An ordinary tag only says: {track['ordinary']['genre']}", "",
                      "</div>", '<div class="sdts-hero__answers" markdown="1">', "",
                      *answers, "",
                      tag_sheet(track), "",
                      "</div>", "</div>"])


def dance_rows(example: dict, docs_root: str) -> list[str]:
    """One row per genre and rhythmic feel that the example shows; only the first row names the dance."""
    by_sound: dict[tuple[str, str], list[dict]] = {}
    for track in example["tracks"]:
        by_sound.setdefault((track["genre"], track["rhythmic_feel"]), []).append(track)
    dance = value_link("dance", example["dance"], docs_root)
    heading = f"*{example['shows']}:*<br>" if "shows" in example else ""
    rows = []
    for (genre, feel), tracks in by_sound.items():
        names = heading + "<br>".join(f"{t['artist']}: {t['title']} {listen_links(t)}" for t in tracks)
        rows.append(f"| {dance} | {value_link('genre', genre, docs_root)} "
                    f"| {value_link('rhythmic_feel', feel, docs_root)} | {names} |")
        dance = heading = ""
    return rows


def dance_table(examples: list[dict], docs_root: str = "") -> str:
    header = " | ".join(field_link(f, docs_root) for f in ("dance", "genre", "rhythmic_feel"))
    return "\n".join([f"| {header} | Tracks |", "|---|---|---|---|",
                      *(row for example in examples for row in dance_rows(example, docs_root))])


@functools.cache
def dances_by_pack() -> dict[str, list[str]]:
    """The current dances of each pack page."""
    return {pack: [v["canonical"] for v in load(f"packs/{pack}/dances.yaml")["values"] if is_current_dance(v)]
            for pack in load("manifest.yaml")["packs"]}


def dance_families() -> str:
    """Every dance under the name of its family."""
    rows = [f"- [{load(f'packs/{pack}/pack.yaml')['display_name']}](model/vocabulary/{pack_file(pack)}) "
            f'<span markdown="span">{" · ".join(value_link("dance", name) for name in names)}</span>'
            for pack, names in dances_by_pack().items()]
    return "\n".join(["Select a dance to see it and hear its music.", "",
                      '<div class="sdts-facts sdts-families" markdown="1">', "", *rows, "", "</div>"])


def typical_tracks_page(examples: list[dict]) -> str:
    """The examples in one table per dance pack, and the dances that have no example."""
    by_dance = {e["dance"]: e for e in examples}
    if len(by_dance) != len(examples):
        sys.exit(f"{EXAMPLES.name}: a dance is listed more than once")
    if unknown := by_dance.keys() - {name for names in dances_by_pack().values() for name in names}:
        sys.exit(f"{EXAMPLES.name}: not a current dance with its own steps: {', '.join(sorted(unknown))}")
    out = ["# Typical tracks", "",
           "Recordings that dancers connect with a dance, and the tags they would carry.", ""]
    missing = []
    for pack, names in dances_by_pack().items():
        missing += [name for name in names if name not in by_dance]
        out += [f"## {load(f'packs/{pack}/pack.yaml')['display_name']}", "",
                dance_table([by_dance[name] for name in names if name in by_dance], "../"), ""]
    if missing:
        out += ["Without an example: "
                + ", ".join(value_link("dance", name, "../") for name in missing) + ".", ""]
    return "\n".join([*out, "<!-- Generated by scripts/gen_start_page.py from data/example-tracks.yaml. -->", ""])


def tag_sheet(track: dict) -> str:
    """The fields that have no large answer, by question group, with their values for the featured track."""
    values = track["more_tags"]
    if (covered := track["tags"].keys() | values.keys() | set(track["left_out"])) != fields().keys():
        sys.exit(f"{EXAMPLES.name}: the featured track must give or leave out every field; check "
                 f"{', '.join(sorted(covered ^ fields().keys()))}")
    out = ['<div class="sdts-sheet" markdown="1">', ""]
    for label, ids in QUESTION_GROUPS:
        lines = []
        for field_id in ids:
            if field_id not in values:
                continue
            value = str(values[field_id])
            if backing_dimension(field_id):
                shown = ", ".join(value_link(field_id, part) for part in value.split("; "))
            elif "scale" in fields()[field_id]:
                shown = scale_image(fields()[field_id], values[field_id], "")
            else:
                shown = html.escape(value)
            name = field_link(field_id)
            lines.append(f"- {f'*{name}*' if fields()[field_id]['status'] == 'proposed' else name} <b>{shown}</b>")
        if lines:
            out += [f"**[{label}](standard/fields/README.md#{group_slug(label)})**", "", *lines, ""]
    return "\n".join([*out, "</div>"])


def banner(track: dict) -> str:
    """The banner of the root README: the featured track and how much the standard covers."""
    values = track["tags"] | track["more_tags"]
    shown = values | {"bpm": f"{values['bpm']} BPM", "energy": f"{values['energy']} of 10"}
    cards = [(label, str(shown[field_id])) for field_id, label in BANNER_LABELS.items()]
    dances, feels = (sum(len(group) for _, group in value_groups(d)) for d in ("dances", "rhythmic_feel"))
    footer = f"{dances} dances  ·  {feels} rhythmic feels  ·  free for every app and every DJ"
    return banner_picture(track, cards, footer)


def replace_part(text: str, name: str, content: str, page: object) -> str:
    pattern = re.compile(rf"(<!-- {name}:begin[^>]*-->\n).*?(<!-- {name}:end -->)", re.S)
    replaced, count = pattern.subn(lambda m: f"{m[1]}\n{content}\n\n{m[2]}", text)
    if count != 1:
        sys.exit(f"{page}: expected one pair of {name} markers, found {count}")
    return replaced


def main() -> None:
    examples = yaml.safe_load(EXAMPLES.read_text(encoding="utf-8"))
    text = START_PAGE.read_text(encoding="utf-8")
    start_page_examples = [e for e in examples["typical"] if e.get("start_page")]
    for name, content in (("dance-families", dance_families()),
                          ("tag-overview", tag_overview()),
                          ("featured-track", featured_track(examples["featured"])),
                          ("typical-tracks", dance_table(start_page_examples))):
        text = replace_part(text, name, content, START_PAGE)
    START_PAGE.write_text(text, encoding="utf-8", newline="\n")
    TRACKS_PAGE.write_text(typical_tracks_page(examples["typical"]), encoding="utf-8", newline="\n")
    featured = examples["featured"]
    PICTURES.mkdir(exist_ok=True)
    for name, picture in (("record.svg", record_picture(featured["artist"], featured["title"], featured["year"])),
                          ("track.svg", track_picture(featured["sections"])),
                          ("banner.svg", banner(featured))):
        (PICTURES / name).write_text(picture, encoding="utf-8", newline="\n")
    print(f"Wrote the start page ({len(examples['typical'])} dances with typical tracks) and its pictures")


if __name__ == "__main__":
    main()

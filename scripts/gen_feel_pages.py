#!/usr/bin/env python3
"""Generate one page per rhythmic feel (docs/model/feels/) and the picture of its pattern (docs/images/feels/).

Sources: data/feel-pages.yaml (the pattern and what to listen for) and data/vocabulary/. The browser draws and plays
the same pattern with docs/javascripts/sdts-rhythm.js.
"""
from __future__ import annotations

import html
import itertools
import json
import re
import sys
from pathlib import Path

import yaml
from _vocabulary import dimension_file, is_current_dance, link, load, slug, value_page
from gen_dance_pages import DOCS_ROOT, YOUTUBE_LINK, player
from gen_field_docs import ROOT, first_sentence

OUT = ROOT / "docs" / "model" / "feels"
PICTURES = ROOT / "docs" / "images" / "feels"
FEEL_PAGES = ROOT / "data" / "feel-pages.yaml"
PAGE_KEYS = {"feel", "bpm", "beats_per_bar", "bars", "steps_per_beat", "about", "listen", "length", "unlike", "lanes",
             "record"}
LANE_KEYS = {"name", "role", "voice", "key", "hits"}
PITCHED_VOICES = {"bass", "piano", "guitar"}
VOICES = PITCHED_VOICES | {"kick", "snare", "brush", "rim", "hat", "openhat", "ride", "shaker", "guiro", "cowbell",
                           "clave", "woodblock", "clap", "tambourine", "bongo", "conga", "surdo", "tambora"}
STROKE = re.compile("[Xx]-*")

NAME_WIDTH, GRID_WIDTH, LANE_HEIGHT, LANE_GAP, HEAD = 190, 560, 34, 6, 26
BACKGROUND, LANE, TEXT, LINE = "#1e2129", "#262a34", "#e6e6e6", "#aab2c5"
FEEL_COLOUR, OTHER_COLOUR = "#ff9d4d", "#7d8596"


def stop(feel: str, problem: str) -> None:
    sys.exit(f"{FEEL_PAGES.name}: {feel}: {problem}")


def strokes(lane: dict, steps: int, feel: str) -> list[dict]:
    """The strokes of a lane: the step they start on, their length in steps, their loudness, notes and word."""
    if wrong := (LANE_KEYS - lane.keys()) | (lane.keys() - LANE_KEYS - {"notes", "words"}):
        stop(feel, f"a lane misses or does not know {', '.join(sorted(wrong))}")
    hits = lane["hits"].replace(" ", "")
    if len(hits) != steps or not re.fullmatch(r"(\.|[Xx]-*)+", hits):
        stop(feel, f"{lane['name']} needs {steps} steps of X, x, - and ., and - only after a stroke")
    if lane["voice"] not in VOICES:
        stop(feel, f"{lane['name']} has the unknown voice {lane['voice']}")
    found = list(STROKE.finditer(hits))
    notes = lane.get("notes", [])
    if len(notes) != (len(found) if lane["voice"] in PITCHED_VOICES else 0):
        stop(feel, f"{lane['name']} needs one note for each stroke of a pitched voice and none for other voices")
    words = itertools.cycle(lane.get("words") or [""])
    return [{"step": m.start(), "length": len(m[0]), "loud": m[0][0] == "X", "word": next(words),
             "notes": notes[i] if notes and isinstance(notes[i], list) else notes[i:i + 1]}
            for i, m in enumerate(found)]


def pattern(entry: dict) -> dict:
    """The pattern as the browser script reads it."""
    beats = entry["beats_per_bar"] * entry["bars"]
    steps = beats * entry["steps_per_beat"]
    lanes = [{"name": lane["name"], "role": lane["role"], "voice": lane["voice"], "key": lane["key"],
              "strokes": strokes(lane, steps, entry["feel"])} for lane in entry["lanes"]]
    if not any(lane["key"] for lane in lanes):
        stop(entry["feel"], "no lane makes the feel")
    return {"name": entry["feel"], "bpm": entry["bpm"], "beats": beats, "beatsPerBar": entry["beats_per_bar"],
            "stepsPerBeat": entry["steps_per_beat"], "lanes": sorted(lanes, key=lambda lane: not lane["key"])}


def picture(drawn: dict) -> str:
    """The pattern as an image, for readers without the script (GitHub, print)."""
    steps = drawn["beats"] * drawn["stepsPerBeat"]
    width, height = NAME_WIDTH + GRID_WIDTH, HEAD + len(drawn["lanes"]) * (LANE_HEIGHT + LANE_GAP)

    def x(step: float) -> float:
        return round(NAME_WIDTH + GRID_WIDTH * step / steps, 1)

    out = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {width} {height}" font-family="sans-serif">',
           f'<rect width="{width}" height="{height}" fill="{BACKGROUND}"/>']
    for row, lane in enumerate(drawn["lanes"]):
        top = HEAD + row * (LANE_HEIGHT + LANE_GAP)
        out += [f'<rect x="{NAME_WIDTH}" y="{top}" width="{GRID_WIDTH}" height="{LANE_HEIGHT}" fill="{LANE}"/>',
                f'<text x="8" y="{top + 22}" font-size="14" fill="{TEXT}">{html.escape(lane["name"])}</text>']
        colour = FEEL_COLOUR if lane["key"] else OTHER_COLOUR
        for stroke in lane["strokes"]:
            size = LANE_HEIGHT if stroke["loud"] else LANE_HEIGHT * 0.45
            out.append(f'<rect x="{x(stroke["step"])}" y="{top + LANE_HEIGHT - size:.1f}" rx="3" fill="{colour}" '
                       f'width="{GRID_WIDTH * stroke["length"] / steps - 3:.1f}" height="{size:.1f}"/>')
    for beat in range(drawn["beats"]):
        first, left = beat % drawn["beatsPerBar"] == 0, x(beat * drawn["stepsPerBeat"])
        out += [f'<path d="M{left} 4V{height}" stroke="{"#fff" if first else LINE}" stroke-width="{3 if first else 1}"/>',
                f'<text x="{left + 6}" y="19" font-size="14" fill="{TEXT}">{beat % drawn["beatsPerBar"] + 1}</text>']
    return "\n".join([*out, "</svg>", ""])


def hear_it(entry: dict, feel: dict) -> list[str]:
    drawn, name = pattern(entry), entry["feel"]
    data = html.escape(json.dumps(drawn, ensure_ascii=False, separators=(",", ":")))
    return ["## Hear and see the rhythm", "",
            f"**Listen for:** {entry['listen']}", "",
            f'<div class="sdts-rhythm" data-rhythm="{data}" markdown="1">', "",
            f"![The pattern of {name}]({DOCS_ROOT}images/feels/{slug(feel['canonical'])}.svg)", "", "</div>", "",
            f"{entry['length']} Orange strokes make the feel. Gray strokes accompany it and can differ from song to song. "
            "A tall stroke is loud, a wide one is long.", ""]


def on_record(entry: dict, feel: dict) -> list[str]:
    audio = feel["audio"]
    video = YOUTUBE_LINK.fullmatch(audio.get("youtube", ""))
    if video is None:
        stop(entry["feel"], "the vocabulary has no YouTube recording for it")
    name = html.escape(audio["youtube_label"])
    return ["## On record", "", f"**{name}.** {entry['record']}", "",
            f'<div class="sdts-videos">{player(video[1], name)}</div>', ""]


def dances_with(feel: dict) -> list[dict]:
    """The dances whose core feel this is."""
    anchors = load("feel_scenes.yaml")["feels"].get(feel["id"], {}).get("anchors") or []
    return [v for pack in load("manifest.yaml")["packs"] for v in load(f"packs/{pack}/dances.yaml")["values"]
            if v["id"] in anchors and is_current_dance(v)]


def used_in(feel: dict) -> list[str]:
    def links(dimension: str, values: list[dict]) -> str:
        return " · ".join(link(v["canonical"], f"{DOCS_ROOT}model/{value_page(dimension, v)}",
                               first_sentence(v["description"])) for v in values)

    genres = [g for g in load("core/genre.yaml")["values"]
              if feel["canonical"] in (g.get("typical_rhythmic_feels") or [])]
    rows = []
    if tempo := feel.get("bpm_range"):
        rows.append(f"**Usual tempo:** {tempo[0]}–{tempo[1]} beats per minute")
    if dances := dances_with(feel):
        rows.append(f"**Dances:** {links('dances', dances)}")
    if genres:
        rows.append(f"**Genres:** {links('genre', genres)}")
    return ["## Where you meet it", "", *[line for row in rows for line in (row, "")]] if rows else []


def in_the_tag(feel: dict) -> list[str]:
    also = " or ".join(f"`{alias}`" for alias in feel.get("aliases") or [])
    return ["## In the tag", "",
            f"Write `{feel['canonical']}` in the field [Rhythmic Feel]({DOCS_ROOT}standard/fields/sdts/rhythmic_feel.md). "
            + (f"Programs also understand {also}. " if also else "")
            + "Read its full definition and its properties in the "
            f"[list of feels]({DOCS_ROOT}model/vocabulary/{dimension_file('rhythmic_feel')}#{slug(feel['canonical'])}).", ""]


def feel_page(entry: dict, feel: dict, feels: dict[str, dict]) -> str:
    unlike = []
    for other in entry["unlike"]:
        if other["feel"] not in feels:
            stop(entry["feel"], f"unknown feel {other['feel']} in `unlike`")
        target = feels[other["feel"]]
        unlike.append(f"- {link(other['feel'], slug(other['feel']) + '.md', first_sentence(target['description']))}: "
                      f"{other['how']}")
    return "\n".join([
        f"# {entry['feel']}", "", entry["about"], "",
        *hear_it(entry, feel),
        *on_record(entry, feel),
        "## Not the same as", "", *unlike, "",
        *used_in(feel),
        *in_the_tag(feel),
        "<!-- Generated by scripts/gen_feel_pages.py; its first lines list the sources. -->", ""])


def page_entries(feels: dict[str, dict]) -> list[dict]:
    """The hand-written entries; every feel has exactly one."""
    entries = yaml.safe_load(FEEL_PAGES.read_text(encoding="utf-8"))
    for entry in entries:
        if wrong := PAGE_KEYS ^ entry.keys():
            stop(entry.get("feel", "an entry"), f"missing or unknown keys: {', '.join(sorted(wrong))}")
    names = [entry["feel"] for entry in entries]
    if len(names) != len(set(names)) or set(names) != feels.keys():
        twice = {n for n in names if names.count(n) > 1}
        sys.exit(f"{FEEL_PAGES.name}: unknown, missing or repeated: {', '.join(sorted(twice | (set(names) ^ feels.keys())))}")
    return entries


def replace_all(directory: Path, files: dict[str, str]) -> None:
    """Write the files and delete what an earlier run left in the directory."""
    directory.mkdir(parents=True, exist_ok=True)
    for old in directory.iterdir():
        if old.name not in files:
            old.unlink()
    for name, content in files.items():
        (directory / name).write_text(content, encoding="utf-8", newline="\n")


def main() -> None:
    feels = {v["canonical"]: v for v in load("core/rhythmic_feel.yaml")["values"]}
    entries = page_entries(feels)
    replace_all(OUT, {f"{slug(e['feel'])}.md": feel_page(e, feels[e["feel"]], feels) for e in entries})
    replace_all(PICTURES, {f"{slug(e['feel'])}.svg": picture(pattern(e)) for e in entries})
    print(f"Wrote {len(entries)} pages of rhythmic feels and their pictures")


if __name__ == "__main__":
    main()

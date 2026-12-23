"""How contests in a dance differ from a social evening (data/dance-contests.yaml): the part on the page of the dance and the
tables of docs/model/social-and-contests.md. Reading the file also checks it."""
from __future__ import annotations

import functools
import html
import sys
from pathlib import Path
from typing import TYPE_CHECKING

import yaml
from _vocabulary import slug

if TYPE_CHECKING:
    from collections.abc import Callable

CONTESTS = Path(__file__).resolve().parent.parent / "data" / "dance-contests.yaml"
CONTEST_PAGE = "social-and-contests.md"
SCOPES = {"federation": "Rules of a federation", "event": "Rules of one event", "guide": "No rules, a description"}


def fail(message: str) -> None:
    sys.exit(f"{CONTESTS.name}: {message}")


def check_keys(item: dict, required: set[str], optional: set[str], where: str) -> None:
    if wrong := (required - item.keys()) | (item.keys() - required - optional):
        fail(f"{where} has missing or unknown keys: {', '.join(sorted(wrong))}")


def statements(entry: dict) -> list[dict]:
    return [*entry["contests"], *entry.get("notes", [])]


@functools.cache
def contest_data() -> dict:
    data = yaml.safe_load(CONTESTS.read_text(encoding="utf-8"))
    check_keys(data, {"sources", "dances"}, set(), "the file")
    for key, source in data["sources"].items():
        check_keys(source, {"title", "url", "read", "scope"}, set(), f"the source {key}")
        if source["scope"] not in SCOPES:
            fail(f"the source {key} has the unknown scope {source['scope']}")
    for dance, entry in data["dances"].items():
        check_keys(entry, {"contests"}, {"notes"}, dance)
        for contest in entry["contests"]:
            where = f"{dance}, {contest.get('name', 'a contest')}"
            check_keys(contest, {"name", "partner", "dancing", "music", "source"}, {"tempo"}, where)
            if "tempo" in contest and not (len(contest["tempo"]) == 2 and contest["tempo"][0] < contest["tempo"][1]):
                fail(f"{where} needs two rising numbers as its tempo")
        for note in entry.get("notes", []):
            check_keys(note, {"text", "source"}, set(), f"a note of {dance}")
    used = {item["source"] for entry in data["dances"].values() for item in statements(entry)}
    if wrong := used ^ data["sources"].keys():
        fail(f"sources that are not listed or not used: {', '.join(sorted(wrong))}")
    return data


def check_dances(current: set[str]) -> None:
    if unknown := contest_data()["dances"].keys() - current:
        fail(f"unknown or deprecated dances: {', '.join(sorted(unknown))}")


def social_band(dance: dict) -> tuple[int, int] | None:
    """The tempos of a social evening. The band of a ballroom dance is the contest tempo, so only its wide band counts."""
    prefix = "tempo_wide" if dance["tradition"].startswith("ballroom-") else "tempo"
    return (dance[f"{prefix}_min"], dance[f"{prefix}_max"]) if f"{prefix}_min" in dance else None


def is_estimate(dance: dict) -> bool:
    return dance["tempo_note"].startswith("Estimate")


def text(value: str) -> str:
    return html.escape(value, quote=False)


def contest_section(dance: dict) -> list[str]:
    """The part of a dance page; empty for a dance without a source."""
    entry = contest_data()["dances"].get(dance["canonical"])
    if entry is None:
        return []
    out = ["## In contests", "",
           "| Contest | Partner | Dancing | Who picks the music | BPM |", "|---|---|---|---|---|"]
    for contest in entry["contests"]:
        tempo = "–".join(map(str, contest.get("tempo", [])))
        cells = " | ".join(text(contest[key]) for key in ("partner", "dancing", "music"))
        out.append(f"| **{text(contest['name'])}** | {cells} | {tempo} |")
    out.append("")
    if band := social_band(dance):
        estimate = ", by our own estimate" if is_estimate(dance) else ""
        out += [f"For comparison, the music of a social evening is mostly at {band[0]}–{band[1]} BPM{estimate}.", ""]
    if notes := entry.get("notes"):
        out += [*(f"- {text(note['text'])}" for note in notes), ""]
    sources = [contest_data()["sources"][key] for key in dict.fromkeys(item["source"] for item in statements(entry))]
    for scope, label in SCOPES.items():
        if links := [f"[{text(s['title'])}]({s['url']})" for s in sources if s["scope"] == scope]:
            out += [f"**{label}:** {' · '.join(links)}", ""]
    return [*out, f"More: [Social dancing and contests](../{CONTEST_PAGE})", ""]


def dance_link(name: str) -> str:
    return f"[{name}](dances/{slug(name)}.md#in-contests)"


def tempo_table(dances: dict[str, dict], bar: Callable[..., str]) -> str:
    """Every dance with a contest tempo: the social band beside the bands of its contests, on one scale."""
    rows = ["| Dance | Social evening | Contest |", "|---|---|---|"]
    for name, entry in contest_data()["dances"].items():
        timed = [contest for contest in entry["contests"] if "tempo" in contest]
        if timed:
            band = social_band(dances[name])
            contests = "<br>".join(f"{bar(*contest['tempo'], name)} {text(contest['name'])}" for contest in timed)
            social = bar(*band, name) if band else "no source"
            mark = " estimate" if band and is_estimate(dances[name]) else ""
            rows.append(f"| {dance_link(name)} | {social}{mark} | {contests} |")
    return "\n".join(rows)


def rules_table() -> str:
    users: dict[str, list[str]] = {}
    for name, entry in contest_data()["dances"].items():
        for key in dict.fromkeys(item["source"] for item in statements(entry)):
            users.setdefault(key, []).append(dance_link(name))
    out: list[str] = []
    for scope, label in SCOPES.items():
        out += [f"### {label}", "", "| Source | Dances |", "|---|---|",
                *(f"| [{text(source['title'])}]({source['url']}) | {' · '.join(users[key])} |"
                  for key, source in contest_data()["sources"].items() if source["scope"] == scope), ""]
    return "\n".join(out).rstrip()

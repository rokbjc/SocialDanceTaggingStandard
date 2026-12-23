"""The videos of the line-ups (data/line-up-pages.yaml) for the pages of the vocabulary."""
from __future__ import annotations

import functools
import html
import re
import sys

import yaml
from _video import player
from _vocabulary import LINE_UP_PAGES, load

KINDS = {"then": "Then", "also": "Another side", "now": "Now"}
REQUIRED = {"kind", "id", "title", "year", "why"}


def stop(problem: str) -> None:
    sys.exit(f"{LINE_UP_PAGES.name}: {problem}")


def check_video(line_up: str, video: dict) -> None:
    if wrong := (REQUIRED - video.keys()) | (video.keys() - REQUIRED - {"source"}):
        stop(f"{line_up}: missing or unknown keys: {', '.join(sorted(wrong))}")
    if video["kind"] not in KINDS or not re.fullmatch(r"[\w-]{11}", video["id"]):
        stop(f"{line_up}: {video['title']!r} has an unknown kind or a wrong id")
    source = video.get("source", {"name": "", "url": "https://"})
    if source.keys() != {"name", "url"} or not source["url"].startswith("https://"):
        stop(f"{line_up}: {video['title']!r} needs a source with a name and an https url")


@functools.cache
def videos() -> dict[str, list[dict]]:
    """Line-up -> its videos."""
    listed = yaml.safe_load(LINE_UP_PAGES.read_text(encoding="utf-8"))["videos"]
    if unknown := listed.keys() - {v["canonical"] for v in load("core/instrumentation.yaml")["values"]}:
        stop(f"videos of unknown line-ups: {', '.join(sorted(unknown))}")
    for line_up, of_one in listed.items():
        for video in of_one:
            check_video(line_up, video)
        if missing := {"then", "now"} - {video["kind"] for video in of_one}:
            stop(f"{line_up} has no video for: {', '.join(sorted(missing))}")
    ids = [video["id"] for of_one in listed.values() for video in of_one]
    if twice := {i for i in ids if ids.count(i) > 1}:
        stop(f"a video stands twice: {', '.join(sorted(twice))}")
    return listed


def video_section(line_up: str) -> list[str]:
    frames: list[str] = []
    for video in videos().get(line_up, []):
        title = html.escape(f"{video['title']} ({video['year']})")
        caption = f"<strong>{KINDS[video['kind']]}: {title}</strong><br>{html.escape(video['why'])}"
        if source := video.get("source"):
            caption += f'<br><small>Source: <a href="{html.escape(source["url"])}">{html.escape(source["name"])}</a></small>'
        frames += ["<figure>", player(video["id"], title), f"<figcaption>{caption}</figcaption>", "</figure>"]
    return ['<div class="sdts-videos">', *frames, "</div>", ""] if frames else []

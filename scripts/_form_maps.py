"""The map of a recording under the description of its song form (data/form-maps.yaml, docs/javascripts/sdts-map.js)."""
from __future__ import annotations

import functools
import html
import json
import pathlib
import re

import yaml

from _vocabulary import load

FORM_MAPS = pathlib.Path(__file__).resolve().parent.parent / "data" / "form-maps.yaml"

_VIDEO_ID = re.compile(r"[\w-]{11}")
_SECTIONS = re.compile(r"[A-Z]\d+(\+[A-Z]\d+)*")


def _sections(pattern: str) -> list[tuple[str, int]]:
    """The lettered sections of a chorus; none for a form whose pattern is described in words."""
    if not _SECTIONS.fullmatch(pattern):
        return []
    return [(part[0], int(part[1:])) for part in pattern.split("+")]


def _marks(form: str, entry: dict) -> list[dict]:
    marks = entry["marks"]
    times = [mark["at"] for mark in marks]
    if "end" in entry:
        times.append(entry["end"])
    if any(not isinstance(at, int | float) or at < 0 for at in times) or times != sorted(set(times)):
        raise ValueError(f"form-maps.yaml: {form}: the marks and the end are rising numbers of seconds")
    return marks


@functools.cache
def _maps() -> dict[str, dict]:
    entries = yaml.safe_load(FORM_MAPS.read_text(encoding="utf-8"))["maps"]
    forms = {v["id"]: v for v in load("core/song_form.yaml")["values"]}
    out: dict[str, dict] = {}
    for entry in entries:
        form = entry["form"]
        if form not in forms or form in out:
            raise ValueError(f"form-maps.yaml: '{form}' is not a song form, or it has two maps")
        if not _VIDEO_ID.fullmatch(entry["youtube"]):
            raise ValueError(f"form-maps.yaml: {form}: '{entry['youtube']}' is not the id of a video")
        out[form] = {"form": form, "youtube": entry["youtube"], "label": entry["label"],
                     "sections": _sections(forms[form]["pattern"]), "marks": _marks(form, entry),
                     "end": entry.get("end")}
    return out


def form_map_section(form: str) -> list[str]:
    """The holder of the map; the script shows it when there are marks, or when the reader takes them."""
    if (entry := _maps().get(form)) is None:
        return []
    return [f'<div class="sdts-map" data-map="{html.escape(json.dumps(entry, ensure_ascii=False))}" hidden></div>', ""]

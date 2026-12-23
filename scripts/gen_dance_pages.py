#!/usr/bin/env python3
"""Generate one page per dance (docs/model/dances/) and the tables of docs/model/social-and-contests.md.

Sources: data/dance-pages.yaml (introduction, videos and what to listen for), data/example-tracks.yaml,
data/dance-links.yaml, data/dance-evenings.yaml, data/dance-contests.yaml, data/origins.yaml and data/vocabulary/.
"""
from __future__ import annotations

import functools
import html
import re
import sys
from pathlib import Path
from urllib.parse import quote_plus

import yaml
from _contests import CONTEST_PAGE, check_dances, contest_section, rules_table, tempo_table
from _origins import TITLE as ORIGIN_TITLE
from _origins import origin_section
from _relations import graph
from _vocabulary import is_current_dance, load, pack_file
from _vocabulary import slug as term_slug
from gen_field_docs import ROOT
from gen_start_page import EXAMPLES, replace_part, value_link
from gen_vocab_docs import REVIEW_PENDING, tempo_bar, wikipedia_link

OUT = ROOT / "docs" / "model" / "dances"
DANCE_PAGES = ROOT / "data" / "dance-pages.yaml"
EVENINGS = ROOT / "data" / "dance-evenings.yaml"
DOCS_ROOT = "../../"
VIDEO_KINDS = {"authentic": "Then", "modern": "Now"}
TEMPO_SCALE = (40, 320)
TEMPO_MARK = 50
PAGE_KEYS = {"dance", "intro", "beside", "videos", "listen"}
VIDEO_KEYS = {"id", "spare", "start", "title", "year", "caption"}
# (field, its role in the selection rule) -> how the line of the page starts.
# A field that decides beside an earlier one reads as MUST_FIT.
MUST_FIT = {"rhythmic_feel": "Rhythm must fit too.", "genre": "Genre must fit too."}
IMPORTANCE = {("bpm", "decides"): "Tempo decides.", ("bpm", "helps"): "Tempo helps.", ("bpm", "open"): "Tempo is open.",
              ("rhythmic_feel", "decides"): "Rhythm decides.", ("rhythmic_feel", "first"): "Rhythm decides.",
              ("rhythmic_feel", "helps"): "Rhythm helps.",
              ("rhythmic_feel", "next"): "Rhythm decides when the genre is not clear.",
              ("rhythmic_feel", "free"): "No single rhythm decides.", ("rhythmic_feel", "open"): "Rhythm is open.",
              ("genre", "decides"): "Genre decides.", ("genre", "first"): "Genre decides.",
              ("genre", "helps"): "Genre helps.", ("genre", "open"): "Genre is open."}
YOUTUBE_LINK = re.compile(r"https://www\.youtube\.com/watch\?v=([\w-]{11})")


def require(entry: dict, keys: set[str], where: str, source: Path = DANCE_PAGES) -> None:
    if missing := keys - entry.keys():
        sys.exit(f"{source.name}: {where} lacks {', '.join(sorted(missing))}")


def player(video_id: str, title: str, start: int = 0) -> str:
    return (f'<iframe src="https://www.youtube-nocookie.com/embed/{video_id}?start={start}" title="{title}" '
            'loading="lazy" referrerpolicy="strict-origin-when-cross-origin" '
            'allow="encrypted-media; picture-in-picture" allowfullscreen></iframe>')


def video_frame(video: dict, kind: str) -> list[str]:
    require(video, VIDEO_KEYS, f"a video ({kind})")
    if any(not re.fullmatch(r"[\w-]{11}", video[key]) for key in ("id", "spare")):
        sys.exit(f"{DANCE_PAGES.name}: {video['title']!r} needs YouTube ids of 11 characters")
    title = html.escape(f"{video['title']} ({video['year']})")
    return ["<figure>",
            player(video["id"], title, int(video["start"])),
            f"<figcaption><strong>{VIDEO_KINDS[kind]}: {title}</strong><br>{html.escape(video['caption'])}</figcaption>",
            "</figure>"]


@functools.cache
def comment_form() -> str:
    """The address of the comment form, from the settings of the site."""
    settings = (ROOT / "mkdocs.yml").read_text(encoding="utf-8")
    if not (found := re.search(r"^  comment_form: (\S+\{page\})$", settings, re.MULTILINE)):
        sys.exit("mkdocs.yml: extra.comment_form with {page} is missing")
    return found[1]


def video_wanted(dance: str) -> list[str]:
    form = comment_form().replace("{page}", quote_plus(f"{dance}: video"))
    return [f"**No video yet.** Do you dance it? [Suggest one]({form}) that shows it on a social dance floor. "
            f"[What we look for]({DOCS_ROOT}contribute.md#a-video-for-a-dance)", ""]


def tempo_chart(dance: dict, compared: list[dict]) -> list[str]:
    """The tempo band of the dance above the bands of the dances it is compared with."""
    low, high = TEMPO_SCALE
    rows = ['<div class="sdts-tempo" markdown="1">', ""]
    for v in [dance, *compared]:
        if not low <= v["tempo_min"] < v["tempo_max"] <= high:
            sys.exit(f"{v['canonical']}: the tempo band does not fit the scale of {low} to {high} BPM")
        left = 100 * (v["tempo_min"] - low) / (high - low)
        width = 100 * (v["tempo_max"] - v["tempo_min"]) / (high - low)
        this = " sdts-tempo__this" if v is dance else ""
        rows.append(f'- {value_link("dance", v["canonical"], DOCS_ROOT)} <span class="sdts-tempo__track">'
                    f'<span class="sdts-tempo__band{this}" style="left:{left:.1f}%;width:{width:.1f}%"></span></span> '
                    f'<span>{v["tempo_min"]}–{v["tempo_max"]}</span>')
    marks = "".join(f'<span style="left:{100 * (bpm - low) / (high - low):.1f}%">{bpm}</span>'
                    for bpm in range(TEMPO_MARK, high, TEMPO_MARK))
    axis = f'<div class="sdts-tempo__axis" aria-hidden="true"><div>{marks}</div></div>'
    return [*rows, "", axis, "", "</div>"]


def core_feels(dance: dict) -> list[str]:
    """The rhythmic feels that the vocabulary names as the core of this dance."""
    anchored = load("feel_scenes.yaml")["feels"]
    return [feel["canonical"] for feel in load("core/rhythmic_feel.yaml")["values"]
            if dance["id"] in (anchored.get(feel["id"], {}).get("anchors") or [])]


@functools.cache
def evenings() -> dict[str, list[dict]]:
    """The dance -> the kinds of event where people dance it, the most usual first."""
    current = {v["canonical"] for pack in load("manifest.yaml")["packs"]
               for v in load(f"packs/{pack}/dances.yaml")["values"] if is_current_dance(v)}
    data = yaml.safe_load(EVENINGS.read_text(encoding="utf-8"))
    require(data, {"sources", "dances"}, "the file", EVENINGS)
    for url, source in data["sources"].items():
        require(source, {"title", "read"}, f"the source {url}", EVENINGS)
    if unknown := data["dances"].keys() - current:
        sys.exit(f"{EVENINGS.name}: unknown or deprecated dances: {', '.join(sorted(unknown))}")
    used = set()
    for name, places in data["dances"].items():
        for place in places:
            require(place, {"at", "search", "sources"}, f"a place of {name}", EVENINGS)
            if not place["sources"]:
                sys.exit(f"{EVENINGS.name}: {name} at {place['at']} has no source")
            used.update(place["sources"])
        if len({place["at"] for place in places}) < len(places):
            sys.exit(f"{EVENINGS.name}: {name} names a kind of event twice")
    if wrong := used ^ data["sources"].keys():
        sys.exit(f"{EVENINGS.name}: sources that are not listed or not used: {', '.join(sorted(wrong))}")
    return data["dances"]


def danced_at(dance: dict) -> str:
    """The kinds of event of the dance, each linked to a web search for such events."""
    return " · ".join(f'[{place["at"]}](https://www.google.com/search?q={quote_plus(place["search"])} '
                      f'"Search the web: {html.escape(place["search"])}")'
                      + (f' ({place["where"]})' if "where" in place else "")
                      for place in evenings().get(dance["canonical"], []))


def facts(dance: dict, pack: str, with_music: bool) -> list[str]:
    """What a DJ needs first, one line each; a fact that the data does not state is left out.

    `with_music` is off for a dance whose tempo, genres and rhythm stand in its selection rule.
    """
    rows = []
    if with_music and "tempo_min" in dance:
        rows.append(("Tempo", f"**{dance['tempo_min']}–{dance['tempo_max']}** beats per minute"))
    if with_music and (genres := dance.get("typical_genres")):
        rows.append(("Music", " · ".join(value_link("genre", genre, DOCS_ROOT) for genre in genres)))
    if with_music and (feels := core_feels(dance)):
        rows.append(("Rhythm", " · ".join(value_link("rhythmic_feel", feel, DOCS_ROOT) for feel in feels)))
    if events := danced_at(dance):
        rows.append(("Danced at", events))
    family = load(f"packs/{pack}/pack.yaml")["display_name"]
    rows += [("Family", f"[{family}]({DOCS_ROOT}model/vocabulary/{pack_file(pack)})"),
             ("In the tag", f"`{dance['canonical']}`" + (", short for International" if dance["canonical"].endswith("(Intl)") else ""))]
    return ['<div class="sdts-facts" markdown="1">', "",
            *(f"- <span>{name}</span> <span markdown=\"span\">{value}</span>" for name, value in rows), "", "</div>"]


def introduction(dance: dict, entry: dict, pack: str) -> list[str]:
    out = [f"{entry['intro']} Wikipedia: {wikipedia_link(dance['canonical'])}.", ""]
    if load(f"packs/{pack}/pack.yaml").get("validation") == REVIEW_PENDING:
        out += ["⚠ No expert has confirmed the tags of this dance yet. "
                f"[What this means]({DOCS_ROOT}model/vocabulary/{pack_file(pack)}#{REVIEW_PENDING})", ""]
    return out


def overview_and_listening(entry: dict, overview: list[str]) -> list[str]:
    videos = entry["videos"]
    if unknown := videos.keys() - VIDEO_KINDS.keys():
        sys.exit(f"{DANCE_PAGES.name}: {entry['dance']} has unknown videos: {', '.join(sorted(unknown))}")
    frames = [line for kind in VIDEO_KINDS if kind in videos for line in video_frame(videos[kind], kind)]
    out = ['<div class="sdts-videos" markdown="1">', *overview, *frames, "</div>", ""]
    if not frames:
        out += video_wanted(entry["dance"])
    out += ["## What to listen for", "", '<div class="grid cards" markdown="1">', ""]
    for point in entry["listen"]:
        require(point, {"hear", "dance"}, f"a listening point of {entry['dance']}")
        out += [f"-   **{point['hear']}**", "", f"    {point['dance']}", ""]
    return [*out, "</div>", ""]


def is_ballroom(dance: dict) -> bool:
    return dance["tradition"].startswith("ballroom-")


def neighbours(dance: dict, entry: dict, dances: dict[str, dict]) -> list[dict]:
    """The dances that the tempo chart compares with this one."""
    if unknown := [n for n in entry["beside"] if "tempo_min" not in dances.get(n, {})]:
        sys.exit(f"{DANCE_PAGES.name}: {entry['dance']} stands beside dances without a tempo: {', '.join(unknown)}")
    if entry["beside"] and "tempo_min" not in dance:
        sys.exit(f"{DANCE_PAGES.name}: {entry['dance']} has no tempo, so `beside` must be empty")
    return [dances[n] for n in entry["beside"]]


def tempo_places(dance: dict) -> tuple[str, str]:
    """Where the tempo of this dance is counted, and where that of a dance of the other kind is."""
    competition, social = "in ballroom competitions", "on a social floor"
    return (competition, social) if is_ballroom(dance) else (social, competition)


def tempo_comparison(dance: dict, compared: list[dict]) -> list[str]:
    here, elsewhere = tempo_places(dance)
    note = f"Beats per minute {here}, beside dances that share music or dancers with it."
    if others := [v["canonical"] for v in compared if is_ballroom(v) != is_ballroom(dance)]:
        note += f" For {' and '.join(others)}, the numbers are those {elsewhere}."
    return [note, "", *tempo_chart(dance, compared), ""]


def tempo(dance: dict, compared: list[dict]) -> list[str]:
    if "tempo_min" not in dance:
        return []
    if not compared:
        band = f"{dance['tempo_min']}–{dance['tempo_max']} beats per minute {tempo_places(dance)[0]}."
        return ["## How fast", "", band, ""]
    return ["## How fast", "", *tempo_comparison(dance, compared)]


def track_frame(track: dict) -> list[str]:
    """The recording, why it is an example of the dance, and its genre and rhythmic feel."""
    name = html.escape(f"{track['artist']}: {track['title']}")
    require(track, {"why"}, name, EXAMPLES)
    ids = [found[1] for url in track["links"] if (found := YOUTUBE_LINK.fullmatch(url))]
    if not ids:
        sys.exit(f"{EXAMPLES.name}: {name} has no YouTube link")
    why = html.escape(track["why"], quote=False)
    tags = " · ".join(value_link(field, track[field], DOCS_ROOT) for field in ("genre", "rhythmic_feel"))
    return ['<figure markdown="1">', player(ids[0], name),
            f'<figcaption markdown="span">**{name}**<br>{why}<br>{tags}</figcaption>', "</figure>"]


def recordings(example: dict | None) -> list[str]:
    if not example:
        return []
    frames = [line for track in example["tracks"] for line in track_frame(track)]
    lead = "A recording that shows" if len(example["tracks"]) == 1 else "Recordings that show"
    return [f"{lead} what dancers look for:", "", '<div class="sdts-videos" markdown="1">', *frames, "</div>", ""]


def music(dance: dict, example: dict | None) -> list[str]:
    out = recordings(example)
    if genres := dance.get("typical_genres"):
        out = [f"Typical genres: {' · '.join(value_link('genre', g, DOCS_ROOT) for g in genres)}", "", *out]
    return ["## Which music", "", *out] if out else []


def role(field: str, rule: dict) -> str:
    """How much the field counts in the rule; "free" if the rule only rules out some of its values."""
    if field in rule["decides"]:
        return "decides"
    if field in rule.get("helps", []):
        return "helps"
    for step in rule["decides"]:
        if isinstance(step, dict) and field in step["first_of"]:
            return "first" if field == step["first_of"][0] else "next"
    return "free" if field in rule.get("rules_out", {}) else "open"


def importance(field: str, rule: dict) -> str:
    first = rule["decides"][0]
    leads = field == first or isinstance(first, dict) and field in first["first_of"]
    if role(field, rule) in ("decides", "first") and not leads:
        return MUST_FIT[field]
    return IMPORTANCE[field, role(field, rule)]


def listed(field: str, values: list[str], joint: str = "or") -> str:
    *others, last = [value_link(field, value, DOCS_ROOT) for value in values]
    return f"{', '.join(others)} {joint} {last}." if others else f"{last}."


def tempo_in_words(dance: dict) -> str:
    if "tempo_min" not in dance:
        return "This standard has no tempo for this dance yet."
    band = f"{dance['tempo_min']} to {dance['tempo_max']} beats a minute"
    if dance["tempo_note"].startswith("Estimate"):
        return f"About {band}. This is an estimate."
    wide = f" The dance also works from {dance['tempo_wide_min']} to {dance['tempo_wide_max']}." if "tempo_wide_min" in dance else ""
    if is_ballroom(dance):
        return f"{band} in competitions.{wide}"
    if not wide:
        return f"{band}."
    text = f"{band} is comfortable.{wide}"
    fast = " The fastest songs are for experienced dancers." if dance["tempo_wide_max"] > dance["tempo_max"] else ""
    return text + fast


def rhythm_in_words(dance: dict, rule: dict) -> str:
    ruled_out = rule.get("rules_out", {}).get("rhythmic_feel")
    leave_out = f"Leave out {listed('rhythmic_feel', ruled_out, 'and')}" if ruled_out else ""
    match role("rhythmic_feel", rule):
        case "free":
            return leave_out
        case "open":
            return "This standard names no rhythm for this dance yet."
        case "first":
            return f"{listed('rhythmic_feel', core_feels(dance))} If the rhythm is not tagged, look at the genre."
        case _:
            return f"{listed('rhythmic_feel', core_feels(dance))} {leave_out}".rstrip()


def genre_in_words(dance: dict) -> str:
    if not dance.get("typical_genres"):
        return "This standard names no genre for this dance yet."
    return listed("genre", dance["typical_genres"])


def how_to_choose(dance: dict, rule: dict, compared: list[dict], example: dict | None) -> list[str]:
    """The selection rule in words, then the tempo chart and the recordings."""
    if unworded := [f for f in ("bpm", "rhythmic_feel", "genre") if (f, role(f, rule)) not in IMPORTANCE]:
        sys.exit(f"selection_rules.yaml: {dance['canonical']} gives {', '.join(unworded)} a role that has no page text")
    known = {"bpm": "tempo_min" in dance, "rhythmic_feel": bool(core_feels(dance)),
             "genre": bool(dance.get("typical_genres"))}
    if unused := [f for f, present in known.items() if present and role(f, rule) == "open"]:
        sys.exit(f"selection_rules.yaml: {dance['canonical']} has data for {', '.join(unused)}, but its rule leaves it out")
    details = {"bpm": tempo_in_words(dance), "rhythmic_feel": rhythm_in_words(dance, rule),
               "genre": genre_in_words(dance)}
    lines = [f"- **{importance(field, rule)}** {detail}" for field, detail in details.items()]
    return ["## How to choose a song", "", *lines, "",
            *(tempo_comparison(dance, compared) if compared else []), *recordings(example)]


def origin(dance: dict) -> list[str]:
    section = origin_section("dance", dance["canonical"])
    return [f"## {ORIGIN_TITLE}", "", *section] if section else []


def in_the_tag(dance: dict, pack: str) -> list[str]:
    name = dance["canonical"]
    also = " or ".join(f"`{alias}`" for alias in dance.get("aliases") or [])
    return ["## In the tag", "",
            f"Write `{name}` in the field [Dance]({DOCS_ROOT}standard/fields/sdts/dance.md). "
            + (f"Programs also understand {also}. " if also else "")
            + f"See it in the [list of dances]({DOCS_ROOT}model/vocabulary/{pack_file(pack)}#dance-{term_slug(name)}).", ""]


def dance_page(dance: dict, pack: str, entry: dict, example: dict | None, dances: dict[str, dict]) -> str:
    compared = neighbours(dance, entry, dances)
    rule = load("selection_rules.yaml")["rules"].get(dance["id"])
    return "\n".join([
        f"# {dance['canonical']}", "",
        *graph("dances", dance),
        *introduction(dance, entry, pack),
        *overview_and_listening(entry, facts(dance, pack, with_music=rule is None)),
        *origin(dance),
        *(how_to_choose(dance, rule, compared, example) if rule
          else [*tempo(dance, compared), *music(dance, example)]),
        *contest_section(dance),
        *in_the_tag(dance, pack),
        "<!-- Generated by scripts/gen_dance_pages.py; its first lines list the sources. -->", ""])


def page_entries(dances: dict[str, dict]) -> dict[str, dict]:
    """Dance -> its hand-written entry; every current dance has exactly one."""
    entries = {}
    for entry in yaml.safe_load(DANCE_PAGES.read_text(encoding="utf-8")):
        name = entry.get("dance", "an entry")
        require(entry, PAGE_KEYS, name)
        if name in entries:
            sys.exit(f"{DANCE_PAGES.name}: {name} is listed more than once")
        entries[name] = entry
    if wrong := entries.keys() ^ dances.keys():
        sys.exit(f"{DANCE_PAGES.name}: unknown dance or dance without an entry: {', '.join(sorted(wrong))}")
    return entries


def write_contest_page(dances: dict[str, dict]) -> None:
    page = OUT.parent / CONTEST_PAGE
    text = page.read_text(encoding="utf-8")
    for name, content in (("contest-tempo", tempo_table(dances, tempo_bar)), ("contest-rules", rules_table())):
        text = replace_part(text, name, content, page)
    page.write_text(text, encoding="utf-8", newline="\n")


def main() -> None:
    packs = {pack: [v for v in load(f"packs/{pack}/dances.yaml")["values"] if is_current_dance(v)]
             for pack in load("manifest.yaml")["packs"]}
    dances = {v["canonical"]: v for values in packs.values() for v in values}
    entries = page_entries(dances)
    check_dances(set(dances))
    examples = {e["dance"]: e for e in yaml.safe_load(EXAMPLES.read_text(encoding="utf-8"))["typical"]}
    pages = {f"{term_slug(v['canonical'])}.md":
             dance_page(v, pack, entries[v["canonical"]], examples.get(v["canonical"]), dances)
             for pack, values in packs.items() for v in values}
    if len(pages) != len(dances):
        sys.exit("two dances share the file name of a page")
    OUT.mkdir(parents=True, exist_ok=True)
    for old in OUT.glob("*.md"):
        if old.name not in pages:
            old.unlink()
    for name, page in pages.items():
        (OUT / name).write_text(page, encoding="utf-8", newline="\n")
    write_contest_page(dances)
    print(f"Wrote {len(pages)} dance pages, {sum(bool(e['videos']) for e in entries.values())} of them with videos")


if __name__ == "__main__":
    main()

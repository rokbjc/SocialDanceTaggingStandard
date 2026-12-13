"""The pictures on the start page: a record, and the sections of a track on a line of bars.

The wave is drawn, not measured.
"""
from __future__ import annotations

import html
from collections.abc import Iterator

WIDTH, HEIGHT = 720, 226
LEFT, RIGHT = 24, WIDTH - 24
MIDDLE = 112
WAVE_TOP, WAVE_BOTTOM = 62, 162
PART_BARS = 8
COLUMNS_PER_BAR = 2
PLAIN = "#8f8d85"
COLOUR = {"A": "#4568b2", "B": "#c76a14"}


def _text(x: float, y: int, text: str, *, anchor: str = "middle", attributes: str = "") -> str:
    return f'<text x="{x:.1f}" y="{y}" text-anchor="{anchor}"{attributes}>{text}</text>'


def record_picture(artist: str, title: str, year: int) -> str:
    artist, title = html.escape(artist), html.escape(title)
    grooves = [f'<circle cx="120" cy="120" r="{r}" fill="none" stroke="#3a3a40" stroke-width="0.8"/>'
               for r in range(58, 114, 5)]
    return "\n".join([
        '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 240 240" width="240" height="240" role="img" '
        'font-family="-apple-system,Segoe UI,sans-serif" text-anchor="middle">',
        f"<title>{artist}: {title} ({year})</title>",
        '<circle cx="120" cy="120" r="119" fill="#17171a" stroke="#4a4a52"/>',
        *grooves,
        # Two opposite wedges of reflected light.
        '<path d="M120 120 L62 20 A116 116 0 0 1 92 8 Z M120 120 L178 220 A116 116 0 0 1 148 232 Z" '
        'fill="#ffffff" opacity="0.09"/>',
        '<circle cx="120" cy="120" r="54" fill="#c76a14"/>',
        f'<text x="120" y="98" font-size="11" font-weight="600" fill="#ffffff">{title}</text>',
        '<circle cx="120" cy="120" r="4" fill="#f7f7f5"/>',
        f'<text x="120" y="142" font-size="10" fill="#ffffff">{artist}</text>',
        f'<text x="120" y="156" font-size="10" fill="#ffffff">{year}</text>',
        "</svg>", ""])


def track_picture(sections: list[dict]) -> str:
    total = sum(s["bars"] for s in sections)

    def x_of(bar: float) -> float:
        return LEFT + (RIGHT - LEFT) * bar / total

    def wave(first_bar: int, bars: int, loudness: int, colour: str, seed: int) -> Iterator[str]:
        # Integer pseudo-random numbers: the output must be identical on every platform.
        state = seed
        step = x_of(1 / COLUMNS_PER_BAR) - x_of(0)
        for column in range(bars * COLUMNS_PER_BAR):
            state = (state * 1103515245 + 12345) % 2**31
            half = loudness - (state >> 16) % 13
            x = x_of(first_bar + column / COLUMNS_PER_BAR) + step * 0.2
            yield (f'<rect x="{x:.1f}" y="{MIDDLE - half}" width="{step * 0.6:.1f}" height="{2 * half}" rx="0.8" '
                   f'fill="{colour}"/>')

    out = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {WIDTH} {HEIGHT}" width="{WIDTH}" '
           f'height="{HEIGHT}" role="img" font-family="-apple-system,Segoe UI,sans-serif" font-size="14" '
           f'fill="#33332f">',
           "<title>" + ", ".join(f"{s['name']}: {s['bars']} bars" for s in sections) + "</title>",
           f'<rect x="0.5" y="0.5" width="{WIDTH - 1}" height="{HEIGHT - 1}" rx="8" fill="#f7f7f5" stroke="#e3e3df"/>']
    bar = 0
    for section in sections:
        form = section.get("form", "")
        bars = section["bars"]
        if form and len(form) * PART_BARS != bars:
            raise ValueError(f"section {section['name']}: form {form} does not fill {bars} bars")
        centre = x_of(bar + bars / 2)
        if bar:
            out.append(f'<line x1="{x_of(bar):.1f}" y1="{WAVE_TOP}" x2="{x_of(bar):.1f}" y2="210" stroke="#33332f"/>')
        anchor, title_x = ("start", LEFT) if bar == 0 else ("middle", centre)
        out.append(_text(title_x, 26, section["name"], anchor=anchor, attributes=' font-weight="600"'))
        if "detail" in section:
            out.append(_text(title_x, 45, section["detail"], anchor=anchor))
        out.append(_text(centre, 208, f"{bars} bars" if bars > PART_BARS else str(bars), attributes=' fill="#6b6a63"'))
        if not form:
            out += wave(bar, bars, section["loudness"], PLAIN, seed=bar + 1)
        for index, letter in enumerate(form):
            first = bar + index * PART_BARS
            if index:
                out.append(f'<line x1="{x_of(first):.1f}" y1="{WAVE_TOP}" x2="{x_of(first):.1f}" y2="{WAVE_BOTTOM + 20}" '
                           f'stroke="#a5a39b" stroke-dasharray="3 3"/>')
            out += wave(first, PART_BARS, section["loudness"] + (4 if letter == "B" else 0), COLOUR[letter],
                        seed=first + 1)
            out.append(_text(x_of(first + PART_BARS / 2), 182, letter,
                             attributes=f' font-size="16" font-weight="600" fill="{COLOUR[letter]}"'))
        bar += bars
    return "\n".join([*out, "</svg>", ""])

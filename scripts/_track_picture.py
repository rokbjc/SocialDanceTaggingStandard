"""The picture on the start page: an invented swing track on a time line, with the fields that describe it."""
from __future__ import annotations

from collections.abc import Iterator

BPM = 160
INTRO_BARS = 8
SECTION_BARS = 8
FORM = "AABA"
CHORUSES = 3
BARS_TOTAL = INTRO_BARS + CHORUSES * len(FORM) * SECTION_BARS

WIDTH, HEIGHT = 720, 250
LEFT, RIGHT = 24, WIDTH - 24
MIDDLE = 128
COLUMNS_PER_BAR = 2
COLOUR = {"intro": "#b4b2a9", "A": "#4568b2", "B": "#d17a22"}
# Half the height of the wave in each part; the last chorus is the loudest.
LOUDNESS = {"intro": 16, "A": 34, "B": 44}


def _seconds(bars: int) -> int:
    return round(bars * 4 * 60 / BPM)


def _clock(seconds: int) -> str:
    return f"{seconds // 60}:{seconds % 60:02d}"


def _x(bar: float) -> float:
    return round(LEFT + (RIGHT - LEFT) * bar / BARS_TOTAL, 1)


def _parts() -> Iterator[tuple[str, int, int]]:
    """(part, first bar, number of the chorus); the intro belongs to chorus 0."""
    yield "intro", 0, 0
    for chorus in range(CHORUSES):
        for index, letter in enumerate(FORM):
            yield letter, INTRO_BARS + (chorus * len(FORM) + index) * SECTION_BARS, chorus + 1


def _wave() -> Iterator[str]:
    # Integer pseudo-random numbers: the output must be identical on every platform.
    state = 7
    step = (_x(1) - _x(0)) / COLUMNS_PER_BAR
    for part, first_bar, chorus in _parts():
        for column in range(SECTION_BARS * COLUMNS_PER_BAR):
            state = (state * 1103515245 + 12345) % 2**31
            half = LOUDNESS[part] + 4 * chorus - (state >> 16) % 15
            x = _x(first_bar + column / COLUMNS_PER_BAR)
            yield (f'<rect x="{x}" y="{MIDDLE - half}" width="{step - 1.2:.1f}" height="{2 * half}" rx="1" '
                   f'fill="{COLOUR[part]}"/>')


def track_picture() -> str:
    end = _clock(_seconds(BARS_TOTAL))
    groove = _clock(_seconds(INTRO_BARS))
    intro_end = _x(INTRO_BARS)
    title = (f"An invented track on a time line: the intro lasts {_seconds(INTRO_BARS)} seconds, then the {FORM} form "
             f"plays {CHORUSES} times and the track ends at {end}.")
    out = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {WIDTH} {HEIGHT}" role="img" '
           f'font-family="-apple-system,Segoe UI,sans-serif" font-size="17" fill="#33332f">',
           f"<title>{title}</title>",
           f'<rect x="0.5" y="0.5" width="{WIDTH - 1}" height="{HEIGHT - 1}" rx="8" fill="#f7f7f5" stroke="#e3e3df"/>',
           f'<text x="{LEFT}" y="34">Intro</text>',
           f'<text x="{intro_end}" y="34">Song form {FORM}, {CHORUSES} times</text>',
           *_wave()]
    for part, first_bar, _ in _parts():
        if part != "intro":
            centre = (_x(first_bar) + _x(first_bar + SECTION_BARS)) / 2
            out.append(f'<text x="{centre:.1f}" y="206" text-anchor="middle" font-weight="600" '
                       f'fill="{COLOUR[part]}">{part}</text>')
    out += [f'<line x1="{intro_end}" y1="44" x2="{intro_end}" y2="212" stroke="#33332f" stroke-dasharray="4 3"/>',
            f'<text x="{LEFT}" y="234">0:00</text>',
            f'<text x="{intro_end}" y="234">{groove} the groove starts</text>',
            f'<text x="{RIGHT}" y="234" text-anchor="end">{end}</text>',
            "</svg>", ""]
    return "\n".join(out)

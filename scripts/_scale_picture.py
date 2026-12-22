"""The pictograms of the scale fields (spec: Scales): five drawings, filled up to the value in half steps."""
from __future__ import annotations

from dataclasses import dataclass

SLOT, GAP, PAD = 24, 6, 1
EMPTY = "#8b93a5"


@dataclass(frozen=True)
class Drawing:
    shape: str
    colour: str
    half: float = SLOT / 2  # where a vertical cut leaves half of the area on each side


MIDDLE = Drawing('<circle cx="12" cy="12" r="4"/>', EMPTY)
# The emoji in `pictogram` (data/fields.yaml) -> its drawing in a box of SLOT x SLOT.
DRAWINGS = {
    "⚡": Drawing('<path d="M13.5 2 4.5 13.5h6L9.5 22l9-12h-6z"/>', "#c76a14"),
    "👣": Drawing('<ellipse cx="6.5" cy="10.5" rx="3.6" ry="5.5"/><ellipse cx="6.5" cy="20" rx="2.6" ry="2.4"/>'
                 '<ellipse cx="17.5" cy="6.5" rx="3.6" ry="5.5"/><ellipse cx="17.5" cy="16" rx="2.6" ry="2.4"/>', "#2f8f6b"),
    "🌙": Drawing('<path d="M20 14.5A8.5 8.5 0 1 1 9.5 4 7 7 0 0 0 20 14.5z"/>', "#5b78c7", half=8.5),
    "☀️": Drawing('<circle cx="12" cy="12" r="4.6"/><path d="M12 1.5v3M12 19.5v3M1.5 12h3M19.5 12h3'
                 'M4.6 4.6l2.1 2.1M17.3 17.3l2.1 2.1M4.6 19.4l2.1-2.1M17.3 6.7l2.1-2.1"/>', "#d18a00"),
}


def scale_values(kind: str) -> range:
    return range(1, 11) if kind == "unipolar" else range(1, 10)


def scale_position(kind: str, value: int) -> str:
    """Where the value stands, in words that replace the picture."""
    if kind == "unipolar":
        return f"{value / 2:g} of 5"
    position = (value - 5) / 2
    return f"{position:+g} on a scale from -2 to +2" if position else "0, neutral, on a scale from -2 to +2"


def _slots(kind: str, pictogram: list[str], value: int) -> list[tuple[Drawing, float, bool]]:
    """Each drawing with its filled part from 0 to 1, and whether it fills from the right."""
    def part(amount: float) -> float:
        return min(max(amount, 0), 1)

    if kind == "unipolar":
        return [(DRAWINGS[pictogram[0]], part(value / 2 - i), False) for i in range(5)]
    position = (value - 5) / 2
    low, high = (DRAWINGS[emoji] for emoji in pictogram)
    return [(low, part(-position - 1), True), (low, part(-position), True), (MIDDLE, 1, False),
            (high, part(position), False), (high, part(position - 1), False)]


def scale_picture(kind: str, pictogram: list[str], value: int) -> str:
    width, height = 5 * SLOT + 4 * GAP + 2 * PAD, SLOT + 2 * PAD
    out = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {width} {height}" width="{width}" height="{height}" '
           'role="img" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round">',
           f"<title>{scale_position(kind, value)}</title>"]
    for i, (drawing, filled, from_right) in enumerate(_slots(kind, pictogram, value)):
        out.append(f'<g transform="translate({PAD + i * (SLOT + GAP)} {PAD})">')
        if filled < 1:
            out.append(f'<g fill="none" stroke="{EMPTY}">{drawing.shape}</g>')
        if filled:
            clip = ""
            if filled < 1:
                left, right = (drawing.half, SLOT + 1) if from_right else (-1, drawing.half)
                out.append(f'<clipPath id="half"><rect x="{left:g}" y="-1" width="{right - left:g}" height="{SLOT + 2}"/>'
                           "</clipPath>")
                clip = ' clip-path="url(#half)"'
            out.append(f'<g fill="{drawing.colour}" stroke="{drawing.colour}"{clip}>{drawing.shape}</g>')
        out.append("</g>")
    return "\n".join([*out, "</svg>", ""])

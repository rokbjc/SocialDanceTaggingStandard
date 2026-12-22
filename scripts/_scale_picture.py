"""The pictograms of the scale fields (spec: Scales): five drawings filled up to the value, or five faces of
which the value picks one."""
from __future__ import annotations

from dataclasses import dataclass

SLOT, GAP, PAD = 24, 6, 1
EMPTY = "#8b93a5"
INK = "#1b1d23"


@dataclass(frozen=True)
class Drawing:
    shape: str
    colour: str


# The emoji in `pictogram` (data/fields.yaml) -> its drawing in a box of SLOT x SLOT.
DRAWINGS = {
    "⚡": Drawing('<path d="M13.5 2 4.5 13.5h6L9.5 22l9-12h-6z"/>', "#c76a14"),
    "👣": Drawing('<ellipse cx="6.5" cy="10.5" rx="3.6" ry="5.5"/><ellipse cx="6.5" cy="20" rx="2.6" ry="2.4"/>'
                 '<ellipse cx="17.5" cy="6.5" rx="3.6" ry="5.5"/><ellipse cx="17.5" cy="16" rx="2.6" ry="2.4"/>', "#2f8f6b"),
}
FACES = ("🙁", "🙂")
FACE_COLOURS = ("#6f8fd8", "#8fa6dc", "#aebbdd", "#c2c9d6", "#d3d3d0", "#e3d09a", "#efcb66", "#f3c040", "#f5b51f")


def pictogram_fits(kind: str, pictogram: list[str]) -> bool:
    if kind == "bipolar":
        return tuple(pictogram) == FACES
    return len(pictogram) == 1 and pictogram[0] in DRAWINGS


def scale_values(kind: str) -> range:
    return range(1, 11) if kind == "unipolar" else range(1, 10)


def scale_position(kind: str, value: int) -> str:
    """Where the value stands, as a reader sees it."""
    if kind == "unipolar":
        return f"{value / 2:g} of 5"
    return (f"{(value - 5) / 2:+g}" if value != 5 else "0") + " on a scale from -2 to +2"


def _row(drawing: Drawing, value: int) -> list[str]:
    out = []
    for i in range(5):
        filled = min(max(value / 2 - i, 0), 1)
        out.append(f'<g transform="translate({i * (SLOT + GAP)})">')
        if filled < 1:
            out.append(f'<g fill="none" stroke="{EMPTY}">{drawing.shape}</g>')
        if filled:
            clip = ""
            if filled < 1:
                out.append(f'<clipPath id="half"><rect x="-1" y="-1" width="{SLOT // 2 + 1}" height="{SLOT + 2}"/></clipPath>')
                clip = ' clip-path="url(#half)"'
            out.append(f'<g fill="{drawing.colour}" stroke="{drawing.colour}"{clip}>{drawing.shape}</g>')
        out.append("</g>")
    return out


def _face(position: float, fill: str, ink: str) -> str:
    """One face; the mouth bends from sad to glad."""
    return (f'<circle cx="12" cy="12" r="11" fill="{fill}" stroke="{EMPTY if fill == "none" else fill}"/>'
            f'<g fill="{ink}"><circle cx="8.2" cy="9.3" r="1.5"/><circle cx="15.8" cy="9.3" r="1.5"/></g>'
            f'<path d="M6.8 {15.8 - 1.1 * position:.2f}Q12 {15.8 + 3 * position:.2f} 17.2 {15.8 - 1.1 * position:.2f}" '
            f'fill="none" stroke="{ink}" stroke-width="1.8"/>')


def _faces(value: int) -> list[str]:
    """The five anchors from sad to glad. The value colours its own face, or the touching halves of its two neighbours."""
    out = []
    for i, anchor in enumerate(scale_values("bipolar")[::2]):
        position = (anchor - 5) / 2
        out.append(f'<g transform="translate({i * (SLOT + GAP)})">')
        if anchor != value:
            out.append(_face(position, "none", EMPTY))
        if abs(anchor - value) < 2:
            clip = ""
            if anchor != value:
                left = 12 if anchor < value else -1
                out.append(f'<clipPath id="half{i}"><rect x="{left}" y="-1" width="13" height="{SLOT + 2}"/></clipPath>')
                clip = f' clip-path="url(#half{i})"'
            out.append(f'<g{clip}>{_face(position, FACE_COLOURS[value - 1], INK)}</g>')
        out.append("</g>")
    return out


def scale_picture(kind: str, pictogram: list[str], value: int) -> str:
    drawn = _faces(value) if kind == "bipolar" else _row(DRAWINGS[pictogram[0]], value)
    width, height = 5 * SLOT + 4 * GAP + 2 * PAD, SLOT + 2 * PAD
    return "\n".join([
        f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{-PAD} {-PAD} {width} {height}" width="{width}" '
        f'height="{height}" role="img" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round">',
        f"<title>{scale_position(kind, value)}</title>", *drawn, "</svg>", ""])

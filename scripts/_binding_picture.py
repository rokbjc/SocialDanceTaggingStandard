"""The picture at the top of the spec: one field, and its name in each kind of file."""
from __future__ import annotations

import html

WIDTH, BOX_LEFT, BOX_WIDTH, BOX_HEIGHT, GAP, TOP = 480, 60, 412, 62, 12, 78


def binding_picture(field: str, value: str, names: list[tuple[str, str]]) -> str:
    """`names`: the kind of file and the name of the field in it."""
    height = TOP + len(names) * (BOX_HEIGHT + GAP)
    described = "; ".join(f"{kind}: {name}" for kind, name in names)
    out = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {WIDTH} {height}" width="{WIDTH}" height="{height}" '
           'role="img" font-family="-apple-system,Segoe UI,sans-serif" font-size="16" fill="#33332f">',
           f"<title>{html.escape(f'The field {field} with the value {value}. {described}')}</title>",
           f'<rect x="1" y="1" width="{WIDTH - 2}" height="52" rx="6" fill="#c76a14"/>',
           f'<text x="18" y="33" font-size="18" font-weight="600" fill="#ffffff">{html.escape(field)}: {value}</text>',
           f'<text x="{WIDTH - 18}" y="33" text-anchor="end" fill="#ffffff">what the DJ decides</text>']
    for row, (kind, name) in enumerate(names):
        top = TOP + row * (BOX_HEIGHT + GAP)
        middle = top + BOX_HEIGHT // 2
        out += [f'<path d="M28 53V{middle}H{BOX_LEFT - 4}" fill="none" stroke="#8b93a5" stroke-width="2"/>',
                f'<path d="M{BOX_LEFT - 10} {middle - 6}l8 6-8 6z" fill="#8b93a5"/>',
                f'<rect x="{BOX_LEFT}" y="{top}" width="{BOX_WIDTH}" height="{BOX_HEIGHT}" rx="6" fill="#f7f7f5" '
                'stroke="#d5d5cf"/>',
                f'<text x="{BOX_LEFT + 14}" y="{top + 25}" font-weight="600">{html.escape(kind)}</text>',
                f'<text x="{BOX_LEFT + 14}" y="{top + 48}" font-family="Consolas,Menlo,monospace" font-size="15">'
                f"{html.escape(name)} = {value}</text>"]
    return "\n".join([*out, "</svg>", ""])

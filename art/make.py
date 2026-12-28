"""Draws the item's texture, the mod's icon and the Workshop preview (needs rsvg-convert)."""
import base64
import os
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
LINE, SHELL, LIGHT, DARK, GLOW = '#1f2629', '#7d8d92', '#aebabd', '#4b585d', '#6fe3e0'

DEFS = f'''<defs>
<linearGradient id="m" x1="0" x2="1"><stop offset="0" stop-color="{LIGHT}"/><stop offset=".45" stop-color="{SHELL}"/><stop offset="1" stop-color="{DARK}"/></linearGradient>
<radialGradient id="g"><stop offset="0" stop-color="#eafffe"/><stop offset=".45" stop-color="{GLOW}"/><stop offset="1" stop-color="#23807f"/></radialGradient>
<radialGradient id="h"><stop offset="0" stop-color="{GLOW}" stop-opacity=".55"/><stop offset="1" stop-color="{GLOW}" stop-opacity="0"/></radialGradient>
</defs>'''


def adapter():
    """the implant, in a square of 256"""
    s = f'<g stroke="{LINE}" stroke-width="7" stroke-linejoin="round" stroke-linecap="round">'
    # wires to the brain, above, and to the spine, below
    for x1, x2, y2 in ((92, 54, 30), (164, 202, 30), (112, 100, 16), (144, 156, 16)):
        s += f'<path d="M{x1} 84 Q{x2} 66 {x2} {y2}" fill="none" stroke-width="13"/><path d="M{x1} 84 Q{x2} 66 {x2} {y2}" fill="none" stroke="{SHELL}" stroke-width="5"/>'
        s += f'<circle cx="{x2}" cy="{y2}" r="7" fill="{GLOW}" stroke-width="5"/>'
    # segments of the stem, narrower downwards
    for y, w in ((214, 15), (192, 20), (170, 26)):
        s += f'<path d="M{128 - w} {y - 6} L{128 + w} {y - 6} L{128 + w - 4} {y + 14} L{128 - w + 4} {y + 14} Z" fill="url(#m)"/>'
    s += f'<path d="M128 232 V244" fill="none" stroke-width="13"/>'
    # claws of a mechanoid that hold the stem
    for f in ('', ' transform="translate(256 0) scale(-1 1)"'):
        s += f'<path{f} d="M80 118 C46 124 38 160 60 190 C62 170 72 158 92 152 Z" fill="url(#m)"/>'
    # body with the circuit
    s += f'<path d="M78 88 L104 70 H152 L178 88 L172 142 L150 164 H106 L84 142 Z" fill="url(#m)"/>'
    s += f'<path d="M94 96 L110 84 H146 L162 96 L158 134 L143 149 H113 L98 134 Z" fill="{DARK}" stroke-width="5"/></g>'
    s += f'<circle cx="128" cy="116" r="46" fill="url(#h)"/>'
    s += f'<g fill="none" stroke="{GLOW}" stroke-width="4" stroke-linecap="round"><path d="M128 116 H104 V104"/><path d="M128 116 H152 V104"/><path d="M128 116 V142"/></g>'
    s += f'<circle cx="128" cy="116" r="15" fill="url(#g)" stroke="{LINE}" stroke-width="5"/>'
    return s


def svg(w, h, body):
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}">{DEFS}{body}</svg>'


def title(x, y, size, s, fill):
    """thick letters with an ink outline, as in the picture"""
    return (f'<text x="{x}" y="{y}" font-family="Impact" font-size="{size}" fill="{fill}" '
            f'stroke="#0f0d0c" stroke-width="14" stroke-linejoin="round" paint-order="stroke" letter-spacing="2">{s}</text>')


def preview():
    """the picture art/cover.png (1536x1024), cut to 16:9 from below, with the name of the mod"""
    picture = base64.b64encode((ROOT / 'art/cover.png').read_bytes()).decode()
    b = f'<image href="data:image/png;base64,{picture}" width="1536" height="1024"/>'
    b += title(884, 394, 129, 'BRAINSTEM', '#f3ead9') + title(884, 550, 168, 'ADAPTER', '#43d0d3')
    b += title(888, 630, 52, 'Stun me again. I dare you.', '#f0cf2e')
    return b


def draw(path, size, source):
    subprocess.run(['rsvg-convert', '-w', str(size), '-o', str(ROOT / path)], input=source.encode(), check=True,
                   env={**os.environ, 'PANGOCAIRO_BACKEND': 'fontconfig'})  # otherwise Impact is not found on macOS


draw('mod/Textures/Things/Item/Health/BrainstemAdapter.png', 256, svg(256, 256, adapter()))
draw('mod/About/ModIcon.png', 64, svg(256, 256, adapter()))
draw('mod/About/Preview.png', 1280, svg(1536, 864, preview()))

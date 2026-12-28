"""Draws the item's texture, the mod's icon and the Workshop preview from the shapes below (needs rsvg-convert)."""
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


def text(x, y, size, s, fill='#e8eceb', weight=400, anchor='start'):
    return f'<text x="{x}" y="{y}" font-family="Helvetica Neue, Arial, sans-serif" font-size="{size}" font-weight="{weight}" fill="{fill}" text-anchor="{anchor}">{s}</text>'


def preview():
    b = '<rect width="1280" height="720" fill="#20282b"/><circle cx="330" cy="360" r="330" fill="url(#h)" opacity=".5"/>'
    b += f'<g transform="translate(60 80) scale(2.15)">{adapter()}</g>'
    b += text(640, 172, 74, 'Brainstem', weight=700) + text(640, 250, 74, 'Adapter', weight=700)
    b += text(640, 306, 31, 'An implant against endless stuns', '#a9b7ba')
    b += text(640, 398, 25, 'Level', '#a9b7ba') + text(910, 398, 25, 'Stun up to', '#a9b7ba', anchor='end') + text(1190, 398, 25, 'Then immune for', '#a9b7ba', anchor='end')
    b += f'<path d="M640 416 H1190" stroke="{DARK}" stroke-width="2"/>'
    for n, (stun, immune) in enumerate(((3, 5), (2, 10), (1, 15))):
        y = 474 + n * 66
        b += text(640, y, 44, str(n + 1), weight=700) + text(910, y, 44, f'{stun} s', anchor='end') + text(1190, y, 44, f'{immune} s', GLOW, 700, 'end')
    return b


def draw(path, size, source):
    subprocess.run(['rsvg-convert', '-w', str(size), '-o', str(ROOT / path)], input=source.encode(), check=True)


draw('mod/Textures/Things/Item/Health/BrainstemAdapter.png', 256, svg(256, 256, adapter()))
draw('mod/About/ModIcon.png', 64, svg(256, 256, adapter()))
draw('mod/About/Preview.png', 1280, svg(1280, 720, preview()))

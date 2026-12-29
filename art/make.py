"""Makes the mod's icon and the Workshop preview out of art/cover.png (needs rsvg-convert)."""
import base64
import os
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
def svg(w, h, body):
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}">{body}</svg>'


def title(x, y, size, s, fill):
    """thick letters with an ink outline, as in the picture"""
    return (f'<text x="{x}" y="{y}" font-family="Impact" font-size="{size}" fill="{fill}" '
            f'stroke="#0f0d0c" stroke-width="14" stroke-linejoin="round" paint-order="stroke" letter-spacing="2">{s}</text>')


def picture():
    data = base64.b64encode((ROOT / 'art/cover.png').read_bytes()).decode()
    return f'<image href="data:image/png;base64,{data}" width="1536" height="1024"/>'


def preview():
    """the picture art/cover.png (1536x1024), cut to 16:9 from below, with the name of the mod"""
    b = picture()
    b += title(887, 262, 52, 'STUN RESISTANCE IMPLANT', '#f3ead9')
    b += title(884, 394, 129, 'BRAINSTEM', '#f3ead9') + title(884, 550, 168, 'ADAPTER', '#43d0d3')
    b += title(888, 630, 52, 'Stun me again. I dare you.', '#f0cf2e')
    return b


def draw(path, size, source):
    subprocess.run(['rsvg-convert', '-w', str(size), '-o', str(ROOT / path)], input=source.encode(), check=True,
                   env={**os.environ, 'PANGOCAIRO_BACKEND': 'fontconfig'})  # otherwise Impact is not found on macOS


draw('mod/About/ModIcon.png', 64, svg(600, 600, f'<g transform="translate(-190 -170)">{picture()}</g>'))  # the face
draw('mod/About/Preview.png', 1280, svg(1536, 864, preview()))

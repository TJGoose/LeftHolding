"""Chipmunk mouth expressions, drawn as textures for the muzzle (CHAR-OPPONENT).

Run: python3 tools/textures/mouths.py OUT_DIR
Writes mouth_<expression>.png (512x512, transparent background). The muzzle's UVs are a straight
front projection of the unit sphere (u = 0.5 + x/2, v = 0.5 + z/2), so the mouth sits around
v = 0.35 (just below the nose) and u = 0.3..0.7. Swapping the texture changes the expression.
"""
import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw

SIZE = 512
SS = 4  # supersample, then shrink for smooth edges
S = SIZE * SS

INK = (27, 18, 12, 255)
MOUTH = (142, 31, 51, 255)
TONGUE = (255, 127, 146, 255)
LINE = 14 * SS  # outline width

EXPRESSIONS = ("happy", "smile", "nervous", "shocked", "dead")


def p(u, v):
    """UV (v up) -> image pixel (y down)."""
    return (u * S, (1.0 - v) * S)


def box(u0, v0, u1, v1):
    (x0, y0), (x1, y1) = p(u0, v1), p(u1, v0)
    return [x0, y0, x1, y1]


def happy(draw, img):
    # Big open grin: lower half of an ellipse, with a tongue.
    grin = box(0.24, 0.12, 0.76, 0.56)
    draw.pieslice(grin, 0, 180, fill=MOUTH)
    tongue = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ImageDraw.Draw(tongue).ellipse(box(0.37, 0.05, 0.63, 0.26), fill=TONGUE)
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).pieslice(grin, 0, 180, fill=255)
    img.paste(tongue, (0, 0), Image.composite(tongue, Image.new("RGBA", img.size), mask))
    draw.pieslice(grin, 0, 180, outline=INK, width=LINE)


def smile(draw, img):
    draw.arc(box(0.27, 0.17, 0.73, 0.53), 15, 165, fill=INK, width=LINE)


def nervous(draw, img):
    points = []
    for i in range(41):
        t = i / 40
        points.append(p(0.27 + 0.46 * t, 0.34 + 0.03 * math.sin(t * math.tau * 2.5)))
    draw.line(points, fill=INK, width=LINE, joint="curve")


def shocked(draw, img):
    draw.ellipse(box(0.40, 0.15, 0.60, 0.45), fill=MOUTH, outline=INK, width=LINE)


def dead(draw, img):
    draw.ellipse(box(0.52, 0.15, 0.68, 0.35), fill=TONGUE, outline=INK, width=LINE)
    draw.line([p(0.29, 0.34), p(0.71, 0.34)], fill=INK, width=LINE)


def render(expression, out_dir):
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    globals()[expression](draw, img)
    out = Path(out_dir) / f"mouth_{expression}.png"
    img.resize((SIZE, SIZE), Image.LANCZOS).save(out)
    return out


if __name__ == "__main__":
    out_dir = Path(sys.argv[1] if len(sys.argv) > 1 else ".")
    out_dir.mkdir(parents=True, exist_ok=True)
    for e in EXPRESSIONS:
        print(render(e, out_dir))

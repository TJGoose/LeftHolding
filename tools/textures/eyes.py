"""Chipmunk eye textures for the eye whites (CHAR-OPPONENT).

Run: python3 tools/textures/eyes.py OUT_DIR
Writes eye_<style>.png (512x512, transparent outside the pupil). Each eye white is a sphere with a
straight front-projection UV map (u = 0.5 + x/2, v = 0.5 + z/2), so the pupil is painted onto the
eye's surface and can never sit outside the white. Swap the texture to change the look (e.g. dead).
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

SIZE = 512
SS = 4
S = SIZE * SS

PUPIL = (27, 18, 12, 255)
SHINE = (255, 255, 255, 255)

STYLES = ("open", "dead")


def p(u, v):
    return (u * S, (1.0 - v) * S)


def box(u0, v0, u1, v1):
    (x0, y0), (x1, y1) = p(u0, v1), p(u1, v0)
    return [x0, y0, x1, y1]


def open_(draw):
    # Big round pupil a touch below centre, with two highlights.
    draw.ellipse(box(0.29, 0.22, 0.71, 0.74), fill=PUPIL)
    draw.ellipse(box(0.37, 0.53, 0.50, 0.66), fill=SHINE)
    draw.ellipse(box(0.55, 0.32, 0.61, 0.38), fill=SHINE)


def dead(draw):
    w = 40 * SS
    draw.line([p(0.28, 0.25), p(0.72, 0.73)], fill=PUPIL, width=w)
    draw.line([p(0.28, 0.73), p(0.72, 0.25)], fill=PUPIL, width=w)


def render(style, out_dir):
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    {"open": open_, "dead": dead}[style](ImageDraw.Draw(img))
    out = Path(out_dir) / f"eye_{style}.png"
    img.resize((SIZE, SIZE), Image.LANCZOS).save(out)
    return out


if __name__ == "__main__":
    out_dir = Path(sys.argv[1] if len(sys.argv) > 1 else ".")
    out_dir.mkdir(parents=True, exist_ok=True)
    for style in STYLES:
        print(render(style, out_dir))

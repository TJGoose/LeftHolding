"""Title screen art (UI-MENU-*): the developer's layered menu art made game-ready, plus the button icons.

Run: python3 tools/textures/menu_art.py

Sources (art-source/menu/, the developer's): background.png (scene without logo, chipmunk or buttons),
title.png and chipmunk.png (transparent), mockup.png (the agreed layout, reference only).

Outputs (assets/ui/menu/):
  background.jpg   the scene, JPEG
  title_sign.png   the logo, cropped to its edges
  chipmunk_hero.png  the chipmunk, cropped to its edges, at most 1000 px tall
  icons/play.png, group.png, gear.png, power.png, info.png   white icons drawn here (128 px)
"""
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "art-source" / "menu"
OUT = ROOT / "assets" / "ui" / "menu"
ICON = 128
SS = 4  # supersampling for the icons
WHITE = (255, 255, 255, 255)


def cropped(path, max_w=None, max_h=None):
    image = Image.open(path).convert("RGBA")
    image = image.crop(image.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox())
    f = min((max_w or image.width) / image.width, (max_h or image.height) / image.height, 1.0)
    if f < 1.0:
        image = image.resize((round(image.width * f), round(image.height * f)), Image.LANCZOS)
    return image


def art():
    OUT.mkdir(parents=True, exist_ok=True)
    Image.open(SRC / "background.png").convert("RGB").save(OUT / "background.jpg", quality=92)
    cropped(SRC / "title.png", max_w=1200).save(OUT / "title_sign.png")
    cropped(SRC / "chipmunk.png", max_h=1000).save(OUT / "chipmunk_hero.png")


# ---- icons ------------------------------------------------------------------------------------------------

def canvas():
    image = Image.new("RGBA", (ICON * SS, ICON * SS), (0, 0, 0, 0))
    return image, ImageDraw.Draw(image), ICON * SS


def finish(image, name):
    (OUT / "icons").mkdir(parents=True, exist_ok=True)
    image.resize((ICON, ICON), Image.LANCZOS).save(OUT / "icons" / f"{name}.png")


def rounded_triangle(draw, points, radius):
    """A filled triangle with rounded corners: the triangle shrunk inwards, then stroked round."""
    cx = sum(p[0] for p in points) / 3
    cy = sum(p[1] for p in points) / 3
    inner = []
    for x, y in points:
        d = math.hypot(x - cx, y - cy)
        k = (d - radius * 2) / d
        inner.append((cx + (x - cx) * k, cy + (y - cy) * k))
    draw.polygon(inner, fill=WHITE)
    draw.line(inner + [inner[0]], fill=WHITE, width=int(radius * 2), joint="curve")
    for x, y in inner:
        draw.ellipse([x - radius, y - radius, x + radius, y + radius], fill=WHITE)


def play():
    image, draw, s = canvas()
    rounded_triangle(draw, [(0.22 * s, 0.1 * s), (0.22 * s, 0.9 * s), (0.92 * s, 0.5 * s)], 0.06 * s)
    finish(image, "play")


def person(draw, cx, top, scale):
    head = 0.13 * scale
    draw.ellipse([cx - head, top, cx + head, top + 2 * head], fill=WHITE)
    body_top = top + 2.25 * head
    w, h = 0.27 * scale, 0.3 * scale
    draw.rounded_rectangle([cx - w, body_top, cx + w, body_top + h], radius=w * 0.9, fill=WHITE)


def group():
    image, draw, s = canvas()
    # Two behind, one in front; the gaps are cut so the three read as separate people.
    for cx in (0.24 * s, 0.76 * s):
        person(draw, cx, 0.2 * s, 0.75 * s)
    cut = Image.new("L", image.size, 0)
    ImageDraw.Draw(cut).ellipse([0.29 * s, 0.1 * s, 0.71 * s, 0.52 * s], fill=255)
    ImageDraw.Draw(cut).rounded_rectangle([0.19 * s, 0.38 * s, 0.81 * s, 0.98 * s], radius=0.3 * s, fill=255)
    alpha = np.minimum(np.asarray(image.getchannel("A")), 255 - np.asarray(cut))
    image.putalpha(Image.fromarray(alpha.astype(np.uint8)))
    draw = ImageDraw.Draw(image)
    person(draw, 0.5 * s, 0.14 * s, 1.0 * s)
    finish(image, "group")


def gear():
    image, draw, s = canvas()
    c, teeth = s / 2, 8
    outer, body, hole = 0.47 * s, 0.35 * s, 0.14 * s
    draw.ellipse([c - body, c - body, c + body, c + body], fill=WHITE)
    for i in range(teeth):
        a = math.tau * i / teeth
        w = 0.11 * s
        pts = []
        for dx, r in ((-w, body * 0.9), (-w * 0.8, outer), (w * 0.8, outer), (w, body * 0.9)):
            pts.append((c + math.cos(a) * r - math.sin(a) * dx, c + math.sin(a) * r + math.cos(a) * dx))
        draw.polygon(pts, fill=WHITE)
    draw.ellipse([c - hole, c - hole, c + hole, c + hole], fill=(0, 0, 0, 0))
    finish(image, "gear")


def power():
    image, draw, s = canvas()
    c, r, w = s / 2, 0.34 * s, int(0.1 * s)
    draw.arc([c - r, c - r + 0.04 * s, c + r, c + r + 0.04 * s], start=-60, end=240, fill=WHITE, width=w)
    draw.line([(c, 0.1 * s), (c, 0.5 * s)], fill=WHITE, width=w)
    for y in (0.1 * s, 0.5 * s):
        draw.ellipse([c - w / 2, y - w / 2, c + w / 2, y + w / 2], fill=WHITE)
    finish(image, "power")


def info():
    image, draw, s = canvas()
    c, w = s / 2, 0.16 * s
    draw.ellipse([c - 0.09 * s, 0.1 * s, c + 0.09 * s, 0.28 * s], fill=WHITE)
    draw.rounded_rectangle([c - w / 2, 0.38 * s, c + w / 2, 0.9 * s], radius=w * 0.35, fill=WHITE)
    finish(image, "info")


if __name__ == "__main__":
    art()
    for make in (play, group, gear, power, info):
        make()
    print("WROTE", OUT)

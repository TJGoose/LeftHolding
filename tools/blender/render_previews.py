"""Renders the art-direction previews into docs/previews/.

Run from the repo root:  python3 tools/blender/render_previews.py [chestnut|honey|cocoa|peaches|pebble|all]
(needs `pip install bpy`). Renders are transparent PNGs, then composited onto a backdrop with Pillow.
"""
import math
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

from PIL import Image  # noqa: E402

import common  # noqa: E402
from cannon import build_cannon  # noqa: E402
from chipmunk import VARIANTS, build_chipmunk  # noqa: E402

OUT = HERE.parent.parent / "docs" / "previews"
TMP = Path("/tmp/lh_renders")


def backdrop(size, top=(150, 214, 120), bottom=(214, 240, 170)):
    w, h = size
    img = Image.new("RGB", size)
    for y in range(h):
        t = y / max(1, h - 1)
        img.paste(tuple(int(a + (b - a) * t) for a, b in zip(top, bottom)), (0, y, w, y + 1))
    return img


def composite(render_path, out_path):
    fg = Image.open(render_path).convert("RGBA")
    bg = backdrop(fg.size).convert("RGBA")
    bg.alpha_composite(fg)
    bg.convert("RGB").save(out_path)


def render_chipmunk(variant):
    common.reset_scene()
    common.setup_render(720, 900, samples=40)
    build_chipmunk(variant)
    common.add_sun((55, 0, -35), energy=2.5)
    common.add_camera((-0.95, -2.0, 0.95), (0, 0, 0.55), lens=50)
    raw = TMP / f"chipmunk_{variant}.png"
    common.render(raw)
    composite(raw, OUT / f"chipmunk_{variant}.png")


def render_paws(variant="chestnut"):
    common.reset_scene()
    common.setup_render(720, 540, samples=40)
    build_chipmunk(variant)
    common.add_sun((55, 0, -35), energy=2.5)
    common.add_camera((-0.35, -0.95, 0.5), (0, -0.12, 0.33), lens=50)
    raw = TMP / f"paws_{variant}.png"
    common.render(raw)
    composite(raw, OUT / f"paws_{variant}.png")


def render_cannon():
    common.reset_scene()
    common.setup_render(720, 900, samples=40)
    build_cannon(pitch_deg=-25)
    common.add_sun((55, 0, -35), energy=2.5)
    common.add_camera((-0.85, -1.35, -0.35), (0, -0.05, -0.33), lens=50)
    raw = TMP / "cannon.png"
    common.render(raw)
    composite(raw, OUT / "cannon.png")


if __name__ == "__main__":
    TMP.mkdir(parents=True, exist_ok=True)
    OUT.mkdir(parents=True, exist_ok=True)
    which = sys.argv[1] if len(sys.argv) > 1 else "chestnut"
    variants = list(VARIANTS) if which == "all" else [which]
    for v in variants:
        render_chipmunk(v)
    if which in ("all", "chestnut"):
        render_paws("chestnut")
    if which in ("all", "chestnut", "cannon"):
        render_cannon()
    print("done")

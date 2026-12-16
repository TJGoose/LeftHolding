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
from turret import build_turret  # noqa: E402
from chipmunk import EXPRESSIONS, VARIANTS, build_chipmunk  # noqa: E402

MOUTHS = Path("/tmp/lh_mouths")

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
    common.add_camera((-0.4, -1.0, 0.45), (0, -0.05, 0.32), lens=45)
    raw = TMP / f"paws_{variant}.png"
    common.render(raw)
    composite(raw, OUT / f"paws_{variant}.png")


def render_expressions(variant="chestnut"):
    """Head close-ups of every mouth expression, side by side."""
    import subprocess
    subprocess.run([sys.executable, str(HERE.parent / "textures" / "mouths.py"), str(MOUTHS)], check=True)
    tiles = []
    for expression in EXPRESSIONS:
        common.reset_scene()
        common.setup_render(420, 420, samples=32)
        build_chipmunk(variant, expression, MOUTHS)
        common.add_sun((55, 0, -35), energy=2.5)
        common.add_camera((-0.3, -1.05, 0.78), (0, -0.1, 0.72), lens=50)
        raw = TMP / f"expr_{expression}.png"
        common.render(raw)
        tile = backdrop((420, 420)).convert("RGBA")
        tile.alpha_composite(Image.open(raw).convert("RGBA"))
        tiles.append(tile.convert("RGB"))
    sheet = Image.new("RGB", (420 * len(tiles), 420))
    for i, tile in enumerate(tiles):
        sheet.paste(tile, (i * 420, 0))
    sheet.save(OUT / f"expressions_{variant}.png")


def render_turret():
    common.reset_scene()
    common.setup_render(900, 760, samples=48)
    build_turret(aim_down_deg=20)
    common.add_sun((55, 0, -35), energy=2.5)
    common.add_camera((-1.0, -1.35, -0.32), (0, -0.15, -0.42), lens=50)
    raw = TMP / "turret.png"
    common.render(raw)
    composite(raw, OUT / "turret.png")


def render_juxtaposition():
    """The turret hanging from the ceiling, aiming down at a cheerful chipmunk."""
    common.reset_scene()
    common.setup_render(900, 1100, samples=48)
    build_chipmunk("chestnut")
    # Hangs in front of the chipmunk, swivelled round to face it. Pivot at (0, -1.0, 1.43);
    # face at about (0, -0.3, 0.72): 0.7 m across and 0.71 m down, so aim ~45 degrees down.
    import math
    mount, swivel, gun = build_turret(aim_down_deg=45)
    mount.location = (0.0, -1.0, 1.9)
    swivel.rotation_euler = (0, 0, math.pi)
    common.add_sun((55, 0, -35), energy=2.5)
    common.add_camera((-1.9, -1.75, 1.25), (0.0, -0.6, 1.0), lens=36)
    raw = TMP / "turret_and_chipmunk.png"
    common.render(raw)
    composite(raw, OUT / "turret_and_chipmunk.png")


if __name__ == "__main__":
    TMP.mkdir(parents=True, exist_ok=True)
    OUT.mkdir(parents=True, exist_ok=True)
    which = sys.argv[1] if len(sys.argv) > 1 else "chestnut"
    import subprocess
    subprocess.run([sys.executable, str(HERE.parent / "textures" / "mouths.py"), str(MOUTHS)], check=True)
    subprocess.run([sys.executable, str(HERE.parent / "textures" / "eyes.py"), str(MOUTHS)], check=True)
    subprocess.run([sys.executable, str(HERE.parent / "textures" / "blush.py"), str(MOUTHS)], check=True)
    if which == "expressions":
        render_expressions("chestnut")
        print("done")
        sys.exit(0)
    variants = list(VARIANTS) if which == "all" else ([] if which == "turret" else [which])
    for v in variants:
        render_chipmunk(v)
    if which in ("all", "chestnut"):
        render_paws("chestnut")
    if which in ("all", "chestnut", "turret"):
        render_turret()
        render_juxtaposition()
    print("done")

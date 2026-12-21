"""Exports the game-ready assets into assets/ (run from the repo root, needs `pip install bpy`):

    python3 tools/blender/export_assets.py [characters|turret|environment]

Writes:
  assets/characters/chipmunk_<variant>.glb   CHAR-OPPONENT variants (scaled to the seat slot)
  assets/characters/textures/*.png           baked face textures: muzzle_<expression>, eye_<style>,
                                             cheek_blush (the game swaps these to change expression)
  assets/props/turret.glb                    PROP-TURRET (nodes TurretMount > TurretSwivel > TurretGun)
  assets/environment/room.glb, table.glb,    ENV-ROOM (nodes Room, Beam, Lanterns), ENV-TABLE,
    stool.glb, chair.glb                     PROP-STOOL / PROP-CHAIR (tools/blender/environment.py)

Materials are exported as plain colours / baked textures; the game applies cel shading and the
outline material by name (scripts/ToonStyle.cs). Fronts face +Z, Y up, metres.
"""
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

import common  # noqa: E402
from chipmunk import EXPRESSIONS, VARIANTS, build_chipmunk  # noqa: E402
from turret import build_turret  # noqa: E402
import environment  # noqa: E402

ROOT = HERE.parent.parent
CHAR_DIR = ROOT / "assets" / "characters"
TEX_DIR = CHAR_DIR / "textures"
PROP_DIR = ROOT / "assets" / "props"
ENV_DIR = ROOT / "assets" / "environment"
WOOD = Path("/tmp/lh_wood")
FONT = ROOT / "assets" / "ui" / "fonts" / "ArchivoBlack-Regular.ttf"
DECALS = Path("/tmp/lh_decals")

# Chipmunks are modelled ~1.1 m tall (with hat). In game they stand on a stool at the table
# (TableLayout.StoolHeight), which lifts their faces to about eye height; 0.9 keeps their big heads
# from swamping the table (1.3 was far too big: heads ~0.75 m wide, poking into the table).
CHIPMUNK_SCALE = 0.9

# The turret is modelled ~0.68 m tall with a ~0.74 m barrel; full size swamped the table.
TURRET_SCALE = 0.6


def make_decals():
    for script in ("mouths.py", "eyes.py", "blush.py"):
        subprocess.run([sys.executable, str(HERE.parent / "textures" / script), str(DECALS)], check=True)


def export_chipmunks():
    for variant in VARIANTS:
        common.reset_scene()
        character = build_chipmunk(variant, "happy", DECALS, "open")
        character.scale = (CHIPMUNK_SCALE,) * 3
        common.export_glb(CHAR_DIR / f"chipmunk_{variant}.glb")


def bake_face_textures():
    """Every expression / eye style as its own baked texture, for swapping at runtime."""
    from chipmunk import CREAM
    for expression in EXPRESSIONS:
        common.bake_decal(f"muzzle_{expression}", CREAM, DECALS / f"mouth_{expression}.png", TEX_DIR)
    for style in ("open", "dead"):
        common.bake_decal(f"eye_{style}", "ffffff", DECALS / f"eye_{style}.png", TEX_DIR)
    common.bake_decal("cheek_blush", CREAM, DECALS / "blush.png", TEX_DIR)


def export_turret():
    common.reset_scene()
    mount, _, _ = build_turret(aim_down_deg=0)
    # Scale on the root node; children (swivel, gun) and their pivots scale with it.
    mount.scale = (TURRET_SCALE,) * 3
    common.export_glb(PROP_DIR / "turret.glb", [mount])


def export_environment():
    """The tree bar (room.glb: Room + Beam + Lanterns), the stump table and the mushroom stool
    (also used for your own seat, as chair.glb). Wood textures are embedded."""
    subprocess.run([sys.executable, str(HERE.parent / "textures" / "wood.py"), str(WOOD)], check=True)
    common.reset_scene()
    room, beam, lanterns = environment.build_room(WOOD, FONT)
    common.export_glb(ENV_DIR / "room.glb", [room, beam, lanterns])
    common.reset_scene()
    table = environment.build_table(WOOD)
    common.export_glb(ENV_DIR / "table.glb", [table])
    for name in ("stool", "chair"):
        common.reset_scene()
        stool = environment.build_stool(name.capitalize())
        common.export_glb(ENV_DIR / f"{name}.glb", [stool])


if __name__ == "__main__":
    # Optional argument: characters | turret | environment (default: everything).
    what = sys.argv[1] if len(sys.argv) > 1 else "all"
    for d in (CHAR_DIR, TEX_DIR, PROP_DIR, ENV_DIR, DECALS):
        d.mkdir(parents=True, exist_ok=True)
    common.EXPORT["enabled"] = True
    common.EXPORT["texture_dir"] = str(TEX_DIR)
    common.EXPORT["detail"] = 0.35  # ~6k triangles per chipmunk (plus the outline hull)
    if what in ("characters", "all"):
        make_decals()
        export_chipmunks()
        bake_face_textures()
    if what in ("turret", "all"):
        export_turret()
    if what in ("environment", "all"):
        export_environment()
    print("exported")

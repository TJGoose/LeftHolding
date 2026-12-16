"""Renders the main-menu art into assets/ui/menu/ (UI-MENU-*). Run from the repo root (needs bpy, pillow):

    python3 tools/blender/render_menu.py [poses|logo|all]

  chipmunk_<name>.png   the cast in poses around the title, transparent, cel-shaded with outlines
  logo.png              the "LEFT HOLDING" title: chunky extruded letters, each tilted a little,
                        with a cartoon red drip (font: Archivo Black, SIL OFL, assets/ui/fonts/)
"""
import math
import random
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

import bpy  # noqa: E402,F401
from mathutils import Vector  # noqa: E402

import common  # noqa: E402
from chipmunk import build_chipmunk  # noqa: E402

ROOT = HERE.parent.parent
OUT = ROOT / "assets" / "ui" / "menu"
DECALS = Path("/tmp/lh_decals")
FONT = ROOT / "assets" / "ui" / "fonts" / "ArchivoBlack-Regular.ttf"

# name: (variant, expression, (right arm, left arm), held prop, lean degrees (+ = to its left))
POSES = {
    "chestnut_wave": ("chestnut", "happy", ("down", "wave"), None, 6),
    "honey_cheer": ("honey", "happy", ("cheer", "cheer"), None, 0),
    "cocoa_cards": ("cocoa", "smile", ("hold", "hold"), "fan", -4),
    "peaches_point": ("peaches", "smile", ("down", "point"), None, -8),
    "pebble_stack": ("pebble", "nervous", ("hold", "hold"), "stack", 3),
}


def make_decals():
    for script in ("mouths.py", "eyes.py", "blush.py"):
        subprocess.run([sys.executable, str(HERE.parent / "textures" / script), str(DECALS)], check=True)


def render_pose(name, samples=48):
    variant, expression, arms, held, lean = POSES[name]
    common.reset_scene()
    common.setup_render(640, 800, samples=samples)
    character = build_chipmunk(variant, expression, DECALS, "open", arms=arms, held=held)
    character.rotation_euler = (0, math.radians(lean), 0)
    common.add_sun((55, 0, -35), energy=2.5)
    common.add_camera((-0.7, -2.3, 0.75), (0, 0, 0.58), lens=50)
    path = OUT / f"chipmunk_{name}.png"
    common.render(path)
    crop_to_content(path)


def crop_to_content(path, pad=12):
    """Trims transparent margins so the menu can size and place images by their visible content."""
    from PIL import Image
    image = Image.open(path).convert("RGBA")
    left, top, right, bottom = image.getbbox()
    image.crop((max(0, left - pad), max(0, top - pad), min(image.width, right + pad),
                min(image.height, bottom + pad))).save(path)


def letter_mesh(name, char, font, material):
    """A single extruded, bevelled letter as a mesh standing up (facing -Y), origin at its centre."""
    curve = bpy.data.curves.new(name, "FONT")
    curve.body = char
    curve.font = font
    curve.size = 0.62
    curve.extrude = 0.06
    curve.bevel_depth = 0.012
    obj = bpy.data.objects.new(name, curve)
    bpy.context.scene.collection.objects.link(obj)
    obj.rotation_euler = (math.radians(90), 0, 0)
    for other in bpy.context.selected_objects:
        other.select_set(False)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.convert(target="MESH")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    # Weld the caps to the sides and fix normals, so the outline hull doesn't leave stray lines.
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.remove_doubles(threshold=0.0005)
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    # Some glyphs (the G) are drawn as overlapping shapes: union them into one solid.
    bpy.ops.mesh.separate(type="LOOSE")
    pieces = [o for o in bpy.context.selected_objects if o is not obj]
    for piece in pieces:
        boolean = obj.modifiers.new("Union", "BOOLEAN")
        boolean.operation = "UNION"
        boolean.solver = "EXACT"
        boolean.object = piece
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=boolean.name)
        bpy.data.objects.remove(piece)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.origin_set(type="ORIGIN_GEOMETRY", center="BOUNDS")
    obj.location = (0, 0, 0)
    obj.select_set(False)
    obj.data.materials.clear()
    obj.data.materials.append(material)
    return obj


def render_logo(samples=48):
    common.reset_scene()
    common.setup_render(1400, 760, samples=samples)
    font = bpy.data.fonts.load(str(FONT))
    yellow = common.toon_material("logo_yellow", "ffd23f", glow=0.9)
    red = common.toon_material("logo_red", "d8343a", glow=0.6)
    orange = common.toon_material("logo_orange", "e8792b", glow=0.8)
    rng = random.Random(5)

    letters = {}
    for word, z in (("LEFT", 0.64), ("HOLDING", 0.0)):
        # One object per letter (so each can tilt on its own), laid out left to right by width.
        row = []
        for index, char in enumerate(word):
            row.append(letter_mesh(f"{word}_{index}_{char}", char, font, yellow))
        gap = 0.035
        total = sum(o.dimensions.x for o in row) + gap * (len(row) - 1)
        x = -total / 2
        for obj in row:
            obj.location = (x + obj.dimensions.x / 2, 0, z + obj.dimensions.z / 2 - 0.22)
            x += obj.dimensions.x + gap
            obj.rotation_euler = (0, math.radians(rng.uniform(-7, 7)), 0)
            obj.location.z += rng.uniform(-0.03, 0.03)
            # Chunky cartoon depth: an orange copy just behind, down and to the right.
            depth = obj.copy()
            depth.data = obj.data.copy()
            depth.data.materials[0] = orange
            bpy.context.scene.collection.objects.link(depth)
            depth.location += Vector((0.035, 0.09, -0.045))

        letters[word] = row

    # Cartoon red drips oozing off the bottom of the O and the N in HOLDING.
    for obj, length in ((letters["HOLDING"][1], 0.17), (letters["HOLDING"][5], 0.26)):
        # Starts inside the letter, so only the bulge below its bottom edge shows.
        bottom = Vector((obj.location.x + 0.04, 0.0, obj.location.z - obj.dimensions.z / 2 + 0.01))
        drip = common.limb("Drip", bottom, bottom - Vector((0, 0, length)), 0.024, red, radius_end=0.03)
        blob = common.sphere("Blob", 0.038, tuple(bottom - Vector((0, 0, length + 0.012))), (1, 1, 1.25), red)
        goop = common.sphere("Goop", 0.06, tuple(bottom + Vector((0, 0, 0.012))), (1.5, 1.0, 0.75), red)
        common.join(drip + [blob, goop], "Drip")

    common.add_sun((55, 0, -25), energy=2.5)
    cam = common.add_camera((0, -6.0, 0.2), (0, 0, 0.2), lens=50)
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 3.3
    colour_path, id_path = Path("/tmp/lh_logo_colour.png"), Path("/tmp/lh_logo_ids.png")
    common.render(colour_path)
    render_ids(id_path)
    outline_2d(colour_path, id_path, OUT / "logo.png")


def render_ids(path):
    """Renders every object in its own flat colour (no shading, no antialiasing) to find edges."""
    scene = bpy.context.scene
    meshes = [o for o in scene.objects if o.type == "MESH"]
    for index, obj in enumerate(meshes):
        mat = bpy.data.materials.new(f"id_{index}")
        mat.use_nodes = True
        nodes = mat.node_tree.nodes
        nodes.clear()
        emit = nodes.new("ShaderNodeEmission")
        rng = random.Random(index * 7919 + 1)
        emit.inputs["Color"].default_value = (rng.random(), rng.random(), rng.random(), 1)
        out = nodes.new("ShaderNodeOutputMaterial")
        mat.node_tree.links.new(emit.outputs[0], out.inputs[0])
        obj.data = obj.data.copy()
        obj.data.materials.clear()
        obj.data.materials.append(mat)
    scene.cycles.samples = 1
    scene.cycles.use_denoising = False
    scene.cycles.filter_width = 0.01
    scene.render.dither_intensity = 0.0
    common.render(path)


def outline_2d(colour_path, id_path, out_path, width=7, ink=(27, 18, 12)):
    """Dark cartoon outline wherever the object changes (and around the silhouette), drawn in 2D so
    sharp inner corners can't produce the stray lines an outline shell does."""
    import numpy as np
    from PIL import Image, ImageFilter
    colour = Image.open(colour_path).convert("RGBA")
    ids = np.asarray(Image.open(id_path).convert("RGBA")).astype(np.int32)
    ids[..., :3] = (ids[..., :3] + 8) // 16   # tolerate tiny colour noise
    key = (ids[..., 0] << 16) | (ids[..., 1] << 8) | ids[..., 2]
    key[ids[..., 3] < 128] = -1
    edge = np.zeros(key.shape, bool)
    edge[:, 1:] |= key[:, 1:] != key[:, :-1]
    edge[1:, :] |= key[1:, :] != key[:-1, :]
    mask = Image.fromarray((edge * 255).astype(np.uint8))
    mask = mask.filter(ImageFilter.MaxFilter(width | 1)).filter(ImageFilter.GaussianBlur(1.0))
    lines = Image.new("RGBA", colour.size, ink + (255,))
    lines.putalpha(mask)
    colour.alpha_composite(lines)
    colour.save(out_path)
    crop_to_content(out_path, pad=16)


if __name__ == "__main__":
    what = sys.argv[1] if len(sys.argv) > 1 else "all"
    OUT.mkdir(parents=True, exist_ok=True)
    if what in ("poses", "all"):
        make_decals()
        for pose in POSES:
            render_pose(pose)
    if what in ("logo", "all"):
        render_logo()
    if what not in ("poses", "logo", "all"):
        make_decals()
        render_pose(what, samples=16)

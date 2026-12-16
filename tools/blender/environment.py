"""The tree bar: ENV-ROOM (inside a hollow tree), ENV-TABLE (tree stump), PROP-STOOL (mushroom).
See docs/art-direction.md ("The table and room").

Blender axes: Z up. In game (glTF, Y up) Blender +Y becomes Godot -Z, i.e. the far side of the table
from the local player, so the bar is built on +Y, opposite your seat; the door is behind you (-Y).

Room objects (separate nodes in room.glb, so the game can treat them differently):
  Room       walls, floor, ceiling, rug, bar, shelves and everything on them, windows, sign, door...
  Beam       the branch across the ceiling the turret hangs from (bottom at z = 2.05)
  Lanterns   two lanterns hanging from the beam (the game puts lights at their glow)
Beam and Lanterns sit between the overhead camera and the table, so the game hides them in that view.
"""
import math
import random

import bmesh
import bpy
from mathutils import Vector

import common
from common import (add_outline, cylinder, cylindrical_uvs, glow_material, join, limb, planar_uvs, sphere,
                    textured_material, toon_material, torus)

WALL_RADIUS = 4.2
WALL_HEIGHT = 3.3
CEILING_PEAK = 1.7          # how far the cone ceiling rises above the wall top
BEAM_BOTTOM = 2.05          # = TableLayout.TurretMount (the turret's ceiling point)
BEAM_RADIUS = 0.17
LANTERN_X = 0.8             # lanterns hang from the beam at +-this x
LANTERN_GLOW_Z = 1.80       # centre of each lantern's glow (the game's lights go here)
TABLE_RADIUS = 0.95         # authored at 1.9 m diameter (AssetManifest.Table); the game scales X/Z
TABLE_TOP = 0.75
STOOL_HEIGHT = 0.45         # = TableLayout.StoolHeight

INK = "2b1a10"


def tex(wood_dir, name):
    return f"{wood_dir}/{name}.png"


# ---- mesh helpers ----------------------------------------------------------------------------------

def _object(name, bm, material=None, smooth=False):
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    if material is not None:
        mesh.materials.append(material)
    for poly in mesh.polygons:
        poly.use_smooth = smooth
    return obj


def disc(name, radius, z, material, segments=64, up=True):
    bm = bmesh.new()
    bmesh.ops.create_circle(bm, cap_ends=True, segments=segments, radius=radius)
    for v in bm.verts:
        v.co.z = z
    for f in bm.faces:
        if (f.normal.z > 0) != up:
            f.normal_flip()
    return _object(name, bm, material)


def open_cylinder(name, radius_at, z0, z1, segments, rings, material, inward=True):
    """Cylinder wall without caps; `radius_at(angle, z)` shapes it (bulges, wobbles)."""
    bm = bmesh.new()
    grid = []
    for r in range(rings + 1):
        z = z0 + (z1 - z0) * r / rings
        row = []
        for s in range(segments):
            a = math.tau * s / segments
            rad = radius_at(a, z)
            row.append(bm.verts.new((math.cos(a) * rad, math.sin(a) * rad, z)))
        grid.append(row)
    for r in range(rings):
        for s in range(segments):
            t = (s + 1) % segments
            quad = [grid[r][s], grid[r][t], grid[r + 1][t], grid[r + 1][s]]
            bm.faces.new(reversed(quad) if inward else quad)
    return _object(name, bm, material, smooth=True)


def ring_sector(name, r_in, r_out, a0, a1, z0, z1, material, segments=24):
    """A solid curved slab between two radii and two angles (degrees), from z0 to z1."""
    bm = bmesh.new()
    loops = []
    for i in range(segments + 1):
        a = math.radians(a0 + (a1 - a0) * i / segments)
        c, s = math.cos(a), math.sin(a)
        loops.append([bm.verts.new((c * r_in, s * r_in, z0)), bm.verts.new((c * r_out, s * r_out, z0)),
                      bm.verts.new((c * r_out, s * r_out, z1)), bm.verts.new((c * r_in, s * r_in, z1))])
    for i in range(segments):
        a, b = loops[i], loops[i + 1]
        for k in range(4):
            bm.faces.new([a[k], b[k], b[(k + 1) % 4], a[(k + 1) % 4]])
    bm.faces.new(loops[0])
    bm.faces.new(list(reversed(loops[-1])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return _object(name, bm, material)


def outlined(obj, thickness=0.012):
    add_outline(obj, thickness)
    common.apply_modifiers([obj])
    return obj


def polar(radius, degrees, z=0.0):
    a = math.radians(degrees)
    return (math.cos(a) * radius, math.sin(a) * radius, z)


def facing_centre(degrees):
    """Rotation (about Z) that turns an object's front (-Y) toward the room centre from `degrees`."""
    return (0, 0, math.radians(degrees) - math.pi / 2)


# ---- room ----------------------------------------------------------------------------------------

def build_room(wood_dir, font_path):
    rng = random.Random(7)
    floor_mat = textured_material("floor_planks", tex(wood_dir, "planks"))
    wall_mat = textured_material("tree_wall", tex(wood_dir, "wall"))
    ceiling_mat = textured_material("tree_ceiling", tex(wood_dir, "wall"), tint="b98a6a")
    bark_mat = textured_material("bark", tex(wood_dir, "bark"))
    rug_mat = textured_material("rug", tex(wood_dir, "rug"))
    bar_front = textured_material("bar_front", tex(wood_dir, "planks"), tint="d9a070")
    bar_top = toon_material("bar_top", "8a5228")
    shelf_wood = toon_material("shelf_wood", "9b6233")
    dark_wood = toon_material("dark_wood", "5b3219")
    iron = toon_material("iron", "3a3a42", glow=0.3)

    parts = []

    # Floor, walls (gently bulging, a little wobbly), cone ceiling.
    floor = disc("Floor", WALL_RADIUS + 0.1, 0.0, floor_mat, segments=72)
    planar_uvs(floor, scale=1.6)
    parts.append(floor)

    wobble = [rng.uniform(-0.05, 0.05) for _ in range(72)]

    def wall_radius(a, z):
        i = int(round(a / math.tau * 72)) % 72
        return WALL_RADIUS * (1 + 0.035 * math.sin(math.pi * z / WALL_HEIGHT)) + wobble[i]

    wall = open_cylinder("Wall", wall_radius, 0.0, WALL_HEIGHT, 72, 6, wall_mat)
    cylindrical_uvs(wall, repeats_around=16, height_scale=1.6)
    parts.append(wall)

    ceiling = open_cylinder(
        "Ceiling", lambda a, z: (WALL_RADIUS + wobble[int(round(a / math.tau * 72)) % 72])
        * (1 - (z - WALL_HEIGHT) / CEILING_PEAK) + 0.05,
        WALL_HEIGHT, WALL_HEIGHT + CEILING_PEAK, 72, 4, ceiling_mat)
    cylindrical_uvs(ceiling, repeats_around=16, height_scale=1.6)
    parts.append(ceiling)

    # Round rug under the table.
    rug = disc("Rug", 1.75, 0.006, rug_mat, segments=64)
    planar_uvs(rug, scale=3.5)
    parts.append(rug)

    # Knot-hole windows left and right, with a peek of blue sky.
    sky = glow_material("window_sky", "9fdcf7", strength=1.6)
    for side in (0, 180):
        x, y, _ = polar(WALL_RADIUS - 0.05, side)
        glass = cylinder(f"Window{side}", 0.45, 0.02, (x, y, 1.9), (0, math.radians(90), 0), sky, vertices=40)
        rim = outlined(torus(f"WindowRim{side}", 0.47, 0.08, (x * 0.995, y, 1.9), (0, math.radians(90), 0),
                             bark_mat), 0.01)
        bars = [outlined(common.box(f"WindowBar{side}{k}", size, (x * 0.99, y, 1.9), dark_wood, bevel=0.01), 0.008)
                for k, size in enumerate(((0.05, 0.05, 0.9), (0.05, 0.9, 0.05)))]
        parts += [glass, rim] + bars

    # Fairy lights round the wall: a wire and coloured bulbs.
    bulb_colours = ["ffd23f", "ff6b6b", "7be07b", "6ec6ff", "ffa14a"]
    bulbs = [glow_material(f"bulb_{c}", c, strength=4.0) for c in bulb_colours]
    wire_z = WALL_HEIGHT - 0.35
    parts.append(torus("FairyWire", WALL_RADIUS - 0.12, 0.008, (0, 0, wire_z), (0, 0, 0), dark_wood))
    for i in range(40):
        x, y, _ = polar(WALL_RADIUS - 0.14, i * 9)
        parts.append(sphere(f"Bulb{i}", 0.035, (x, y, wire_z - 0.045), (1, 1, 1.3), bulbs[i % len(bulbs)],
                            segments=12, rings=6))

    # Bracket mushrooms growing on the wall.
    cap = toon_material("bracket_fungus", "e8a04a")
    for i, (deg, z) in enumerate(((210, 1.1), (225, 1.35), (320, 0.7), (335, 0.95), (20, 2.3))):
        x, y, _ = polar(WALL_RADIUS - 0.08, deg)
        f = sphere(f"Fungus{i}", 0.22, (x, y, z), (1.0, 0.6, 0.18), cap, segments=24, rings=12,
                   rotation=facing_centre(deg), keep=lambda c: c.y < 0.05)
        parts.append(outlined(f, 0.01))

    parts += build_bar(bar_front, bar_top, shelf_wood, dark_wood, iron, rng)
    parts += build_sign(font_path, dark_wood)
    parts += build_door(bar_front, dark_wood, iron)

    room = join(parts, "Room")

    beam = cylinder("Beam", BEAM_RADIUS, (WALL_RADIUS + 0.2) * 2, (0, 0, BEAM_BOTTOM + BEAM_RADIUS),
                    (0, math.radians(90), 0), bark_mat, vertices=24)
    bpy.context.view_layer.objects.active = beam
    beam.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    beam.select_set(False)
    cylindrical_uvs(beam, repeats_around=2, height_scale=1.2, axis="x", centre=(0.0, BEAM_BOTTOM + BEAM_RADIUS))
    outlined(beam, 0.015)

    lanterns = build_lanterns(dark_wood, iron)
    return room, beam, lanterns


def build_bar(front_mat, top_mat, shelf_mat, dark_mat, iron, rng):
    """Curved bar counter on the far side (+Y), shelves of jars and bottles on the wall behind."""
    parts = []
    a0, a1 = 58, 122
    counter = ring_sector("BarCounter", 2.95, 3.5, a0, a1, 0.0, 1.0, front_mat, segments=24)
    cylindrical_uvs(counter, repeats_around=16, height_scale=1.6)
    parts.append(outlined(counter, 0.012))
    parts.append(outlined(ring_sector("BarTop", 2.86, 3.56, a0 - 1.5, a1 + 1.5, 1.0, 1.07, top_mat, 24), 0.01))
    parts.append(ring_sector("BarFoot", 2.93, 3.3, a0, a1, 0.0, 0.1, dark_mat, 24))

    glass_colours = ["8fd3f4", "7be07b", "ff8a8a", "c39cf0", "ffd23f"]
    honey = toon_material("honey", "f2a72e", glow=0.75)
    lid = toon_material("lid_red", "d8343a")
    cork = toon_material("cork", "c9935a")
    mug_mat = toon_material("mug", "fff0cc")

    def bottle(i, deg, r, z):
        mat = toon_material(f"bottle_{i % 5}", glass_colours[i % 5], glow=0.75)
        x, y, _ = polar(r, deg)
        h = rng.uniform(0.2, 0.28)
        body = cylinder(f"Bottle{i}", 0.05, h, (x, y, z + h / 2), material=mat, vertices=16)
        neck = cylinder(f"Neck{i}", 0.02, 0.08, (x, y, z + h + 0.04), material=mat, vertices=12)
        top = cylinder(f"Cork{i}", 0.022, 0.03, (x, y, z + h + 0.09), material=cork, vertices=12)
        return [outlined(body, 0.006), outlined(neck, 0.005), top]

    def jar(i, deg, r, z):
        x, y, _ = polar(r, deg)
        body = cylinder(f"Jar{i}", 0.075, 0.15, (x, y, z + 0.075), material=honey, vertices=18)
        top = cylinder(f"JarLid{i}", 0.08, 0.03, (x, y, z + 0.165), material=lid, vertices=18)
        return [outlined(body, 0.006), outlined(top, 0.005)]

    def mug(i, deg, r, z):
        x, y, _ = polar(r, deg)
        body = cylinder(f"Mug{i}", 0.055, 0.12, (x, y, z + 0.06), material=mug_mat, vertices=16)
        handle = torus(f"MugHandle{i}", 0.035, 0.012, (x + 0.06, y, z + 0.06), (math.radians(90), 0, 0), mug_mat)
        return [outlined(body, 0.006), handle]

    # Two shelves on the wall behind the bar, lined with jars and bottles.
    for level, z in enumerate((1.45, 2.05)):
        shelf = ring_sector(f"Shelf{level}", 3.82, 4.12, a0 + 2, a1 - 2, z - 0.05, z, shelf_mat, 20)
        parts.append(outlined(shelf, 0.008))
        deg = a0 + 6
        k = 0
        while deg < a1 - 5:
            maker = bottle if rng.random() < 0.6 else jar
            parts += maker(level * 100 + k, deg, 3.97, z)
            deg += rng.uniform(4.5, 6.5)
            k += 1

    # Mugs on the counter.
    for i, deg in enumerate((70, 84, 101)):
        parts += mug(i, deg, 3.2, 1.07)

    # Barrels at both ends of the bar.
    for i, deg in enumerate((48, 132)):
        x, y, _ = polar(3.5, deg)
        barrel = open_cylinder(f"Barrel{i}", lambda a, z: 0.3 + 0.05 * math.sin(math.pi * z / 0.84),
                               0.0, 0.84, 24, 6, front_mat, inward=False)
        barrel.location = (x, y, 0)
        cylindrical_uvs(barrel, repeats_around=4, height_scale=1.6, centre=(x, y))
        parts.append(outlined(barrel, 0.01))
        for z in (0.16, 0.68):
            parts.append(torus(f"Hoop{i}{z}", 0.3 + 0.05 * math.sin(math.pi * z / 0.84) + 0.005, 0.018,
                               (x, y, z), (0, 0, 0), iron))
        parts.append(cylinder(f"BarrelLid{i}", 0.3, 0.03, (x, y, 0.83), material=dark_mat, vertices=24))
    return parts


def build_sign(font_path, dark_mat):
    """A plank sign over the shelves: THE NUT HOUSE."""
    parts = []
    y = WALL_RADIUS - 0.25
    board = common.box("SignBoard", (2.3, 0.07, 0.42), (0, y, 2.72), toon_material("sign_board", "a86e38"),
                       bevel=0.02)
    parts.append(outlined(board, 0.012))
    for x in (-0.9, 0.9):
        parts.append(cylinder(f"SignRope{x}", 0.012, 0.6, (x, y + 0.02, 3.2), material=dark_mat, vertices=8))

    font = bpy.data.fonts.load(str(font_path))
    curve = bpy.data.curves.new("SignText", "FONT")
    curve.body = "THE NUT HOUSE"
    curve.font = font
    curve.align_x = "CENTER"
    curve.align_y = "CENTER"
    curve.size = 0.22
    curve.extrude = 0.012
    text = bpy.data.objects.new("SignText", curve)
    bpy.context.scene.collection.objects.link(text)
    text.rotation_euler = (math.radians(90), 0, 0)
    text.location = (0, y - 0.05, 2.72)
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = text
    text.select_set(True)
    bpy.ops.object.convert(target="MESH")
    text.data.materials.clear()
    text.data.materials.append(toon_material("sign_letters", "ffd23f", glow=0.8))
    parts.append(outlined(text, 0.006))
    return parts


def build_door(plank_mat, dark_mat, iron):
    """Round-topped door in the wall behind the local player (-Y)."""
    deg = 270
    x, y, _ = polar(WALL_RADIUS - 0.06, deg)
    door = common.box("Door", (1.0, 0.08, 1.5), (x, y, 0.75), plank_mat, bevel=0.02)
    top = cylinder("DoorTop", 0.5, 0.08, (x, y, 1.5), (math.radians(90), 0, 0), plank_mat, vertices=32)
    for obj in (door, top):
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        obj.select_set(False)
        cylindrical_uvs(obj, repeats_around=4, height_scale=1.6)
    knob = sphere("DoorKnob", 0.05, (x + 0.32, y + 0.08, 0.95), material=toon_material("brass", "e0b03a"))
    frame = torus("DoorFrame", 0.53, 0.05, (x, y + 0.01, 1.5), (math.radians(90), 0, 0), dark_mat)
    return [outlined(door, 0.01), outlined(top, 0.01), outlined(knob, 0.006), frame]


def build_lanterns(dark_mat, iron):
    glass = glow_material("lantern_glow", "ffcf6a", strength=5.0)
    parts = []
    for side in (-1, 1):
        x = LANTERN_X * side
        parts.append(cylinder(f"Chain{side}", 0.008, BEAM_BOTTOM - LANTERN_GLOW_Z - 0.06,
                              (x, 0, (BEAM_BOTTOM + LANTERN_GLOW_Z + 0.06) / 2), material=iron, vertices=8))
        parts.append(outlined(cylinder(f"LanternCap{side}", 0.075, 0.05, (x, 0, LANTERN_GLOW_Z + 0.1),
                                       material=dark_mat, radius_top=0.03, vertices=16), 0.006))
        parts.append(sphere(f"LanternGlow{side}", 0.07, (x, 0, LANTERN_GLOW_Z), (1, 1, 1.2), glass,
                            segments=16, rings=8))
        parts.append(outlined(cylinder(f"LanternBase{side}", 0.06, 0.03, (x, 0, LANTERN_GLOW_Z - 0.09),
                                       material=dark_mat, vertices=16), 0.006))
    return join(parts, "Lanterns")


# ---- table and stools ------------------------------------------------------------------------------

def build_table(wood_dir):
    """Tree-stump table: bark sides flaring at the foot, growth rings on top, roots at the base.
    Top at z = 0.75, 1.9 m across; origin at the floor centre."""
    bark = textured_material("stump_bark", tex(wood_dir, "bark"))
    rings = textured_material("stump_rings", tex(wood_dir, "rings"))
    parts = []

    side = open_cylinder("StumpSide", lambda a, z: TABLE_RADIUS + 0.09 * (1 - z / TABLE_TOP) ** 3,
                         0.0, TABLE_TOP, 48, 6, bark, inward=False)
    cylindrical_uvs(side, repeats_around=5, height_scale=0.9)
    parts.append(side)

    top = disc("StumpTop", TABLE_RADIUS + 0.001, TABLE_TOP, rings, segments=48)
    planar_uvs(top, scale=TABLE_RADIUS * 2)
    parts.append(top)

    for i in range(7):
        deg = i * 360 / 7 + 12
        start = Vector(polar(TABLE_RADIUS * 0.92, deg, 0.16))
        end = Vector(polar(TABLE_RADIUS + 0.42, deg + 8, 0.0))
        root = limb(f"Root{i}", start, end, 0.11, bark, radius_end=0.04)
        root_obj = join(root, f"Root{i}")
        cylindrical_uvs(root_obj, repeats_around=5, height_scale=0.9)
        parts.append(root_obj)

    stump = join(parts, "Table")
    outlined(stump, 0.012)
    return stump


def build_stool(name="Stool"):
    """Mushroom stool: cream stem, red cap with white spots. Cap top at z = 0.45 (StoolHeight)."""
    stem_mat = toon_material("mushroom_stem", "fff0cc")
    cap_mat = toon_material("mushroom_cap", "d8343a")
    spot_mat = toon_material("mushroom_spot", "ffffff", glow=0.85)
    stem = cylinder("Stem", 0.12, 0.36, (0, 0, 0.18), material=stem_mat, radius_top=0.09, vertices=24)
    cap = sphere("Cap", 0.24, (0, 0, 0.375), (1.0, 1.0, 0.32), cap_mat, segments=32, rings=16)
    spots = []
    rng = random.Random(9)
    for i in range(7):
        a = i / 7 * math.tau + rng.uniform(-0.2, 0.2)
        r = 0.13 if i else 0.0
        z = 0.375 + 0.24 * 0.32 * math.sqrt(max(0.0, 1 - (r / 0.24) ** 2))
        spots.append(sphere(f"Spot{i}", 0.035, (math.cos(a) * r, math.sin(a) * r, z), (1, 1, 0.35), spot_mat,
                            segments=12, rings=6))
    stool = join([stem, cap] + spots, name)
    outlined(stool, 0.008)
    return stool

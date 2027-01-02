"""The tavern: the developer's Meshy environment, made game-ready.

Run from the repo root (needs bpy, pillow):

    python3 tools/blender/tavern.py [export|preview|plan]

Source: art-source/tavern/tavern.glb + tavern.tscn (Meshy's Godot export: the room, embedded textures,
24 reference cameras; the .tscn holds its lights and environment).

  - Drops the 24 seated reference cameras (the game spaces 2-6 seats evenly itself).
  - Cuts the four heavy Meshy props (fireplace, chandelier, bar, barrel) to DECIMATE of their
    triangles, and shrinks every texture to at most TEXTURE_SIZE as JPEG.
  - Scales the room by SCALE so its table top lands on the game's (0.75 m), with the table centre at the
    origin. Seat 0 (you) is on the south side (+Z), facing north (door, bar), the fireplace behind,
    like Meshy's "01 South".
  - The round table goes to its own file, exactly 1.9 m across with its top at 0.75 m, so the game can
    scale it to the player count (TableLayout.AuthoredTableDiameter) the way it did the stump.
  - Adds the developer's pub furniture (art-source/pub_furniture/, FURNITURE) around the walls.
  - Writes scripts/TavernLayout.cs: the .tscn's lights moved to game space, and where the turret hangs
    (the ceiling above the table), and groups the ceiling, bar canopy and chandelier under
    "OverheadHidden" (the game hides them in the Tab overhead view).

Outputs: assets/environment/tavern.glb, assets/environment/tavern_table.glb, scripts/TavernLayout.cs.
Blender axes: Z up; game = (x, z, -y).
"""
import re
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

ROOT = HERE.parent.parent
SRC = ROOT / "art-source" / "tavern"
SRC_GLB = SRC / "tavern.glb"
SRC_TSCN = SRC / "tavern.tscn"
OUT_ROOM = ROOT / "assets" / "environment" / "tavern.glb"
OUT_TABLE = ROOT / "assets" / "environment" / "tavern_table.glb"
OUT_CS = ROOT / "scripts" / "TavernLayout.cs"
WORK = Path("/tmp/lh_tavern")

TABLE_NAME = "Circular oak table · 2.47 m diameter"
CHANDELIER = "FBX · Wagon-wheel chandelier"
HEAVY = ("FBX · Stone fireplace & crest", CHANDELIER,
         "FBX · Bar counter", "FBX · Acorn barrel")
DECIMATE = 0.15
TEXTURE_SIZE = 1024
JPEG_QUALITY = 88

GAME_TABLE_TOP = 0.75
GAME_TABLE_DIAMETER = 1.9      # = TableLayout.AuthoredTableDiameter
TABLE_TOP = 0.893              # Meshy's table top (m)
SCALE = GAME_TABLE_TOP / TABLE_TOP


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


# The developer's changes to Meshy's room: the window between the door and the bar becomes plain wall
# (a copy of the next solid bay, one bay along), and the two lanterns beside the door go, lights too.
REMOVE = ("North · 1.3 · Window", "North · 1.3 · Window · removable leadlight",
          "Wall lantern 3.4/11.8", "Wall lantern 5.7/11.8")
REMOVE_LIGHTS = ("Wall lantern 3_4_11_8 glow", "Wall lantern 5_7_11_8 glow")
FILL = (("North · 1.4 · Solid", (-3.0, 0.0, 0.0)),)     # copy, moved (Blender metres, source scale)


def edit_room():
    for name, offset in FILL:
        source = bpy.data.objects[name]
        copy = source.copy()
        copy.name = name.replace("1.4", "1.3")
        for collection in source.users_collection:
            collection.objects.link(copy)
        copy.location = source.location + Vector(offset)
    for name in REMOVE:
        o = bpy.data.objects.get(name)
        if o is not None:
            bpy.data.objects.remove(o, do_unlink=True)


def import_tavern():
    reset()
    bpy.ops.import_scene.gltf(filepath=str(SRC_GLB))
    for o in [o for o in bpy.data.objects if o.type == "CAMERA" or o.name.startswith("07 · Seated cameras")]:
        bpy.data.objects.remove(o, do_unlink=True)
    edit_room()
    table = bpy.data.objects[TABLE_NAME]
    centre = table.matrix_world.translation.copy()
    centre.z = 0.0
    return table, centre


def decimate_heavy():
    for name in HEAVY:
        o = bpy.data.objects[name]
        before = sum(len(p.vertices) - 2 for p in o.data.polygons)
        mod = o.modifiers.new("decimate", "DECIMATE")
        mod.decimate_type = "COLLAPSE"
        mod.ratio = DECIMATE
        mod.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = o
        for other in bpy.context.selected_objects:
            other.select_set(False)
        o.select_set(True)
        bpy.ops.object.modifier_apply(modifier=mod.name)
        after = sum(len(p.vertices) - 2 for p in o.data.polygons)
        print(f"DECIMATED {name}: {before} -> {after}")


def shrink_textures():
    """Every image to at most TEXTURE_SIZE; the export writes them as JPEG (nothing here uses alpha)."""
    for image in bpy.data.images:
        w, h = image.size
        if max(w, h) > TEXTURE_SIZE:
            f = TEXTURE_SIZE / max(w, h)
            image.scale(int(w * f), int(h * f))


def place_room(centre, table):
    """Table centre to the origin, then SCALE (one root node, so the hierarchy stays as Meshy made it)."""
    root = bpy.data.objects.new("Tavern", None)
    bpy.context.scene.collection.objects.link(root)
    for o in bpy.data.objects:
        if o.parent is None and o is not root and o is not table:
            o.parent = root
    root.matrix_world = Matrix.Scale(SCALE, 4) @ Matrix.Translation(-centre)
    return root


def place_table(table, centre):
    """The table on its own: origin at its floor centre, 1.9 m across, top at 0.75 m."""
    world = table.matrix_world.copy()
    table.parent = None
    table.matrix_world = Matrix.Translation(-centre) @ world
    across = max(table.dimensions.x, table.dimensions.y)
    s = GAME_TABLE_DIAMETER / across
    table.scale = (s, s, GAME_TABLE_TOP / table.dimensions.z)
    table.location = (0, 0, 0)
    table.name = "TavernTable"


def turret_mount(centre):
    """The ceiling straight above the table centre, in game space: the underside of whatever a ray going
    up from the table meets (the chandelier hangs off to one side and too low to hang the turret from)."""
    from mathutils.bvhtree import BVHTree
    hits = []
    start = Vector((centre.x, centre.y, 1.2 / SCALE))
    for o in bpy.data.objects:
        if o.type != "MESH" or o.name in (CHANDELIER, TABLE_NAME):
            continue
        depsgraph = bpy.context.evaluated_depsgraph_get()
        tree = BVHTree.FromObject(o, depsgraph)
        local = o.matrix_world.inverted()
        origin = local @ start
        direction = (local.to_3x3() @ Vector((0, 0, 1))).normalized()
        location, _n, _i, _d = tree.ray_cast(origin, direction)
        if location is not None:
            hits.append((o.matrix_world @ location).z)
    ceiling = min(hits)
    return game((Vector((centre.x, centre.y, ceiling)) - centre) * SCALE)


# Everything overhead: hidden from the Tab overhead view in game (it looks down from above the ceiling
# height), grouped under one node the game can find.
OVERHEAD = ("10 · Low oak-beam ceiling and upper stairwell", "11 · Pub bar canopy", CHANDELIER)
OVERHEAD_GROUP = "OverheadHidden"


def group_overhead(root):
    """(No parent-inverse matrices anywhere: the glTF exporter doesn't keep them.)"""
    from mathutils import Matrix
    group = bpy.data.objects.new(OVERHEAD_GROUP, None)
    bpy.context.scene.collection.objects.link(group)
    group.parent = root
    group.matrix_parent_inverse = Matrix.Identity(4)
    group.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    for name in OVERHEAD:
        o = bpy.data.objects.get(name)
        if o is None:
            continue
        world = o.matrix_world.copy()
        o.parent = group
        o.matrix_parent_inverse = Matrix.Identity(4)
        o.matrix_basis = group.matrix_world.inverted() @ world
    bpy.context.view_layer.update()


def game(blender_point):
    return Vector((blender_point.x, blender_point.z, -blender_point.y))


# ---- lights from Meshy's .tscn ---------------------------------------------------------------------------

def numbers(text):
    """The numbers inside 'Vector3(1, 2, 3)' / 'Color(...)'."""
    return [float(v) for v in text[text.index("(") + 1:text.rindex(")")].split(",")]


def tscn_lights(centre):
    """[(name, position (game, m), colour, energy, range, shadow)] for every OmniLight3D, moved and scaled
    like the room. The .tscn is already in Godot space (Y up)."""
    text = SRC_TSCN.read_text(encoding="utf-8")
    offset = game(centre)
    lights = []
    for block in text.split("[node ")[1:]:
        if 'type="OmniLight3D"' not in block:
            continue
        name = re.search(r'name="([^"]*)"', block).group(1)
        if name in REMOVE_LIGHTS:
            continue
        values = dict(re.findall(r"^(\w+) = (.+)$", block, re.M))
        pos = Vector(numbers(values["position"]))
        colour = numbers(values.get("light_color", "Color(1, 1, 1, 1)"))[:3]
        lights.append((name, (pos - offset) * SCALE, colour, float(values.get("light_energy", 1.0)),
                       float(values.get("omni_range", 5.0)) * SCALE, values.get("shadow_enabled") == "true"))
    env = re.search(r"\[sub_resource type=\"Environment\"[^\]]*\](.*?)\n\n", text, re.S).group(1)
    return lights, dict(re.findall(r"^(\w+) = (.+)$", env, re.M))


def write_layout(lights, env, mount):
    def v3(p):
        return f"new Vector3({p[0]:.3f}f, {p[1]:.3f}f, {p[2]:.3f}f)"

    def col(c):
        return f"new Color({c[0]:.3f}f, {c[1]:.3f}f, {c[2]:.3f}f)"

    def env_colour(key):
        return col(numbers(env[key]))

    rows = "\n".join(
        f"        new(\"{n}\", {v3(p)}, {col(c)}, {e:.2f}f, {r:.2f}f, {'true' if s else 'false'}),"
        for n, p, c, e, r, s in lights)
    OUT_CS.write_text(f"""// Generated by tools/blender/tavern.py from Meshy's tavern.tscn. Don't edit by hand: re-run the script.
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// The tavern (ENV-ROOM): its lights and environment from Meshy's Godot scene, moved so the table centre is
/// the origin and scaled by {SCALE:.3f} (the room's table top lands on the game's 0.75 m).
/// </summary>
public static class TavernLayout
{{
    public sealed record Light(string Name, Vector3 Position, Color Colour, float Energy, float Range, bool Shadow);

    public static readonly Light[] Lights =
    {{
{rows}
    }};

    public static readonly Color BackgroundColour = {env_colour("background_color")};
    public static readonly Color AmbientColour = {env_colour("ambient_light_color")};
    public const float AmbientEnergy = {float(env["ambient_light_energy"]):.2f}f;

    /// <summary>The ceiling straight above the table centre.</summary>
    public static readonly Vector3 TurretMount = {v3(mount)};
}}
""", encoding="utf-8")
    print("WROTE", OUT_CS)


# ---- export -----------------------------------------------------------------------------------------------

def export_glb(path, objects):
    for o in bpy.context.selected_objects:
        o.select_set(False)
    for o in objects:
        o.select_set(True)
    path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.gltf(
        filepath=str(path), export_format="GLB", use_selection=True, export_apply=True,
        export_yup=True, export_image_format="JPEG", export_jpeg_quality=JPEG_QUALITY,
        export_materials="EXPORT", export_cameras=False, export_lights=False)
    print("EXPORTED", path, f"{path.stat().st_size / 1e6:.1f} MB")


def descendants(o):
    out = [o]
    for c in o.children:
        out += descendants(c)
    return out


# ---- pub furniture ----------------------------------------------------------------------------------------
# The developer's furniture (art-source/pub_furniture/, game scale already: origin on the floor, front -Y in
# Blender = +Z in game). Set out in small groups around the walls, clear of the rug and the game table, the
# stairs, the door and the fireplace. Positions are game metres (x, z) after the room is placed; "facing" is
# the game direction the front points, in degrees: 0 = +Z (south, towards your seat), 90 = +X (east),
# 180 = -Z (north, the door), -90 = -X (west). Pieces marked against a wall are pushed back until they
# touch it (ray-cast), so they sit flush whatever the room's exact wall depth.
FURNITURE_DIR = ROOT / "art-source" / "pub_furniture"
CHAIR, CORNER, STOOL = "burgundy-pub-chair", "green-corner-banquette", "green-pub-stool"
ROUND, BENCH, OAK = "round-pedestal-table", "green-straight-banquette", "rectangular-oak-table"

# (model, x, z, facing, against-wall direction or None). facing is degrees, or ("at", x, z, tweak) to face a
# point (chairs face their table, turned a few degrees so they don't look lined up).
NW_ROUND, NW_OAK, EAST, SE = (-3.5, -4.6), (-3.55, -2.95), (4.1, 0.9), (4.05, 3.0)
FURNITURE = [
    # North-west corner (by the door, under the top of the stairs): a corner banquette, long side along the
    # west wall, with a round table in the corner and the oak table along the long side, and chairs.
    (CORNER, -4.0, -4.9, 0, "northwest"),
    # Extended under the stair landing with one straight piece (to where the stair flight starts, z -1.1:
    # room for one 1.52 m piece, not two).
    (BENCH, -4.4, -2.35, 90, "west"),
    (ROUND, *NW_ROUND, 0, None),
    (CHAIR, -2.75, -4.85, ("at", *NW_ROUND, 8), None),
    (OAK, *NW_OAK, 90, None),
    (CHAIR, -2.7, -3.3, ("at", *NW_OAK, -4), None),
    (CHAIR, -2.72, -2.6, ("at", *NW_OAK, 7), None),
    # South-east corner, past the fireplace: the corner banquette, extended up the east wall with the straight
    # piece, a round table at each, and a chair.
    (CORNER, 4.2, 3.2, 0, "southeast"),
    (BENCH, 4.9, 0.85, -90, "east"),
    (BENCH, 4.9, -0.67, -90, "east"),
    (ROUND, *SE, 0, None),
    (CHAIR, 3.3, 2.3, ("at", *SE, 12), None),
    (ROUND, *EAST, 0, None),
    (CHAIR, 3.35, 0.55, ("at", *EAST, -14), None),
]
# Meshy props moved (game x, z of their floor centre).
MOVE = {"FBX · Acorn barrel": (1.6, -4.45)}      # from beside the bar's east end to its west end
# Corner banquette: backs along +Y and +X (Blender); turned -90 degrees they're against the south and east
# walls, turned +90 against the west and north (long side west).
CORNER_FACING = {"southeast": -90, "northwest": 90}


def game_to_blender(x, z, y=0.0):
    return Vector((x, -z, y))


def wall_hit(origin, direction, ignore):
    """Distance along a game-space direction to the first room surface, at knee height."""
    depsgraph = bpy.context.evaluated_depsgraph_get()
    start = game_to_blender(origin[0], origin[1], 0.35)
    d = game_to_blender(direction[0], direction[1]).normalized()
    while True:
        hit, location, _, _, obj, _ = bpy.context.scene.ray_cast(depsgraph, start, d)
        if not hit:
            return None
        if obj not in ignore:
            return location
        start = location + d * 1e-3


def piece_bounds(objects):
    points = [o.matrix_world @ Vector(c) for o in objects if o.type == "MESH" for c in o.bound_box]
    return (Vector((min(p.x for p in points), min(p.y for p in points))),
            Vector((max(p.x for p in points), max(p.y for p in points))))


# Bits of the room cut out at the developer's request: every face wholly inside one of these game-space boxes
# (object, x range, z range, height range) is deleted.
#  - The two posts under the stair landing (which frees the space under it), their floor plinths, and the two
#    diagonal braces that ran from the landing beam down to them (left hanging once the posts went).
#  - The bar canopy's two turned supports, which stopped in mid-air behind the counter.
STAIRS = "Stair · straight flight and rectangular landing"
CANOPY = "Back bar · dark timber canopy and turned supports"
CUTS = []
for post_z in (-1.165, -3.625):
    CUTS += [(STAIRS, (-3.325, -3.105), (post_z - 0.11, post_z + 0.11), (-0.01, 2.27)),     # post
             (STAIRS, (-3.38, -3.06), (post_z - 0.16, post_z + 0.16), (-0.01, 0.25))]       # plinth
CUTS += [(STAIRS, (-3.285, -3.145), (-3.67, -3.13), (1.74, 2.325)),                           # braces
         (STAIRS, (-3.285, -3.145), (-1.67, -1.13), (1.74, 2.325)),
         (CANOPY, (2.05, 2.45), (-5.1, -4.55), (0.9, 2.245)),                                   # supports
         (CANOPY, (4.85, 5.3), (-5.1, -4.55), (0.9, 2.245))]


def cut_room():
    import bmesh
    for name in dict.fromkeys(c[0] for c in CUTS):
        o = bpy.data.objects[name]
        world = o.matrix_world
        boxes = [c[1:] for c in CUTS if c[0] == name]
        bm = bmesh.new()
        bm.from_mesh(o.data)
        doomed = [face for face in bm.faces
                  if any(all(xs[0] <= p.x <= xs[1] and zs[0] <= -p.y <= zs[1] and ys[0] <= p.z <= ys[1]
                             for p in (world @ v.co for v in face.verts))
                         for xs, zs, ys in boxes)]
        bmesh.ops.delete(bm, geom=doomed, context="FACES")
        bm.to_mesh(o.data)
        bm.free()
        o.data.update()
        print(f"CUT {len(doomed)} faces from {name}")


def move_props():
    for name, (x, z) in MOVE.items():
        o = bpy.data.objects[name]
        lo, hi = piece_bounds(descendants(o))
        centre = (lo + hi) / 2
        target = game_to_blender(x, z)
        world = o.matrix_world.copy()
        world.translation += Vector((target.x - centre.x, target.y - centre.y, 0))
        o.matrix_world = world
        bpy.context.view_layer.update()
        print(f"MOVED {name} to ({x}, {z})")


def add_furniture(table):
    """Imports and places FURNITURE under an unscaled "Furniture" root (exported with the room)."""
    import math
    group = bpy.data.objects.new("Furniture", None)
    bpy.context.scene.collection.objects.link(group)
    placed = []
    for model, x, z, facing, wall in FURNITURE:
        before = set(bpy.data.objects)
        bpy.ops.import_scene.gltf(filepath=str(FURNITURE_DIR / f"{model}.glb"))
        new = list(set(bpy.data.objects) - before)
        tops = [o for o in new if o.parent is None]
        piece = bpy.data.objects.new(model, None)
        bpy.context.scene.collection.objects.link(piece)
        for o in tops:
            o.parent = piece                              # piece is at the origin: identity parent inverse
        if isinstance(facing, tuple):                     # ("at", x, z, tweak): face that point
            _, tx, tz, tweak = facing
            facing = math.degrees(math.atan2(tx - x, tz - z)) + tweak
        yaw = CORNER_FACING.get(wall, facing) if model == CORNER else facing
        piece.rotation_euler = (0, 0, math.radians(yaw))
        piece.location = game_to_blender(x, z)
        bpy.context.view_layer.update()
        if wall:
            ignore = set(new) | {table} | set(placed)
            directions = {"north": [(0, -1)], "east": [(1, 0)], "west": [(-1, 0)],
                          "southeast": [(1, 0), (0, 1)], "northwest": [(-1, 0), (0, -1)]}[wall]
            for dx, dz in directions:
                hit = wall_hit((x, z), (dx, dz), ignore)
                lo, hi = piece_bounds(new)
                d = game_to_blender(dx, dz)
                # How far the piece's back edge is from the wall along d; close the gap (leave 1 cm).
                back = hi.x if d.x > 0 else lo.x if d.x < 0 else hi.y if d.y > 0 else lo.y
                wall_at = hit.x if d.x else hit.y
                gap = (wall_at - back) * (1 if (d.x + d.y) > 0 else -1) - 0.01
                piece.location += d * gap
                bpy.context.view_layer.update()
                print(f"FURNITURE {model} pushed {gap:+.2f} m to the {wall} wall")
        piece.parent = group
        placed += new
    return group


def build():
    table, centre = import_tavern()
    lights, env = tscn_lights(centre)
    mount = turret_mount(centre)
    decimate_heavy()
    shrink_textures()
    place_table(table, centre)
    root = place_room(centre, table)
    group_overhead(root)
    bpy.context.view_layer.update()
    cut_room()
    move_props()
    furniture = add_furniture(table)
    return root, table, lights, env, mount, furniture


def export():
    root, table, lights, env, mount, furniture = build()
    export_glb(OUT_ROOM, descendants(root) + descendants(furniture))
    export_glb(OUT_TABLE, [table])
    write_layout(lights, env, mount)


# ---- previews ---------------------------------------------------------------------------------------------

def add_table_dressing(layout_text, players=4):
    """A 4-player table as the game sets it: table scaled, chipmunks on stools, the turret under the hub."""
    import math
    table = bpy.data.objects.get("TavernTable")
    radius = {2: 0.65, 3: 0.7, 4: 0.8, 5: 0.9, 6: 0.95}[players]      # TableLayout.RadiusFor
    if table:
        s = radius * 2 / GAME_TABLE_DIAMETER
        table.scale = (table.scale.x * s, table.scale.y * s, table.scale.z)

    def place(path, location, yaw=0.0):
        before = set(bpy.data.objects)
        bpy.ops.import_scene.gltf(filepath=str(path))
        for o in set(bpy.data.objects) - before:
            if o.parent is None:
                o.location = location
                o.rotation_mode = "XYZ"
                o.rotation_euler = (0, 0, yaw)
    for seat in range(1, players):
        a = math.tau * seat / players                  # seat 0 at +Z (game) = -Y (Blender)
        r = radius + 0.3                               # CharacterRadius
        pos = Vector((math.sin(a) * r, -math.cos(a) * r, 0))
        yaw = math.atan2(-pos.x, pos.y)                 # front (-Y) toward the table centre
        place(ROOT / "assets/environment/stool.glb", pos, yaw)
        place(ROOT / "assets/characters/chipmunk.glb", pos + Vector((0, 0, 0.45)), yaw)
    m = re.search(r"TurretMount = new Vector3\(([^)]*)\)", layout_text)
    x, y, z = [float(v.rstrip("f")) for v in m.group(1).split(",")]
    place(ROOT / "assets/props/turret.glb", Vector((x, -z, y)), math.pi)
    for o in bpy.data.objects:
        if "Outline" in o.name:
            o.hide_render = True                       # the game draws it as a dark rim, not here
        if o.animation_data:
            o.animation_data.action = None
            for t in o.animation_data.nla_tracks:
                t.mute = True


def preview(glbs=(OUT_ROOM, OUT_TABLE), out=WORK / "tavern_game.png", tag="game"):
    """Renders the exported files (as the game gets them) with the generated lights, from your seat
    and across the room, plus a close look at the decimated props."""
    import common
    from PIL import Image
    reset()
    for g in glbs:
        bpy.ops.import_scene.gltf(filepath=str(g))
    for o in [o for o in bpy.data.objects if o.type == "CAMERA"]:
        bpy.data.objects.remove(o, do_unlink=True)
    text = OUT_CS.read_text()
    add_table_dressing(text)
    for m in re.finditer(r'new\("[^"]*", new Vector3\(([^)]*)\), new Color\(([^)]*)\), ([\d.]+)f', text):
        x, y, z = [float(v.rstrip("f")) for v in m.group(1).split(",")]
        light = bpy.data.lights.new("L", "POINT")
        light.energy = float(m.group(3)) * 60
        light.color = [float(v.rstrip("f")) for v in m.group(2).split(",")]
        lo = bpy.data.objects.new("L", light)
        lo.location = (x, -z, y)
        bpy.context.scene.collection.objects.link(lo)
    key = bpy.data.lights.new("Key", "POINT")
    key.energy = 90
    ko = bpy.data.objects.new("Key", key)
    ko.location = (0, 0, 1.97)
    bpy.context.scene.collection.objects.link(ko)
    WORK.mkdir(parents=True, exist_ok=True)
    shots = [
        ("seat", (0, 1.25, 1.2), (0, 0.55, -1.5), 24),          # your seat (game: z +1.2, eye 1.22)
        ("room", (3.0, 2.0, 2.8), (-1.0, 1.0, -1.6), 16),
        ("fireplace", (0.4, 1.5, 0.9), (1.55, 1.7, 3.9), 22),          # behind your seat (south wall), portrait above
        ("chandelier", (1.2, 1.5, 1.2), (0.0, 1.9, -0.8), 22),         # chandelier and the turret
    ]
    images = []
    for label, cam, target, lens in shots:
        for o in [o for o in bpy.data.objects if o.type == "CAMERA"]:
            bpy.data.objects.remove(o, do_unlink=True)
        common.setup_render(560, 340, samples=20)
        bpy.context.scene.render.film_transparent = False
        background = bpy.context.scene.world.node_tree.nodes["Background"]
        background.inputs[0].default_value = (0.94, 0.79, 0.67, 1)     # Meshy's ambient colour
        background.inputs[1].default_value = 0.3
        bl = lambda p: (p[0], -p[2], p[1])  # game -> blender
        common.add_camera(bl(cam), bl(target), lens=lens)
        path = WORK / f"{tag}_{label}.png"
        common.render(path)
        images.append(Image.open(path).convert("RGB"))
    sheet = Image.new("RGB", (1120, 680))
    for i, im in enumerate(images):
        sheet.paste(im, ((i % 2) * 560, (i // 2) * 340))
    sheet.save(out)
    print("PREVIEW", out)


def plan(out=WORK / "tavern_plan.png"):
    """Top-down floor plan of the exported room (ceiling hidden), 1 m grid, game axes: +X right, +Z down."""
    import common
    reset()
    for g in (OUT_ROOM, OUT_TABLE):
        bpy.ops.import_scene.gltf(filepath=str(g))
    for o in bpy.data.objects:
        if o.type == "CAMERA":
            o.hide_render = True
    group = bpy.data.objects.get(OVERHEAD_GROUP)
    if group:
        for o in descendants(group):
            o.hide_render = True
    # Grid lines every metre (thin red boxes just above the floor).
    material = bpy.data.materials.new("Grid")
    material.use_nodes = True
    material.node_tree.nodes["Principled BSDF"].inputs["Emission Color"].default_value = (1, 0, 0, 1)
    material.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 3
    for i in range(-7, 8):
        for size, loc in (((0.015, 16, 0.01), (i, 0, 0.02)), ((16, 0.015, 0.01), (0, i, 0.02))):
            bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
            cube = bpy.context.object
            cube.scale = size
            cube.data.materials.append(material)
    sun = bpy.data.lights.new("Sun", "SUN")
    sun.energy = 4
    so = bpy.data.objects.new("Sun", sun)
    bpy.context.scene.collection.objects.link(so)
    common.setup_render(900, 900, samples=12)
    camera = bpy.data.cameras.new("Plan")
    camera.type = "ORTHO"
    camera.ortho_scale = 14
    co = bpy.data.objects.new("Plan", camera)
    co.location = (0, 0, 2.3)
    bpy.context.scene.collection.objects.link(co)
    bpy.context.scene.camera = co
    camera.clip_end = 3
    WORK.mkdir(parents=True, exist_ok=True)
    common.render(out)
    print("PREVIEW", out)


if __name__ == "__main__":
    what = sys.argv[1] if len(sys.argv) > 1 else "export"
    {"export": export, "preview": preview, "plan": plan}[what]()

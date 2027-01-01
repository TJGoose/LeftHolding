"""The game chipmunk, v5: the developer's finished rigged model, made ready for the game.

Run from the repo root (needs bpy, pillow):

    python3 tools/blender/chipmunk_v5.py [export|preview|front|head]

Source: art-source/chipmunk_v5/chipmunk-rigged-v5.glb (the developer's approved v5: textured, 24-joint rig,
face morph targets Worried / OpenGrin / Dead / Blink on the face meshes, animations Idle_Breathe,
Idle_Alert, Play_Card, and a playing-card prop). See art-source/chipmunk_v5/CLAUDE-HANDOFF-v5.md.

What this does, and nothing more (the model, skin, face and those three animations are kept as they are):
  - removes the playing-card prop (the game moves its own cards; the Card bone stays, unused),
    and the "FACE CONTROLS" helper;
  - moves the origin to between the feet (the game stands it there), front still +Z;
  - adds the game's two extra body animations, made here as poses on top of Idle_Breathe's first frame:
      nervous_loop  1 s loop: hunched, arms pulled in, tail tucked, head trembling (turret on it)
      lose          shot: head snaps back, arms fling out, then head and arms flop forward and stay
  - adds a dark outline shell round the body (material "Outline", same skin; ToonStyle draws it);
  - recolours the cream patches round the eyes in the fur texture to the orange fur (they didn't line up
    with the eyes);
  - bakes the per-vertex colours (muzzle + lip line, mouth inside) into small textures, so the game
    shades them like the fur (no differently coloured oval round the mouth);
  - gives the other untextured parts a UV map (Godot needs one on every mesh to make tangents).

Output: assets/characters/chipmunk.glb. Blender axes: Z up, front -Y (glTF/Godot: Y up, front +Z).
"""
import math
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

import bpy  # noqa: E402
from mathutils import Quaternion, Vector  # noqa: E402

import common  # noqa: E402

ROOT = HERE.parent.parent
SOURCE = ROOT / "art-source" / "chipmunk_v5" / "chipmunk-rigged-v5.glb"
OUT = ROOT / "assets" / "characters" / "chipmunk.glb"
WORK = Path("/tmp/lh_chipmunk_v5")
FPS = 24
OUTLINE_THICKNESS = 0.005
CARD_PROP = "Playing card — separate prop"
BODY = "Body and fur"


def load():
    common.reset_scene()
    bpy.ops.import_scene.gltf(filepath=str(SOURCE))
    bpy.context.scene.render.fps = FPS
    for o in list(bpy.data.objects):
        if o.name == CARD_PROP or o.type == "EMPTY" or (o.type == "MESH" and o.parent is None):
            bpy.data.objects.remove(o, do_unlink=True)    # the card, FACE CONTROLS and its icosphere
    rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    rig.name = "ChipmunkRig"
    # Origin between the feet.
    bpy.context.view_layer.update()
    feet = [rig.matrix_world @ rig.data.bones[f"Foot.{s}"].head_local for s in "LR"]
    centre = (feet[0] + feet[1]) / 2
    rig.location = (rig.location.x - centre.x, rig.location.y - centre.y, rig.location.z)
    bpy.context.view_layer.update()
    return rig


# ---- posing (same helpers as meshy_chipmunk.py) -------------------------------------------------------

def base_pose_from(rig, action_name, frame=None):
    """Idle_Breathe's first frame, as {bone: (rotation, location)}: the relaxed stance the extra
    animations start from."""
    action = bpy.data.actions[action_name]
    rig.animation_data.action = action
    bpy.context.scene.frame_set(int(action.frame_range[0] if frame is None else frame))
    pose = {pb.name: (pb.rotation_quaternion.copy(), pb.location.copy()) for pb in rig.pose.bones}
    rig.animation_data.action = None
    return pose


def set_pose(rig, pose):
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.rotation_quaternion, pb.location = pose[pb.name]


def turn(rig, bone, axis, degrees):
    """Adds a rotation about a world axis ("X", "Y", "Z" or a vector). +X nods the front down."""
    pb = rig.pose.bones[bone]
    axis = Vector({"X": (1, 0, 0), "Y": (0, 1, 0), "Z": (0, 0, 1)}[axis] if isinstance(axis, str) else axis)
    rest = pb.bone.matrix_local.to_quaternion()
    pb.rotation_mode = "QUATERNION"
    pb.rotation_quaternion = rest.inverted() @ Quaternion(axis, math.radians(degrees)) @ rest @ pb.rotation_quaternion


def key_pose(rig, frame):
    for pb in rig.pose.bones:
        pb.keyframe_insert("rotation_quaternion", frame=frame)
        pb.keyframe_insert("location", frame=frame)


def make_action(rig, name, keys):
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    rig.animation_data.action = action
    for frame, pose in keys:
        pose(rig)
        key_pose(rig, frame)
    rig.animation_data.action = None
    return action


# Character's left is +X, front is -Y. For an arm hanging down: -X swings the hand forward, +Y (left)
# / -Y (right) brings it in towards the middle. Only world axes are used.

def nervous(base, tremble):
    def pose(rig):
        set_pose(rig, base)
        turn(rig, "Spine", "X", 5)
        turn(rig, "Chest", "X", 6)
        turn(rig, "Head", "X", 6)
        turn(rig, "Head", "Z", tremble)
        for side, s in (("L", 1.0), ("R", -1.0)):
            turn(rig, f"Clavicle.{side}", "Y", -8 * s)        # shoulders up
            turn(rig, f"UpperArm.{side}", "X", -40)           # elbows forward
            turn(rig, f"UpperArm.{side}", "Y", 12 * s)        # and in
            turn(rig, f"Forearm.{side}", "X", -85)            # paws up in front of the chest
            turn(rig, f"Forearm.{side}", "Y", 15 * s)
        turn(rig, "Tail.01", "X", -12)
        turn(rig, "Tail.02", "X", -10)
    return pose


def hit(base, phase):
    """0: standing. 1: the snap back, arms flung out. 2: the flop forward, head and arms hanging."""
    def pose(rig):
        set_pose(rig, base)
        if phase == 1:
            turn(rig, "Chest", "X", -10)
            turn(rig, "Neck", "X", -25)
            turn(rig, "Head", "X", -30)
            for side, s in (("L", 1.0), ("R", -1.0)):
                turn(rig, f"UpperArm.{side}", "Y", -45 * s)   # flung out sideways
                turn(rig, f"Forearm.{side}", "Y", -20 * s)
        elif phase == 2:
            turn(rig, "Spine", "X", 8)
            turn(rig, "Chest", "X", 12)
            turn(rig, "Neck", "X", 22)
            turn(rig, "Head", "X", 26)
            turn(rig, "Head", "Y", 10)
            for side, s in (("L", 1.0), ("R", -1.0)):
                turn(rig, f"UpperArm.{side}", "X", -35)       # arms hang forward
                turn(rig, f"Forearm.{side}", "X", -15)
    return pose


def build_animations(rig):
    base = base_pose_from(rig, "Idle_Breathe")
    make_action(rig, "nervous_loop", [(f, nervous(base, 3.5 if (f // 3) % 2 == 0 else -3.5)) for f in range(0, 25, 3)])
    make_action(rig, "lose", [(0, hit(base, 0)), (2, hit(base, 1)), (9, hit(base, 1)), (26, hit(base, 2)),
                              (36, hit(base, 2))])
    # Every action on its own NLA track, muted, so the exporter writes each one as a clip.
    rig.animation_data.action = None
    for track in list(rig.animation_data.nla_tracks):
        rig.animation_data.nla_tracks.remove(track)
    for action in bpy.data.actions:
        track = rig.animation_data.nla_tracks.new()
        track.name = action.name
        track.strips.new(action.name, int(action.frame_range[0]), action)
    set_pose(rig, base)


# ---- outline ------------------------------------------------------------------------------------------

def add_outline_shell(rig):
    """The body pushed out along its normals with flipped faces, in material "Outline" (a flat dark rim in
    game; see ToonStyle). Keeps the skin. The face parts on top (eyes, brows, muzzle) have no outline:
    they carry the expression morphs, which a shell wouldn't follow."""
    import bmesh
    body = bpy.data.objects[BODY]
    shell = body.copy()
    shell.data = body.data.copy()
    shell.name = "ChipmunkOutline"
    bpy.context.scene.collection.objects.link(shell)
    for v in shell.data.vertices:
        v.co += v.normal * OUTLINE_THICKNESS
    bm = bmesh.new()
    bm.from_mesh(shell.data)
    bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.to_mesh(shell.data)
    bm.free()
    shell.data.materials.clear()
    outline = bpy.data.materials.get(common.OUTLINE_NAME) or bpy.data.materials.new(common.OUTLINE_NAME)
    shell.data.materials.append(outline)
    for poly in shell.data.polygons:
        poly.material_index = 0
    return shell


def add_missing_uvs():
    """The plain-coloured parts (brows, whiskers, teeth, tongue, muzzle, X-eyes) have no UV map. Godot wants
    one on every mesh to work out tangents ("UVs are required to generate tangents" at import), so give
    them a simple projected one; their materials have no texture, so it changes nothing you can see."""
    for o in bpy.data.objects:
        if o.type != "MESH" or o.data.uv_layers:
            continue
        uv = o.data.uv_layers.new(name="UVMap")
        for loop in o.data.loops:
            co = o.data.vertices[loop.vertex_index].co
            uv.data[loop.index].uv = (co.x + 0.5, co.z)


BAKE_SIZE = 512

# The cream patches round the eyes in the fur texture didn't line up with the eyes (the eyes overhung
# them). recolour_eye_patches() turns each patch into the orange fur round it: cream texels on the fur
# faces near an eye (within PATCH_REACH x the eye's radius across the face, not below the eye's lower
# third, where the cheeks start) are re-tinted to the surrounding orange, keeping their fur strokes
# (each texel keeps its brightness relative to the cream), with a soft edge. The eyes stay as delivered.
EYEBALLS = ("Eyeball L", "Eyeball R")
PATCH_REACH = 1.9
CREAM = 0.72          # mean sRGB level above which a fur texel counts as cream


def recolour_eye_patches():
    import numpy as np
    from PIL import Image, ImageDraw, ImageFilter
    body = bpy.data.objects[BODY]
    image = next(n.image for m in body.data.materials for n in m.node_tree.nodes if n.type == "TEX_IMAGE")
    w, h = image.size
    pixels = np.array(image.pixels[:], dtype=np.float32).reshape(h, w, 4)   # rows bottom-up
    uv = body.data.uv_layers.active.data
    to_world = body.matrix_world

    area = Image.new("L", (w, h), 0)            # fur faces near the eyes (image rows top-down)
    draw = ImageDraw.Draw(area)
    for name in EYEBALLS:
        eye = bpy.data.objects[name]
        points = [eye.matrix_world @ v.co for v in eye.data.vertices]
        centre = sum(points, Vector()) / len(points)
        radius = max(math.hypot(p.x - centre.x, p.z - centre.z) for p in points)
        for poly in body.data.polygons:
            c = to_world @ poly.center
            if c.y > centre.y + 0.05 or c.z < centre.z - radius * 0.35:
                continue
            if math.hypot(c.x - centre.x, c.z - centre.z) < radius * PATCH_REACH:
                draw.polygon([(uv[i].uv.x * w, (1 - uv[i].uv.y) * h) for i in poly.loop_indices], fill=255)
    near = np.asarray(area, dtype=np.float32)[::-1] / 255.0 > 0.5

    rgb = pixels[..., :3]
    level = rgb.mean(axis=2)
    cream = near & (level > CREAM)
    orange = near & (level < 0.6) & (rgb[..., 0] > rgb[..., 2] + 0.2)
    cream_colour = np.median(rgb[cream], axis=0)
    orange_colour = np.median(rgb[orange], axis=0)
    # Each cream texel becomes orange, as much lighter or darker than the orange as it was than the cream.
    tinted = np.clip(rgb / np.maximum(cream_colour, 1e-3) * orange_colour, 0, 1)
    mask = Image.fromarray((cream[::-1] * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(3))
    soft = np.asarray(mask.filter(ImageFilter.GaussianBlur(2.5)), dtype=np.float32)[::-1] / 255.0
    soft *= near
    pixels[..., :3] = rgb * (1 - soft[..., None]) + tinted * soft[..., None]
    image.pixels = pixels.ravel()
    image.update()
    image.pack()
    print("RECOLOURED eye patches:", int(cream.sum()), "texels; cream", cream_colour.round(2), "-> orange",
          orange_colour.round(2))


def bake_vertex_colours():
    """The muzzle (with the lip line) and the mouth inside are coloured per vertex. In game the fur is a
    texture drawn through ToonStyle, and per-vertex colour can't go through the same shading, so the muzzle
    showed as a differently coloured oval. Bake each one's colours into a small texture of its own (its own
    UV layout), so it's drawn exactly like the fur."""
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 1
    scene.cycles.device = "CPU"
    for o in [o for o in bpy.data.objects if o.type == "MESH" and o.data.color_attributes]:
        # A UV layout for this part alone.
        for other in bpy.context.selected_objects:
            other.select_set(False)
        bpy.context.view_layer.objects.active = o
        o.select_set(True)
        while o.data.uv_layers:
            o.data.uv_layers.remove(o.data.uv_layers[0])
        o.data.uv_layers.new(name="UVMap")
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.smart_project(island_margin=0.02)
        bpy.ops.object.mode_set(mode="OBJECT")

        image = bpy.data.images.new(f"{o.name} colours", BAKE_SIZE, BAKE_SIZE)
        attribute = o.data.color_attributes[0].name
        mat = o.data.materials[0].copy()
        o.data.materials[0] = mat
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        for n in [n for n in nodes if n.type not in ("OUTPUT_MATERIAL",)]:
            nodes.remove(n)
        out = next(n for n in nodes if n.type == "OUTPUT_MATERIAL")
        colour = nodes.new("ShaderNodeVertexColor")
        colour.layer_name = attribute
        emit = nodes.new("ShaderNodeEmission")
        links.new(colour.outputs["Color"], emit.inputs["Color"])
        links.new(emit.outputs["Emission"], out.inputs["Surface"])
        target = nodes.new("ShaderNodeTexImage")
        target.image = image
        nodes.active = target
        # Bake in the rest shape: shape keys off.
        keys = o.data.shape_keys.key_blocks if o.data.shape_keys else []
        saved = [k.value for k in keys]
        for k in keys:
            k.value = 0.0
        bpy.ops.object.bake(type="EMIT", margin=8)
        for k, v in zip(keys, saved):
            k.value = v

        # Now the plain material: the baked texture as its colour.
        nodes.remove(emit)
        nodes.remove(colour)
        bsdf = nodes.new("ShaderNodeBsdfPrincipled")
        bsdf.inputs["Roughness"].default_value = 0.9
        links.new(target.outputs["Color"], bsdf.inputs["Base Color"])
        links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
        image.pack()
        while o.data.color_attributes:
            o.data.color_attributes.remove(o.data.color_attributes[0])
        print("BAKED", o.name)


def build():
    rig = load()
    recolour_eye_patches()
    bake_vertex_colours()
    add_missing_uvs()
    build_animations(rig)
    add_outline_shell(rig)
    return rig


def export():
    rig = build()
    for o in bpy.context.selected_objects:
        o.select_set(False)
    for o in bpy.data.objects:
        o.select_set(True)
    OUT.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.gltf(
        filepath=str(OUT), export_format="GLB", use_selection=True, export_yup=True, export_skins=True,
        export_morph=True, export_morph_normal=True, export_animations=True,
        export_animation_mode="NLA_TRACKS", export_image_format="AUTO", export_materials="EXPORT")
    print("EXPORTED", OUT, f"{OUT.stat().st_size / 1e6:.1f} MB")


# ---- previews -----------------------------------------------------------------------------------------

def preview():
    """Each animation at a few moments, and the four faces."""
    from PIL import Image
    rig = build()
    bpy.data.objects["ChipmunkOutline"].hide_render = True
    for track in rig.animation_data.nla_tracks:
        track.mute = True
    WORK.mkdir(parents=True, exist_ok=True)
    common.add_sun((55, 0, -35), energy=3.0)
    world = bpy.context.scene.world or bpy.data.worlds.new("World")
    bpy.context.scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.8

    def shot(path, cam, target, lens, size=(300, 380)):
        for o in [o for o in bpy.data.objects if o.type == "CAMERA"]:
            bpy.data.objects.remove(o)
        common.setup_render(*size, samples=16)
        common.add_camera(cam, target, lens=lens)
        common.render(path)
        return Image.open(path).convert("RGBA")

    rows = []
    side = ((1.3, -1.6, 0.7), (0, 0, 0.42), 45)
    for name in ("Idle_Breathe", "Idle_Alert", "Play_Card", "nervous_loop", "lose"):
        action = bpy.data.actions[name]
        rig.animation_data.action = action
        start, end = action.frame_range
        row = []
        for i in range(4):
            bpy.context.scene.frame_set(int(start + (end - start) * i / 3))
            row.append(shot(WORK / f"{name}_{i}.png", *side))
        rows.append(row)
    rig.animation_data.action = bpy.data.actions["Idle_Breathe"]
    bpy.context.scene.frame_set(1)
    faces = []
    for face in (None, "Worried", "OpenGrin", "Dead", "Blink"):
        for o in bpy.data.objects:
            if o.type == "MESH" and o.data.shape_keys:
                for key in o.data.shape_keys.key_blocks[1:]:
                    key.value = 1.0 if key.name == face else 0.0
        faces.append(shot(WORK / f"face_{face}.png", (0, -1.0, 0.62), (0, 0, 0.58), 70, size=(240, 240)))
    w, h = rows[0][0].size
    sheet = Image.new("RGBA", (w * 4, h * len(rows) + 240), (190, 225, 160, 255))
    for r, row in enumerate(rows):
        for c, im in enumerate(row):
            sheet.alpha_composite(im, (c * w, r * h))
    for i, im in enumerate(faces):
        sheet.alpha_composite(im, (i * 240, h * len(rows)))
    sheet.convert("RGB").save(WORK / "chipmunk_v5.png")
    print("PREVIEW", WORK / "chipmunk_v5.png")


def preview_front():
    """Front views: the stance, nervous, the snap and the flop."""
    from PIL import Image
    rig = build()
    bpy.data.objects["ChipmunkOutline"].hide_render = True
    for track in rig.animation_data.nla_tracks:
        track.mute = True
    WORK.mkdir(parents=True, exist_ok=True)
    common.add_sun((55, 0, -35), energy=3.0)
    images = []
    for name, frame in (("Idle_Breathe", 1), ("nervous_loop", 3), ("lose", 5), ("lose", 30)):
        rig.animation_data.action = bpy.data.actions[name]
        bpy.context.scene.frame_set(frame)
        for o in [o for o in bpy.data.objects if o.type == "CAMERA"]:
            bpy.data.objects.remove(o)
        common.setup_render(320, 400, samples=12)
        common.add_camera((0.2, -1.5, 0.55) if frame != 3 else (1.5, -0.6, 0.55), (0, 0, 0.42), lens=50)
        path = WORK / f"front_{name}_{frame}.png"
        common.render(path)
        images.append(Image.open(path).convert("RGBA"))
    sheet = Image.new("RGBA", (320 * len(images), 400), (190, 225, 160, 255))
    for i, im in enumerate(images):
        sheet.alpha_composite(im, (i * 320, 0))
    sheet.convert("RGB").save(WORK / "front.png")
    print("PREVIEW", WORK / "front.png")


def preview_head(out=WORK / "head.png"):
    """Close-ups of the head: front and both three-quarter views, Happy face."""
    from PIL import Image
    rig = build()
    bpy.data.objects["ChipmunkOutline"].hide_render = True
    for track in rig.animation_data.nla_tracks:
        track.mute = True
    rig.animation_data.action = bpy.data.actions["Idle_Breathe"]
    bpy.context.scene.frame_set(1)
    WORK.mkdir(parents=True, exist_ok=True)
    common.add_sun((55, 0, -35), energy=3.0)
    images = []
    for i, cam in enumerate(((0, -0.75, 0.68), (0.5, -0.55, 0.7), (-0.5, -0.55, 0.7))):
        for o in [o for o in bpy.data.objects if o.type == "CAMERA"]:
            bpy.data.objects.remove(o)
        common.setup_render(360, 360, samples=16)
        common.add_camera(cam, (0, -0.16, 0.66), lens=60)
        path = WORK / f"head_{i}.png"
        common.render(path)
        images.append(Image.open(path).convert("RGBA"))
    sheet = Image.new("RGBA", (360 * len(images), 360), (190, 225, 160, 255))
    for i, im in enumerate(images):
        sheet.alpha_composite(im, (i * 360, 0))
    sheet.convert("RGB").save(out)
    print("PREVIEW", out)


if __name__ == "__main__":
    what = sys.argv[1] if len(sys.argv) > 1 else "preview"
    {"export": export, "preview": preview, "front": preview_front, "head": preview_head}[what]()

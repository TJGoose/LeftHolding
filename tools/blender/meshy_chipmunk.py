"""The game chipmunk: the developer's Meshy models, with three faces to blend between.

Run from the repo root (needs bpy, numpy, scipy, opencv, pillow):

    python3 tools/blender/meshy_chipmunk.py [export|preview|faces|menu]

  - Base: the startled low-poly in its A-pose, rigged and skinned by Meshy (art-source/chipmunk_rigged/).
    The A-pose keeps Meshy's own sculpted shoulders and neck with the arms down, and the rig's collarbones
    lower the arms cleanly. Bones are renamed without the "mixamorig:" prefix (Godot dislikes ':').
  - Faces (tools/blender/chipmunk_faces.py): shape keys "neutral" and "cheerful" on top of startled, plus
    "dead_eyes" (closed lids with an X). Each face has its own colour texture on the same UVs; the game
    blends the textures with the same weights as the shape keys (ChipmunkFace). Startled is what's left:
    weights (neutral, cheerful) = (0, 0).
  - Animations: idle_loop, nervous_loop, lose. Outline: a flipped shell with the same skin and shape keys.

Blender axes: Z up, the chipmunk faces -Y (= +Z in game); its left is +X. Exported to
assets/characters/chipmunk.glb: feet at the origin, ~0.91 m tall.
"""
import math
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

import bpy  # noqa: E402
from mathutils import Matrix, Quaternion, Vector  # noqa: E402

import common  # noqa: E402
import chipmunk_faces as faces  # noqa: E402

ROOT = HERE.parent.parent
FACES_DIR = faces.OUT
WORK = faces.WORK

SCALE = 0.48            # source units -> metres (the chipmunk is ~0.91 m tall)
DEFAULT_FACE = "neutral"
FACE_TEXTURES = ("startled", "neutral", "cheerful")


# ---- base: Meshy's rigged startled ---------------------------------------------------------------------

def import_base():
    """Imports the rigged model, drops its rest action and the 'mixamorig:' prefix. (mesh, rig)"""
    common.reset_scene()
    bpy.ops.import_scene.fbx(filepath=str(faces.BASE_FBX))
    mesh = next(o for o in bpy.data.objects if o.type == "MESH")
    rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    mesh.name, rig.name = "Chipmunk", "ChipmunkRig"
    rig.animation_data_clear()
    for action in list(bpy.data.actions):
        bpy.data.actions.remove(action)
    for bone in rig.data.bones:
        bone.name = bone.name.replace("mixamorig:", "")     # vertex groups follow the rename
    return mesh, rig


def add_face_keys(mesh, keys):
    """Shape keys: Basis (= startled), neutral, cheerful. keys: positions in the faces' source frame."""
    import numpy as np
    inv = mesh.matrix_world.inverted()
    mesh.shape_key_add(name="Basis", from_mix=False)
    for name in faces.TARGETS:
        key = mesh.shape_key_add(name=name, from_mix=False)
        world = keys[name] + np.array([0.0, 0.0, faces.Z_SHIFT])
        for i, p in enumerate(world):
            key.data[i].co = inv @ Vector(p)


def face_image(name):
    path = FACES_DIR / f"{name}.jpg"
    return bpy.data.images.get(path.name) or bpy.data.images.load(str(path))


def chipmunk_material():
    """Colour (the default face) + the shared normal map. The game swaps this for its blending shader,
    matched by name."""
    mat = bpy.data.materials.new("chipmunk_fur")
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = nodes["Principled BSDF"]
    colour = nodes.new("ShaderNodeTexImage"); colour.name = "face"
    colour.image = face_image(DEFAULT_FACE)
    links.new(colour.outputs["Color"], bsdf.inputs["Base Color"])
    normal_tex = nodes.new("ShaderNodeTexImage")
    normal_tex.image = bpy.data.images.load(str(FACES_DIR / "normal.png"))
    normal_tex.image.colorspace_settings.name = "Non-Color"
    normal = nodes.new("ShaderNodeNormalMap")
    links.new(normal_tex.outputs["Color"], normal.inputs["Color"])
    links.new(normal.outputs["Normal"], bsdf.inputs["Normal"])
    bsdf.inputs["Roughness"].default_value = 0.85
    bsdf.inputs["Metallic"].default_value = 0.0
    return mat


# ---- dead eyes -------------------------------------------------------------------------------------------

EYE_HALF_WIDTH, EYE_HALF_HEIGHT = 0.11, 0.12      # source units
EYE_TURN_OUT = 25.0                               # degrees each eye faces outward
DEAD_EYE_GROUP = "dead_eyes_parts"


def add_dead_eyes(mesh, landmarks):
    """Closed lids with a black X over each eye, joined into the mesh on the head bone. They sit hidden
    inside the head in every shape but "dead_eyes"."""
    lid_mat = common._plain_material("lid", common.hex_colour("f8e4b8"))
    ink_mat = common._plain_material("dead_x", common.hex_colour("2b1a10"))
    face_x = (landmarks["eye_r"][0] + landmarks["eye_l"][0]) / 2
    parts = []
    for key, side in (("eye_r", -1), ("eye_l", 1)):
        x, y, z = landmarks[key]
        centre = Vector((x, y + 0.02, z + faces.Z_SHIFT))       # pupils are painted on a bulge: sit on it
        turn = math.radians(EYE_TURN_OUT) * side
        out = Vector((math.sin(turn), -math.cos(turn), 0.08)).normalized()
        lid = common.sphere(f"Lid{side}", 1.0, tuple(centre + out * 0.015),
                            (EYE_HALF_WIDTH * 1.1, 0.03, EYE_HALF_HEIGHT * 1.1), lid_mat, segments=20, rings=10,
                            rotation=(0.0, 0.0, turn))
        parts.append(lid)
        for k, angle in enumerate((45, -45)):
            bar = common.box(f"X{side}{k}", (0.16, 0.012, 0.028), tuple(centre + out * 0.04), ink_mat, bevel=0.004)
            bar.rotation_euler = (0.0, math.radians(angle), turn)
            parts.append(bar)
    common.apply_modifiers(parts)
    hidden = Vector((face_x, 0.0, 0.6 + faces.Z_SHIFT))
    real = []
    for part in parts:
        mw = part.matrix_world
        real.extend(mw @ v.co for v in part.data.vertices)
        part.vertex_groups.new(name="Head").add(list(range(len(part.data.vertices))), 1.0, "REPLACE")
        part.vertex_groups.new(name=DEAD_EYE_GROUP).add(list(range(len(part.data.vertices))), 1.0, "REPLACE")
    first_new = len(mesh.data.vertices)
    for o in bpy.context.selected_objects:
        o.select_set(False)
    for part in parts:
        part.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.object.join()
    mesh.select_set(False)
    keys = mesh.data.shape_keys.key_blocks
    inv = mesh.matrix_world.inverted()
    dead = mesh.shape_key_add(name="dead_eyes", from_mix=False)
    for n, p in enumerate(real):
        i = first_new + n
        for key in keys:
            key.data[i].co = inv @ (p if key.name == "dead_eyes" else hidden)
    return mesh


# ---- placing: origin between the feet, metres -------------------------------------------------------------

def place(mesh, rig):
    """Feet at the origin (between them), facing -Y, scaled to metres; transforms applied."""
    bpy.context.view_layer.update()
    feet = [rig.matrix_world @ rig.data.bones[n].head_local for n in ("LeftFoot", "RightFoot")]
    centre = (feet[0] + feet[1]) / 2
    move = Matrix.Scale(SCALE, 4) @ Matrix.Translation(Vector((-centre.x, -centre.y, 0.0)))
    rig.matrix_world = move @ rig.matrix_world
    bpy.context.view_layer.update()
    for o in (rig, mesh):
        for other in bpy.context.selected_objects:
            other.select_set(False)
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        o.select_set(False)


# ---- posing ---------------------------------------------------------------------------------------------
# Rotations are given in world (= armature) space and assume the bone's parents are unposed; small
# compound errors down a chain don't matter for these poses.

def rest_pose(rig):
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.location = (0, 0, 0)


def turn(rig, bone, axis, degrees):
    """Adds a rotation about a world axis ("X", "Y", "Z" or a vector). +X nods the front down."""
    pb = rig.pose.bones[bone]
    axis = Vector({"X": (1, 0, 0), "Y": (0, 1, 0), "Z": (0, 0, 1)}[axis] if isinstance(axis, str) else axis)
    rest = pb.bone.matrix_local.to_quaternion()
    pb.rotation_mode = "QUATERNION"
    pb.rotation_quaternion = rest.inverted() @ Quaternion(axis, math.radians(degrees)) @ rest @ pb.rotation_quaternion


def aim(rig, bone, direction):
    """Points a bone along a world direction."""
    pb = rig.pose.bones[bone]
    rest = pb.bone.matrix_local.to_quaternion()
    rest_dir = (pb.bone.tail_local - pb.bone.head_local).normalized()
    q = rest_dir.rotation_difference(Vector(direction).normalized())
    pb.rotation_mode = "QUATERNION"
    pb.rotation_quaternion = rest.inverted() @ q @ rest


SIDES = (("Left", 1.0), ("Right", -1.0))
TAIL = ("Bone_008", "Bone_007", "Bone_006", "Bone_005", "Bone_004")
EARS = (("Bone_036", "Bone_035"), ("Bone_038", "Bone_037"))


HEAD_FORWARD = 18.0   # degrees: the startled sculpt leans its head back (looking up); bring it level


def standing_pose(rig):
    """At the table: arms down by its sides (from the A-pose), head level."""
    rest_pose(rig)
    for side, s in SIDES:
        aim(rig, f"{side}Arm", (0.25 * s, -0.04, -1.0))
    turn(rig, "Neck", "X", HEAD_FORWARD * 0.4)
    turn(rig, "Head", "X", HEAD_FORWARD * 0.6)


def arms(rig, left, right=None):
    right = right or (-left[0], left[1], left[2])
    aim(rig, "LeftArm", left)
    aim(rig, "RightArm", right)


# ---- animations -------------------------------------------------------------------------------------------
# Godot loops any animation whose name ends in "_loop".
#   idle_loop     3 s: breathing, a slow tail sway, an ear flick
#   nervous_loop  1 s: arms pulled in, hunched, tail tucked, head trembling
#   lose          1.5 s: the hit (head snaps back), then the head and arms flop forward and stay there

FPS = 24


def key_pose(rig, frame):
    for pb in rig.pose.bones:
        pb.keyframe_insert("rotation_quaternion", frame=frame)


def make_action(rig, name, keys):
    rig.animation_data_create()
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    rig.animation_data.action = action
    for frame, pose in keys:
        pose(rig)
        key_pose(rig, frame)
    track = rig.animation_data.nla_tracks.new()
    track.name = name
    track.strips.new(name, int(keys[0][0]), action)
    rig.animation_data.action = None
    return action


def breathe(amount, sway, ear=0.0):
    def pose(rig):
        standing_pose(rig)
        turn(rig, "Spine2", "X", -2.5 * amount)
        turn(rig, "Spine1", "X", 1.0 * amount)
        turn(rig, "Head", "X", 2.0 * amount)
        for i, bone in enumerate(TAIL[1:]):
            turn(rig, bone, "Z", sway * (0.6 if i % 2 else 1.0))
        if ear:
            turn(rig, EARS[0][0], "X", ear)
    return pose


def nervous(tremble):
    def pose(rig):
        standing_pose(rig)
        arms(rig, (0.14, -0.2, -1.0))
        for side, s in SIDES:
            turn(rig, f"{side}ForeArm", "X", -35)
        turn(rig, "Spine2", "X", 6)
        turn(rig, "Head", "X", 8)
        turn(rig, "Head", "Z", tremble)
        for ear in EARS:
            turn(rig, ear[0], "X", -20)
        turn(rig, TAIL[1], "Z", -18)
    return pose


def hit(phase):
    """The shot: 0 = standing, 1 = head snapped back, 2 = flopped forward (final)."""
    def pose(rig):
        standing_pose(rig)
        if phase == 1:
            turn(rig, "Spine2", "X", -8)
            turn(rig, "Neck", "X", -28)
            turn(rig, "Head", "X", -30)
            arms(rig, (0.8, 0.1, -0.4))
        elif phase == 2:
            turn(rig, "Spine1", "X", 8)
            turn(rig, "Spine2", "X", 10)
            turn(rig, "Neck", "X", 22)
            turn(rig, "Head", "X", 26)
            turn(rig, "Head", "Y", 10)
            arms(rig, (0.25, -0.45, -1.0))
            for ear in EARS:
                turn(rig, ear[0], "X", 25)
            turn(rig, TAIL[1], "X", 20)
    return pose


def build_animations(rig):
    make_action(rig, "idle_loop", [
        (0, breathe(0.0, 0.0)), (18, breathe(1.0, 6.0)), (36, breathe(0.0, 0.0, ear=12)),
        (40, breathe(0.0, 0.0)), (54, breathe(1.0, -6.0)), (72, breathe(0.0, 0.0)),
    ])
    make_action(rig, "nervous_loop", [(f, nervous(4.0 if f % 6 == 0 else -4.0)) for f in range(0, 25, 3)])
    make_action(rig, "lose", [(0, hit(0)), (2, hit(1)), (9, hit(1)), (26, hit(2)), (36, hit(2))])
    rest_pose(rig)


# ---- outline and export -----------------------------------------------------------------------------------

OUTLINE_THICKNESS = 0.006  # metres


def add_outline_shell(mesh):
    """A copy pushed out along its normals with flipped faces, all in material "Outline" (drawn as a flat
    dark rim in game; see ToonStyle). Keeps the skin and every shape key so it follows the face."""
    import bmesh
    shell = mesh.copy()
    shell.data = mesh.data.copy()
    shell.name = "ChipmunkOutline"
    bpy.context.scene.collection.objects.link(shell)
    normals = [v.normal.copy() for v in mesh.data.vertices]
    for v, n in zip(shell.data.vertices, normals):
        v.co += n * OUTLINE_THICKNESS
    for key in shell.data.shape_keys.key_blocks:
        for i, n in enumerate(normals):
            key.data[i].co += n * OUTLINE_THICKNESS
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


def build_all():
    keys = faces.cached()
    landmarks = __import__("json").loads((WORK / "landmarks.json").read_text())[faces.BASE]
    mesh, rig = import_base()
    add_face_keys(mesh, keys)
    mesh.data.materials.clear()
    mesh.data.materials.append(chipmunk_material())
    add_dead_eyes(mesh, landmarks)
    place(mesh, rig)
    for poly in mesh.data.polygons:
        poly.use_smooth = True
    shell = add_outline_shell(mesh)
    build_animations(rig)
    return mesh, shell, rig


def export(path=ROOT / "assets" / "characters" / "chipmunk.glb"):
    mesh, shell, rig = build_all()
    for o in bpy.context.selected_objects:
        o.select_set(False)
    for o in (mesh, shell, rig):
        o.select_set(True)
    path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.gltf(
        filepath=str(path), export_format="GLB", use_selection=True, export_apply=False,
        export_yup=True, export_skins=True, export_morph=True, export_morph_normal=False,
        export_animations=True, export_animation_mode="NLA_TRACKS", export_image_format="JPEG",
        export_jpeg_quality=90, export_materials="EXPORT")
    print("EXPORTED", path)


# ---- previews and menu art --------------------------------------------------------------------------------

def set_face(mesh, weights, dead=False):
    """weights: {"neutral": w, "cheerful": w} (startled = what's left). Also blends the face texture
    (for renders: the heaviest face's texture)."""
    keys = mesh.data.shape_keys.key_blocks
    for name in faces.TARGETS:
        keys[name].value = weights.get(name, 0.0)
    keys["dead_eyes"].value = 1.0 if dead else 0.0
    startled = 1.0 - sum(weights.values())
    chosen = max(list(weights.items()) + [("startled", startled)], key=lambda kv: kv[1])[0]
    mesh.data.materials["chipmunk_fur"].node_tree.nodes["face"].image = face_image(chosen)


EXPRESSIONS = {
    # game expression: (shape-key weights, dead eyes). Matches ChipmunkFace in the game.
    "happy": ({"cheerful": 1.0}, False),
    "smile": ({"neutral": 1.0}, False),
    "nervous": ({}, False),
    "shocked": ({}, False),
    "dead": ({}, True),
}


def mute_animations():
    """Previews pose the rig by hand: stop the baked animation tracks overriding it."""
    for o in bpy.data.objects:
        if o.animation_data:
            for track in o.animation_data.nla_tracks:
                track.mute = True


def render_views(out, shots, samples=16, size=(520, 640)):
    from PIL import Image
    mute_animations()
    for o in [o for o in bpy.data.objects if o.type in ("CAMERA", "LIGHT")]:
        bpy.data.objects.remove(o)
    common.add_sun((55, 0, -35), energy=3.0)
    world = bpy.context.scene.world or bpy.data.worlds.new("World")
    bpy.context.scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.8
    images = []
    for label, setup, camera, target, lens in shots:
        setup()
        bpy.context.view_layer.update()
        for o in [o for o in bpy.data.objects if o.type == "CAMERA"]:
            bpy.data.objects.remove(o)
        common.setup_render(*size, samples=samples)
        common.add_camera(camera, target, lens=lens)
        path = WORK / f"view_{label}.png"
        common.render(path)
        images.append(Image.open(path).convert("RGBA"))
    sheet = Image.new("RGBA", (sum(i.width for i in images), images[0].height), (190, 225, 160, 255))
    x = 0
    for im in images:
        sheet.alpha_composite(im, (x, 0))
        x += im.width
    sheet.convert("RGB").save(out)
    print("PREVIEW", out)


def preview():
    """Rig test: rest (A-pose), standing, side, nervous, the hit, the flop."""
    mesh, shell, rig = build_all()
    shell.hide_render = True
    set_face(mesh, {"neutral": 1.0})
    cam, tgt = (0, -2.4, 0.5), (0, 0, 0.45)
    render_views(WORK / "rig_test.png", [
        ("rest", lambda: rest_pose(rig), cam, tgt, 40),
        ("stand", lambda: standing_pose(rig), cam, tgt, 40),
        ("side", lambda: standing_pose(rig), (-1.9, -1.4, 0.6), tgt, 40),
        ("nervous", lambda: nervous(0)(rig), cam, tgt, 40),
        ("hit", lambda: hit(1)(rig), (1.2, -2.0, 0.6), tgt, 40),
        ("flop", lambda: hit(2)(rig), (1.6, -1.6, 0.6), tgt, 40),
    ])


def preview_faces():
    mesh, shell, rig = build_all()
    shell.hide_render = True
    standing_pose(rig)
    cam, tgt = (0.0, -1.1, 0.7), (0.0, 0.0, 0.64)
    shots = []
    for name, (weights, dead) in EXPRESSIONS.items():
        shots.append((name, (lambda w=weights, d=dead: set_face(mesh, w, d)), cam, tgt, 60))
    render_views(WORK / "faces.png", shots, size=(420, 420))


def _arms_up(rig, left, right):
    aim(rig, "LeftArm", left)
    aim(rig, "RightArm", right)


def pose_wave(rig):
    standing_pose(rig)
    aim(rig, "LeftArm", (0.55, -0.15, 0.8))
    turn(rig, "LeftForeArm", "Y", -30)
    turn(rig, "Head", "Y", -8)


def pose_cheer(rig):
    standing_pose(rig)
    _arms_up(rig, (0.5, -0.1, 0.86), (-0.5, -0.1, 0.86))
    turn(rig, "Head", "X", -8)


def pose_hold(rig):
    """Both paws in front of the chest (holding cards)."""
    standing_pose(rig)
    _arms_up(rig, (0.2, -0.35, -0.9), (-0.2, -0.35, -0.9))
    for side, s in SIDES:
        aim(rig, f"{side}ForeArm", (-0.45 * s, -0.88, -0.12))
    turn(rig, "Head", "X", 6)


def pose_point(rig):
    standing_pose(rig)
    aim(rig, "LeftArm", (1.0, -0.3, 0.1))
    turn(rig, "Head", "Z", 20)


MENU_POSES = {
    # file name: (pose, expression, held cards: None / "fan" / "stack")
    "chestnut_wave": (pose_wave, "happy", None),
    "honey_cheer": (pose_cheer, "happy", None),
    "cocoa_cards": (pose_hold, "smile", "fan"),
    "peaches_point": (pose_point, "smile", None),
    "pebble_stack": (pose_hold, "nervous", "stack"),
}


def add_cards(rig, kind):
    """Cards between the two paws: a fan (red backs) or an untidy armful."""
    bpy.context.view_layer.update()
    hands = [rig.matrix_world @ rig.pose.bones[n].head for n in ("LeftHand", "RightHand")]
    centre = (hands[0] + hands[1]) / 2 + Vector((0, -0.03, 0.02))
    back = common.toon_material("card_back", "d8343a", glow=0.6)
    face = common.toon_material("card_face", "fff8e8", glow=0.85)
    cards = []
    if kind == "fan":
        for i, angle in enumerate((-30, 0, 30)):
            a = math.radians(angle)
            cards.append(common.box(f"Card{i}", (0.07, 0.004, 0.1),
                                    tuple(centre + Vector((math.sin(a) * 0.05, -0.01 * i, 0.06 + math.cos(a) * 0.04))),
                                    back if i != 1 else face, rotation=(0, a, 0), bevel=0.002))
    else:
        for i in range(22):
            twist = math.radians(math.sin(i * 1.7) * 16)
            cards.append(common.box(f"Card{i}", (0.13, 0.085, 0.004),
                                    tuple(centre + Vector((math.sin(i * 2.3) * 0.015, -0.03, -0.02 + i * 0.006))),
                                    face if i % 3 else back, rotation=(0, 0, twist), bevel=0.0015))
    for card in cards:
        common.add_outline(card, 0.003)
    return cards


def render_menu_art(out_dir=ROOT / "assets" / "ui" / "menu", samples=40):
    from PIL import Image
    mesh, shell, rig = build_all()
    shell.hide_render = True
    mute_animations()
    common.add_sun((55, 0, -35), energy=3.0)
    world = bpy.context.scene.world or bpy.data.worlds.new("World")
    bpy.context.scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.8
    common.add_camera((-0.6, -2.1, 0.65), (0, 0, 0.47), lens=50)
    for name, (pose, expression, held) in MENU_POSES.items():
        pose(rig)
        weights, dead = EXPRESSIONS[expression]
        set_face(mesh, weights, dead)
        cards = add_cards(rig, held) if held else []
        common.setup_render(640, 800, samples=samples)
        path = out_dir / f"chipmunk_{name}.png"
        common.render(path)
        image = Image.open(path).convert("RGBA")
        left, top, right, bottom = image.getbbox()
        image.crop((max(0, left - 12), max(0, top - 12), min(image.width, right + 12),
                    min(image.height, bottom + 12))).save(path)
        for card in cards:
            bpy.data.objects.remove(card)
        print("MENU", path)


if __name__ == "__main__":
    WORK.mkdir(parents=True, exist_ok=True)
    what = sys.argv[1] if len(sys.argv) > 1 else "preview"
    {"export": export, "preview": preview, "faces": preview_faces, "menu": render_menu_art}[what]()

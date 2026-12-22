"""The game chipmunk: the developer's Meshy model, rigged and skinned by Meshy.

Run from the repo root (needs bpy, pillow):

    python3 tools/blender/meshy_chipmunk.py [export|preview|idles|menu]

  - The startled low-poly in its A-pose, rigged and skinned by Meshy (art-source/chipmunk_rigged/), with its
    own colour and normal maps (art-source/chipmunk_startled/). The A-pose keeps Meshy's own sculpted
    shoulders and neck with the arms down, and the rig's collarbones lower the arms cleanly. Bones are
    renamed without the "mixamorig:" prefix (Godot dislikes ':').
  - One face for now: the startled expression as Meshy made it (no face morphs yet).
  - Animations: idle_a..idle_d (the developer's Meshy idles, art-source/chipmunk_idles/, retargeted with
    the head brought level), nervous_loop, lose (made here). Outline: a flipped shell with the same skin.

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

ROOT = HERE.parent.parent
ART = ROOT / "art-source"
BASE_FBX = ART / "chipmunk_rigged" / "Meshy_AI_Startled_Chipmunk_20261222_character_mixamo.fbx"
COLOUR_TEX = ART / "chipmunk_startled" / "Meshy_AI_Startled_Chipmunk_20261222_texture.png"
NORMAL_TEX = ART / "chipmunk_startled" / "Meshy_AI_Startled_Chipmunk_20261222_texture_normal.png"
IDLE_DIR = ART / "chipmunk_idles"
# Meshy's idle animations for the same rig (exported names -> source file). Godot plays them in a random
# order, one after another (see scripts/ChipmunkRig.cs).
MESHY_IDLES = {
    "idle_a": "Meshy_AI_Startled_Chipmunk_20261222_animate.fbx",     # Meshy "Idle_02", 1.9 s
    "idle_b": "Meshy_AI_Startled_Chipmunk_20261222_animate_1.fbx",   # Meshy "Idle_3", 10 s
    "idle_c": "Meshy_AI_Startled_Chipmunk_20261222_animate_2.fbx",   # Meshy "Idle_11", 1.9 s
    "idle_d": "Meshy_AI_Startled_Chipmunk_20261222_animate_3.fbx",   # Meshy "Idle_12", 6 s
}
WORK = Path("/tmp/lh_chipmunk")
TEXTURE_SIZE = 1024

SCALE = 0.48            # source units -> metres (the chipmunk is ~0.91 m tall)


# ---- base: Meshy's rigged startled ---------------------------------------------------------------------

def import_base():
    """Imports the rigged model, drops its rest action and the 'mixamorig:' prefix. (mesh, rig)"""
    common.reset_scene()
    bpy.ops.import_scene.fbx(filepath=str(BASE_FBX))
    mesh = next(o for o in bpy.data.objects if o.type == "MESH")
    rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    mesh.name, rig.name = "Chipmunk", "ChipmunkRig"
    rig.animation_data_clear()
    for action in list(bpy.data.actions):
        bpy.data.actions.remove(action)
    for bone in rig.data.bones:
        bone.name = bone.name.replace("mixamorig:", "")     # vertex groups follow the rename
    return mesh, rig


def shrink(src, size=TEXTURE_SIZE):
    """A copy of a source texture at game size (the exported .glb embeds it)."""
    from PIL import Image
    WORK.mkdir(parents=True, exist_ok=True)
    out = WORK / f"{Path(src).stem}_{size}.png"
    if not out.exists():
        Image.open(src).convert("RGB").resize((size, size), Image.LANCZOS).save(out)
    return out


def chipmunk_material():
    """Meshy's colour + normal maps. Named so the game can find it (ToonStyle cel-shades it)."""
    mat = bpy.data.materials.new("chipmunk_fur")
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = nodes["Principled BSDF"]
    colour = nodes.new("ShaderNodeTexImage")
    colour.image = bpy.data.images.load(str(shrink(COLOUR_TEX)))
    links.new(colour.outputs["Color"], bsdf.inputs["Base Color"])
    normal_tex = nodes.new("ShaderNodeTexImage")
    normal_tex.image = bpy.data.images.load(str(shrink(NORMAL_TEX)))
    normal_tex.image.colorspace_settings.name = "Non-Color"
    normal = nodes.new("ShaderNodeNormalMap")
    links.new(normal_tex.outputs["Color"], normal.inputs["Color"])
    links.new(normal.outputs["Normal"], bsdf.inputs["Normal"])
    bsdf.inputs["Roughness"].default_value = 0.85
    bsdf.inputs["Metallic"].default_value = 0.0
    return mat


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
#   idle_a..d     the developer's Meshy idles (not looped: the game chains them in a random order)
#   nervous_loop  1 s: arms pulled in, hunched, tail tucked, head trembling
#   lose          1.5 s: the hit (head snaps back), then the head and arms flop forward and stay there

FPS = 24


def key_pose(rig, frame):
    for pb in rig.pose.bones:
        pb.keyframe_insert("rotation_quaternion", frame=frame)
    rig.pose.bones["Hips"].keyframe_insert("location", frame=frame)   # the Meshy idles move the hips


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


def read_meshy_animation(path):
    """Samples a Meshy animation FBX (same skeleton as the base) at FPS. Returns (frames, hips_scale): one
    {bone: (rotation, location)} per frame, local to each bone (so it carries over to our placed rig), with
    the first frame repeated at the end so it loops; hips_scale converts its hips movement to our units."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(path))
    new = [o for o in bpy.data.objects if o not in before]
    src = next(o for o in new if o.type == "ARMATURE")
    action = src.animation_data.action
    start, end = action.frame_range
    src_fps = bpy.context.scene.render.fps          # the import sets the scene to the file's rate (30)
    seconds = (end - start) / src_fps
    count = max(2, round(seconds * FPS))
    frames = []
    for k in range(count):
        t = start + k * (end - start) / count
        bpy.context.scene.frame_set(int(t), subframe=t - int(t))
        frames.append({pb.name.replace("mixamorig:", ""): (pb.rotation_quaternion.copy(), pb.location.copy())
                       for pb in src.pose.bones})
    frames.append(frames[0])
    hips_scale = src.data.bones["mixamorig:Hips"].length
    for o in new:
        bpy.data.objects.remove(o, do_unlink=True)
    for a in [a for a in bpy.data.actions if a.users == 0]:
        bpy.data.actions.remove(a)
    bpy.context.scene.render.fps = FPS
    return frames, hips_scale


def meshy_pose(rig, sample, hips_scale):
    """A Meshy frame on our rig, with the startled head brought level like standing_pose."""
    def pose(rig=rig):
        rest_pose(rig)
        ratio = rig.data.bones["Hips"].length / hips_scale
        for name, (rotation, location) in sample.items():
            pb = rig.pose.bones.get(name)
            if pb is None:
                continue
            pb.rotation_quaternion = rotation
            if name == "Hips":
                pb.location = location * ratio
        turn(rig, "Neck", "X", HEAD_FORWARD * 0.4)
        turn(rig, "Head", "X", HEAD_FORWARD * 0.6)
    return pose


def build_animations(rig):
    for name, file in MESHY_IDLES.items():
        frames, hips_scale = read_meshy_animation(IDLE_DIR / file)
        make_action(rig, name, [(f, meshy_pose(rig, sample, hips_scale)) for f, sample in enumerate(frames)])
    make_action(rig, "nervous_loop", [(f, nervous(4.0 if f % 6 == 0 else -4.0)) for f in range(0, 25, 3)])
    make_action(rig, "lose", [(0, hit(0)), (2, hit(1)), (9, hit(1)), (26, hit(2)), (36, hit(2))])
    rest_pose(rig)


# ---- outline and export -----------------------------------------------------------------------------------

OUTLINE_THICKNESS = 0.006  # metres


def add_outline_shell(mesh):
    """A copy pushed out along its normals with flipped faces, all in material "Outline" (drawn as a flat
    dark rim in game; see ToonStyle). Keeps the skin, so it bends with the chipmunk."""
    import bmesh
    shell = mesh.copy()
    shell.data = mesh.data.copy()
    shell.name = "ChipmunkOutline"
    bpy.context.scene.collection.objects.link(shell)
    normals = [v.normal.copy() for v in mesh.data.vertices]
    for v, n in zip(shell.data.vertices, normals):
        v.co += n * OUTLINE_THICKNESS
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
    mesh, rig = import_base()
    mesh.data.materials.clear()
    mesh.data.materials.append(chipmunk_material())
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
    cam, tgt = (0, -2.4, 0.5), (0, 0, 0.45)
    render_views(WORK / "rig_test.png", [
        ("rest", lambda: rest_pose(rig), cam, tgt, 40),
        ("stand", lambda: standing_pose(rig), cam, tgt, 40),
        ("side", lambda: standing_pose(rig), (-1.9, -1.4, 0.6), tgt, 40),
        ("nervous", lambda: nervous(0)(rig), cam, tgt, 40),
        ("hit", lambda: hit(1)(rig), (1.2, -2.0, 0.6), tgt, 40),
        ("flop", lambda: hit(2)(rig), (1.6, -1.6, 0.6), tgt, 40),
    ])


def play_frame(rig, action, frame):
    """Poses the rig from one of its baked actions (previews)."""
    def setup():
        rig.animation_data.action = action
        bpy.context.scene.frame_set(frame)
    return setup


def preview_idles():
    """Each Meshy idle (one row each) at four moments."""
    mesh, shell, rig = build_all()
    shell.hide_render = True
    cam, tgt = (0.7, -1.9, 0.6), (0, 0, 0.47)
    for name in MESHY_IDLES:
        action = bpy.data.actions[name]
        last = int(action.frame_range[1])
        render_views(WORK / f"idles_{name}.png", [
            (f"{name}_{i}", play_frame(rig, action, last * i // 4), cam, tgt, 50) for i in range(4)
        ], size=(300, 400))
    from PIL import Image
    rows = [Image.open(WORK / f"idles_{name}.png") for name in MESHY_IDLES]
    sheet = Image.new("RGB", (rows[0].width, sum(r.height for r in rows)))
    for i, row in enumerate(rows):
        sheet.paste(row, (0, i * row.height))
    sheet.save(WORK / "idles.png")
    print("PREVIEW", WORK / "idles.png")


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
    # file name: (pose, held cards: None / "fan" / "stack")
    "chestnut_wave": (pose_wave, None),
    "honey_cheer": (pose_cheer, None),
    "cocoa_cards": (pose_hold, "fan"),
    "peaches_point": (pose_point, None),
    "pebble_stack": (pose_hold, "stack"),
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
    for name, (pose, held) in MENU_POSES.items():
        pose(rig)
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
    {"export": export, "preview": preview, "idles": preview_idles, "menu": render_menu_art}[what]()

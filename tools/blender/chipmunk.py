"""Chipmunk character (CHAR-OPPONENT variants). See docs/art-direction.md.

Built from rounded primitives, cel-shaded with bold outlines. Blender axes: Z up, faces -Y.
Roughly 1.0 m tall standing (scaled to the seat slot on export).
"""
import math
import subprocess
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

import common
from common import (add_outline, cylinder, decal_material, front_project_uvs, join, limb, sphere,
                    spherical_uvs, textured_material, toon_material, torus)

FUR_DIR = Path("/tmp/lh_fur")
HATS = ("acorn_cap", "beanie")

# Mouth expression textures (tools/textures/mouths.py). Swapping the muzzle's texture changes the face.
EXPRESSIONS = ("happy", "smile", "nervous", "shocked", "dead")

VARIANTS = {
    # name: (fur, dark stripe, tail, accessory)
    "chestnut": ("c8733a", "5b3219", "b5622c", "acorn_cap"),
    "honey": ("e6a93a", "6b4316", "cf9124", "neckerchief"),
    "cocoa": ("8a5a3c", "3a2216", "7a4c31", "glasses"),
    "peaches": ("f0a07e", "8c4a35", "e08b69", "flower"),
    "pebble": ("a9a29b", "4d4742", "958e87", "beanie"),
}

CREAM = "fff0cc"


# Arm poses: (elbow, wrist) for the character's left arm (+X); mirrored for the right.
# Shoulder is fixed at (0.16, 0, 0.48). Front is -Y.
ARM_POSES = {
    "down": ((0.205, -0.015, 0.34), (0.215, -0.035, 0.225)),    # hanging by the side (in game)
    "wave": ((0.31, -0.03, 0.56), (0.34, -0.06, 0.74)),        # hand up by the head
    "cheer": ((0.33, -0.02, 0.60), (0.44, -0.05, 0.76)),       # thrown up and out
    "hold": ((0.21, -0.12, 0.36), (0.13, -0.29, 0.42)),        # in front of the chest, holding something
    "point": ((0.31, -0.08, 0.50), (0.45, -0.17, 0.55)),       # straight out to the side
}


def fur_textures(variant, fur_dir=FUR_DIR):
    """Head and body fur-marking textures (tools/textures/fur.py), generated if missing."""
    head, body = Path(fur_dir) / f"head_{variant}.png", Path(fur_dir) / f"body_{variant}.png"
    if not (head.exists() and body.exists()):
        script = Path(__file__).resolve().parent.parent / "textures" / "fur.py"
        subprocess.run([sys.executable, str(script), str(fur_dir)], check=True, capture_output=True)
    return head, body


def build_chipmunk(variant="chestnut", expression="happy", mouth_dir="/tmp/lh_mouths", eye_style="open",
                   arms=("down", "down"), held=None):
    """`mouth_dir` holds both the mouth (tools/textures/mouths.py) and eye (tools/textures/eyes.py) textures.
    `arms` is the (right, left) arm pose from ARM_POSES; `held` adds a prop held in front
    ("fan" of cards or "stack" of cards, for the "hold" pose). The game models use the defaults."""
    fur_hex, stripe_hex, tail_hex, accessory = VARIANTS[variant]
    fur = toon_material(f"{variant}_fur", fur_hex)
    stripe = toon_material(f"{variant}_stripe", stripe_hex)
    tail_fur = toon_material(f"{variant}_tail", tail_hex)
    cream = toon_material("cream", CREAM, glow=0.85)
    eye_mat = decal_material(f"eye_{eye_style}", "ffffff", Path(mouth_dir) / f"eye_{eye_style}.png", glow=0.9)
    nose = toon_material("nose", "3a2418", glow=0.4)
    muzzle_mat = decal_material(f"muzzle_{expression}", CREAM, Path(mouth_dir) / f"mouth_{expression}.png")
    cheek_mat = decal_material("cheek_blush", CREAM, Path(mouth_dir) / "blush.png")
    inner_ear = toon_material("inner_ear", "f2a7a0")

    head_tex, body_tex = fur_textures(variant)
    head_fur = textured_material(f"{variant}_head_fur", head_tex, glow=0.6)
    body_fur = textured_material(f"{variant}_body_fur", body_tex, glow=0.6)
    shine = toon_material("shine", "ffffff", glow=1.0)

    body = sphere("Body", 0.22, (0, 0, 0.33), (1.0, 0.92, 1.12), body_fur, segments=64, rings=32)
    spherical_uvs(body)
    pear(body)
    head = sphere("Head", 0.27, (0, -0.02, 0.74), (1.08, 0.98, 0.95), head_fur, segments=96, rings=48)
    spherical_uvs(head)

    parts = [
        body,
        # Belly patch as its own smooth shape (painted faces leave stair-steps).
        sphere("Belly", 0.16, (0, -0.145, 0.31), (0.85, 0.5, 1.0), cream),
        head,
        muzzle(muzzle_mat),
        sphere("Nose", 0.035, (0, -0.315, 0.70), (1.3, 0.8, 0.9), nose),
        sphere("NoseShine", 0.011, (-0.014, -0.338, 0.712), (1.3, 0.6, 0.8), shine, segments=12, rings=6),
    ]

    # A fluffy cream tuft at the top of the chest (hidden by the neckerchief, so not with it).
    if accessory != "neckerchief":
        for x, drop in ((-0.04, 0.045), (0.0, 0.06), (0.04, 0.045)):
            parts += limb(f"ChestTuft{x}", (x, -0.16, 0.53), (x * 1.3, -0.2, 0.53 - drop), 0.03, cream,
                          radius_end=0.008)

    # A little curl of hair on top of the hatless.
    if accessory not in HATS:
        for x, lean in ((-0.032, -0.03), (0.0, 0.0), (0.032, 0.03)):
            parts += limb(f"HairTuft{x}", (x, -0.07, 0.955), (x + lean, -0.16, 1.015 - abs(lean) * 0.6), 0.028,
                          fur, radius_end=0.008)

    for side in (-1, 1):
        parts += [
            cheek(f"Cheek{side}", side, cheek_mat),
            eye(f"Eye{side}", side, eye_mat),
            # Ears tilt out a little; the pink inner ear sits in a deeper bowl.
            sphere(f"Ear{side}", 0.076, (0.19 * side, 0.0, 0.97), (1.0, 0.5, 1.1), fur,
                   rotation=(0, math.radians(14 * side), 0)),
            sphere(f"InnerEar{side}", 0.05, (0.192 * side, -0.03, 0.962), (0.95, 0.3, 1.0), inner_ear,
                   rotation=(0, math.radians(14 * side), 0)),
            # Fluffy cheek tufts at the jaw.
            *limb(f"CheekTuftA{side}", (0.25 * side, -0.05, 0.63), (0.312 * side, -0.07, 0.585), 0.04, fur,
                  radius_end=0.01),
            *limb(f"CheekTuftB{side}", (0.26 * side, -0.03, 0.68), (0.322 * side, -0.035, 0.655), 0.036, fur,
                  radius_end=0.009),
            *build_arm(side, fur, cream, arms[0] if side < 0 else arms[1]),
            # Haunches: round thighs at the bottom of the body.
            sphere(f"Haunch{side}", 0.105, (0.125 * side, -0.01, 0.18), (0.85, 1.1, 0.9), fur),
            sphere(f"Foot{side}", 0.08, (0.1 * side, -0.07, 0.07), (0.9, 1.4, 0.55), fur),
            # Three little cream toes on the front of each foot.
            *[sphere(f"Toe{side}{k}", 0.026, (0.1 * side + dx, -0.168, 0.048), (1.0, 1.0, 0.8), cream,
                     segments=16, rings=8) for k, dx in enumerate((-0.033, 0.0, 0.033))],
        ]

    parts.append(build_tail(tail_fur, stripe))

    parts += build_accessory(accessory)
    if held:
        parts += build_held(held)

    # The muzzle goes first: the joined mesh keeps the first object's UV map (the mouth texture needs it).
    parts.sort(key=lambda o: o.name != "Muzzle")
    character = join(parts, f"Chipmunk_{variant}")
    add_outline(character, thickness=0.008)
    return character


def pear(obj):
    """Widens the lower half of a unit `sphere()` a little (call before scaling): a pear-shaped tummy."""
    for v in obj.data.vertices:
        if v.co.z < 0:
            grow = 1 + 0.09 * (-v.co.z)
            v.co.x *= grow
            v.co.y *= grow


def build_tail(fur, tip):
    """One bushy tail curling up behind: a tube swept along a smooth curve, fat in the middle, with a
    zig-zag cross-section (alternate rings turned half a step) so its edge reads as fluffy fur, and a
    dark tip. The base is buried in the body."""
    points = [Vector(p) for p in ((0, 0.12, 0.22), (0, 0.26, 0.25), (0, 0.35, 0.37), (0, 0.38, 0.54),
                                  (0, 0.35, 0.69), (0, 0.28, 0.78), (0, 0.21, 0.78))]

    def catmull(t):
        n = len(points) - 1
        i = min(int(t * n), n - 1)
        f = t * n - i
        p0, p1, p2, p3 = points[max(i - 1, 0)], points[i], points[i + 1], points[min(i + 2, n)]
        return 0.5 * ((2 * p1) + (-p0 + p2) * f + (2 * p0 - 5 * p1 + 4 * p2 - p3) * f * f
                      + (-p0 + 3 * p1 - 3 * p2 + p3) * f * f * f)

    def radius(t):
        return 0.04 + 0.055 * math.sin(math.pi * min(1.0, 0.12 + t * 0.8))

    rings = common._detail(48, 18)
    around = common._detail(24, 12) // 2 * 2
    side = Vector((1, 0, 0))
    bm = bmesh.new()
    loops, centres = [], []
    for r in range(rings + 1):
        t = r / rings
        c = catmull(t)
        tangent = (catmull(min(1.0, t + 0.01)) - catmull(max(0.0, t - 0.01))).normalized()
        normal = side.cross(tangent).normalized()
        ring = []
        for k in range(around):
            a = math.tau * (k + 0.5 * (r % 2)) / around
            rad = radius(t) * (1.0 + 0.17 * (k % 2))
            ring.append(bm.verts.new(c + (side * math.cos(a) + normal * math.sin(a)) * rad))
        loops.append(ring)
        centres.append((c, tangent))

    faces_tip = []
    for r in range(rings):
        for k in range(around):
            f = bm.faces.new((loops[r][k], loops[r][(k + 1) % around], loops[r + 1][(k + 1) % around],
                              loops[r + 1][k]))
            if r >= rings * 0.8:
                faces_tip.append(f)
    # Caps: a rounded point at the tip, a flat fan at the (hidden) base.
    end, end_dir = centres[-1]
    tip_vert = bm.verts.new(end + end_dir * radius(1.0) * 0.9)
    for k in range(around):
        faces_tip.append(bm.faces.new((loops[-1][k], loops[-1][(k + 1) % around], tip_vert)))
    base_vert = bm.verts.new(centres[0][0])
    for k in range(around):
        bm.faces.new((loops[0][(k + 1) % around], loops[0][k], base_vert))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    mesh = bpy.data.meshes.new("Tail")
    for f in faces_tip:
        f.material_index = 1
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(fur)
    mesh.materials.append(tip)
    for poly in mesh.polygons:
        poly.use_smooth = True
    obj = bpy.data.objects.new("Tail", mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def eye(name, side, material):
    """Eye white with the pupil and highlights painted on (front-projection UVs), so the pupil can't
    poke out past the white at an angle."""
    obj = sphere(name, 1.0, (0.10 * side, -0.225, 0.80), (0.0675, 0.0413, 0.0825), material,
                 segments=48, rings=24)
    front_project_uvs(obj)
    return obj


def cheek(name, side, material):
    """Cheek puff with the rosy blush painted on (front-projection UVs), flush with the surface."""
    obj = sphere(name, 1.0, (0.15 * side, -0.19, 0.66), (0.10, 0.08, 0.085), material, segments=48, rings=24)
    front_project_uvs(obj)
    return obj


def muzzle(material):
    """Cream muzzle that carries the mouth texture: a bit bigger and lower than the old one so the
    whole mouth area sits on it. UVs are a front projection (see tools/textures/mouths.py)."""
    obj = sphere("Muzzle", 1.0, (0, -0.235, 0.64), (0.13, 0.085, 0.10), material, segments=64, rings=32)
    front_project_uvs(obj)
    return obj


def build_arm(side, fur, paw, pose="down"):
    """Arm hanging down by the side with a slight bend at the elbow, ending in a mitten paw
    (rounded mitt + small thumb). Set into the body so there's no gap under the arm.
    `side` is -1 (character's right) or +1."""
    s = side
    # Body half-width is ~0.18 at shoulder height and ~0.22 at its widest (z 0.33), so these
    # points keep the arm overlapping the body all the way down.
    shoulder = Vector((0.16 * s, 0.0, 0.48))
    (ex, ey, ez), (wx, wy, wz) = ARM_POSES[pose]
    elbow = Vector((ex * s, ey, ez))
    wrist = Vector((wx * s, wy, wz))

    parts = limb(f"UpperArm{s}", shoulder, elbow, 0.046, fur, radius_end=0.042)
    parts += limb(f"Forearm{s}", elbow, wrist, 0.042, fur, radius_end=0.037)

    down = (wrist - elbow).normalized()
    mitt_centre = wrist + down * 0.04
    if pose == "down":
        rotation = (0, 0, 0)
    else:
        # Long axis of the mitt along the forearm.
        rotation = tuple(down.to_track_quat("Z", "Y").to_euler())
    parts.append(sphere(f"Mitt{s}", 0.048, tuple(mitt_centre), (0.85, 0.72, 1.2), paw, segments=32, rings=16,
                        rotation=rotation))

    # Small thumb on the front of the mitt, pointing forward and slightly in.
    thumb_base = mitt_centre + Vector((-0.012 * s, -0.03, 0.012))
    thumb_tip = thumb_base + Vector((-0.012 * s, -0.022, -0.016))
    parts += limb(f"Thumb{s}", thumb_base, thumb_tip, 0.017, paw, radius_end=0.015)
    return parts


def build_held(kind):
    """Cards held in front of the chest (between the two "hold" paws)."""
    from common import box
    face = toon_material("card_face", "fff8e8", glow=0.85)
    back = toon_material("card_back", "d8343a", glow=0.6)
    parts = []
    if kind == "fan":
        # Three cards fanned out, red backs towards the viewer (no values shown).
        for i, angle in enumerate((-32, 0, 32)):
            a = math.radians(angle)
            parts.append(box(f"FanCard{i}", (0.12, 0.006, 0.17),
                             (math.sin(a) * 0.08, -0.34 - i * 0.014, 0.37 + math.cos(a) * 0.08),
                             back if i != 1 else face, rotation=(0, a, 0), bevel=0.003))
    elif kind == "stack":
        # A big untidy armful of cards: the one left holding them.
        for i in range(26):
            jitter = math.sin(i * 2.3) * 0.03
            twist = math.radians(math.sin(i * 1.7) * 16)
            tilt = math.radians(math.sin(i * 0.9) * 5)
            parts.append(box(f"StackCard{i}", (0.24, 0.15, 0.007),
                             (jitter, -0.36 + math.cos(i * 1.3) * 0.015, 0.33 + i * 0.0105),
                             face if i % 3 else back, rotation=(tilt, 0, twist), bevel=0.002))
    return parts


def build_accessory(kind):
    if kind == "acorn_cap":
        cap_a = toon_material("acorn_cap_a", "8a5a2b")
        cap_b = toon_material("acorn_cap_b", "6e4420")

        def scales(c):
            # Little checker of acorn-cap "scales".
            u = int((math.atan2(c.y, c.x) + math.pi) / (2 * math.pi) * 16)
            v = int(c.z * 6)
            return cap_b if (u + v) % 2 else cap_a

        cap = sphere("AcornCap", 0.15, (0.04, 0.02, 0.99), (1.0, 1.0, 0.5), cap_a, paint=scales,
                     rotation=(math.radians(-8), math.radians(14), 0))
        stem = cylinder("AcornStem", 0.014, 0.07, (0.055, 0.03, 1.08), (0, math.radians(14), 0),
                        toon_material("acorn_stem", "5b3a1e"))
        return [cap, stem]
    if kind == "neckerchief":
        red = toon_material("neckerchief", "d8343a")
        return [sphere("Neckerchief", 0.2, (0, -0.03, 0.52), (1.0, 0.95, 0.25), red)]
    if kind == "glasses":
        rim = toon_material("glasses", "2b2b33", glow=0.3)
        rims = [torus(f"Rim{s}", 0.08, 0.011, (0.10 * s, -0.282, 0.80), (math.radians(90), 0, 0), rim)
                for s in (-1, 1)]
        bridge = cylinder("Bridge", 0.008, 0.05, (0, -0.30, 0.81), (0, math.radians(90), 0), rim)
        return rims + [bridge]
    if kind == "flower":
        petal = toon_material("petal", "ffffff", glow=0.5)
        centre = toon_material("flower_centre", "f6c445", glow=0.5)
        petals = [sphere(f"Petal{i}", 0.035,
                         (0.22 + 0.04 * math.cos(i * 1.257), -0.05, 0.93 + 0.04 * math.sin(i * 1.257)),
                         (1, 0.4, 1), petal) for i in range(5)]
        return petals + [sphere("FlowerCentre", 0.025, (0.22, -0.065, 0.93), (1, 0.5, 1), centre)]
    if kind == "beanie":
        a = toon_material("beanie_a", "4a7fd6")
        b = toon_material("beanie_b", "f2f2f2")
        hat = sphere("Beanie", 0.27, (0, -0.0, 0.84), (1.1, 1.0, 0.75), a,
                     paint=lambda c: b if int((c.z + 1) * 5) % 2 else None)
        bobble = sphere("Bobble", 0.05, (0, 0.0, 1.06), (1, 1, 1), b)
        return [hat, bobble]
    return []

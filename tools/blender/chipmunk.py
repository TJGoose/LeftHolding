"""Chipmunk character (CHAR-OPPONENT variants). See docs/art-direction.md.

Built from rounded primitives, cel-shaded with bold outlines. Blender axes: Z up, faces -Y.
Roughly 1.0 m tall standing (scaled to the seat slot on export).
"""
import math

from mathutils import Vector

from common import add_outline, cylinder, join, limb, sphere, toon_material, torus

VARIANTS = {
    # name: (fur, dark stripe, tail, accessory)
    "chestnut": ("c8733a", "5b3219", "b5622c", "acorn_cap"),
    "honey": ("e6a93a", "6b4316", "cf9124", "neckerchief"),
    "cocoa": ("8a5a3c", "3a2216", "7a4c31", "glasses"),
    "peaches": ("f0a07e", "8c4a35", "e08b69", "flower"),
    "pebble": ("a9a29b", "4d4742", "958e87", "beanie"),
}

CREAM = "fff0cc"


def build_chipmunk(variant="chestnut"):
    fur_hex, stripe_hex, tail_hex, accessory = VARIANTS[variant]
    fur = toon_material(f"{variant}_fur", fur_hex)
    stripe = toon_material(f"{variant}_stripe", stripe_hex)
    tail_fur = toon_material(f"{variant}_tail", tail_hex)
    cream = toon_material("cream", CREAM, glow=0.85)
    white = toon_material("eye_white", "ffffff", glow=0.9)
    black = toon_material("pupil", "1b120c", glow=0.2)
    nose = toon_material("nose", "3a2418", glow=0.4)
    mouth = toon_material("mouth", "8e1f33", glow=0.7)
    tongue = toon_material("tongue", "ff7f92", glow=0.8)
    blush = toon_material("blush", "ff9fb4", glow=0.85)
    inner_ear = toon_material("inner_ear", "f2a7a0")

    def body_paint(c):
        # Back stripes (back is +Y): dark centre, cream, dark. Cream belly at the front.
        if c.y > 0.2:
            ax = abs(c.x)
            if ax < 0.12:
                return stripe
            if ax < 0.24:
                return cream
            if ax < 0.36:
                return stripe
        return None

    def head_paint(c):
        # One dark stripe from between the eyes over the top of the head and down the back.
        if c.z > 0.15 and c.y > -0.8 and abs(c.x) < 0.09:
            return stripe
        return None

    parts = [
        sphere("Body", 0.22, (0, 0, 0.33), (1.0, 0.92, 1.12), fur, paint=body_paint, segments=64, rings=32),
        # Belly patch as its own smooth shape (painted faces leave stair-steps).
        sphere("Belly", 0.16, (0, -0.145, 0.31), (0.85, 0.5, 1.0), cream),
        sphere("Head", 0.27, (0, -0.02, 0.74), (1.08, 0.98, 0.95), fur, paint=head_paint, segments=96, rings=48),
        sphere("Muzzle", 0.10, (0, -0.24, 0.66), (1.15, 0.75, 0.8), cream),
        sphere("Nose", 0.035, (0, -0.315, 0.70), (1.3, 0.8, 0.9), nose),
        # Big open grin: the lower half of a flattened sphere (a "D" lying on its back).
        sphere("Mouth", 0.08, (0, -0.30, 0.625), (1.35, 0.42, 0.75), mouth, keep=lambda c: c.z <= 0.02),
        sphere("Tongue", 0.035, (0, -0.318, 0.582), (1.3, 0.35, 0.55), tongue),
    ]

    for side in (-1, 1):
        parts += [
            sphere(f"Cheek{side}", 0.10, (0.15 * side, -0.19, 0.66), (1.0, 0.8, 0.85), cream),
            sphere(f"Blush{side}", 0.04, (0.17 * side, -0.262, 0.675), (1.0, 0.3, 0.7), blush),
            sphere(f"Eye{side}", 0.075, (0.10 * side, -0.225, 0.80), (0.9, 0.55, 1.1), white),
            sphere(f"Pupil{side}", 0.045, (0.095 * side, -0.265, 0.79), (0.9, 0.5, 1.1), black),
            sphere(f"Shine{side}", 0.015, (0.08 * side, -0.29, 0.815), (1, 0.6, 1), white),
            sphere(f"Ear{side}", 0.07, (0.19 * side, 0.0, 0.97), (1.0, 0.45, 1.1), fur),
            sphere(f"InnerEar{side}", 0.045, (0.19 * side, -0.025, 0.965), (1.0, 0.3, 1.0), inner_ear),
            *build_arm(side, fur, cream),
            sphere(f"Foot{side}", 0.08, (0.1 * side, -0.07, 0.07), (0.9, 1.4, 0.55), fur),
        ]

    # Bushy tail curling up behind.
    parts += [
        sphere("Tail1", 0.09, (0, 0.22, 0.28), (1, 1, 1), tail_fur),
        sphere("Tail2", 0.115, (0, 0.30, 0.45), (1, 1, 1.05), tail_fur),
        sphere("Tail3", 0.105, (0, 0.31, 0.63), (1, 1, 1.05), tail_fur),
        sphere("TailTip", 0.08, (0, 0.27, 0.76), (1, 1, 1), stripe),
    ]

    parts += build_accessory(accessory)

    character = join(parts, f"Chipmunk_{variant}")
    add_outline(character, thickness=0.008)
    return character


def build_arm(side, fur, paw):
    """Upper arm and forearm (bent at the elbow) ending in a paw with four fingers and a thumb,
    resting in front of the tummy. `side` is -1 (character's right) or +1."""
    s = side
    shoulder = Vector((0.165 * s, -0.03, 0.47))
    elbow = Vector((0.235 * s, -0.08, 0.35))
    wrist = Vector((0.19 * s, -0.19, 0.29))

    parts = limb(f"UpperArm{s}", shoulder, elbow, 0.045, fur, radius_end=0.04)
    parts += limb(f"Forearm{s}", elbow, wrist, 0.04, fur, radius_end=0.034)

    # Paw frame: `forward` along the forearm, `across` the knuckles, `up` the back of the paw.
    forward = (wrist - elbow).normalized()
    across = Vector((1, 0, 0))
    up = forward.cross(across).normalized()
    across = up.cross(forward).normalized()

    palm_centre = wrist + forward * 0.032
    parts.append(sphere(f"Palm{s}", 0.042, tuple(palm_centre), (1, 1, 1), paw, segments=32, rings=16))

    # Four short, slightly fanned fingers from the front edge of the palm.
    for i, offset in enumerate((-0.027, -0.009, 0.009, 0.027)):
        base = palm_centre + forward * 0.03 + across * offset
        fan = forward + across * offset * 3.0 - up * 0.35  # curl a little
        tip = base + fan.normalized() * 0.04
        parts += limb(f"Finger{s}_{i}", base, tip, 0.0125, paw, radius_end=0.011)

    # Thumb on the inner side (towards the body's centre line).
    inner = across * (-s)
    thumb_base = palm_centre + inner * 0.03 + forward * 0.005
    thumb_tip = thumb_base + (inner * 0.6 + forward * 0.8).normalized() * 0.035
    parts += limb(f"Thumb{s}", thumb_base, thumb_tip, 0.013, paw, radius_end=0.0115)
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

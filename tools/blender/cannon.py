"""Ceiling cannon turret (PROP-CANNON). See docs/art-direction.md.

Hangs from the ceiling over the table. Three parts so the game can animate them:
  Mount  (fixed)  ceiling plate + arm, origin at the ceiling attachment point
  Swivel (yaw)    hub + yoke, turns to face the current player
  Barrel (pitch)  the cannon itself, pivots on its trunnions to tilt down at them
Blender axes: Z up, the barrel points -Y (the model's front).
"""
import math

from common import add_outline, cylinder, join, sphere, toon_material, torus

PIVOT_Z = -0.45  # barrel trunnion height below the ceiling point


def build_cannon(pitch_deg=-25.0):
    gold = toon_material("cannon_gold", "ffc93d", glow=0.7)
    brass = toon_material("cannon_brass", "e3a23a", glow=0.6)
    red = toon_material("cannon_red", "ef3b45", glow=0.65)
    dark = toon_material("cannon_dark", "1b120c", glow=0.1)
    fuse = toon_material("fuse", "6b4a2b")
    spark = toon_material("spark", "fff07a", glow=1.0)

    mount = join([
        cylinder("Plate", 0.14, 0.03, (0, 0, -0.015), material=gold),
        cylinder("Arm", 0.03, 0.25, (0, 0, -0.155), material=brass),
    ], "CannonMount")

    swivel = join([
        sphere("Hub", 0.06, (0, 0, -0.29), material=gold),
        cylinder("YokeBar", 0.025, 0.36, (0, 0, -0.33), (0, math.radians(90), 0), brass),
        cylinder("YokeLeft", 0.022, 0.14, (-0.17, 0, -0.39), material=brass),
        cylinder("YokeRight", 0.022, 0.14, (0.17, 0, -0.39), material=brass),
    ], "CannonSwivel")

    # Barrel built around the pivot at the origin, then moved to PIVOT_Z and tilted.
    x90 = (math.radians(90), 0, 0)
    barrel_parts = [
        cylinder("Tube", 0.095, 0.55, (0, -0.1, 0), x90, red, radius_top=0.072),
        torus("MuzzleRing", 0.078, 0.022, (0, -0.37, 0), x90, gold),
        torus("MidBand", 0.088, 0.016, (0, -0.13, 0), x90, gold),
        torus("BreechBand", 0.097, 0.018, (0, 0.15, 0), x90, gold),
        sphere("Breech", 0.096, (0, 0.17, 0), (1, 1, 1), gold),
        sphere("Knob", 0.04, (0, 0.28, 0), (1, 1, 1), gold),
        cylinder("Bore", 0.05, 0.02, (0, -0.385, 0), x90, dark),
        cylinder("Trunnions", 0.03, 0.36, (0, 0, 0), (0, math.radians(90), 0), gold),
        cylinder("Fuse", 0.009, 0.07, (0, 0.2, 0.1), (math.radians(-30), 0, 0), fuse),
        sphere("Spark", 0.022, (0, 0.215, 0.135), (1, 1, 1), spark),
    ]
    barrel = join(barrel_parts, "CannonBarrel")
    barrel.location = (0, 0, PIVOT_Z)
    barrel.rotation_euler = (math.radians(pitch_deg), 0, 0)

    for part in (mount, swivel, barrel):
        add_outline(part, thickness=0.007)

    swivel.parent = mount
    barrel.parent = swivel
    return mount, swivel, barrel

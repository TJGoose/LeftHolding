"""Ceiling sentry turret (PROP-TURRET), replacing the bomb. See docs/art-direction.md.

An original, realistic-looking military turret (hard edges, metal materials, no cartoon outlines)
hanging over the cartoon table: the clash is the joke. Three parts so the game can animate them:
  Mount  (fixed)  ceiling plate, hydraulic mast, gear ring; origin at the ceiling attachment point
  Swivel (yaw)    turntable + yoke; turns to face the current player
  Gun    (pitch)  armoured receiver, barrel, sensor pod, ammo box; tilts down on its trunnions
Blender axes: Z up, the barrel points -Y (the model's front).
"""
import math

from common import (apply_modifiers, box, cylinder, hazard_material, join, metal_material, sphere,
                    torus)

PIVOT_Z = -0.47  # trunnion height below the ceiling point


def build_turret(aim_down_deg=20.0):
    """`aim_down_deg`: how far the barrel tilts down from horizontal (positive = down)."""
    gunmetal = metal_material("gunmetal", "4a4f55", metallic=0.8, roughness=0.42)
    dark = metal_material("dark_steel", "26292d", metallic=0.85, roughness=0.5)
    steel = metal_material("bright_steel", "a7adb4", metallic=1.0, roughness=0.28)
    rubber = metal_material("rubber", "141414", metallic=0.0, roughness=0.8)
    lens = metal_material("sensor_lens", "300000", metallic=0.0, roughness=0.1,
                          emission="ff2a1a", emission_strength=6.0)
    hazard = hazard_material()

    x90 = (math.radians(90), 0, 0)
    y90 = (0, math.radians(90), 0)

    # ---- Mount (fixed to the ceiling) ----
    mount_parts = [
        box("CeilingPlate", (0.30, 0.30, 0.035), (0, 0, -0.0175), dark, bevel=0.008),
        cylinder("MastSleeve", 0.05, 0.10, (0, 0, -0.085), material=gunmetal),
        cylinder("Mast", 0.032, 0.14, (0, 0, -0.18), material=steel),
        cylinder("GearRing", 0.095, 0.035, (0, 0, -0.255), material=dark, vertices=48),
    ]
    for bx in (-0.12, 0.12):
        for by in (-0.12, 0.12):
            mount_parts.append(cylinder(f"Bolt{bx}{by}", 0.012, 0.02, (bx, by, -0.04), material=steel,
                                        vertices=6))
    # Gear teeth around the ring.
    for i in range(24):
        a = i / 24 * math.tau
        mount_parts.append(box(f"Tooth{i}", (0.014, 0.012, 0.03),
                               (math.cos(a) * 0.1, math.sin(a) * 0.1, -0.255), dark,
                               rotation=(0, 0, a), bevel=0.0))
    apply_modifiers(mount_parts)
    mount = join(mount_parts, "TurretMount")

    # ---- Swivel (yaw) ----
    swivel_parts = [
        cylinder("Turntable", 0.085, 0.03, (0, 0, -0.29), material=gunmetal),
        box("YokeBar", (0.34, 0.08, 0.045), (0, 0, -0.325), gunmetal, bevel=0.008),
        box("YokeLeft", (0.035, 0.09, 0.19), (-0.155, 0, -0.42), gunmetal, bevel=0.008),
        box("YokeRight", (0.035, 0.09, 0.19), (0.155, 0, -0.42), gunmetal, bevel=0.008),
        # A coiled cable down the back of the yoke.
        *(torus(f"Coil{i}", 0.018, 0.005, (0.13, 0.05, -0.34 - i * 0.012), y90, rubber) for i in range(6)),
    ]
    apply_modifiers(swivel_parts)
    swivel = join(swivel_parts, "TurretSwivel")

    # ---- Gun (pitch), built around the trunnion pivot at the origin ----
    gun_parts = [
        # Armoured receiver with a sloped front, and a lower housing.
        box("Receiver", (0.20, 0.40, 0.15), (0, 0.04, 0.02), gunmetal, bevel=0.01, slope_front_top=0.09),
        box("LowerHousing", (0.16, 0.30, 0.06), (0, 0.06, -0.075), dark, bevel=0.008),
        box("TopRail", (0.05, 0.26, 0.018), (0, 0.06, 0.104), dark, bevel=0.003),
        # Barrel shroud, barrel and muzzle brake.
        box("Shroud", (0.075, 0.22, 0.075), (0, -0.24, 0.0), dark, bevel=0.006),
        cylinder("Barrel", 0.019, 0.34, (0, -0.51, 0.0), x90, steel),
        box("MuzzleBrake", (0.05, 0.075, 0.04), (0, -0.70, 0.0), dark, bevel=0.004),
        box("BrakeSlotL", (0.052, 0.012, 0.02), (0, -0.69, 0.0), rubber, bevel=0.0),
        box("BrakeSlotR", (0.052, 0.012, 0.02), (0, -0.71, 0.0), rubber, bevel=0.0),
        # Trunnion drums the yoke holds.
        cylinder("DrumLeft", 0.06, 0.04, (-0.12, 0, 0), y90, gunmetal),
        cylinder("DrumRight", 0.06, 0.04, (0.12, 0, 0), y90, gunmetal),
        cylinder("DrumCapLeft", 0.035, 0.012, (-0.142, 0, 0), y90, steel),
        cylinder("DrumCapRight", 0.035, 0.012, (0.142, 0, 0), y90, steel),
        # Sensor pod on top with the glowing red eye.
        box("SensorPod", (0.07, 0.10, 0.055), (0.05, -0.02, 0.135), dark, bevel=0.006),
        cylinder("SensorHood", 0.024, 0.04, (0.05, -0.085, 0.135), x90, dark),
        cylinder("SensorLens", 0.018, 0.01, (0.05, -0.106, 0.135), x90, lens),
        # Ammo box with hazard stripes and a feed chute on the left side.
        box("AmmoBox", (0.07, 0.16, 0.13), (-0.205, 0.08, -0.02), gunmetal, bevel=0.006),
        box("AmmoStripes", (0.004, 0.14, 0.05), (-0.242, 0.08, -0.045), hazard, bevel=0.0),
        box("FeedChute", (0.06, 0.06, 0.03), (-0.16, 0.0, 0.035), dark, bevel=0.004),
        # Bolt heads along the receiver sides.
        *(cylinder(f"Rivet{side}{i}", 0.007, 0.008, (0.102 * side, -0.06 + i * 0.07, 0.06), y90, steel,
                   vertices=8) for side in (-1, 1) for i in range(4)),
    ]
    apply_modifiers(gun_parts)
    gun = join(gun_parts, "TurretGun")
    gun.location = (0, 0, PIVOT_Z)
    # The barrel points -Y; rotating +X about the trunnions dips the muzzle.
    gun.rotation_euler = (math.radians(aim_down_deg), 0, 0)

    swivel.parent = mount
    gun.parent = swivel
    return mount, swivel, gun

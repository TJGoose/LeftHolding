"""Fur markings for the chipmunks' head and body (smooth painted stripes instead of stair-stepped faces).

Run:  python3 tools/textures/fur.py [out_dir]     (needs numpy, pillow; default out_dir /tmp/lh_fur)
Writes head_<variant>.png and body_<variant>.png (512 x 256, equirectangular), mapped onto the head
and body spheres by common.spherical_uvs: u = 0.5 is the front (-Y), the seam is at the back,
v = 1 is the top. Patterns are worked out per pixel on the unit sphere, drawn 2x and scaled down.

Head: base fur; a dark stripe from between the eyes over the crown and down the back; on each side a
dark stripe running back from the eye toward the ear with a cream stripe above it (the classic
chipmunk face). Body: dark - cream - dark stripes down the back, tapering at both ends.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "blender"))

W, H, S = 512, 256, 2
CREAM = "fff0cc"


def rgb(hex_colour):
    return np.array([int(hex_colour[i:i + 2], 16) for i in (0, 2, 4)], dtype=np.float32)


def sphere_grid():
    """Unit-sphere direction (x, y, z), longitude from the front and latitude, for every pixel."""
    w, h = W * S, H * S
    u = (np.arange(w) + 0.5) / w
    v = 1.0 - (np.arange(h) + 0.5) / h
    lon = (u - 0.5) * 2 * np.pi            # 0 = front (-Y), +/-pi = back
    lat = (v - 0.5) * np.pi                # +pi/2 = top
    lon, lat = np.meshgrid(lon, lat)
    x = np.sin(lon) * np.cos(lat)
    y = -np.cos(lon) * np.cos(lat)
    z = np.sin(lat)
    return x, y, z, lon, lat


def band(value, centre, half_width):
    """1 inside |value - centre| < half_width, with a 1-pixel-ish soft edge (antialiasing comes from 2x)."""
    return (np.abs(value - centre) < half_width).astype(np.float32)


def compose(shape, base_hex, layers):
    """`layers`: list of (mask, hex) painted in order over the base colour."""
    out = np.empty(shape + (3,), dtype=np.float32)
    out[:] = rgb(base_hex)
    for mask, colour in layers:
        m = mask[..., None]
        out = out * (1 - m) + rgb(colour) * m
    return out


def save(array, path):
    image = Image.fromarray(np.clip(array, 0, 255).astype(np.uint8), "RGB")
    image.resize((W, H), Image.LANCZOS).save(path)
    print(path)


def head_texture(fur, stripe, path):
    x, y, z, lon, lat = sphere_grid()
    deg = np.degrees
    side = np.abs(deg(lon))                 # 0 at the front, 180 at the back (both sides mirrored)
    la = deg(lat)

    # Crown stripe: from just above the eyes, over the top and down the back of the head.
    crown_width = 0.075 + 0.03 * np.clip(z, 0, 1)
    crown = ((np.abs(x) < crown_width) & (z > 0.12) & ((y > -0.85) | (z > 0.5))).astype(np.float32)

    # Face stripes, running back from the eye (eye centre is at about 24 deg round, 15 deg up) toward
    # the ear, rising gently. Tapered at both ends.
    along = np.clip((side - 22) / 80, 0, 1)                  # 0 at the eye .. 1 by the ear
    live = ((side > 16) & (side < 104)).astype(np.float32)
    taper = np.sin(np.pi * np.clip((side - 16) / 88, 0, 1)) ** 0.5
    eye_line = 14 + 10 * along
    dark = band(la, eye_line, 6.5 * taper) * live
    light = band(la, eye_line + 12.5, 4.5 * taper) * live

    image = compose(x.shape, fur, [(light, CREAM), (dark, stripe), (crown, stripe)])
    save(image, path)


def body_texture(fur, stripe, path):
    x, y, z, _, _ = sphere_grid()
    back = (y > 0.15).astype(np.float32)
    # Taper the stripes toward the shoulders and the hips.
    reach = np.sqrt(np.clip(1 - ((z - 0.12) / 0.72) ** 2, 0, 1))
    ax = np.abs(x)
    centre = (ax < 0.11 * reach) * back
    cream = ((ax >= 0.13 * reach) & (ax < 0.23 * reach)) * back
    outer = ((ax >= 0.25 * reach) & (ax < 0.34 * reach)) * back
    image = compose(x.shape, fur, [(cream.astype(np.float32), CREAM), (centre.astype(np.float32), stripe),
                                   (outer.astype(np.float32), stripe)])
    save(image, path)


def main(out_dir):
    import bpy  # noqa: F401  (chipmunk.py needs Blender's modules loaded first)
    from chipmunk import VARIANTS
    out_dir.mkdir(parents=True, exist_ok=True)
    for name, (fur, stripe, _tail, _accessory) in VARIANTS.items():
        head_texture(fur, stripe, out_dir / f"head_{name}.png")
        body_texture(fur, stripe, out_dir / f"body_{name}.png")


if __name__ == "__main__":
    main(Path(sys.argv[1]) if len(sys.argv) > 1 else Path("/tmp/lh_fur"))

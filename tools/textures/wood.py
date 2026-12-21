"""Cartoon wood textures for the tree bar (ENV-ROOM, ENV-TABLE, stools). Flat colours, dark ink lines.

Run from the repo root:  python3 tools/textures/wood.py [out_dir]   (needs pillow)
Default out_dir: /tmp/lh_wood (the Blender scripts embed them in the .glb files).

  planks.png   floor boards (tiles)          bark.png   stump side / beam bark (tiles)
  wall.png     inside of the hollow tree (tiles)
  rings.png    tree-stump table top (whole disc)
  rug.png      round rug under the table (whole disc)
"""
import math
import random
import sys
from pathlib import Path

from PIL import Image, ImageDraw

SIZE = 512
S = 2  # supersampling
INK = (58, 34, 18)


def hexc(value):
    value = value.lstrip("#")
    return tuple(int(value[i:i + 2], 16) for i in (0, 2, 4))


def shade(colour, f):
    return tuple(max(0, min(255, int(c * f))) for c in colour)


def finish(image, out_dir, name):
    image = image.resize((SIZE, SIZE), Image.LANCZOS)
    out_dir.mkdir(parents=True, exist_ok=True)
    image.convert("RGB").save(out_dir / name)
    print(out_dir / name)


def wrapped(draw_fn, offsets):
    """Draws a shape at every wrap offset so the texture tiles seamlessly."""
    for dx, dy in offsets:
        draw_fn(dx, dy)


WRAP = [(dx, dy) for dx in (-SIZE * S, 0, SIZE * S) for dy in (-SIZE * S, 0, SIZE * S)]


def grain_line(d, x0, y0, length, amplitude, colour, width, vertical=False, phase=0.0):
    points = []
    for i in range(41):
        t = i / 40
        wobble = math.sin(t * math.tau * 1.5 + phase) * amplitude
        points.append((x0 + wobble, y0 + t * length) if vertical else (x0 + t * length, y0 + wobble))
    d.line(points, fill=colour, width=width, joint="curve")


def planks(out_dir):
    rng = random.Random(1)
    n = SIZE * S
    image = Image.new("RGB", (n, n))
    d = ImageDraw.Draw(image)
    colours = [hexc(c) for c in ("b5793f", "a86e38", "bd8449", "a36a35")]
    rows = 4
    h = n // rows
    for r in range(rows):
        y = r * h
        # Each row: two boards with a joint at a random place (wrapping across the edge).
        joint = rng.randrange(n // 4, n * 3 // 4)
        for k, (x0, x1) in enumerate(((joint - n, joint), (joint, joint + n))):
            colour = colours[(r * 2 + k) % len(colours)]
            for dx in (-n, 0, n):
                d.rectangle([x0 + dx, y, x1 + dx, y + h], fill=colour)
                for g in range(3):
                    gy = y + h * (0.25 + 0.25 * g) + rng.uniform(-6, 6) * S
                    grain_line(d, x0 + dx + 30 * S, gy, (x1 - x0) - 60 * S, 5 * S, shade(colour, 0.82), 3 * S,
                               phase=rng.uniform(0, 6))
                # A knot now and then.
                if rng.random() < 0.6:
                    kx = x0 + dx + rng.uniform(0.2, 0.8) * (x1 - x0)
                    ky = y + h * rng.uniform(0.35, 0.65)
                    d.ellipse([kx - 16 * S, ky - 9 * S, kx + 16 * S, ky + 9 * S], fill=shade(colour, 0.7),
                              outline=shade(colour, 0.55), width=3 * S)
            # Joint line and nails.
            for dx in (-n, 0, n):
                d.line([x1 + dx, y, x1 + dx, y + h], fill=INK, width=5 * S)
                for ny in (y + h * 0.3, y + h * 0.7):
                    for nx in (x1 + dx - 14 * S, x1 + dx + 14 * S):
                        d.ellipse([nx - 4 * S, ny - 4 * S, nx + 4 * S, ny + 4 * S], fill=shade(INK, 1.3))
        d.line([0, y, n, y], fill=INK, width=6 * S)
    finish(image, out_dir, "planks.png")


def vertical_grain(out_dir, name, base, streaks, ridge=False, seed=2):
    rng = random.Random(seed)
    n = SIZE * S
    image = Image.new("RGB", (n, n), base)
    d = ImageDraw.Draw(image)
    for i in range(streaks):
        x = rng.uniform(0, n)
        colour = shade(base, rng.uniform(0.7, 0.9) if not ridge else rng.uniform(0.55, 0.75))
        width = int(rng.uniform(3, 8 if not ridge else 18) * S)
        amplitude = rng.uniform(4, 14) * S
        phase = rng.uniform(0, 6)
        for dx in (-n, 0, n):
            # Lines span exactly one tile height with a whole number of wobbles, so they tile vertically.
            points = [(x + dx + math.sin(t / 60 * math.tau * 2 + phase) * amplitude, t / 60 * n) for t in range(61)]
            d.line(points, fill=colour, width=width, joint="curve")
    if ridge:
        # Bark: dark cracks between ridges.
        for i in range(9):
            x = (i + rng.uniform(-0.2, 0.2)) * n / 9
            phase = rng.uniform(0, 6)
            for dx in (-n, 0, n):
                points = [(x + dx + math.sin(t / 60 * math.tau * 2 + phase) * 10 * S, t / 60 * n) for t in range(61)]
                d.line(points, fill=INK, width=5 * S, joint="curve")
    finish(image, out_dir, name)


def rings(out_dir):
    """Stump top: wobbly growth rings, a crack, darker bark band at the rim."""
    rng = random.Random(3)
    n = SIZE * S
    image = Image.new("RGB", (n, n), hexc("6b3f20"))
    d = ImageDraw.Draw(image)
    c = n / 2
    light = hexc("e6b676")
    # Rim: bark band, then the light wood.
    d.ellipse([0, 0, n, n], fill=hexc("7a4a28"))
    d.ellipse([n * 0.035, n * 0.035, n * 0.965, n * 0.965], fill=INK)
    d.ellipse([n * 0.045, n * 0.045, n * 0.955, n * 0.955], fill=light)
    for k in range(1, 15):
        r = c * 0.9 * k / 15
        phase = rng.uniform(0, 6)
        points = []
        for i in range(121):
            a = i / 120 * math.tau
            rr = r * (1 + 0.025 * math.sin(a * 3 + phase) + 0.015 * math.sin(a * 7 + phase * 2))
            points.append((c + math.cos(a) * rr, c + math.sin(a) * rr))
        d.line(points, fill=shade(light, 0.78 if k % 3 else 0.68), width=(4 if k % 3 else 6) * S, joint="curve")
    d.ellipse([c - 14 * S, c - 14 * S, c + 14 * S, c + 14 * S], fill=shade(light, 0.6))
    # A crack from the edge toward the middle.
    crack = [(c + 40 * S, c + 30 * S)]
    for i in range(4):
        x, y = crack[-1]
        crack.append((x + rng.uniform(25, 40) * S, y + rng.uniform(10, 30) * S))
    d.line(crack, fill=INK, width=5 * S, joint="curve")
    finish(image, out_dir, "rings.png")


def rug(out_dir):
    """Round rug: red with a sunny yellow ring and cream scallops."""
    n = SIZE * S
    image = Image.new("RGB", (n, n), hexc("b5793f"))  # outside the circle is never seen
    d = ImageDraw.Draw(image)
    c = n / 2
    red, yellow, cream = hexc("d8343a"), hexc("ffd23f"), hexc("fff0cc")
    d.ellipse([0, 0, n, n], fill=red)
    for k in range(24):
        a = k / 24 * math.tau
        x, y = c + math.cos(a) * c * 0.86, c + math.sin(a) * c * 0.86
        d.ellipse([x - 26 * S, y - 26 * S, x + 26 * S, y + 26 * S], fill=cream)
    r = c * 0.72
    d.ellipse([c - r, c - r, c + r, c + r], fill=yellow)
    r = c * 0.62
    d.ellipse([c - r, c - r, c + r, c + r], fill=red)
    r = c * 0.3
    d.ellipse([c - r, c - r, c + r, c + r], fill=cream)
    finish(image, out_dir, "rug.png")


if __name__ == "__main__":
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("/tmp/lh_wood")
    planks(out)
    vertical_grain(out, "wall.png", hexc("c98d52"), streaks=40)
    vertical_grain(out, "bark.png", hexc("7a4a28"), streaks=30, ridge=True, seed=4)
    rings(out)
    rug(out)

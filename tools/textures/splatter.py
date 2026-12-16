"""Cartoon blood splatter for the screen when you lose (UI-SPLATTER).

Run: python3 tools/textures/splatter.py  ->  assets/ui/splatter.png (1600x900 RGBA)
Bright flat cartoon red with a darker rim, big blobs, droplets and drip streaks. Deterministic.
"""
import random
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

W, H = 1600, 900
SS = 2
RED = (214, 18, 32)
DARK = (140, 8, 18)
OUT = Path(__file__).resolve().parents[2] / "assets" / "ui" / "splatter.png"


def blob(draw, cx, cy, r, rnd):
    """A splat: a disc plus lumpy lobes and flung droplets."""
    draw.ellipse([cx - r, cy - r, cx + r, cy + r], fill=255)
    for _ in range(rnd.randint(7, 12)):
        a = rnd.uniform(0, 6.283)
        d = r * rnd.uniform(0.6, 1.05)
        lr = r * rnd.uniform(0.25, 0.55)
        x, y = cx + d * __import__("math").cos(a), cy + d * __import__("math").sin(a)
        draw.ellipse([x - lr, y - lr, x + lr, y + lr], fill=255)
        for k in range(rnd.randint(1, 3)):
            dd = r * rnd.uniform(1.2, 2.2)
            dr = r * rnd.uniform(0.04, 0.12)
            x2 = cx + dd * __import__("math").cos(a + rnd.uniform(-0.2, 0.2))
            y2 = cy + dd * __import__("math").sin(a + rnd.uniform(-0.2, 0.2))
            draw.ellipse([x2 - dr, y2 - dr, x2 + dr, y2 + dr], fill=255)


def main():
    rnd = random.Random(11)
    mask = Image.new("L", (W * SS, H * SS), 0)
    draw = ImageDraw.Draw(mask)
    splats = [(0.22, 0.30, 0.16), (0.70, 0.22, 0.12), (0.52, 0.62, 0.2), (0.88, 0.70, 0.1), (0.10, 0.78, 0.09)]
    for fx, fy, fr in splats:
        cx, cy, r = fx * W * SS, fy * H * SS, fr * H * SS
        blob(draw, cx, cy, r, rnd)
        # Drips running down from the splat.
        for _ in range(rnd.randint(2, 4)):
            x = cx + rnd.uniform(-0.7, 0.7) * r
            w = rnd.uniform(0.05, 0.1) * r
            length = rnd.uniform(0.6, 1.6) * r
            draw.rounded_rectangle([x - w, cy, x + w, cy + r * 0.4 + length], radius=w, fill=255)
            draw.ellipse([x - w * 1.5, cy + r * 0.4 + length - w * 1.5, x + w * 1.5, cy + r * 0.4 + length + w * 1.5],
                         fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(1.5 * SS)).point(lambda v: 255 if v > 127 else 0)
    rim = mask.filter(ImageFilter.MaxFilter(1)).filter(ImageFilter.GaussianBlur(3 * SS))

    img = Image.new("RGBA", (W * SS, H * SS), DARK + (0,))
    img.putalpha(mask)
    inner = mask.filter(ImageFilter.MinFilter(9))  # shrink -> leaves a dark rim
    fill = Image.new("RGBA", img.size, RED + (255,))
    img.paste(fill, (0, 0), inner)
    del rim
    img = img.resize((W, H), Image.LANCZOS)
    OUT.parent.mkdir(parents=True, exist_ok=True)
    img.save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()

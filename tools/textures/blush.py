"""Rosy-cheek texture for the chipmunk cheek puffs (CHAR-OPPONENT).

Run: python3 tools/textures/blush.py OUT_DIR  ->  blush.png (512x512, transparent outside the blush)
Painted onto each cheek with a front-projection UV map (u = 0.5 + x/2, v = 0.5 + z/2), so the
blush is flush with the cheek instead of a separate bump. Soft edges.
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

SIZE = 512
PINK = (255, 150, 172)


def render(out_dir):
    alpha = Image.new("L", (SIZE, SIZE), 0)
    # Oval a little above the cheek's centre (v ~ 0.58), as wide as it is tall-ish.
    ImageDraw.Draw(alpha).ellipse([0.30 * SIZE, 0.22 * SIZE, 0.70 * SIZE, 0.62 * SIZE], fill=235)
    alpha = alpha.filter(ImageFilter.GaussianBlur(SIZE * 0.025))
    img = Image.new("RGBA", (SIZE, SIZE), PINK + (0,))
    img.putalpha(alpha)
    out = Path(out_dir) / "blush.png"
    img.save(out)
    return out


if __name__ == "__main__":
    out_dir = Path(sys.argv[1] if len(sys.argv) > 1 else ".")
    out_dir.mkdir(parents=True, exist_ok=True)
    print(render(out_dir))

"""Title screen art (UI-MENU-*): the developer's layered menu art made game-ready, plus the button icons.

Run: python3 tools/textures/menu_art.py

Sources (art-source/menu/, the developer's): background.png (scene without logo, chipmunk or buttons),
title.png and chipmunk.png (transparent), mockup.png (the agreed layout, reference only);
pane_tabs.png and pane_single.png (the sub-menu frames, with blank title plaques), plaque.png (a spare
plaque), settings_mockup.png (reference only).

Outputs (assets/ui/menu/):
  background.jpg   the scene, JPEG
  title_sign.png   the logo, cropped to its edges
  chipmunk_hero.png  the chipmunk, cropped to its edges, at most 1000 px tall
  pane_tabs.png    the tabbed frame, with the leaves copied over from pane_single so the two match
  pane_single.png  the frame with one big parchment
  frame_9.png      the single frame cut down to its corners and edges, for a NinePatchRect of any shape
                   (margins FRAME_MARGINS), without the plaque
  frame_plaque.png the plaque with its leaves, cut from the single frame, laid over frame_9's top edge
  icons/*.png      white icons drawn here (128 px): play, group, gear, power, info, back, reset, close,
                   monitor, speaker, keyboard, cards, chevron_up, chevron_down
"""
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "art-source" / "menu"
OUT = ROOT / "assets" / "ui" / "menu"
ICON = 128
SS = 4  # supersampling for the icons
WHITE = (255, 255, 255, 255)


def cropped(path, max_w=None, max_h=None):
    image = Image.open(path).convert("RGBA")
    image = image.crop(image.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox())
    f = min((max_w or image.width) / image.width, (max_h or image.height) / image.height, 1.0)
    if f < 1.0:
        image = image.resize((round(image.width * f), round(image.height * f)), Image.LANCZOS)
    return image


def leaves_onto_tabbed_pane():
    """The tabbed pane came without the leaves beside its plaque: copy them from the single pane (leaf
    pixels plus their dark outline), moved out to the tabbed plaque's wider ends."""
    import cv2
    single = np.asarray(Image.open(SRC / "pane_single.png").convert("RGBA")).copy()
    tabs = np.asarray(Image.open(SRC / "pane_tabs.png").convert("RGBA")).copy()
    r, g, b, a = [single[..., i].astype(int) for i in range(4)]
    green = ((g > r + 15) & (g > b + 15) & (a > 100)).astype(np.uint8)
    count, labels, stats, _ = cv2.connectedComponentsWithStats(green, connectivity=8)
    leaves = np.zeros_like(green)
    for i in range(1, count):
        if stats[i, cv2.CC_STAT_AREA] > 200 and stats[i, cv2.CC_STAT_TOP] < 250:
            leaves[labels == i] = 1
    contours, _ = cv2.findContours(leaves, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    filled = np.zeros_like(leaves)
    cv2.drawContours(filled, contours, -1, 1, -1)
    ring = cv2.dilate(filled, np.ones((9, 9), np.uint8))
    mask = (filled > 0) | ((ring > 0) & (r + g + b < 200) & (a > 100))
    half = single.shape[1] // 2
    for x0, x1, dx in ((0, half, -30), (half, single.shape[1], 40)):   # plaque ends: 470->440, 1060->1100
        part = np.zeros_like(mask)
        part[:, x0:x1] = mask[:, x0:x1]
        ys, xs = np.where(part)
        tabs[ys, xs + dx] = single[ys, xs]
    Image.fromarray(tabs).save(OUT / "pane_tabs.png")


# frame_9: the single frame's outline (cropped to FRAME_BOX), keeping FRAME_KEEP px from each side; the
# seams land on plain plank and parchment. Godot's NinePatchRect uses FRAME_MARGINS (MenuPanel.cs).
FRAME_BOX = (120, 115, 1416, 1012)
FRAME_KEEP = (240, 250)              # columns kept from the left and right, rows from the top and bottom
PLAQUE_BOX = (355, 0, 1182, 208)     # plaque + leaves (down to the rail, above the parchment), in pane_single pixels


def nine_slice_frame():
    pane = Image.open(SRC / "pane_single.png").convert("RGBA")
    box = pane.crop(FRAME_BOX)
    kx, ky = FRAME_KEEP
    w, h = box.size
    frame = Image.new("RGBA", (2 * kx, 2 * ky), (0, 0, 0, 0))
    for (sx, dx) in ((0, 0), (w - kx, kx)):
        for (sy, dy) in ((0, 0), (h - ky, ky)):
            frame.paste(box.crop((sx, sy, sx + kx, sy + ky)), (dx, dy))
    frame.save(OUT / "frame_9.png")
    pane.crop(PLAQUE_BOX).save(OUT / "frame_plaque.png")


def art():
    OUT.mkdir(parents=True, exist_ok=True)
    leaves_onto_tabbed_pane()
    nine_slice_frame()
    Image.open(SRC / "pane_single.png").convert("RGBA").save(OUT / "pane_single.png")
    Image.open(SRC / "background.png").convert("RGB").save(OUT / "background.jpg", quality=92)
    cropped(SRC / "title.png", max_w=1200).save(OUT / "title_sign.png")
    cropped(SRC / "chipmunk.png", max_h=1000).save(OUT / "chipmunk_hero.png")


# ---- icons ------------------------------------------------------------------------------------------------

def canvas():
    image = Image.new("RGBA", (ICON * SS, ICON * SS), (0, 0, 0, 0))
    return image, ImageDraw.Draw(image), ICON * SS


def finish(image, name):
    (OUT / "icons").mkdir(parents=True, exist_ok=True)
    image.resize((ICON, ICON), Image.LANCZOS).save(OUT / "icons" / f"{name}.png")


def rounded_triangle(draw, points, radius):
    """A filled triangle with rounded corners: the triangle shrunk inwards, then stroked round."""
    cx = sum(p[0] for p in points) / 3
    cy = sum(p[1] for p in points) / 3
    inner = []
    for x, y in points:
        d = math.hypot(x - cx, y - cy)
        k = (d - radius * 2) / d
        inner.append((cx + (x - cx) * k, cy + (y - cy) * k))
    draw.polygon(inner, fill=WHITE)
    draw.line(inner + [inner[0]], fill=WHITE, width=int(radius * 2), joint="curve")
    for x, y in inner:
        draw.ellipse([x - radius, y - radius, x + radius, y + radius], fill=WHITE)


def play():
    image, draw, s = canvas()
    rounded_triangle(draw, [(0.22 * s, 0.1 * s), (0.22 * s, 0.9 * s), (0.92 * s, 0.5 * s)], 0.06 * s)
    finish(image, "play")


def person(draw, cx, top, scale):
    head = 0.13 * scale
    draw.ellipse([cx - head, top, cx + head, top + 2 * head], fill=WHITE)
    body_top = top + 2.25 * head
    w, h = 0.27 * scale, 0.3 * scale
    draw.rounded_rectangle([cx - w, body_top, cx + w, body_top + h], radius=w * 0.9, fill=WHITE)


def group():
    image, draw, s = canvas()
    # Two behind, one in front; the gaps are cut so the three read as separate people.
    for cx in (0.24 * s, 0.76 * s):
        person(draw, cx, 0.2 * s, 0.75 * s)
    cut = Image.new("L", image.size, 0)
    ImageDraw.Draw(cut).ellipse([0.29 * s, 0.1 * s, 0.71 * s, 0.52 * s], fill=255)
    ImageDraw.Draw(cut).rounded_rectangle([0.19 * s, 0.38 * s, 0.81 * s, 0.98 * s], radius=0.3 * s, fill=255)
    alpha = np.minimum(np.asarray(image.getchannel("A")), 255 - np.asarray(cut))
    image.putalpha(Image.fromarray(alpha.astype(np.uint8)))
    draw = ImageDraw.Draw(image)
    person(draw, 0.5 * s, 0.14 * s, 1.0 * s)
    finish(image, "group")


def gear():
    image, draw, s = canvas()
    c, teeth = s / 2, 8
    outer, body, hole = 0.47 * s, 0.35 * s, 0.14 * s
    draw.ellipse([c - body, c - body, c + body, c + body], fill=WHITE)
    for i in range(teeth):
        a = math.tau * i / teeth
        w = 0.11 * s
        pts = []
        for dx, r in ((-w, body * 0.9), (-w * 0.8, outer), (w * 0.8, outer), (w, body * 0.9)):
            pts.append((c + math.cos(a) * r - math.sin(a) * dx, c + math.sin(a) * r + math.cos(a) * dx))
        draw.polygon(pts, fill=WHITE)
    draw.ellipse([c - hole, c - hole, c + hole, c + hole], fill=(0, 0, 0, 0))
    finish(image, "gear")


def power():
    image, draw, s = canvas()
    c, r, w = s / 2, 0.34 * s, int(0.1 * s)
    draw.arc([c - r, c - r + 0.04 * s, c + r, c + r + 0.04 * s], start=-60, end=240, fill=WHITE, width=w)
    draw.line([(c, 0.1 * s), (c, 0.5 * s)], fill=WHITE, width=w)
    for y in (0.1 * s, 0.5 * s):
        draw.ellipse([c - w / 2, y - w / 2, c + w / 2, y + w / 2], fill=WHITE)
    finish(image, "power")


def info():
    image, draw, s = canvas()
    c, w = s / 2, 0.16 * s
    draw.ellipse([c - 0.09 * s, 0.1 * s, c + 0.09 * s, 0.28 * s], fill=WHITE)
    draw.rounded_rectangle([c - w / 2, 0.38 * s, c + w / 2, 0.9 * s], radius=w * 0.35, fill=WHITE)
    finish(image, "info")


def back():
    image, draw, s = canvas()
    w = int(0.15 * s)
    draw.line([(0.2 * s, 0.5 * s), (0.85 * s, 0.5 * s)], fill=WHITE, width=w)
    draw.line([(0.5 * s, 0.18 * s), (0.2 * s, 0.5 * s), (0.5 * s, 0.82 * s)], fill=WHITE, width=w, joint="curve")
    for x, y in ((0.85 * s, 0.5 * s), (0.5 * s, 0.18 * s), (0.5 * s, 0.82 * s), (0.2 * s, 0.5 * s)):
        draw.ellipse([x - w / 2, y - w / 2, x + w / 2, y + w / 2], fill=WHITE)
    finish(image, "back")


def reset():
    image, draw, s = canvas()
    c, r, w = s / 2, 0.3 * s, int(0.12 * s)
    end = 300.0
    draw.arc([c - r, c - r, c + r, c + r], start=20, end=end, fill=WHITE, width=w)
    t = math.radians(end)
    p = (c + r * math.cos(t), c + r * math.sin(t))
    d = (-math.sin(t), math.cos(t))            # along the arc (clockwise on screen)
    n = (math.cos(t), math.sin(t))             # outwards
    head = 0.17 * s
    draw.polygon([(p[0] + d[0] * head, p[1] + d[1] * head),
                  (p[0] + n[0] * head - d[0] * 0.02 * s, p[1] + n[1] * head - d[1] * 0.02 * s),
                  (p[0] - n[0] * head - d[0] * 0.02 * s, p[1] - n[1] * head - d[1] * 0.02 * s)], fill=WHITE)
    finish(image, "reset")


def close():
    image, draw, s = canvas()
    w = int(0.17 * s)
    for (x0, y0, x1, y1) in ((0.22, 0.22, 0.78, 0.78), (0.78, 0.22, 0.22, 0.78)):
        draw.line([(x0 * s, y0 * s), (x1 * s, y1 * s)], fill=WHITE, width=w)
        for x, y in ((x0, y0), (x1, y1)):
            draw.ellipse([x * s - w / 2, y * s - w / 2, x * s + w / 2, y * s + w / 2], fill=WHITE)
    finish(image, "close")


def monitor():
    image, draw, s = canvas()
    w = int(0.08 * s)
    draw.rounded_rectangle([0.1 * s, 0.14 * s, 0.9 * s, 0.68 * s], radius=0.07 * s, outline=WHITE, width=w)
    draw.rectangle([0.44 * s, 0.68 * s, 0.56 * s, 0.82 * s], fill=WHITE)
    draw.rounded_rectangle([0.28 * s, 0.8 * s, 0.72 * s, 0.9 * s], radius=0.04 * s, fill=WHITE)
    finish(image, "monitor")


def speaker():
    image, draw, s = canvas()
    draw.rounded_rectangle([0.08 * s, 0.36 * s, 0.28 * s, 0.64 * s], radius=0.04 * s, fill=WHITE)
    draw.polygon([(0.24 * s, 0.36 * s), (0.5 * s, 0.14 * s), (0.5 * s, 0.86 * s), (0.24 * s, 0.64 * s)], fill=WHITE)
    w = int(0.07 * s)
    for r in (0.2, 0.34):
        draw.arc([0.5 * s - r * s, 0.5 * s - r * s, 0.5 * s + r * s, 0.5 * s + r * s], start=-50, end=50,
                 fill=WHITE, width=w)
    finish(image, "speaker")


def keyboard():
    image, draw, s = canvas()
    w = int(0.07 * s)
    draw.rounded_rectangle([0.05 * s, 0.22 * s, 0.95 * s, 0.78 * s], radius=0.08 * s, outline=WHITE, width=w)
    k = 0.09 * s
    for row, y in enumerate((0.34, 0.47)):
        for i in range(6):
            x = 0.16 * s + i * 0.125 * s + (row * 0.05 * s)
            draw.rounded_rectangle([x, y * s, x + k, y * s + k], radius=0.02 * s, fill=WHITE)
    draw.rounded_rectangle([0.27 * s, 0.61 * s, 0.73 * s, 0.61 * s + k], radius=0.02 * s, fill=WHITE)
    finish(image, "keyboard")


def cards():
    """Three cards fanned from a point below: each white with a clear gap round it."""
    image, draw, s = canvas()
    alpha = np.zeros((s, s), np.uint8)
    for angle in (-22, 0, 22):
        card = Image.new("L", (s, s), 0)
        d = ImageDraw.Draw(card)
        box = [0.34 * s, 0.1 * s, 0.66 * s, 0.62 * s]
        d.rounded_rectangle(box, radius=0.05 * s, fill=128)                              # the gap
        d.rounded_rectangle([box[0] + 0.035 * s, box[1] + 0.035 * s, box[2] - 0.035 * s, box[3] - 0.035 * s],
                            radius=0.03 * s, fill=255)
        card = np.asarray(card.rotate(-angle, center=(0.5 * s, 0.92 * s), resample=Image.BICUBIC))
        alpha = np.where(card >= 64, np.where(card > 190, 255, 0), alpha).astype(np.uint8)
    image = Image.new("RGBA", (s, s), WHITE)
    image.putalpha(Image.fromarray(alpha))
    finish(image, "cards")


def chevrons():
    for name, flip in (("chevron_down", False), ("chevron_up", True)):
        image, draw, s = canvas()
        w = int(0.16 * s)
        pts = [(0.18 * s, 0.36 * s), (0.5 * s, 0.68 * s), (0.82 * s, 0.36 * s)]
        draw.line(pts, fill=WHITE, width=w, joint="curve")
        for x, y in pts:
            draw.ellipse([x - w / 2, y - w / 2, x + w / 2, y + w / 2], fill=WHITE)
        if flip:
            image = image.transpose(Image.FLIP_TOP_BOTTOM)
        finish(image, name)


if __name__ == "__main__":
    art()
    chevrons()
    for make in (play, group, gear, power, info, back, reset, close, monitor, speaker, keyboard, cards):
        make()
    print("WROTE", OUT)

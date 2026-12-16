"""Card art in the cartoon menu style (CARD-FACE-*, CARD-BACK, CARD-FACE-HIDDEN). See docs/art-direction.md.

Run from the repo root:  python3 tools/textures/cards.py   ->  assets/cards/*.png   (needs pillow)

- Number cards: cream face, thick dark outline, a big chunky number whose colour runs from cool
  green (1) to hot red (10), corner indices and a little acorn.
- Power cards: sunny yellow with rays, a big cartoon icon and a name banner.
- Back: red with cream border and a grid of acorns. Hidden face: pale blue frosted stripes and a "?".
Drawn at 2x and scaled down for smooth edges. 504 x 704 px (63 x 88 mm card), corners rounded to
match the card mesh in scripts/CardView.cs (radius 4 mm = 32 px).
"""
import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "assets" / "cards"
FONT = ROOT / "assets" / "ui" / "fonts" / "ArchivoBlack-Regular.ttf"

W, H = 504, 704
S = 2                      # supersampling
RADIUS = 32                # matches CardView.CornerRadius (4 mm)
BORDER = 14

INK = (43, 26, 16)
CREAM = (255, 248, 232)
YELLOW = (255, 210, 63)
ORANGE = (232, 121, 43)
RED = (216, 52, 58)
WHITE = (255, 255, 255)

# 1 (cool) .. 10 (hot): the number's colour hints at its value.
RANK_COLOURS = {
    1: "#4fb86a", 2: "#3eae92", 3: "#38a9c4", 4: "#4a8fd8", 5: "#6a6ed8",
    6: "#965fd0", 7: "#c455b2", 8: "#e0567f", 9: "#e8792b", 10: "#d8343a",
}


def hexc(value):
    value = value.lstrip("#")
    return tuple(int(value[i:i + 2], 16) for i in (0, 2, 4))


def darker(colour, f=0.7):
    return tuple(int(c * f) for c in colour)


def font(size):
    return ImageFont.truetype(str(FONT), size * S)


def canvas():
    return Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))


def card_shape(draw, fill, border=BORDER, outline=INK):
    """The card's rounded rectangle with a thick outline (the outline is the outer edge of the card)."""
    draw.rounded_rectangle([0, 0, W * S - 1, H * S - 1], RADIUS * S, fill=outline)
    b = border * S
    draw.rounded_rectangle([b, b, W * S - 1 - b, H * S - 1 - b], (RADIUS - border // 2) * S, fill=fill)


def outlined_text(draw, centre, text, size, fill, stroke=10, shadow=None, anchor="mm"):
    f = font(size)
    x, y = centre
    if shadow:
        draw.text((x + size * 0.06 * S, y + size * 0.08 * S), text, font=f, fill=shadow,
                  stroke_width=stroke * S, stroke_fill=INK, anchor=anchor)
    draw.text((x, y), text, font=f, fill=fill, stroke_width=stroke * S, stroke_fill=INK, anchor=anchor)


def acorn(draw, cx, cy, size, cap=(138, 90, 43), nut=(214, 160, 92)):
    """Small cartoon acorn centred at (cx, cy), `size` = total height (supersampled pixels)."""
    w = size * 0.78
    lw = max(2, int(size * 0.07))
    # Nut
    draw.ellipse([cx - w * 0.42, cy - size * 0.12, cx + w * 0.42, cy + size * 0.5], fill=nut, outline=INK, width=lw)
    # Point at the bottom
    draw.polygon([(cx - w * 0.12, cy + size * 0.42), (cx + w * 0.12, cy + size * 0.42), (cx, cy + size * 0.56)],
                 fill=INK)
    # Cap
    draw.chord([cx - w * 0.52, cy - size * 0.42, cx + w * 0.52, cy + size * 0.1], 180, 360, fill=cap,
               outline=INK, width=lw)
    draw.line([cx - w * 0.5, cy - size * 0.16, cx + w * 0.5, cy - size * 0.16], fill=INK, width=lw)
    # Stem
    draw.line([cx, cy - size * 0.42, cx + size * 0.08, cy - size * 0.55], fill=INK, width=lw * 2)
    # Shine
    draw.ellipse([cx - w * 0.24, cy, cx - w * 0.1, cy + size * 0.18], fill=(255, 236, 200))


def finish(image, name):
    image = image.resize((W, H), Image.LANCZOS)
    OUT.mkdir(parents=True, exist_ok=True)
    image.save(OUT / name)
    print(OUT / name)


# ---- number cards ---------------------------------------------------------------------------------

def number_card(rank):
    image = canvas()
    d = ImageDraw.Draw(image)
    colour = hexc(RANK_COLOURS[rank])
    card_shape(d, CREAM)

    # Soft colour panel behind the big number.
    inset = 84 * S
    d.rounded_rectangle([inset, 120 * S, W * S - inset, H * S - 120 * S], 40 * S,
                        fill=tuple(int(c * 0.18 + 255 * 0.82) for c in colour), outline=colour, width=5 * S)

    text = str(rank)
    size = 230 if rank < 10 else 160
    outlined_text(d, (W * S / 2, H * S / 2), text, size, fill=colour, stroke=12, shadow=darker(colour, 0.55))

    # Acorn pips at the top and bottom of the panel.
    acorn(d, W * S / 2, 170 * S, 56 * S)
    acorn(d, W * S / 2, H * S - 190 * S, 56 * S)

    # Corner indices (top-left, and bottom-right upside down).
    corner = Image.new("RGBA", (110 * S, 100 * S), (0, 0, 0, 0))
    cd = ImageDraw.Draw(corner)
    cd.text((55 * S, 50 * S), text, font=font(64 if rank < 10 else 50), fill=colour, stroke_width=5 * S,
            stroke_fill=INK, anchor="mm")
    image.alpha_composite(corner, (26 * S, 22 * S))
    image.alpha_composite(corner.rotate(180), (W * S - 26 * S - corner.width, H * S - 22 * S - corner.height))
    finish(image, f"face_{rank:02d}.png")


# ---- power cards ----------------------------------------------------------------------------------

def power_base(title, accent):
    image = canvas()
    d = ImageDraw.Draw(image)
    card_shape(d, YELLOW)

    # Sunburst inside the border (clipped by drawing it on a masked layer).
    rays = Image.new("RGBA", image.size, (0, 0, 0, 0))
    rd = ImageDraw.Draw(rays)
    cx, cy = W * S / 2, H * S * 0.43
    for i in range(16):
        a0 = math.tau * i / 16
        a1 = a0 + math.tau / 32
        far = H * S
        rd.polygon([(cx, cy), (cx + math.cos(a0) * far, cy + math.sin(a0) * far),
                    (cx + math.cos(a1) * far, cy + math.sin(a1) * far)], fill=(255, 236, 140, 255))
    mask = Image.new("L", image.size, 0)
    b = BORDER * S
    ImageDraw.Draw(mask).rounded_rectangle([b, b, W * S - 1 - b, H * S - 1 - b], (RADIUS - BORDER // 2) * S, fill=255)
    image.paste(rays, (0, 0), Image.composite(rays.getchannel("A"), Image.new("L", image.size, 0), mask))

    # Name banner at the bottom.
    d = ImageDraw.Draw(image)
    top = H * S - 170 * S
    d.rounded_rectangle([40 * S, top + 8 * S, W * S - 40 * S, top + 108 * S], 26 * S, fill=INK)
    d.rounded_rectangle([40 * S, top, W * S - 40 * S, top + 100 * S], 26 * S, fill=accent, outline=INK, width=6 * S)
    size = 46 if len(title) <= 7 else 36
    outlined_text(d, (W * S / 2, top + 50 * S), title, size, fill=CREAM, stroke=5)
    return image, d, (cx, cy)


def thick_arc_arrow(d, centre, radius, start, end, width, colour):
    """A fat cartoon arc from `start` to `end` degrees (clockwise, as Pillow measures), outlined, with a
    big arrowhead at `end` pointing onward around the circle."""
    cx, cy = centre
    head = width * 1.5                                   # arrowhead length
    stop = end - math.degrees(head * 0.6 / radius)       # band stops under the head
    o = 7 * S                                            # outline thickness
    # Pillow arcs grow inwards from their box: grow the outline's box by `o` so it surrounds the band.
    d.arc([cx - radius - o, cy - radius - o, cx + radius + o, cy + radius + o], start, stop, fill=INK,
          width=int(width + 2 * o))
    d.arc([cx - radius, cy - radius, cx + radius, cy + radius], start, stop, fill=colour, width=int(width))
    # Round outlined cap at the tail.
    a0 = math.radians(start)
    tx, ty = cx + math.cos(a0) * (radius - width / 2), cy + math.sin(a0) * (radius - width / 2)
    r = width / 2
    d.ellipse([tx - r - 7 * S, ty - r - 7 * S, tx + r + 7 * S, ty + r + 7 * S], fill=INK)
    d.ellipse([tx - r, ty - r, tx + r, ty + r], fill=colour)

    a = math.radians(stop)
    tangent = (-math.sin(a), math.cos(a))                # clockwise direction
    normal = (math.cos(a), math.sin(a))
    mid = radius - width / 2                             # Pillow arcs grow inwards from the box
    bx, by = cx + normal[0] * mid, cy + normal[1] * mid
    spread = width * 1.2
    points = [
        (bx + tangent[0] * head, by + tangent[1] * head),
        (bx + normal[0] * spread, by + normal[1] * spread),
        (bx - normal[0] * spread, by - normal[1] * spread),
    ]
    d.polygon(points, fill=colour, outline=INK, width=8 * S)


def reset_card():
    image, d, (cx, cy) = power_base("RESET", hexc("#4a8fd8"))
    thick_arc_arrow(d, (cx, cy), 135 * S, 200, 500, 40 * S, hexc("#4a8fd8"))
    outlined_text(d, (cx, cy), "0", 150, fill=CREAM, stroke=11, shadow=hexc("#2f5f99"))
    finish(image, "face_reset.png")


def see_through_card():
    image, d, (cx, cy) = power_base("SEE-THROUGH", hexc("#38a9c4"))
    lens_c = (cx - 20 * S, cy - 20 * S)
    r = 118 * S
    # Handle
    a = math.radians(45)
    hx0, hy0 = lens_c[0] + math.cos(a) * r, lens_c[1] + math.sin(a) * r
    hx1, hy1 = hx0 + math.cos(a) * 130 * S, hy0 + math.sin(a) * 130 * S
    d.line([hx0, hy0, hx1, hy1], fill=INK, width=60 * S)
    d.line([hx0, hy0, hx1, hy1], fill=hexc("#8a5a2b"), width=40 * S)
    d.ellipse([hx1 - 30 * S, hy1 - 30 * S, hx1 + 30 * S, hy1 + 30 * S], fill=INK)
    d.ellipse([hx1 - 20 * S, hy1 - 20 * S, hx1 + 20 * S, hy1 + 20 * S], fill=hexc("#8a5a2b"))
    # Lens: rim, glass, and a card peeking through it.
    d.ellipse([lens_c[0] - r - 22 * S, lens_c[1] - r - 22 * S, lens_c[0] + r + 22 * S, lens_c[1] + r + 22 * S], fill=INK)
    d.ellipse([lens_c[0] - r - 14 * S, lens_c[1] - r - 14 * S, lens_c[0] + r + 14 * S, lens_c[1] + r + 14 * S],
              fill=hexc("#b8bfc7"))
    d.ellipse([lens_c[0] - r, lens_c[1] - r, lens_c[0] + r, lens_c[1] + r], fill=hexc("#d4f1fb"))
    d.rounded_rectangle([lens_c[0] - 50 * S, lens_c[1] - 70 * S, lens_c[0] + 50 * S, lens_c[1] + 70 * S], 12 * S,
                        fill=CREAM, outline=INK, width=6 * S)
    outlined_text(d, lens_c, "?", 90, fill=hexc("#38a9c4"), stroke=6)
    # Glint
    d.arc([lens_c[0] - r * 0.75, lens_c[1] - r * 0.75, lens_c[0] + r * 0.75, lens_c[1] + r * 0.75], 200, 250,
          fill=WHITE, width=14 * S)
    finish(image, "face_seethrough.png")


def reverse_card():
    colour = hexc("#965fd0")
    image, d, (cx, cy) = power_base("REVERSE", colour)
    thick_arc_arrow(d, (cx, cy), 120 * S, 200, 330, 38 * S, colour)
    thick_arc_arrow(d, (cx, cy), 120 * S, 20, 150, 38 * S, colour)
    finish(image, "face_reverse.png")


def burn_card():
    image, d, (cx, cy) = power_base("BURN", RED)

    def flame(scale, fill, dy=0.0):
        s = scale * S
        top = (cx + 10 * s, cy - 175 * s + dy * S)
        pts = []
        # Teardrop with a few licks: build from a parametric curve.
        for i in range(60):
            t = i / 59 * math.tau
            x = math.sin(t) * 110 * s
            y = -math.cos(t) * 120 * s
            if y < 0:  # stretch the top into a point with a wobble
                y *= 1.0 + 0.55 * (-y / (120 * s))
                x *= 1.0 - 0.35 * (-y / (200 * s)) + 0.12 * math.sin(t * 5)
            pts.append((cx + x, cy + 40 * s + y + dy * S))
        d.polygon(pts, fill=fill, outline=INK, width=8 * S)
        return top

    flame(1.0, RED)
    flame(0.7, ORANGE, dy=22)
    flame(0.42, YELLOW, dy=38)
    finish(image, "face_burn.png")


# ---- back and hidden face ---------------------------------------------------------------------------

def back():
    image = canvas()
    d = ImageDraw.Draw(image)
    card_shape(d, RED)
    b = 34 * S
    d.rounded_rectangle([b, b, W * S - b, H * S - b], 22 * S, outline=CREAM, width=8 * S)
    # Diagonal grid of acorns.
    layer = Image.new("RGBA", image.size, (0, 0, 0, 0))
    ld = ImageDraw.Draw(layer)
    step = 92 * S
    for row in range(-1, 10):
        for col in range(-1, 7):
            x = col * step + (step / 2 if row % 2 else 0) + 20 * S
            y = row * step * 0.82 + 50 * S
            acorn(ld, x, y, 54 * S, cap=(120, 30, 34), nut=(240, 110, 110))
    mask = Image.new("L", image.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle([b + 10 * S, b + 10 * S, W * S - b - 10 * S, H * S - b - 10 * S],
                                           16 * S, fill=255)
    image.paste(layer, (0, 0), Image.composite(layer.getchannel("A"), Image.new("L", image.size, 0), mask))
    # Centre badge.
    d = ImageDraw.Draw(image)
    r = 92 * S
    d.ellipse([W * S / 2 - r - 8 * S, H * S / 2 - r - 8 * S, W * S / 2 + r + 8 * S, H * S / 2 + r + 8 * S], fill=INK)
    d.ellipse([W * S / 2 - r, H * S / 2 - r, W * S / 2 + r, H * S / 2 + r], fill=CREAM)
    acorn(d, W * S / 2, H * S / 2 - 8 * S, 120 * S)
    finish(image, "back.png")


def hidden_face():
    """Face side of a card you're not allowed to see: frosted pale blue, no value anywhere."""
    image = canvas()
    d = ImageDraw.Draw(image)
    card_shape(d, hexc("#cfe9f7"))
    layer = Image.new("RGBA", image.size, (0, 0, 0, 0))
    ld = ImageDraw.Draw(layer)
    for i in range(-12, 24):
        x = i * 46 * S
        ld.line([x, 0, x + H * S, H * S], fill=(255, 255, 255, 120), width=16 * S)
    mask = Image.new("L", image.size, 0)
    b = BORDER * S
    ImageDraw.Draw(mask).rounded_rectangle([b, b, W * S - 1 - b, H * S - 1 - b], (RADIUS - BORDER // 2) * S, fill=255)
    image.paste(layer, (0, 0), Image.composite(layer.getchannel("A"), Image.new("L", image.size, 0), mask))
    d = ImageDraw.Draw(image)
    outlined_text(d, (W * S / 2, H * S / 2), "?", 200, fill=WHITE, stroke=10, shadow=hexc("#8fc3dd"))
    finish(image, "face_hidden.png")


if __name__ == "__main__":
    for rank in range(1, 11):
        number_card(rank)
    reset_card()
    see_through_card()
    reverse_card()
    burn_card()
    back()
    hidden_face()

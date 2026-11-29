"""Generates the Lighthouse Keeper app icon (striped lighthouse throwing its beam over a night sea).

Writes Assets/Lighthouse/Icon/icon.png (full icon), icon_bg.png and icon_fg.png
(Android adaptive icon layers). Run: python3 tools/make_icon.py
"""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter

S = 1024
SS = 3
W = S * SS
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Lighthouse", "Icon")


def hexc(h, a=255):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)


def lerp(a, b, t):
    return tuple(int(a[i] * (1 - t) + b[i] * t) for i in range(4))


def background():
    img = Image.new("RGBA", (W, W))
    d = ImageDraw.Draw(img)
    top, mid, bot = hexc("#0B1630"), hexc("#16305A"), hexc("#0A1A33")
    horizon = int(W * 0.62)
    for y in range(W):
        if y < horizon:
            c = lerp(top, mid, y / horizon)
        else:
            c = lerp(hexc("#123A66"), bot, (y - horizon) / (W - horizon))
        d.line([(0, y), (W, y)], fill=c)
    rnd = random.Random(3)
    for _ in range(70):  # stars
        x, y, r = rnd.randint(0, W), rnd.randint(0, int(horizon * 0.8)), rnd.randint(2, 6) * SS // 2
        d.ellipse([x - r, y - r, x + r, y + r], fill=(255, 255, 255, rnd.randint(90, 220)))
    # moon
    mx, my, mr = int(W * 0.8), int(W * 0.17), int(W * 0.06)
    d.ellipse([mx - mr, my - mr, mx + mr, my + mr], fill=hexc("#F4EBD0"))
    # low-poly wave facets
    for row in range(6):
        y0 = horizon + row * (W - horizon) // 6
        h = (W - horizon) // 6
        for i in range(10):
            x0 = i * W // 10 + rnd.randint(-30, 30)
            k = rnd.uniform(-1, 1)
            col = (120, 170, 230, int(28 * k)) if k > 0 else (0, 0, 20, int(-40 * k))
            layer = Image.new("RGBA", (W, W), (0, 0, 0, 0))
            ImageDraw.Draw(layer).polygon([(x0, y0 + h), (x0 + W // 10, y0 + rnd.randint(0, h)), (x0 + W // 5, y0 + h)], fill=col)
            img = Image.alpha_composite(img, layer)
    return img


def beam_layer():
    layer = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    lx, ly = int(W * 0.5), int(W * 0.33)
    for spread, alpha in ((0.2, 70), (0.13, 90), (0.07, 120)):
        a0, a1 = math.radians(-18 - spread * 60), math.radians(-18 + spread * 60)
        L = W * 1.2
        pts = [(lx, ly), (lx - L * math.cos(a0), ly + L * math.sin(a0)), (lx - L * math.cos(a1), ly + L * math.sin(a1))]
        d.polygon(pts, fill=(255, 226, 140, alpha))
    layer = layer.filter(ImageFilter.GaussianBlur(10 * SS))
    glow = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    r = int(W * 0.09)
    gd.ellipse([lx - r, ly - r, lx + r, ly + r], fill=(255, 225, 150, 200))
    glow = glow.filter(ImageFilter.GaussianBlur(14 * SS))
    return Image.alpha_composite(layer, glow)


def lighthouse_layer():
    layer = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    shade = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shade)
    cx = W * 0.5
    base_y, top_y = W * 0.78, W * 0.40
    rb, rt = W * 0.105, W * 0.07
    # rock
    d.polygon([(cx - W * 0.25, W * 0.86), (cx - W * 0.17, W * 0.75), (cx - W * 0.05, W * 0.72), (cx + W * 0.1, W * 0.73), (cx + W * 0.22, W * 0.77), (cx + W * 0.27, W * 0.86)], fill=hexc("#2E3440"))
    d.polygon([(cx - W * 0.17, W * 0.75), (cx - W * 0.05, W * 0.72), (cx, W * 0.80), (cx - W * 0.12, W * 0.84)], fill=hexc("#3D4452"))
    # stripes
    n = 5
    for i in range(n):
        t0, t1 = i / n, (i + 1) / n
        y0 = base_y - (base_y - top_y) * t0
        y1 = base_y - (base_y - top_y) * t1
        r0 = rb + (rt - rb) * t0
        r1 = rb + (rt - rb) * t1
        col = hexc("#F2EFE8") if i % 2 == 0 else hexc("#C9372C")
        d.polygon([(cx - r0, y0), (cx + r0, y0), (cx + r1, y1), (cx - r1, y1)], fill=col)
        sd.polygon([(cx + r0 * 0.35, y0), (cx + r0, y0), (cx + r1, y1), (cx + r1 * 0.35, y1)], fill=(0, 0, 0, 45))
    layer = Image.alpha_composite(layer, shade)
    d = ImageDraw.Draw(layer)
    # gallery, lamp room, roof
    d.rectangle([cx - rt * 1.35, top_y - W * 0.02, cx + rt * 1.35, top_y], fill=hexc("#22262D"))
    d.rectangle([cx - rt * 0.85, top_y - W * 0.095, cx + rt * 0.85, top_y - W * 0.02], fill=hexc("#FFE7A3"))
    d.polygon([(cx - rt * 1.1, top_y - W * 0.095), (cx + rt * 1.1, top_y - W * 0.095), (cx, top_y - W * 0.17)], fill=hexc("#22262D"))
    return layer


def main():
    os.makedirs(OUT, exist_ok=True)
    bg = background()
    fg = Image.alpha_composite(beam_layer(), lighthouse_layer())
    full = Image.alpha_composite(bg, fg)
    # rounded-square full icon
    mask = Image.new("L", (W, W), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, W - 1, W - 1], radius=int(W * 0.2), fill=255)
    icon = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    icon.paste(full, (0, 0), mask)
    icon.resize((S, S), Image.LANCZOS).save(os.path.join(OUT, "icon.png"))
    bg.resize((S, S), Image.LANCZOS).save(os.path.join(OUT, "icon_bg.png"))
    # adaptive foreground: keep the art inside the 66% safe zone
    small = fg.resize((int(W * 0.72), int(W * 0.72)), Image.LANCZOS)
    fgc = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    off = (W - small.width) // 2
    fgc.paste(small, (off, off + int(W * 0.02)), small)
    fgc.resize((S, S), Image.LANCZOS).save(os.path.join(OUT, "icon_fg.png"))
    print("icons written to", os.path.abspath(OUT))


if __name__ == "__main__":
    main()

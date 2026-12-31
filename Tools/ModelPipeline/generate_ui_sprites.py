#!/usr/bin/env python3
"""Generate crisp, anti-aliased RGBA UI sprites for Hamster-Escape (Android + itch.io).

Outputs power-of-two friendly PNGs into Assets/_Project/Art/UI/ (NO .meta files fabricated!)
and a contact-sheet preview PNG into the optional --preview path.

Sprites:
  - UI_RoundedPanel.png   (128x128, 9-sliceable glassmorphic rounded card fill, border 32)
  - UI_RoundedBorder.png  (128x128, 9-sliceable crisp luminous rounded outline, border 32)
  - UI_PillButton.png     (128x64,  9-sliceable glossy tactile pill button, border 30)
  - UI_CircleSoft.png     (256x256, pure radial Gaussian falloff for glows & contact shadows)
  - UI_CircleButton.png   (256x256, tactile circular button with inner bevel & soft rim)
  - UI_RingJoystick.png   (256x256, double-ring translucent joystick base with cardinal ticks)
  - UI_IconHeart.png      (128x128, crisp white SDF heart icon for tint/pulse)
  - UI_IconPause.png      (128x128, crisp white dual rounded pill pause icon)
  - UI_IconSkull.png      (128x128, stylized cute-creepy hamster skull badge icon)
  - UI_WheelZones.png     (256x32,  yellow / green (0.45..0.78) / red wheel charge zone track)
"""

from __future__ import annotations

import argparse
import math
import os
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont


def clamp(x: float, lo: float = 0.0, hi: float = 1.0) -> float:
    return lo if x < lo else (hi if x > hi else x)


def smoothstep(edge0: float, edge1: float, x: float) -> float:
    if edge1 == edge0:
        return 0.0 if x < edge0 else 1.0
    t = clamp((x - edge0) / (edge1 - edge0))
    return t * t * (3.0 - 2.0 * t)


def sd_rounded_box(px: float, py: float, hx: float, hy: float, r: float) -> float:
    qx = abs(px) - (hx - r)
    qy = abs(py) - (hy - r)
    ox = max(qx, 0.0)
    oy = max(qy, 0.0)
    return math.hypot(ox, oy) + min(max(qx, qy), 0.0) - r


def sd_segment(px: float, py: float, ax: float, ay: float, bx: float, by: float) -> float:
    pax, pay = px - ax, py - ay
    bax, bay = bx - ax, by - ay
    denom = bax * bax + bay * bay
    h = 0.0 if denom <= 1e-12 else clamp((pax * bax + pay * bay) / denom)
    return math.hypot(pax - bax * h, pay - bay * h)


def sd_heart(px: float, py: float) -> float:
    # Classic Inigo Quilez heart SDF, flipped so lobes are at top (-y in image coords)
    x = abs(px)
    y = -py
    if y + x > 1.0:
        return math.hypot(x - 0.25, y - 0.75) - math.sqrt(2.0) / 4.0
    d1 = (x) ** 2 + (y - 1.0) ** 2
    t = 0.5 * max(x + y, 0.0)
    d2 = (x - t) ** 2 + (y - t) ** 2
    s = 1.0 if (x - y) >= 0.0 else -1.0
    return math.sqrt(min(d1, d2)) * s


def render_grid(w: int, h: int, pixel_fn, ss: int = 2) -> Image.Image:
    sw, sh = w * ss, h * ss
    img = Image.new("RGBA", (sw, sh))
    px = img.load()
    for y in range(sh):
        fy = (y + 0.5) / sh
        for x in range(sw):
            fx = (x + 0.5) / sw
            r, g, b, a = pixel_fn(fx, fy, x + 0.5, y + 0.5, sw, sh)
            px[x, y] = (
                int(clamp(r) * 255 + 0.5),
                int(clamp(g) * 255 + 0.5),
                int(clamp(b) * 255 + 0.5),
                int(clamp(a) * 255 + 0.5),
            )
    if ss > 1:
        img = img.resize((w, h), Image.Resampling.LANCZOS)
    return img


def make_rounded_panel() -> Image.Image:
    def fn(u, v, x, y, w, h):
        px = x - w * 0.5
        py = y - h * 0.5
        d = sd_rounded_box(px, py, w * 0.5 - 3.0, h * 0.5 - 3.0, 26.0 * (w / 128.0))
        aa = 1.0 - smoothstep(-1.2, 1.2, d)
        if aa <= 0.001:
            return (1.0, 1.0, 1.0, 0.0)
        # Subtle glassmorphic white gradient so Image.color tinting stays bright & clean
        sheen = 1.0 - 0.14 * v + 0.06 * math.exp(-((v - 0.08) ** 2) / 0.025)
        inner_rim = smoothstep(-5.5 * (w / 128.0), -0.8 * (w / 128.0), d)
        val = clamp(sheen + 0.10 * inner_rim)
        alpha = aa * (0.94 + 0.06 * inner_rim)
        return (val, val, clamp(val + 0.02), alpha)

    return render_grid(128, 128, fn, ss=2)


def make_rounded_border() -> Image.Image:
    def fn(u, v, x, y, w, h):
        scale = w / 128.0
        px = x - w * 0.5
        py = y - h * 0.5
        d = sd_rounded_box(px, py, w * 0.5 - 3.0 * scale, h * 0.5 - 3.0 * scale, 26.0 * scale)
        outer = 1.0 - smoothstep(-1.0, 1.0, d)
        inner = smoothstep(-3.8 * scale, -1.6 * scale, d)
        ring = outer * inner
        glow = (1.0 - smoothstep(-1.0, 4.0 * scale, d)) * smoothstep(-8.0 * scale, -1.0, d) * 0.16
        a = clamp(ring + glow)
        # Brighter top edge for glass catchlight
        lum = 0.88 + 0.12 * (1.0 - v)
        return (lum, lum, 1.0, a)

    return render_grid(128, 128, fn, ss=2)


def make_pill_button() -> Image.Image:
    def fn(u, v, x, y, w, h):
        scale = h / 64.0
        px = x - w * 0.5
        py = y - h * 0.5
        d = sd_rounded_box(px, py, w * 0.5 - 2.5 * scale, h * 0.5 - 2.5 * scale, 27.0 * scale)
        aa = 1.0 - smoothstep(-1.1, 1.1, d)
        if aa <= 0.001:
            return (1.0, 1.0, 1.0, 0.0)
        # Clean glossy tactile button shading (pure neutral so color tint stays exact)
        grad = 1.0 - 0.18 * v
        top_spec = 0.14 * math.exp(-((v - 0.18) ** 2) / 0.032) * (1.0 - smoothstep(-14.0 * scale, -2.0 * scale, d) * 0.5)
        rim = smoothstep(-4.8 * scale, -1.0 * scale, d) * (0.24 + 0.16 * (1.0 - v))
        val = clamp(grad + top_spec + rim)
        return (val, val, val, aa)

    return render_grid(128, 64, fn, ss=2)


def make_circle_soft() -> Image.Image:
    # Pure white RGB with silky radial Gaussian falloff (used for glows + contact shadows!)
    def fn(u, v, x, y, w, h):
        dx = (u - 0.5) * 2.0
        dy = (v - 0.5) * 2.0
        r = math.hypot(dx, dy)
        if r >= 1.0:
            return (1.0, 1.0, 1.0, 0.0)
        # Soft core + smooth feather reaching exactly 0 at edge
        g = math.exp(-r * r * 3.8)
        edge_fade = 1.0 - smoothstep(0.62, 0.99, r)
        a = clamp(g * edge_fade * 1.12)
        return (1.0, 1.0, 1.0, a)

    return render_grid(256, 256, fn, ss=1)


def make_circle_button() -> Image.Image:
    def fn(u, v, x, y, w, h):
        dx = (u - 0.5) * 2.0
        dy = (v - 0.5) * 2.0
        r = math.hypot(dx, dy)
        d = r - 0.93
        aa = 1.0 - smoothstep(-0.018, 0.018, d)
        if aa <= 0.001:
            return (1.0, 1.0, 1.0, 0.0)
        # Tactile dome shading + subtle luminous bevel rim
        center_glow = (1.0 - clamp(r / 0.93) ** 1.8) * 0.10
        top_sheen = 0.18 * max(0.0, 1.0 - math.hypot(dx * 0.95, (dy + 0.36) * 1.45))
        rim_outer = smoothstep(0.82, 0.90, r)
        rim_bright = smoothstep(0.85, 0.91, r) * (0.65 + 0.35 * (1.0 - v))
        base = 0.80 + center_glow + top_sheen - 0.12 * v - 0.16 * rim_outer + 0.34 * rim_bright
        val = clamp(base)
        return (val, val, clamp(val + 0.02), aa)

    return render_grid(256, 256, fn, ss=2)


def make_ring_joystick() -> Image.Image:
    def fn(u, v, x, y, w, h):
        dx = (u - 0.5) * 2.0
        dy = (v - 0.5) * 2.0
        r = math.hypot(dx, dy)
        # Soft translucent pad interior
        disc = (1.0 - smoothstep(0.90, 0.94, r)) * (0.20 + 0.10 * smoothstep(0.55, 0.90, r))
        # Crisp outer ring
        outer_ring = math.exp(-((r - 0.91) ** 2) / 0.00055) * 0.88
        # Fine inner guide ring
        inner_ring = math.exp(-((r - 0.52) ** 2) / 0.00028) * 0.34
        # Cardinal direction ticks (N/S/E/W)
        ang = math.atan2(dy, dx)
        tick_band = (1.0 - smoothstep(0.02, 0.055, abs(r - 0.74)))
        ang_card = min(abs(math.sin(ang * 2.0)), 1.0)
        ticks = tick_band * (1.0 - smoothstep(0.08, 0.16, ang_card)) * 0.52
        # Tiny center crosshair dot
        dot = (1.0 - smoothstep(0.035, 0.055, r)) * 0.32
        a = clamp(max(disc, outer_ring, inner_ring, ticks, dot))
        if a <= 0.001:
            return (1.0, 1.0, 1.0, 0.0)
        lum = 0.85 + 0.15 * max(outer_ring, ticks)
        return (lum, lum, 1.0, a)

    return render_grid(256, 256, fn, ss=2)


def make_icon_heart() -> Image.Image:
    def fn(u, v, x, y, w, h):
        # IQ heart spans y in [0.0 (tip) .. 1.25 (top of lobes)], mid ~ 0.58
        px = (u - 0.5) * 2.25
        py = (v - 0.5) * 2.25 - 0.58
        d = sd_heart(px, py)
        aa = 1.0 - smoothstep(-0.045, 0.045, d)
        if aa <= 0.001:
            return (1.0, 1.0, 1.0, 0.0)
        # Subtle inner glossy highlight on upper-left lobe
        hi = 0.22 * math.exp(-(((px + 0.26) ** 2) + ((py + 0.85) ** 2)) / 0.14)
        val = clamp(0.86 + hi - 0.12 * v)
        return (val, val, val, aa)

    return render_grid(128, 128, fn, ss=2)


def make_icon_pause() -> Image.Image:
    def fn(u, v, x, y, w, h):
        px = (u - 0.5) * 2.0
        py = (v - 0.5) * 2.0
        d1 = sd_rounded_box(px + 0.27, py, 0.16, 0.52, 0.09)
        d2 = sd_rounded_box(px - 0.27, py, 0.16, 0.52, 0.09)
        d = min(d1, d2)
        aa = 1.0 - smoothstep(-0.035, 0.035, d)
        if aa <= 0.001:
            return (1.0, 1.0, 1.0, 0.0)
        val = clamp(0.95 - 0.12 * v)
        return (val, val, val, aa)

    return render_grid(128, 128, fn, ss=2)


def make_icon_skull() -> Image.Image:
    def fn(u, v, x, y, w, h):
        px = (u - 0.5) * 2.2
        py = (v - 0.5) * 2.2
        # Rounded cranium + tapered jaw
        head = math.hypot(px * 0.96, (py + 0.14) * 1.05) - 0.68
        cheek_l = math.hypot((px + 0.34) * 1.15, (py - 0.14) * 1.25) - 0.36
        cheek_r = math.hypot((px - 0.34) * 1.15, (py - 0.14) * 1.25) - 0.36
        jaw = sd_rounded_box(px, py - 0.44, 0.34, 0.26, 0.11)
        skull_d = min(head, cheek_l, cheek_r, jaw)

        # Slightly tilted cute-spooky eye sockets
        el = math.hypot((px + 0.24) * 1.08, (py + 0.06) * 0.98) - 0.175
        er = math.hypot((px - 0.24) * 1.08, (py + 0.06) * 0.98) - 0.175
        # Inverted teardrop nose notch
        nose = math.hypot(px * 1.45, (py - 0.17) * 1.05) - 0.09
        # Three crisp tooth divider grooves
        g1 = sd_segment(px, py, -0.14, 0.48, -0.14, 0.72) - 0.032
        g2 = sd_segment(px, py, 0.0, 0.48, 0.0, 0.72) - 0.032
        g3 = sd_segment(px, py, 0.14, 0.48, 0.14, 0.72) - 0.032

        cutouts = min(el, er, nose, g1, g2, g3)
        d = max(skull_d, -cutouts)
        aa = 1.0 - smoothstep(-0.04, 0.04, d)
        if aa <= 0.001:
            return (1.0, 1.0, 1.0, 0.0)
        hi = 0.14 * math.exp(-(((px + 0.18) ** 2) + ((py + 0.42) ** 2)) / 0.18)
        val = clamp(0.88 + hi - 0.12 * v)
        return (val, val, val, aa)

    return render_grid(128, 128, fn, ss=2)


def make_wheel_zones() -> Image.Image:
    # Matches WheelLauncherPuzzle.cs: _safeMin = 0.45f, _safeMax = 0.78f
    def fn(u, v, x, y, w, h):
        px = x - w * 0.5
        py = y - h * 0.5
        d = sd_rounded_box(px, py, w * 0.5 - 2.0, h * 0.5 - 2.0, h * 0.42)
        aa = 1.0 - smoothstep(-1.1, 1.1, d)
        if aa <= 0.001:
            return (0.0, 0.0, 0.0, 0.0)

        # Zone colors: amber-yellow [0..0.45], emerald-green [0.45..0.78], crimson-red [0.78..1.0]
        g1 = smoothstep(0.442, 0.458, u)
        g2 = smoothstep(0.772, 0.788, u)
        # Yellow
        r0, gr0, b0 = 0.96, 0.76, 0.22
        # Green
        r1, gr1, b1 = 0.24, 0.90, 0.44
        # Red
        r2, gr2, b2 = 0.96, 0.26, 0.24

        r = r0 * (1.0 - g1) + r1 * g1
        g = gr0 * (1.0 - g1) + gr1 * g1
        b = b0 * (1.0 - g1) + b1 * g1

        r = r * (1.0 - g2) + r2 * g2
        g = g * (1.0 - g2) + gr2 * g2
        b = b * (1.0 - g2) + b2 * g2

        # Crisp white separator ticks at 0.45 and 0.78
        tick = max(
            1.0 - smoothstep(0.003, 0.009, abs(u - 0.45)),
            1.0 - smoothstep(0.003, 0.009, abs(u - 0.78)),
        )
        sheen = 1.06 - 0.24 * v + 0.14 * math.exp(-((v - 0.22) ** 2) / 0.025)
        r = clamp(r * sheen + tick * 0.85)
        g = clamp(g * sheen + tick * 0.85)
        b = clamp(b * sheen + tick * 0.85)
        return (r, g, b, aa)

    return render_grid(256, 32, fn, ss=2)


def build_contact_sheet(sprites: dict[str, Image.Image], preview_path: Path) -> None:
    cols = 5
    rows = 2
    cell_w, cell_h = 240, 220
    pad = 24
    title_h = 56
    W = pad + cols * (cell_w + pad)
    H = title_h + pad + rows * (cell_h + pad)
    sheet = Image.new("RGBA", (W, H), (22, 26, 34, 255))
    draw = ImageDraw.Draw(sheet)

    try:
        font_hdr = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 20)
        font_lbl = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", 13)
    except Exception:
        font_hdr = ImageFont.load_default()
        font_lbl = ImageFont.load_default()

    draw.text((pad, 16), "Hamster-Escape  |  Anti-Aliased Rounded UI Sprites (Android + itch.io)", fill=(235, 240, 248, 255), font=font_hdr)

    # Preview tints so white sprites read naturally on the contact sheet
    tint_map = {
        "UI_RoundedPanel.png": (36, 44, 62),
        "UI_RoundedBorder.png": (120, 210, 255),
        "UI_PillButton.png": (235, 168, 46),
        "UI_CircleSoft.png": (255, 255, 255),
        "UI_CircleButton.png": (46, 178, 190),
        "UI_RingJoystick.png": (225, 238, 255),
        "UI_IconHeart.png": (245, 72, 92),
        "UI_IconPause.png": (238, 242, 250),
        "UI_IconSkull.png": (245, 232, 224),
        "UI_WheelZones.png": (255, 255, 255),
    }

    items = list(sprites.items())
    for idx, (name, img) in enumerate(items):
        r = idx // cols
        c = idx % cols
        x0 = pad + c * (cell_w + pad)
        y0 = title_h + pad + r * (cell_h + pad)
        # Checkerboard backing tile
        draw.rounded_rectangle((x0, y0, x0 + cell_w, y0 + cell_h - 32), radius=12, fill=(36, 40, 50, 255), outline=(66, 74, 90, 255), width=1)
        sq = 16
        for cy in range(y0 + 10, y0 + cell_h - 42, sq):
            for cx in range(x0 + 10, x0 + cell_w - 10, sq):
                if ((cx // sq) + (cy // sq)) % 2 == 0:
                    draw.rectangle((cx, cy, min(cx + sq, x0 + cell_w - 10), min(cy + sq, y0 + cell_h - 42)), fill=(48, 53, 66, 255))

        # Apply display tint copy
        tr, tg, tb = tint_map.get(name, (255, 255, 255))
        disp = img.copy()
        px = disp.load()
        for py in range(disp.height):
            for px_i in range(disp.width):
                rr, gg, bb, aa = px[px_i, py]
                px[px_i, py] = (rr * tr // 255, gg * tg // 255, bb * tb // 255, aa)

        max_w, max_h = cell_w - 36, cell_h - 68
        scale = min(max_w / disp.width, max_h / disp.height)
        nw, nh = max(1, int(disp.width * scale)), max(1, int(disp.height * scale))
        disp = disp.resize((nw, nh), Image.Resampling.LANCZOS)
        ox = x0 + (cell_w - nw) // 2
        oy = y0 + (cell_h - 32 - nh) // 2
        sheet.alpha_composite(disp, (ox, oy))

        label = f"{name.replace('.png', '')} ({img.width}x{img.height})"
        draw.text((x0 + 8, y0 + cell_h - 24), label, fill=(210, 220, 235, 255), font=font_lbl)

    preview_path.parent.mkdir(parents=True, exist_ok=True)
    sheet.convert("RGB").save(preview_path, "PNG", optimize=True)


def main() -> None:
    parser = argparse.ArgumentParser(description="Generate rounded Android/itch.io UI sprites.")
    parser.add_argument("--out-dir", default="Assets/_Project/Art/UI", help="Output folder for UI PNGs")
    parser.add_argument("--preview", default="", help="Optional path for contact-sheet PNG")
    args = parser.parse_args()

    out_dir = Path(args.out_dir)
    out_dir.mkdir(parents=True, exist_ok=True)

    sprites = {
        "UI_RoundedPanel.png": make_rounded_panel(),
        "UI_RoundedBorder.png": make_rounded_border(),
        "UI_PillButton.png": make_pill_button(),
        "UI_CircleSoft.png": make_circle_soft(),
        "UI_CircleButton.png": make_circle_button(),
        "UI_RingJoystick.png": make_ring_joystick(),
        "UI_IconHeart.png": make_icon_heart(),
        "UI_IconPause.png": make_icon_pause(),
        "UI_IconSkull.png": make_icon_skull(),
        "UI_WheelZones.png": make_wheel_zones(),
    }

    total_bytes = 0
    for name, img in sprites.items():
        path = out_dir / name
        img.save(path, "PNG", optimize=True)
        sz = path.stat().st_size
        total_bytes += sz
        print(f"Wrote {path} ({img.width}x{img.height}, {img.mode}, {sz} bytes)")

    print(f"Total UI sprite bytes: {total_bytes} ({total_bytes / 1024:.1f} KB)")

    if args.preview:
        preview_path = Path(args.preview)
        build_contact_sheet(sprites, preview_path)
        print(f"Wrote preview contact sheet: {preview_path}")


if __name__ == "__main__":
    main()

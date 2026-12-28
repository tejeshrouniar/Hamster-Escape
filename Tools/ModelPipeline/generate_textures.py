"""Generate crisp procedural PBR textures, birthday sign text, TV static,
and transparent crimson blood splat PNGs for Squeak Out using Blender's numpy."""
import os
import struct
import zlib
import numpy as np

OUT_DIR = "/home/justy/Documents/GitHub/Hamster-Escape/Assets/_Project/Art/Textures/SqueakOut"
os.makedirs(OUT_DIR, exist_ok=True)


def save_png(path, rgba_uint8):
    h, w, c = rgba_uint8.shape
    color_type = 6 if c == 4 else 2
    raw = b"".join(b"\x00" + rgba_uint8[y].tobytes() for y in range(h))

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    ihdr = struct.pack(">IIBBBBB", w, h, 8, color_type, 0, 0, 0)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", zlib.compress(raw, 6)) + chunk(b"IEND", b"")
    with open(path, "wb") as f:
        f.write(png)
    print(f"[Tex] Saved {os.path.basename(path)} ({w}x{h})")


def height_to_normal(height, strength=3.0):
    gy = np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)
    gx = np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)
    nx = -gx * strength
    ny = -gy * strength
    nz = np.ones_like(height)
    inv_len = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz + 1e-8)
    rgb = np.stack([(nx * inv_len * 0.5 + 0.5), (ny * inv_len * 0.5 + 0.5), (nz * inv_len * 0.5 + 0.5)], axis=-1)
    return (np.clip(rgb, 0, 1) * 255).astype(np.uint8)


def make_cardboard(wet=False):
    rng = np.random.default_rng(42 if not wet else 99)
    n = 512
    yy, xx = np.mgrid[0:n, 0:n]
    ribs = np.sin(xx * 2.0 * np.pi / 16.0) * 0.5 + 0.5
    fiber = rng.normal(0.0, 0.045, (n, n))
    streaks = np.sin(yy * 2.0 * np.pi / 128.0 + rng.normal(0, 0.05, (n, n))) * 0.05
    h = np.clip(0.5 + (ribs - 0.5) * 0.45 + fiber + streaks, 0, 1)

    if not wet:
        base = np.array([0.78, 0.59, 0.37])
        col = base[None, None, :] * (0.86 + 0.24 * h[:, :, None])
        # Subtle tape crease line horizontally across middle
        crease = np.exp(-((yy - n * 0.5) / 4.0) ** 2) * 0.14
        col -= crease[:, :, None]
        save_png(os.path.join(OUT_DIR, "TEX_Cardboard_Dry.png"), (np.clip(col, 0, 1) * 255).astype(np.uint8))
        save_png(os.path.join(OUT_DIR, "TEX_Cardboard_Dry_Normal.png"), height_to_normal(h, 4.2))
    else:
        base = np.array([0.36, 0.27, 0.18])
        # Organic dark damp blotches
        blob = (
            np.exp(-((xx - 160) ** 2 + (yy - 200) ** 2) / (2 * 95 ** 2)) +
            np.exp(-((xx - 370) ** 2 + (yy - 320) ** 2) / (2 * 115 ** 2)) +
            np.exp(-((xx - 260) ** 2 + (yy - 110) ** 2) / (2 * 70 ** 2))
        )
        blob = np.clip(blob, 0, 1)
        col = base[None, None, :] * (0.78 + 0.28 * h[:, :, None]) * (1.0 - 0.38 * blob[:, :, None])
        col += np.array([0.05, 0.09, 0.10])[None, None, :] * blob[:, :, None]
        save_png(os.path.join(OUT_DIR, "TEX_Cardboard_Wet.png"), (np.clip(col, 0, 1) * 255).astype(np.uint8))
        save_png(os.path.join(OUT_DIR, "TEX_Cardboard_Wet_Normal.png"), height_to_normal(h + blob * 0.25, 5.0))


def make_reinforced():
    rng = np.random.default_rng(7)
    n = 512
    yy, xx = np.mgrid[0:n, 0:n]
    ribs = np.sin(xx * 2.0 * np.pi / 24.0) * 0.5 + 0.5
    noise = rng.normal(0.0, 0.04, (n, n))
    base = np.array([0.34, 0.23, 0.14])[None, None, :] * (0.82 + 0.28 * (ribs + noise)[:, :, None])
    # Bold yellow-black caution stripe along bottom border
    band = (yy > 390) & (yy < 455)
    stripe = ((xx + yy) // 28) % 2 == 0
    yellow = np.array([0.92, 0.72, 0.16])
    dark = np.array([0.12, 0.10, 0.09])
    base[band & stripe] = yellow
    base[band & ~stripe] = dark
    save_png(os.path.join(OUT_DIR, "TEX_Cardboard_Reinforced.png"), (np.clip(base, 0, 1) * 255).astype(np.uint8))


def make_kitchen_tile():
    n = 512
    yy, xx = np.mgrid[0:n, 0:n]
    tile = 64
    chk = ((xx // tile) + (yy // tile)) % 2 == 0
    grout = ((xx % tile) < 3) | ((yy % tile) < 3)
    rng = np.random.default_rng(11)
    speck = rng.normal(0, 0.025, (n, n, 1))
    col = np.where(chk[:, :, None], np.array([0.84, 0.82, 0.77]), np.array([0.16, 0.18, 0.21])) + speck
    col[grout] = np.array([0.08, 0.09, 0.10])
    save_png(os.path.join(OUT_DIR, "TEX_Kitchen_Tile.png"), (np.clip(col, 0, 1) * 255).astype(np.uint8))


def make_blood_splat():
    rng = np.random.default_rng(66)
    n = 512
    yy, xx = np.mgrid[0:n, 0:n]
    cx, cy = n * 0.5, n * 0.5
    ang = np.arctan2(yy - cy, xx - cx)
    dist = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)
    r = 128 + 38 * np.sin(ang * 5 + 0.5) + 22 * np.cos(ang * 9 - 0.3) + 14 * np.sin(ang * 13)
    mask = (dist < r).astype(np.float32)
    # 22 outer flying droplets!
    for _ in range(22):
        a = rng.uniform(0, 2 * np.pi)
        d = rng.uniform(115, 228)
        br = rng.uniform(8, 28)
        dx, dy = cx + np.cos(a) * d, cy + np.sin(a) * d
        mask = np.maximum(mask, (np.sqrt((xx - dx) ** 2 + (yy - dy) ** 2) < br).astype(np.float32))
    # Deep glossy crimson blood-red with dark rim & bright wet highlight
    edge = np.clip(1.0 - (dist / (r + 30.0)) * 0.35, 0.45, 1.0)
    rgb = np.zeros((n, n, 3), dtype=np.float32)
    rgb[:, :, 0] = 0.78 * edge
    rgb[:, :, 1] = 0.03 * edge
    rgb[:, :, 2] = 0.05 * edge
    spec = np.exp(-((xx - (cx - 42)) ** 2 + (yy - (cy - 48)) ** 2) / (2 * 26 ** 2)) * 0.55
    rgb += np.stack([spec, spec * 0.35, spec * 0.35], axis=-1)
    rgba = np.concatenate([np.clip(rgb, 0, 1), mask[:, :, None]], axis=-1)
    save_png(os.path.join(OUT_DIR, "TEX_Blood_Splat.png"), (rgba * 255).astype(np.uint8))


def make_tv_static():
    rng = np.random.default_rng(101)
    n = 256
    noise = rng.uniform(0.05, 0.95, (n, n))
    scan = (np.arange(n) % 4 == 0).astype(np.float32)[:, None] * 0.25
    v = np.clip(noise - scan, 0, 1)
    rgb = np.stack([v * 0.85, v * 0.95, v], axis=-1)
    save_png(os.path.join(OUT_DIR, "TEX_TV_Static.png"), (rgb * 255).astype(np.uint8))


# Compact 5x7 pixel font for rendering a razor-sharp handmade birthday sign!
FONT_5X7 = {
    "H": ["10001", "10001", "10001", "11111", "10001", "10001", "10001"],
    "A": ["01110", "10001", "10001", "11111", "10001", "10001", "10001"],
    "P": ["11110", "10001", "10001", "11110", "10000", "10000", "10000"],
    "Y": ["10001", "10001", "01010", "00100", "00100", "00100", "00100"],
    "1": ["00100", "01100", "00100", "00100", "00100", "00100", "01110"],
    "S": ["01111", "10000", "10000", "01110", "00001", "00001", "11110"],
    "T": ["11111", "00100", "00100", "00100", "00100", "00100", "00100"],
    "B": ["11110", "10001", "10001", "11110", "10001", "10001", "11110"],
    "I": ["01110", "00100", "00100", "00100", "00100", "00100", "01110"],
    "R": ["11110", "10001", "10001", "11110", "10100", "10010", "10001"],
    "D": ["11100", "10010", "10001", "10001", "10001", "10010", "11100"],
    "N": ["10001", "11001", "10101", "10011", "10001", "10001", "10001"],
    "K": ["10001", "10010", "10100", "11000", "10100", "10010", "10001"],
    "U": ["10001", "10001", "10001", "10001", "10001", "10001", "01110"],
    "G": ["01111", "10000", "10000", "10111", "10001", "10001", "01110"],
    "E": ["11111", "10000", "10000", "11110", "10000", "10000", "11111"],
    "!": ["00100", "00100", "00100", "00100", "00100", "00000", "00100"],
    ",": ["00000", "00000", "00000", "00000", "00100", "00100", "01000"],
    " ": ["00000", "00000", "00000", "00000", "00000", "00000", "00000"],
}


def draw_text(img, text, y0, scale, color):
    h, w, _ = img.shape
    total_w = len(text) * 6 * scale
    x0 = (w - total_w) // 2
    for idx, ch in enumerate(text):
        glyph = FONT_5X7.get(ch, FONT_5X7[" "])
        for gy, row in enumerate(glyph):
            for gx, bit in enumerate(row):
                if bit == "1":
                    px = x0 + (idx * 6 + gx) * scale
                    py = y0 + gy * scale
                    img[max(0, py):min(h, py + scale), max(0, px):min(w, px + scale)] = color


def make_birthday_sign():
    w, h = 1024, 512
    img = np.full((h, w, 3), [250, 240, 214], dtype=np.uint8)
    # Border + festive bunting triangles along top
    img[:22, :] = [235, 118, 165]
    img[-22:, :] = [235, 118, 165]
    img[:, :22] = [235, 118, 165]
    img[:, -22:] = [235, 118, 165]
    for i in range(10):
        bx = 44 + i * 94
        c = [245, 200, 62] if i % 2 == 0 else [118, 196, 224]
        for row in range(44):
            half = max(0, 38 - row)
            img[22 + row, max(22, bx + 42 - half):min(w - 22, bx + 42 + half)] = c
    draw_text(img, "HAPPY 1ST", 120, 14, [64, 38, 28])
    draw_text(img, "BIRTHDAY,", 242, 14, [215, 58, 118])
    draw_text(img, "KITTU!", 364, 14, [64, 38, 28])
    save_png(os.path.join(OUT_DIR, "TEX_Birthday_Sign.png"), img)


if __name__ == "__main__":
    make_cardboard(wet=False)
    make_cardboard(wet=True)
    make_reinforced()
    make_kitchen_tile()
    make_blood_splat()
    make_tv_static()
    make_birthday_sign()
    print("[Tex] All Squeak Out textures generated!")

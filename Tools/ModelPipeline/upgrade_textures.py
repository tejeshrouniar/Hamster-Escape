"""Upgrade PBR & stylized textures for Kittu the Hamster (no birthday sign).
Run with Blender's bundled Python (has numpy):
  blender --background --python Tools/ModelPipeline/upgrade_textures.py
"""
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
    print(f"[Tex] Upgraded {os.path.basename(path)} ({w}x{h})")


def height_to_normal(height, strength=4.0):
    gy = np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)
    gx = np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)
    nx, ny, nz = -gx * strength, -gy * strength, np.ones_like(height)
    inv_len = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz + 1e-8)
    rgb = np.stack([(nx * inv_len * 0.5 + 0.5), (ny * inv_len * 0.5 + 0.5), (nz * inv_len * 0.5 + 0.5)], axis=-1)
    return (np.clip(rgb, 0, 1) * 255).astype(np.uint8)


def fbm_grid(rng, n, octaves=(8, 16, 32, 64)):
    acc = np.zeros((n, n), dtype=np.float32)
    amp = 0.5
    yy, xx = np.mgrid[0:n, 0:n]
    for freq in octaves:
        phx = rng.uniform(0, 6.283)
        phy = rng.uniform(0, 6.283)
        acc += amp * (0.5 + 0.5 * np.sin(xx * 2 * np.pi / (n / freq) + phx) * np.cos(yy * 2 * np.pi / (n / freq) + phy))
        amp *= 0.5
    return acc / max(1e-5, acc.max())


def make_cardboard(wet=False):
    rng = np.random.default_rng(142 if not wet else 199)
    n = 512
    yy, xx = np.mgrid[0:n, 0:n]
    ribs = np.sin(xx * 2.0 * np.pi / 16.0) * 0.5 + 0.5
    fiber = rng.normal(0.0, 0.04, (n, n))
    blotch = fbm_grid(rng, n, (3, 6, 14, 28))
    h = np.clip(0.5 + (ribs - 0.5) * 0.48 + fiber + (blotch - 0.5) * 0.25, 0, 1)

    if not wet:
        base = np.array([0.80, 0.60, 0.36])
        col = base[None, None, :] * (0.76 + 0.34 * h[:, :, None])
        # Subtle worn packing tape strip across horizontal center
        tape = (np.abs(yy - n * 0.5) < 28).astype(np.float32)
        col = col * (1.0 - tape[:, :, None] * 0.25) + np.array([0.90, 0.78, 0.54])[None, None, :] * (tape[:, :, None] * 0.25)
        edge_v = np.minimum(yy, n - 1 - yy) / 48.0
        vign = np.clip(edge_v, 0.65, 1.0)
        col *= vign[:, :, None]
        save_png(os.path.join(OUT_DIR, "TEX_Cardboard_Dry.png"), (np.clip(col, 0, 1) * 255).astype(np.uint8))
        save_png(os.path.join(OUT_DIR, "TEX_Cardboard_Dry_Normal.png"), height_to_normal(h, 4.8))
    else:
        base = np.array([0.33, 0.24, 0.16])
        damp = np.clip((blotch - 0.32) * 2.1, 0, 1)
        col = base[None, None, :] * (0.72 + 0.30 * h[:, :, None]) * (1.0 - 0.45 * damp[:, :, None])
        col += np.array([0.04, 0.11, 0.15])[None, None, :] * damp[:, :, None]
        save_png(os.path.join(OUT_DIR, "TEX_Cardboard_Wet.png"), (np.clip(col, 0, 1) * 255).astype(np.uint8))
        save_png(os.path.join(OUT_DIR, "TEX_Cardboard_Wet_Normal.png"), height_to_normal(h + damp * 0.35, 5.8))


def make_reinforced():
    rng = np.random.default_rng(77)
    n = 512
    yy, xx = np.mgrid[0:n, 0:n]
    ribs = np.sin(xx * 2.0 * np.pi / 20.0) * 0.5 + 0.5
    grime = fbm_grid(rng, n, (4, 10, 22))
    noise = rng.normal(0.0, 0.035, (n, n))
    base = np.array([0.28, 0.20, 0.14])[None, None, :] * (0.72 + 0.36 * (ribs * 0.6 + grime * 0.4 + noise)[:, :, None])
    # Reinforced cross duct-tape strips + steel corner rivets
    cross = (np.abs(yy - n * 0.5) < 26) | (np.abs(xx - n * 0.5) < 26)
    base[cross] = base[cross] * 0.35 + np.array([0.52, 0.54, 0.56]) * 0.65
    # Crisp caution stripe at bottom
    band = (yy > 410) & (yy < 476)
    stripe = ((xx + yy) // 28) % 2 == 0
    base[band & stripe] = np.array([0.95, 0.74, 0.14])
    base[band & ~stripe] = np.array([0.10, 0.09, 0.09])
    save_png(os.path.join(OUT_DIR, "TEX_Cardboard_Reinforced.png"), (np.clip(base, 0, 1) * 255).astype(np.uint8))


def make_kitchen_tile():
    rng = np.random.default_rng(111)
    n = 512
    yy, xx = np.mgrid[0:n, 0:n]
    tile = 64
    chk = ((xx // tile) + (yy // tile)) % 2 == 0
    gx = np.minimum(xx % tile, tile - (xx % tile))
    gy = np.minimum(yy % tile, tile - (yy % tile))
    bevel = np.clip(np.minimum(gx, gy) / 6.0, 0.0, 1.0)
    grout = (gx < 2) | (gy < 2)
    wear = fbm_grid(rng, n, (4, 12, 24))
    speck = rng.normal(0, 0.02, (n, n, 1))
    light_t = np.array([0.86, 0.84, 0.79])
    dark_t = np.array([0.18, 0.21, 0.25])
    col = np.where(chk[:, :, None], light_t, dark_t) * (0.85 + 0.16 * bevel[:, :, None]) * (0.90 + 0.14 * wear[:, :, None]) + speck
    col[grout] = np.array([0.07, 0.07, 0.08])
    save_png(os.path.join(OUT_DIR, "TEX_Kitchen_Tile.png"), (np.clip(col, 0, 1) * 255).astype(np.uint8))


def make_blood_splat():
    rng = np.random.default_rng(666)
    n = 512
    yy, xx = np.mgrid[0:n, 0:n]
    cx, cy = n * 0.5, n * 0.5
    ang = np.arctan2(yy - cy, xx - cx)
    dist = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)
    # Organic irregular puddle pool (blobby layered circles, never sharp starfish spikes!)
    mask = (dist < 108 + 16 * np.sin(ang * 3 + 0.5) + 12 * np.cos(ang * 5 - 0.8) + 8 * np.sin(ang * 7)).astype(np.float32)
    for _ in range(18):
        a = rng.uniform(0, 2 * np.pi)
        d = rng.uniform(35, 118)
        br = rng.uniform(28, 56)
        dx, dy = cx + np.cos(a) * d, cy + np.sin(a) * d
        mask = np.maximum(mask, (np.sqrt((xx - dx) ** 2 + (yy - dy) ** 2) < br).astype(np.float32))
    # 44 varied flying droplets around perimeter
    for _ in range(44):
        a = rng.uniform(0, 2 * np.pi)
        d = rng.uniform(125, 232)
        br = rng.uniform(4, 19)
        dx, dy = cx + np.cos(a) * d, cy + np.sin(a) * d
        mask = np.maximum(mask, (np.sqrt((xx - dx) ** 2 + (yy - dy) ** 2) < br).astype(np.float32))
    # Deep glossy arterial-to-dark-crimson gradient with bright wet highlights
    t = np.clip(dist / 210.0, 0.0, 1.0)
    rgb = np.zeros((n, n, 3), dtype=np.float32)
    rgb[:, :, 0] = 0.90 * (1.0 - t * 0.48)
    rgb[:, :, 1] = 0.025 * (1.0 - t * 0.65)
    rgb[:, :, 2] = 0.045 * (1.0 - t * 0.55)
    spec1 = np.exp(-((xx - (cx - 38)) ** 2 + (yy - (cy - 44)) ** 2) / (2 * 24 ** 2)) * 0.65
    spec2 = np.exp(-((xx - (cx + 26)) ** 2 + (yy - (cy - 22)) ** 2) / (2 * 14 ** 2)) * 0.42
    rgb += np.stack([spec1 + spec2, (spec1 + spec2) * 0.4, (spec1 + spec2) * 0.4], axis=-1)
    rgba = np.concatenate([np.clip(rgb, 0, 1), mask[:, :, None]], axis=-1)
    save_png(os.path.join(OUT_DIR, "TEX_Blood_Splat.png"), (rgba * 255).astype(np.uint8))


def make_tv_static():
    rng = np.random.default_rng(202)
    n = 256
    noise = rng.uniform(0.05, 0.98, (n, n))
    # Horizontal glitch sync bands
    band = ((np.arange(n) // 18) % 5 == 0).astype(np.float32)[:, None] * 0.25
    scan = (np.arange(n) % 3 == 0).astype(np.float32)[:, None] * 0.30
    v = np.clip(noise - scan + band, 0, 1)
    rgb = np.stack([v * 0.80, v * 0.95, v], axis=-1)
    save_png(os.path.join(OUT_DIR, "TEX_TV_Static.png"), (rgb * 255).astype(np.uint8))


if __name__ == "__main__":
    make_cardboard(wet=False)
    make_cardboard(wet=True)
    make_reinforced()
    make_kitchen_tile()
    make_blood_splat()
    make_tv_static()
    print("[Tex] All textures upgraded!")

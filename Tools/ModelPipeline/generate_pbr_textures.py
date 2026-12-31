"""Generate realistic-stylized PBR & VFX textures for Hamster-Escape (SqueakOut).

Runs under Blender's bundled Python (which includes NumPy 2.x):
  blender --background --python Tools/ModelPipeline/generate_pbr_textures.py -- --preview-dir <dir>
Or directly with Blender's python binary:
  /snap/blender/current/5.3/python/bin/python3.13 Tools/ModelPipeline/generate_pbr_textures.py --preview-dir <dir>

Preserves exact existing filenames and .meta GUIDs under:
  - Assets/_Project/Art/Textures/SqueakOut/*.png
  - Assets/_Project/Art/Characters/Hamster/Textures/TEX_Hamster_Pip.png
"""
import argparse
import math
import os
import struct
import sys
import zlib
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
TEX_DIR = os.path.join(ROOT, "Assets/_Project/Art/Textures/SqueakOut")
PIP_TEX_PATH = os.path.join(ROOT, "Assets/_Project/Art/Characters/Hamster/Textures/TEX_Hamster_Pip.png")
os.makedirs(TEX_DIR, exist_ok=True)


# ---------------------------------------------------------------------------
# PNG I/O & Core Math Helpers
# ---------------------------------------------------------------------------

def save_png(path, img_u8):
    h, w, c = img_u8.shape
    color_type = 6 if c == 4 else 2
    img_c = np.ascontiguousarray(img_u8, dtype=np.uint8)
    raw = b"".join(b"\x00" + img_c[y].tobytes() for y in range(h))

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    ihdr = struct.pack(">IIBBBBB", w, h, 8, color_type, 0, 0, 0)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", zlib.compress(raw, 6)) + chunk(b"IEND", b"")
    with open(path, "wb") as f:
        f.write(png)
    print(f"[PBR] {os.path.relpath(path, ROOT)} ({w}x{h} {'RGBA' if c == 4 else 'RGB'}, {len(png)//1024}KB)")


def clamp01(x):
    return np.clip(x, 0.0, 1.0)


def smoothstep(edge0, edge1, x):
    if edge0 > edge1:
        t = np.clip((x - edge1) / max(1e-8, edge0 - edge1), 0.0, 1.0)
        return 1.0 - t * t * (3.0 - 2.0 * t)
    t = np.clip((x - edge0) / max(1e-8, edge1 - edge0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def lerp_col(a, b, t):
    aa = a[None, None, :] if a.ndim == 1 else a
    bb = b[None, None, :] if b.ndim == 1 else b
    tt = t[:, :, None] if t.ndim == 2 else t
    return aa * (1.0 - tt) + bb * tt


def downsample_box(img, factor):
    h, w = img.shape[:2]
    if img.ndim == 2:
        return img.reshape(h // factor, factor, w // factor, factor).mean(axis=(1, 3))
    return img.reshape(h // factor, factor, w // factor, factor, img.shape[2]).mean(axis=(1, 3))


def height_to_normal(height, strength=4.0):
    """OpenGL tangent-space normal (+X right, +Y up) matching Unity flipGreenChannel=0."""
    h = height.astype(np.float32)
    gy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * 0.5
    gx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * 0.5
    nx = -gx * strength
    ny = gy * strength
    nz = np.ones_like(h)
    inv = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz + 1e-8)
    rgb = np.stack([nx * inv * 0.5 + 0.5, ny * inv * 0.5 + 0.5, nz * inv * 0.5 + 0.5], axis=-1)
    return (np.clip(rgb, 0.0, 1.0) * 255.0 + 0.5).astype(np.uint8)


def periodic_delta(coord, center):
    """Shortest signed wrap-around delta in [-0.5, 0.5)."""
    return ((coord - center + 0.5) % 1.0) - 0.5


def fft_bandpass(rng, h, w, fx_sigma, fy_sigma, angle=0.0, hp_frac=0.0):
    """Truly periodic isotropic or anisotropic Gaussian-filtered noise (zero diamond grids)."""
    fy = np.fft.fftfreq(h) * h
    fx = np.fft.fftfreq(w) * w
    FX, FY = np.meshgrid(fx, fy)
    if angle != 0.0:
        ca, sa = math.cos(angle), math.sin(angle)
        rx = FX * ca - FY * sa
        ry = FX * sa + FY * ca
    else:
        rx, ry = FX, FY
    r2 = (rx / max(1e-3, fx_sigma)) ** 2 + (ry / max(1e-3, fy_sigma)) ** 2
    filt = np.exp(-0.5 * r2)
    if hp_frac > 0.0:
        filt *= (1.0 - np.exp(-0.5 * r2 / (hp_frac * hp_frac)))
    filt[0, 0] = 0.0
    white = rng.normal(0.0, 1.0, (h, w)).astype(np.float32)
    out = np.real(np.fft.ifft2(np.fft.fft2(white) * filt)).astype(np.float32)
    std = float(np.std(out))
    if std > 1e-6:
        out /= std
    return out


def fft_fbm(rng, h, w, octaves=((3.0, 1.0), (6.0, 0.5), (12.0, 0.28), (24.0, 0.14))):
    """Seamless isotropic multi-octave FFT FBM normalized into [0, 1]."""
    fy = np.fft.fftfreq(h) * h
    fx = np.fft.fftfreq(w) * w
    r2 = fy[:, None] ** 2 + fx[None, :] ** 2
    acc = np.zeros((h, w), dtype=np.float32)
    wsum = 0.0
    for cutoff, amp in octaves:
        white = rng.normal(0.0, 1.0, (h, w)).astype(np.float32)
        filt = np.exp(-r2 / (2.0 * cutoff * cutoff))
        filt[0, 0] = 0.0
        layer = np.real(np.fft.ifft2(np.fft.fft2(white) * filt)).astype(np.float32)
        std = float(np.std(layer))
        if std > 1e-6:
            layer /= std
        acc += layer * amp
        wsum += amp
    acc /= max(1e-6, wsum)
    return np.clip(acc * 0.22 + 0.5, 0.0, 1.0)


def fft_blur(arr, sigma_px):
    """Exact periodic Gaussian blur via FFT."""
    h, w = arr.shape[:2]
    fy = np.fft.fftfreq(h) * h
    fx = np.fft.fftfreq(w) * w
    # sigma in spatial pixels -> sigma_f in cycles/image
    sy = h / (2.0 * math.pi * max(1e-3, sigma_px))
    sx = w / (2.0 * math.pi * max(1e-3, sigma_px))
    filt = np.exp(-0.5 * ((fy[:, None] / sy) ** 2 + (fx[None, :] / sx) ** 2))
    return np.real(np.fft.ifft2(np.fft.fft2(arr) * filt)).astype(np.float32)


def draw_periodic_specks(rng, n, count, r_min, r_max, elong_min=1.0, elong_max=1.0, angle_spread=math.pi):
    """Stamp wrap-around organic specks/fibers/flecks into a float [0,1] mask (localized patch for speed)."""
    mask = np.zeros((n, n), dtype=np.float32)
    for _ in range(count):
        cx = rng.uniform(0.0, 1.0)
        cy = rng.uniform(0.0, 1.0)
        rad = rng.uniform(r_min, r_max)
        elong = rng.uniform(elong_min, elong_max)
        ang = rng.uniform(-angle_spread, angle_spread)
        ca, sa = math.cos(ang), math.sin(ang)
        amp = rng.uniform(0.45, 1.0)
        hw = max(3, int(math.ceil(rad * elong * 2.4 * n)))
        ix = int(cx * n)
        iy = int(cy * n)
        ys = np.arange(iy - hw, iy + hw + 1) % n
        xs = np.arange(ix - hw, ix + hw + 1) % n
        dy = periodic_delta(ys.astype(np.float32) / n, cy)[:, None]
        dx = periodic_delta(xs.astype(np.float32) / n, cx)[None, :]
        u = (dx * ca + dy * sa) / (rad * elong)
        v = (-dx * sa + dy * ca) / rad
        patch = np.exp(-(u * u + v * v) * 2.2) * amp
        idx = np.ix_(ys, xs)
        mask[idx] = np.maximum(mask[idx], patch)
    return np.clip(mask, 0.0, 1.0)


def draw_periodic_fibers(rng, n, count, length_px=(8, 28), width_px=0.9, base_angle=0.0, spread=math.pi):
    """Stamp crisp short curved kraft pulp fibers / micro-scratches seamlessly across wrap edges."""
    canvas = np.zeros((n, n), dtype=np.float32)
    for _ in range(count):
        x0 = rng.uniform(0, n)
        y0 = rng.uniform(0, n)
        ang = base_angle + rng.uniform(-spread, spread)
        length = rng.uniform(length_px[0], length_px[1])
        steps = max(4, int(length * 1.4))
        curv = rng.uniform(-0.08, 0.08)
        amp = rng.uniform(0.35, 1.0)
        w = width_px * rng.uniform(0.7, 1.3)
        x, y = x0, y0
        for s in range(steps):
            t = s / float(steps)
            fade = math.sin(t * math.pi)
            ang += curv
            x += math.cos(ang) * (length / steps)
            y += math.sin(ang) * (length / steps)
            ix, iy = int(round(x)) % n, int(round(y)) % n
            canvas[iy, ix] = max(canvas[iy, ix], amp * fade)
            if w > 0.85:
                canvas[iy, (ix + 1) % n] = max(canvas[iy, (ix + 1) % n], amp * fade * 0.45)
                canvas[(iy + 1) % n, ix] = max(canvas[(iy + 1) % n, ix], amp * fade * 0.45)
    return np.clip(canvas, 0.0, 1.0)


def bilinear_sample_periodic(img, u, v):
    """Bilinear wrap-around sampling of img (H,W) or (H,W,C) at normalized coords u,v."""
    h, w = img.shape[:2]
    x = np.mod(u, 1.0) * w
    y = np.mod(v, 1.0) * h
    x0 = np.floor(x).astype(np.int32) % w
    y0 = np.floor(y).astype(np.int32) % h
    x1 = (x0 + 1) % w
    y1 = (y0 + 1) % h
    wx = x - np.floor(x)
    wy = y - np.floor(y)
    if img.ndim == 3:
        wx = wx[:, :, None]
        wy = wy[:, :, None]
    top = img[y0, x0] * (1.0 - wx) + img[y0, x1] * wx
    bot = img[y1, x0] * (1.0 - wx) + img[y1, x1] * wx
    return top * (1.0 - wy) + bot * wy


def warp_field_periodic(rng, n, amp=0.03, cutoff=3.5):
    wx = (fft_fbm(rng, n, n, octaves=((cutoff, 1.0), (cutoff * 2.1, 0.4))) - 0.5) * 2.0 * amp
    wy = (fft_fbm(rng, n, n, octaves=((cutoff, 1.0), (cutoff * 2.1, 0.4))) - 0.5) * 2.0 * amp
    return wx, wy


# ---------------------------------------------------------------------------
# 1. CARDBOARD (DRY, WET, REINFORCED)
# ---------------------------------------------------------------------------

def _kraft_paper_layers(seed, n):
    rng = np.random.default_rng(seed)
    pulp_broad = fft_fbm(rng, n, n, octaves=((2.5, 1.0), (6.0, 0.55), (14.0, 0.30)))
    pulp_fine = fft_fbm(rng, n, n, octaves=((24.0, 1.0), (48.0, 0.6), (96.0, 0.3)))
    grain_h = fft_bandpass(rng, n, n, fx_sigma=26.0, fy_sigma=120.0, angle=0.0, hp_frac=0.15)
    grain_h = np.clip(grain_h * 0.22 + 0.5, 0.0, 1.0)
    light_fibers = draw_periodic_fibers(rng, n, 420, (7, 24), 0.9, base_angle=0.0, spread=0.95)
    dark_fibers = draw_periodic_fibers(rng, n, 380, (5, 18), 0.85, base_angle=0.0, spread=1.3)
    bark_flecks = draw_periodic_specks(rng, n, 150, 0.0018, 0.0046, 1.0, 2.2)
    return rng, pulp_broad, pulp_fine, grain_h, light_fibers, dark_fibers, bark_flecks


def make_cardboard_dry():
    n = 512
    rng, broad, fine, grain_h, lfib, dfib, bark = _kraft_paper_layers(1401, n)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / n

    # Subtle authentic corrugated flutes (14 soft flutes per tile, gently organic with micro-warp)
    warp_x = (broad - 0.5) * 0.0035
    flutes = 0.5 + 0.5 * np.sin((xx + warp_x) * 2.0 * math.pi * 14.0)
    flute_soft = 0.35 + 0.65 * (flutes ** 0.88)

    # Diagonal & horizontal gentle scuff/compression creases (subtle wear, fully seamless!)
    creases = np.zeros((n, n), dtype=np.float32)
    for angle, freq, phase, thresh in [(0.18, 1.0, 0.2, 0.96), (-0.42, 1.0, 0.7, 0.97), (1.57, 2.0, 0.35, 0.985)]:
        ca, sa = math.cos(angle), math.sin(angle)
        wob = (fft_fbm(rng, n, n, octaves=((3.0, 1.0), (8.0, 0.4))) - 0.5) * 0.06
        band = np.abs(np.sin(((xx * round(ca * 2) + yy * round(sa * 2) + wob) * math.pi) + phase * math.pi))
        line = np.exp(-((band) * 52.0) ** 2) * (0.4 + 0.6 * fine)
        creases = np.maximum(creases, line * rng.uniform(0.25, 0.55))

    scuffs = fft_bandpass(rng, n, n, fx_sigma=6.0, fy_sigma=36.0, angle=0.35, hp_frac=0.3)
    scuffs = smoothstep(0.9, 2.4, scuffs) * (0.4 + 0.6 * broad)

    # Authentic warm natural kraft tan (NOT saturated orange, NO fake horizontal tape strip or dark vignette!)
    col_deep = np.array([0.55, 0.39, 0.24], dtype=np.float32)
    col_mid = np.array([0.72, 0.54, 0.36], dtype=np.float32)
    col_hi = np.array([0.82, 0.66, 0.47], dtype=np.float32)

    tone = clamp01(0.45 * broad + 0.22 * fine + 0.20 * grain_h + 0.13 * flute_soft)
    col = np.where(
        tone[:, :, None] < 0.52,
        lerp_col(col_deep, col_mid, tone / 0.52),
        lerp_col(col_mid, col_hi, (tone - 0.52) / 0.48),
    )

    # Baked gentle ambient occlusion in corrugated flute valleys
    ao = 0.89 + 0.11 * flute_soft
    col *= ao[:, :, None]

    # Fibrous recycled paper flecks & subtle scuff lightening & compression crease shadows
    col += lfib[:, :, None] * np.array([0.11, 0.09, 0.06])[None, None, :]
    col -= dfib[:, :, None] * np.array([0.10, 0.075, 0.05])[None, None, :]
    col = col * (1.0 - bark[:, :, None] * 0.65) + np.array([0.24, 0.16, 0.10])[None, None, :] * (bark[:, :, None] * 0.65)
    col += scuffs[:, :, None] * np.array([0.09, 0.08, 0.06])[None, None, :]
    col *= (1.0 - creases[:, :, None] * 0.22)

    # Gentle normal map: subtle smooth flute undulations + crisp organic pulp fiber micro-relief + creases
    height = (
        flutes * 0.26
        + (broad - 0.5) * 0.18
        + (fine - 0.5) * 0.22
        + (grain_h - 0.5) * 0.14
        + lfib * 0.08
        - dfib * 0.06
        - creases * 0.30
    )
    save_png(os.path.join(TEX_DIR, "TEX_Cardboard_Dry.png"), (clamp01(col) * 255.0 + 0.5).astype(np.uint8))
    save_png(os.path.join(TEX_DIR, "TEX_Cardboard_Dry_Normal.png"), height_to_normal(height, strength=4.2))


def make_cardboard_wet():
    n = 512
    rng, broad, fine, grain_h, lfib, dfib, bark = _kraft_paper_layers(2402, n)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / n

    # Organic domain-warped water stain map (ZERO diamond sin*cos grids!)
    wx, wy = warp_field_periodic(rng, n, amp=0.055, cutoff=3.0)
    stain_base = fft_fbm(rng, n, n, octaves=((1.8, 1.0), (3.8, 0.58), (8.0, 0.30), (16.0, 0.16)))
    stain_field = bilinear_sample_periodic(stain_base, xx + wx, yy + wy)
    stain_field2 = fft_fbm(rng, n, n, octaves=((2.2, 1.0), (5.5, 0.5), (13.0, 0.25)))

    # Irregular soaked zones + thin organic capillary tide-line rings around water edges!
    wet_mask = smoothstep(0.36, 0.62, stain_field * 0.78 + stain_field2 * 0.22)
    tide_ring1 = np.exp(-((stain_field - 0.44) / 0.022) ** 2) * 0.85
    tide_ring2 = np.exp(-((stain_field - 0.56) / 0.017) ** 2) * 0.60
    tide_rings = clamp01(tide_ring1 + tide_ring2)

    # Softened swollen blister domes inside soaked areas + sagging weakened flutes
    blisters = fft_fbm(rng, n, n, octaves=((4.0, 1.0), (8.5, 0.55), (16.0, 0.2)))
    blister_bump = smoothstep(0.46, 0.82, blisters) * wet_mask
    flute_warp = (stain_field - 0.5) * 0.012
    flutes = 0.5 + 0.5 * np.sin((xx + flute_warp) * 2.0 * math.pi * 14.0)
    flute_amp = 1.0 - 0.60 * wet_mask  # wet corrugated liner softens & loses crispness!

    # Damp kraft palette: weathered soggy taupe-brown edge -> deep dark espresso-umber wet pulp
    col_damp_hi = np.array([0.50, 0.37, 0.24], dtype=np.float32)
    col_damp_mid = np.array([0.36, 0.26, 0.17], dtype=np.float32)
    col_soaked = np.array([0.19, 0.135, 0.095], dtype=np.float32)
    col_ring = np.array([0.14, 0.095, 0.062], dtype=np.float32)

    paper_var = clamp01(0.45 * broad + 0.25 * fine + 0.30 * grain_h)
    dry_edge_col = lerp_col(col_damp_mid, col_damp_hi, paper_var)
    soaked_col = lerp_col(col_soaked, col_damp_mid * 0.72, paper_var * 0.7 + blister_bump * 0.3)
    col = dry_edge_col * (1.0 - wet_mask[:, :, None]) + soaked_col * wet_mask[:, :, None]

    # Subtle cool damp specular sheen inside wettest pools + darkened capillary tide rings!
    col += (wet_mask * (0.25 + 0.75 * blister_bump))[:, :, None] * np.array([0.025, 0.042, 0.052])[None, None, :]
    col = col * (1.0 - tide_rings[:, :, None] * 0.48) + col_ring[None, None, :] * (tide_rings[:, :, None] * 0.48)

    # Softened pulp fibers & bark specks still readable through damp paper
    col += (lfib * (1.0 - 0.55 * wet_mask))[:, :, None] * np.array([0.06, 0.048, 0.032])[None, None, :]
    col -= dfib[:, :, None] * np.array([0.05, 0.038, 0.025])[None, None, :]
    col = col * (1.0 - bark[:, :, None] * 0.55) + np.array([0.12, 0.08, 0.05])[None, None, :] * (bark[:, :, None] * 0.55)
    col *= (0.90 + 0.10 * (flutes * flute_amp + 0.5 * (1.0 - flute_amp)))[:, :, None]

    height = (
        flutes * 0.20 * flute_amp
        + blister_bump * 0.62
        + (broad - 0.5) * 0.18
        + (fine - 0.5) * 0.16
        - tide_rings * 0.14
        + lfib * 0.05
    )
    save_png(os.path.join(TEX_DIR, "TEX_Cardboard_Wet.png"), (clamp01(col) * 255.0 + 0.5).astype(np.uint8))
    save_png(os.path.join(TEX_DIR, "TEX_Cardboard_Wet_Normal.png"), height_to_normal(height, strength=5.4))


def make_cardboard_reinforced():
    n = 512
    rng, broad, fine, grain_h, lfib, dfib, bark = _kraft_paper_layers(3403, n)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / n

    # Heavy double-wall industrial dark kraft base
    flutes = 0.5 + 0.5 * np.sin(xx * 2.0 * math.pi * 16.0)
    tone = clamp01(0.45 * broad + 0.25 * fine + 0.18 * grain_h + 0.12 * flutes)
    col = lerp_col(np.array([0.28, 0.20, 0.135], np.float32), np.array([0.46, 0.34, 0.23], np.float32), tone)
    col *= (0.88 + 0.12 * flutes)[:, :, None]
    col += lfib[:, :, None] * np.array([0.075, 0.06, 0.04])[None, None, :]
    col -= dfib[:, :, None] * np.array([0.07, 0.05, 0.035])[None, None, :]
    col = col * (1.0 - bark[:, :, None] * 0.6) + np.array([0.16, 0.105, 0.065])[None, None, :] * (bark[:, :, None] * 0.6)

    # Scuffed worn amber-black caution stripe band (seamless horizontally!)
    y_stripe_lo, y_stripe_hi = 0.77, 0.90
    in_stripe = smoothstep(y_stripe_lo, y_stripe_lo + 0.005, yy) * (1.0 - smoothstep(y_stripe_hi - 0.005, y_stripe_hi, yy))
    stripe_phase = np.mod((xx * 8.0 + yy * 8.0), 1.0)
    yellow_band = smoothstep(0.02, 0.06, stripe_phase) * (1.0 - smoothstep(0.50, 0.54, stripe_phase))
    wear = smoothstep(0.58, 0.85, fft_fbm(rng, n, n, octaves=((5.0, 1.0), (14.0, 0.6), (34.0, 0.4))))
    scratches = draw_periodic_fibers(rng, n, 140, (6, 26), 0.9, base_angle=0.25, spread=1.1)
    caution_y = np.array([0.86, 0.65, 0.14], np.float32)
    caution_b = np.array([0.11, 0.105, 0.10], np.float32)
    caution_col = lerp_col(caution_b, caution_y, yellow_band)
    caution_col = caution_col * (0.86 + 0.16 * fine[:, :, None])
    # Slightly dark border lip above/below caution tape
    s_edge = (np.exp(-((yy - y_stripe_lo) / 0.006) ** 2) + np.exp(-((yy - y_stripe_hi) / 0.006) ** 2)) * 0.45
    caution_alpha = in_stripe * (1.0 - wear * 0.32 - scratches * 0.25)
    col *= (1.0 - s_edge[:, :, None] * 0.55)
    col = col * (1.0 - caution_alpha[:, :, None]) + caution_col * caution_alpha[:, :, None]

    # Criss-crossed glossy amber/beige filament packing tape strips with subtle scrim grid!
    def apply_tape_strip(dist, axis_coord, sheen_angle):
        nonlocal col
        half_w = 0.072
        # Slight crinkle along tape edges
        wob = (fft_fbm(rng, n, n, octaves=((6.0, 1.0), (16.0, 0.4))) - 0.5) * 0.003
        d = np.abs(dist) + wob
        mask = 1.0 - smoothstep(half_w - 0.004, half_w + 0.002, d)
        edge_shadow = np.exp(-((d - (half_w + 0.004)) / 0.007) ** 2) * 0.30
        edge_hl = np.exp(-((d - (half_w - 0.005)) / 0.005) ** 2) * 0.22
        # Translucent amber-beige acrylic tape tint showing cardboard flutes dimly underneath
        tape_tint = np.array([0.74, 0.61, 0.42], np.float32)
        crinkle = fft_fbm(rng, n, n, octaves=((5.0, 1.0), (13.0, 0.45)))
        gloss = 0.14 * np.sin((axis_coord * 2.0 + crinkle * 0.7 + sheen_angle) * 2.0 * math.pi) ** 2
        # Reinforced fiberglass scrim threads (subtle longitudinal + diagonal diamond fibers!)
        scrim_long = np.exp(-((np.mod(d * 130.0, 1.0) - 0.5) * 10.0) ** 2)
        scrim_diag1 = np.exp(-((np.mod((axis_coord + d) * 32.0, 1.0) - 0.5) * 11.0) ** 2)
        scrim_diag2 = np.exp(-((np.mod((axis_coord - d) * 32.0, 1.0) - 0.5) * 11.0) ** 2)
        scrim = clamp01(scrim_long * 0.42 + (scrim_diag1 + scrim_diag2) * 0.24)
        tape_col = col * 0.34 + tape_tint[None, None, :] * 0.66
        tape_col += scrim[:, :, None] * np.array([0.14, 0.13, 0.10])[None, None, :]
        tape_col += (gloss + edge_hl)[:, :, None] * np.array([0.20, 0.18, 0.14])[None, None, :]
        tape_col *= (0.90 + 0.15 * crinkle[:, :, None])
        col *= (1.0 - edge_shadow[:, :, None])
        col = col * (1.0 - (mask * 0.88)[:, :, None]) + tape_col * (mask * 0.88)[:, :, None]

    apply_tape_strip(periodic_delta(yy, 0.44), xx, 0.2)
    apply_tape_strip(periodic_delta(xx, 0.50), yy, 0.7)

    # Subtle steel corner staples/rivets flanking the tape cross intersection
    rivet_col = np.array([0.56, 0.58, 0.61], np.float32)
    for rx, ry in [(0.455, 0.395), (0.545, 0.395), (0.455, 0.485), (0.545, 0.485)]:
        dx = periodic_delta(xx, rx)
        dy = periodic_delta(yy, ry)
        rd = np.sqrt(dx * dx + dy * dy)
        rmask = 1.0 - smoothstep(0.0085, 0.0115, rd)
        rshadow = np.exp(-((rd - 0.012) / 0.004) ** 2) * 0.42
        rhl = np.exp(-(((dx + 0.003) / 0.004) ** 2 + ((dy + 0.003) / 0.004) ** 2)) * 0.45
        col *= (1.0 - rshadow[:, :, None])
        col = col * (1.0 - rmask[:, :, None]) + clamp01(rivet_col[None, None, :] * (0.75 + 0.25 * (1.0 - rd[:, :, None] / 0.012)) + rhl[:, :, None]) * rmask[:, :, None]

    save_png(os.path.join(TEX_DIR, "TEX_Cardboard_Reinforced.png"), (clamp01(col) * 255.0 + 0.5).astype(np.uint8))


# ---------------------------------------------------------------------------
# 2. KITCHEN CERAMIC TILE
# ---------------------------------------------------------------------------

def make_kitchen_tile():
    n = 512
    rng = np.random.default_rng(1110)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / n

    tiles_per_side = 4
    tx = xx * tiles_per_side
    ty = yy * tiles_per_side
    ix = np.floor(tx).astype(np.int32)
    iy = np.floor(ty).astype(np.int32)
    fx = tx - ix
    fy = ty - iy

    # Checkerboard retro kitchen floor: warm aged ivory + muted slate-charcoal ceramic
    is_light = ((ix + iy) % 2 == 0)

    # Per-tile subtle glaze shade & slight hue shift (makes tiled floors feel genuinely handcrafted!)
    tile_tone = rng.uniform(-0.045, 0.045, (tiles_per_side, tiles_per_side)).astype(np.float32)
    tile_warm = rng.uniform(-0.02, 0.02, (tiles_per_side, tiles_per_side)).astype(np.float32)
    tv = tile_tone[iy, ix]
    tw = tile_warm[iy, ix]

    # Chamfered micro-bevel & recessed organic grout lines
    edge_d = np.minimum(np.minimum(fx, 1.0 - fx), np.minimum(fy, 1.0 - fy))
    grout_w = 0.024
    bevel_w = 0.068
    grout_mask = 1.0 - smoothstep(grout_w - 0.006, grout_w + 0.005, edge_d)
    bevel = smoothstep(grout_w, bevel_w, edge_d)
    # Corner grime accumulation baked directly into albedo (no SSAO needed!)
    corner_d = np.sqrt(np.minimum(fx, 1.0 - fx) ** 2 + np.minimum(fy, 1.0 - fy) ** 2)
    corner_ao = 0.78 + 0.22 * smoothstep(0.02, 0.22, corner_d)

    glaze = fft_fbm(rng, n, n, octaves=((3.0, 1.0), (7.0, 0.55), (16.0, 0.25)))
    micro = fft_fbm(rng, n, n, octaves=((28.0, 1.0), (64.0, 0.55), (110.0, 0.3)))
    specks = draw_periodic_specks(rng, n, 260, 0.0012, 0.0032)
    scratches = draw_periodic_fibers(rng, n, 120, (8, 30), 0.7, base_angle=0.0, spread=math.pi)

    # Warm cream porcelain + deep smoky blue-slate ceramic
    light_base = np.array([0.84, 0.80, 0.73], np.float32)
    dark_base = np.array([0.20, 0.24, 0.28], np.float32)
    col = np.where(is_light[:, :, None], light_base, dark_base)
    col += np.stack([tv + tw, tv + tw * 0.4, tv - tw * 0.5], axis=-1)

    # Ceramic mottling, tiny mineral speckles, gentle sheen streaks, corner AO & bevel shading
    col *= (0.91 + 0.14 * glaze + 0.06 * (micro - 0.5))[:, :, None]
    col *= (0.86 + 0.14 * bevel)[:, :, None] * corner_ao[:, :, None]
    # Subtle inner ceramic highlight near bevel crest
    crest_hl = np.exp(-((edge_d - bevel_w * 0.9) / 0.018) ** 2) * 0.07
    col += crest_hl[:, :, None]
    col -= specks[:, :, None] * np.where(is_light[:, :, None], 0.10, 0.03)
    col += scratches[:, :, None] * np.where(is_light[:, :, None], -0.025, 0.045)

    # Dirt-tinted recessed grout with granular sand variation
    grout_noise = fft_fbm(rng, n, n, octaves=((22.0, 1.0), (54.0, 0.7), (108.0, 0.4)))
    grout_col = lerp_col(np.array([0.11, 0.10, 0.095], np.float32), np.array([0.26, 0.24, 0.21], np.float32), grout_noise)
    col = col * (1.0 - grout_mask[:, :, None]) + grout_col * grout_mask[:, :, None]

    save_png(os.path.join(TEX_DIR, "TEX_Kitchen_Tile.png"), (clamp01(col) * 255.0 + 0.5).astype(np.uint8))


# ---------------------------------------------------------------------------
# 3. GLUE AMBER (HONEY-GOLD MOUSE TRAP ADHESIVE)
# ---------------------------------------------------------------------------

def make_glue_amber():
    n = 512
    rng = np.random.default_rng(5050)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / n

    # Multi-scale isotropic + anisotropic domain warp for thick pulled honey-taffy swirls!
    wx1, wy1 = warp_field_periodic(rng, n, amp=0.075, cutoff=2.4)
    wx2, wy2 = warp_field_periodic(rng, n, amp=0.028, cutoff=5.5)
    ux = xx + wx1 + wx2
    uy = yy + wy1 + wy2

    # Flowing viscous swirl ribbons (periodic harmonic waves in warped coordinates)
    swirl_a = 0.5 + 0.5 * np.sin((ux * 2.0 + uy * 1.0) * 2.0 * math.pi)
    swirl_b = 0.5 + 0.5 * np.sin((ux * -1.0 + uy * 3.0) * 2.0 * math.pi + swirl_a * 1.8)
    pull_streaks = 0.5 + 0.5 * np.sin((ux * 4.0 - uy * 2.0 + swirl_b * 0.65) * 2.0 * math.pi)
    # Concentric viscous puddle pull (subtle, toroidally wrapped so 2x2 repeat feels natural!)
    rip_x = periodic_delta(xx + wx1 * 0.65, 0.38)
    rip_y = periodic_delta(yy + wy1 * 0.65, 0.52)
    r_pool = np.sqrt(rip_x * rip_x + rip_y * rip_y)
    concentric = (0.5 + 0.5 * np.sin(r_pool * 2.0 * math.pi * 8.0)) * np.exp(-r_pool * 5.2)

    pool_depth = fft_fbm(rng, n, n, octaves=((2.0, 1.0), (4.5, 0.55), (9.5, 0.25)))
    pool_depth = bilinear_sample_periodic(pool_depth, xx + wx1 * 0.6, yy + wy1 * 0.6)
    gloss_ridges = (pull_streaks ** 2.2) * 0.38 + (swirl_b ** 1.8) * 0.28

    height = clamp01(0.42 * pool_depth + 0.26 * swirl_a + 0.22 * gloss_ridges + 0.10 * concentric)
    # Sharpen gentle thick honey valleys vs plump viscous crests
    h_shaped = smoothstep(0.14, 0.88, height)

    # Rich honey-amber subsurface color ramp: dark raw caramel pool -> fiery amber -> luminous golden honey crest
    c_deep = np.array([0.33, 0.125, 0.008], np.float32)
    c_amber = np.array([0.79, 0.42, 0.025], np.float32)
    c_gold = np.array([0.97, 0.72, 0.12], np.float32)
    c_pale = np.array([1.00, 0.90, 0.48], np.float32)

    col = np.where(
        h_shaped[:, :, None] < 0.48,
        lerp_col(c_deep, c_amber, h_shaped / 0.48),
        lerp_col(c_amber, c_gold, (h_shaped - 0.48) / 0.52),
    )
    # Glossy warm highlights along thin pulled ridge crests
    crest_hl = (smoothstep(0.74, 0.98, h_shaped) ** 1.8) * 0.42
    col = lerp_col(col, c_pale, crest_hl)

    # Realistic trapped air bubbles (varied clusters of micro-bubbles + medium bubbles, crisp meniscus!)
    bub_h = np.zeros((n, n), dtype=np.float32)
    bub_specs = []
    # 4 loose clusters + scattered lone bubbles
    clusters = [(rng.uniform(0, 1), rng.uniform(0, 1)) for _ in range(5)]
    for i in range(62):
        if i < 38:
            cx, cy = clusters[i % len(clusters)]
            bx = (cx + rng.normal(0.0, 0.075)) % 1.0
            by = (cy + rng.normal(0.0, 0.075)) % 1.0
            br = rng.uniform(0.0045, 0.0155)
        else:
            bx = rng.uniform(0.0, 1.0)
            by = rng.uniform(0.0, 1.0)
            br = rng.uniform(0.009, 0.024)
        bub_specs.append((bx, by, br))

    dark_rim = np.zeros((n, n), dtype=np.float32)
    spec_bub = np.zeros((n, n), dtype=np.float32)
    inner_glow = np.zeros((n, n), dtype=np.float32)
    for bx, by, br in bub_specs:
        dx = periodic_delta(xx, bx)
        dy = periodic_delta(yy, by)
        d = np.sqrt(dx * dx + dy * dy) / br
        inside = d < 1.0
        dome = np.where(inside, np.sqrt(np.maximum(0.0, 1.0 - d * d)), 0.0)
        bub_h = np.maximum(bub_h, dome * (0.24 + br * 8.0))
        # Dark refracted meniscus rim at lower-right + bright inner caustic at lower-right
        meniscus = np.exp(-((d - 0.90) / 0.10) ** 2) * (0.35 + 0.65 * clamp01((dx + dy) / br * 0.5 + 0.5))
        dark_rim = np.maximum(dark_rim, meniscus * 0.58)
        caust = np.exp(-(((dx - br * 0.24) / (br * 0.42)) ** 2 + ((dy - br * 0.26) / (br * 0.42)) ** 2)) * np.where(inside, 0.28, 0.0)
        inner_glow = np.maximum(inner_glow, caust)
        # Razor-crisp tiny curved specular highlight at upper-left
        sp1 = np.exp(-(((dx + br * 0.30) / (br * 0.18)) ** 2 + ((dy + br * 0.32) / (br * 0.16)) ** 2) * 1.9) * 0.92
        sp2 = np.exp(-(((dx + br * 0.08) / (br * 0.09)) ** 2 + ((dy + br * 0.46) / (br * 0.08)) ** 2) * 2.2) * 0.45
        spec_bub = np.maximum(spec_bub, sp1 + sp2)

    col *= (1.0 - dark_rim[:, :, None])
    col += inner_glow[:, :, None] * np.array([0.85, 0.62, 0.18])[None, None, :]
    col = clamp01(col + spec_bub[:, :, None] * np.array([1.0, 0.97, 0.84])[None, None, :])

    save_png(os.path.join(TEX_DIR, "TEX_Glue_Amber.png"), (col * 255.0 + 0.5).astype(np.uint8))
    save_png(os.path.join(TEX_DIR, "TEX_Glue_Amber_Normal.png"), height_to_normal(h_shaped * 0.82 + bub_h * 0.95, strength=8.5))


# ---------------------------------------------------------------------------
# 4. WATER RIPPLE & OPTICAL CAUSTICS (ZERO VORONOI POLYGONS!)
# ---------------------------------------------------------------------------

def make_water_ripple():
    """Organic optical water caustics computed from Laplacian focusing of smooth periodic waves."""
    n = 512
    rng = np.random.default_rng(6060)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / n

    # Smooth periodic domain warp for liquid refraction feel
    wx, wy = warp_field_periodic(rng, n, amp=0.048, cutoff=2.6)
    ux = xx + wx
    uy = yy + wy

    # Multi-directional periodic swell wave heightfield (integer wavevectors -> 100% seamless!)
    wave_modes = [
        (2, 1, 0.2, 0.28),
        (-1, 2, 1.4, 0.25),
        (3, -2, 2.7, 0.18),
        (1, 3, 0.9, 0.16),
        (-3, -1, 3.8, 0.13),
        (4, 2, 2.1, 0.08),
        (-2, 4, 4.9, 0.07),
    ]
    h_wave = np.zeros((n, n), dtype=np.float32)
    for kx, ky, ph, amp in wave_modes:
        h_wave += amp * np.sin((ux * kx + uy * ky) * 2.0 * math.pi + ph)

    # Secondary warped wave field for luminous interconnected optical caustic web (zero Voronoi polygons!)
    wx2, wy2 = warp_field_periodic(rng, n, amp=0.042, cutoff=3.2)
    ux2 = xx + wx2
    uy2 = yy + wy2
    c1 = np.abs(np.sin((ux2 * 2.0 + uy2 * 1.0) * 2.0 * math.pi + 0.4) + np.sin((ux2 * -1.0 + uy2 * 2.0) * 2.0 * math.pi + 1.6))
    c2 = np.abs(np.cos((ux2 * 1.0 - uy2 * 3.0) * 2.0 * math.pi + 0.9) + np.sin((ux2 * 3.0 + uy2 * 1.0) * 2.0 * math.pi + 2.4))
    # Optical caustics peak softly along bright interference ridges (smooth organic glowing web!)
    web_a = np.exp(-((c1 * 2.2) ** 2))
    web_b = np.exp(-((c2 * 2.6) ** 2)) * 0.68
    fbm_soft = fft_fbm(rng, n, n, octaves=((3.0, 1.0), (6.5, 0.5), (14.0, 0.22)))
    caustics = clamp01((web_a * 0.85 + web_b * 0.65) * (0.62 + 0.48 * fbm_soft))
    caustics = smoothstep(0.18, 0.92, caustics)

    # 2 gentle damped concentric droplet ripple rings (subtle, never bullseye-heavy when tiled!)
    ripples = np.zeros((n, n), dtype=np.float32)
    ripple_centers = [(0.29, 0.36, 16.0, 8.2, 0.48), (0.76, 0.68, 20.0, 9.6, 0.38)]
    for cx, cy, freq, decay, amp in ripple_centers:
        rx = periodic_delta(xx + wx * 0.14, cx)
        ry = periodic_delta(yy + wy * 0.14, cy)
        r = np.sqrt(rx * rx + ry * ry)
        ring = np.sin(r * 2.0 * math.pi * freq) * np.exp(-r * decay) * smoothstep(0.0, 0.032, r)
        ripples += ring * amp

    # Normalize total height cleanly
    h_wave_n = (h_wave / max(1e-5, float(np.std(h_wave)))) * 0.20 + 0.5
    height = clamp01(0.56 * h_wave_n + 0.24 * fbm_soft + 0.20 * (ripples * 0.5 + 0.5))

    # Vibrant translucent cerulean -> luminous cyan-aqua -> crisp shimmering white caustic glints
    c_deep = np.array([0.04, 0.34, 0.56], np.float32)
    c_mid = np.array([0.12, 0.63, 0.84], np.float32)
    c_bright = np.array([0.38, 0.86, 0.96], np.float32)
    c_foam = np.array([0.91, 0.98, 1.00], np.float32)

    col = lerp_col(c_deep, c_mid, smoothstep(0.18, 0.72, height))
    col = lerp_col(col, c_bright, smoothstep(0.58, 0.96, height) * 0.55)
    ripple_glint = clamp01(np.maximum(0.0, ripples) * 0.42)
    col = lerp_col(col, c_foam, clamp01(caustics * 0.62 + ripple_glint))
    alpha = clamp01(0.68 + 0.20 * caustics + 0.08 * ripple_glint)

    rgba = np.concatenate([clamp01(col), alpha[:, :, None]], axis=-1)
    save_png(os.path.join(TEX_DIR, "TEX_Water_Ripple.png"), (rgba * 255.0 + 0.5).astype(np.uint8))
    save_png(os.path.join(TEX_DIR, "TEX_Water_Ripple_Normal.png"), height_to_normal(height + ripples * 0.14 + caustics * 0.08, strength=5.6))


# ---------------------------------------------------------------------------
# 5. BLOOD SPLATTER (512x512 RGBA — organic streaks + glossy meniscus)
# ---------------------------------------------------------------------------

def make_blood_splat():
    """2x supersampled organic glossy crimson splatter with radiating viscous fingers & micro-droplets."""
    ss = 2
    n = 512 * ss
    rng = np.random.default_rng(6661)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    # Center slightly offset right/down (+2%, +1%)? Keep centered to fit existing .meta rects cleanly (x:90..448, y:63..442)
    cx, cy = n * 0.51, n * 0.50
    dx = (xx - cx) / (n * 0.5)
    dy = (yy - cy) / (n * 0.5)
    r = np.sqrt(dx * dx + dy * dy)
    ang = np.arctan2(dy, dx)

    # Organic blobby warped pool contour (ZERO raw overlapping circles!)
    rad_base = (
        0.34
        + 0.055 * np.sin(ang * 3.0 + 0.7)
        + 0.038 * np.cos(ang * 5.0 - 1.1)
        + 0.025 * np.sin(ang * 8.0 + 2.3)
        + 0.015 * np.cos(ang * 13.0 - 0.5)
    )
    # Soft field value > 0 inside puddle
    pool_field = rad_base - r

    # 16 radiating viscous splash fingers tapering naturally to rounded teardrop tips!
    for i in range(16):
        a = (i / 16.0) * 2.0 * math.pi + rng.uniform(-0.18, 0.18)
        ca, sa = math.cos(a), math.sin(a)
        length = rng.uniform(0.36, 0.74)
        w0 = rng.uniform(0.034, 0.072)
        u = dx * ca + dy * sa
        v = -dx * sa + dy * ca
        # Subtle curved whip deflection
        curve = rng.uniform(-0.08, 0.08) * (u * u)
        t = np.clip(u / length, 0.0, 1.0)
        # Taper narrow neck then swell slightly into rounded droplet tip!
        w_t = w0 * ((1.0 - 0.62 * t) + 0.38 * np.exp(-((t - 0.90) / 0.12) ** 2))
        inside_u = (u > 0.10) & (u < length + w_t * 0.4)
        d_finger = w_t - np.abs(v - curve)
        d_tip = (w_t * 0.92) - np.sqrt((u - length) ** 2 + (v - curve) ** 2)
        finger_val = np.where(inside_u, d_finger, -1.0)
        finger_val = np.maximum(finger_val, d_tip)
        pool_field = np.maximum(pool_field, finger_val)

    # Smooth organic field merging via slight smin-like softness + outer droplet satellites
    drop_field = np.full((n, n), -1.0, dtype=np.float32)
    for i in range(72):
        a = rng.uniform(0.0, 2.0 * math.pi)
        dist = rng.uniform(0.38, 0.88) if i < 42 else rng.uniform(0.42, 0.92)
        dr = rng.uniform(0.016, 0.052) if i < 28 else rng.uniform(0.006, 0.020)
        elong = rng.uniform(1.1, 2.1)
        ca, sa = math.cos(a), math.sin(a)
        px = ca * dist
        py = sa * dist
        rx = (dx - px) * ca + (dy - py) * sa
        ry = -(dx - px) * sa + (dy - py) * ca
        d_drop = dr - np.sqrt((rx / elong) ** 2 + ry * ry)
        drop_field = np.maximum(drop_field, d_drop)

    field = np.maximum(pool_field, drop_field)
    # Anti-aliased crisp liquid edge going strictly to 0 before outer border!
    border_kill = np.minimum(np.minimum(xx, n - 1 - xx), np.minimum(yy, n - 1 - yy)) / (n * 0.04)
    alpha = smoothstep(-0.004, 0.005, field) * np.clip(border_kill, 0.0, 1.0)

    # Height profile inside puddle for glossy meniscus lighting (steep rim bead + gentle wavy liquid dome!)
    rim_h = smoothstep(0.0, 0.055, np.maximum(0.0, field))
    meniscus_bead = np.exp(-((field - 0.028) / 0.022) ** 2)
    # Compute smooth liquid normal from rim_h + slight internal ripple
    gy = (np.roll(rim_h, -2, axis=0) - np.roll(rim_h, 2, axis=0)) * 0.25
    gx = (np.roll(rim_h, -2, axis=1) - np.roll(rim_h, 2, axis=1)) * 0.25
    nx, ny, nz = -gx * 16.0, -gy * 16.0, np.ones_like(rim_h)
    inv_n = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz + 1e-8)
    nx *= inv_n; ny *= inv_n; nz *= inv_n

    # Crisp overhead-left key reflection for glossy wet liquid (NO blurry pink airbrush spots!)
    lx, ly, lz = -0.45, -0.52, 0.72
    hx, hy, hz = lx, ly, lz + 1.0
    hnorm = math.sqrt(hx * hx + hy * hy + hz * hz)
    ndh = np.clip((nx * hx + ny * hy + nz * hz) / hnorm, 0.0, 1.0)
    spec_sharp = (ndh ** 42.0) * 0.92 * alpha
    spec_broad = (ndh ** 10.0) * 0.16 * alpha

    # Rich dark coagulated crimson center/edge -> vibrant wet arterial scarlet rim
    center_depth = clamp01(1.0 - r / 0.42) * smoothstep(0.04, 0.18, field)
    c_rim = np.array([0.88, 0.085, 0.10], np.float32)
    c_mid = np.array([0.62, 0.022, 0.036], np.float32)
    c_dark = np.array([0.28, 0.009, 0.018], np.float32)

    col = lerp_col(c_rim, c_mid, smoothstep(0.0, 0.06, field))
    col = lerp_col(col, c_dark, center_depth * 0.78 + meniscus_bead * 0.24)
    col = clamp01(col + spec_broad[:, :, None] * np.array([0.95, 0.30, 0.28])[None, None, :] + spec_sharp[:, :, None] * np.array([1.0, 0.88, 0.86])[None, None, :])

    rgba_hi = np.concatenate([col, alpha[:, :, None]], axis=-1)
    rgba = downsample_box(rgba_hi, ss)
    # Zero 2px border strictly
    rgba[:2, :, 3] = 0.0; rgba[-2:, :, 3] = 0.0; rgba[:, :2, 3] = 0.0; rgba[:, -2:, 3] = 0.0
    save_png(os.path.join(TEX_DIR, "TEX_Blood_Splat.png"), (clamp01(rgba) * 255.0 + 0.5).astype(np.uint8))


# ---------------------------------------------------------------------------
# 6. TV STATIC (256x256 RGB — authentic CRT phosphor scanline noise!)
# ---------------------------------------------------------------------------

def make_tv_static():
    n = 256
    rng = np.random.default_rng(2026)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)

    # Analog RF noise has horizontal temporal correlation (streaky snow, not flat salt/pepper!)
    white = rng.normal(0.0, 1.0, (n, n)).astype(np.float32)
    fx = np.fft.fftfreq(n)[None, :]
    fy = np.fft.fftfreq(n)[:, None]
    streak_filt = np.exp(-0.5 * ((fx / 0.14) ** 2 + (fy / 0.48) ** 2))
    snow = np.real(np.fft.ifft2(np.fft.fft2(white) * streak_filt)).astype(np.float32)
    snow = snow / max(1e-5, float(np.std(snow)))
    # Crisp snow speck overlay
    fine = rng.uniform(-0.22, 0.22, (n, n)).astype(np.float32)
    luma = clamp01(0.46 + snow * 0.28 + fine)

    # Horizontal rolling CRT sync hum bar + subtle interference tear lines
    hum = 0.14 * np.exp(-((np.mod((yy / n) - 0.34, 1.0) - 0.5) / 0.09) ** 2)
    hum2 = 0.08 * np.exp(-((np.mod((yy / n) - 0.80, 1.0) - 0.5) / 0.04) ** 2)
    tear = (rng.random(n) > 0.94).astype(np.float32)[:, None] * rng.uniform(0.18, 0.40, (n, 1)).astype(np.float32)
    luma = clamp01(luma + hum + hum2 + tear)

    # Horizontal dark CRT scanlines (period 3px smooth cosine)
    scan = 0.72 + 0.28 * np.cos(yy * 2.0 * math.pi / 3.0)

    # Faint RGB aperture-grille sub-pixel phosphor shimmer
    phase_x = np.mod(xx, 3.0)
    r_mask = 0.86 + 0.22 * (phase_x < 1.0).astype(np.float32)
    g_mask = 0.86 + 0.22 * ((phase_x >= 1.0) & (phase_x < 2.0)).astype(np.float32)
    b_mask = 0.88 + 0.26 * (phase_x >= 2.0).astype(np.float32)

    # Cool slightly cyan-blue CRT phosphor tone + subtle soft CRT glass vignette band
    u = (xx / (n - 1)) * 2.0 - 1.0
    v = (yy / (n - 1)) * 2.0 - 1.0
    vig = clamp01(1.0 - 0.28 * (u * u * 0.8 + v * v * 0.9))

    rgb = np.stack([
        luma * 0.82 * r_mask * scan * vig,
        luma * 0.93 * g_mask * scan * vig,
        luma * 1.04 * b_mask * scan * vig,
    ], axis=-1)
    save_png(os.path.join(TEX_DIR, "TEX_TV_Static.png"), (clamp01(rgb) * 255.0 + 0.5).astype(np.uint8))


# ---------------------------------------------------------------------------
# 7. X-RAY RIBS (256x256 RGBA — crisp glowing hamster skeleton for #5 Crispy)
# ---------------------------------------------------------------------------

def make_xray_ribs():
    ss = 4
    n = 256 * ss
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    u = (xx - (n - 1) * 0.5) / (n * 0.5)
    v = (yy - (n - 1) * 0.5) / (n * 0.5)

    def ell_sdf(cu, cv, rx, ry):
        return 1.0 - np.sqrt(((u - cu) / rx) ** 2 + ((v - cv) / ry) ** 2)

    def cap_sdf(ax, ay, bx, by, r):
        pax, pay = u - ax, v - ay
        bax, bay = bx - ax, by - ay
        h = np.clip((pax * bax + pay * bay) / (bax * bax + bay * bay + 1e-8), 0.0, 1.0)
        return r - np.sqrt((pax - bax * h) ** 2 + (pay - bay * h) ** 2)

    # Signed-ish soft distance union for smooth sculpted bone ridges!
    bone = np.full((n, n), -1.0, dtype=np.float32)
    def add(d, scale=1.0):
        nonlocal bone
        bone = np.maximum(bone, d * scale)

    # Slight zany electric curve to spine center
    spine_x = lambda y: 0.025 * np.sin((y + 0.15) * 4.2)

    # Chubby-cheeked cute cartoon hamster skull + round ear rims + snout/teeth
    add(ell_sdf(0.0, -0.47, 0.33, 0.24), 0.26)
    add(ell_sdf(-0.20, -0.38, 0.18, 0.13), 0.14)
    add(ell_sdf(0.20, -0.38, 0.18, 0.13), 0.14)
    add(ell_sdf(-0.26, -0.69, 0.105, 0.095), 0.09)
    add(ell_sdf(0.26, -0.69, 0.105, 0.095), 0.09)
    add(ell_sdf(0.0, -0.25, 0.14, 0.065), 0.08)
    # Buck teeth
    add(cap_sdf(-0.036, -0.22, -0.036, -0.145, 0.024))
    add(cap_sdf(0.036, -0.22, 0.036, -0.145, 0.024))

    # Gently curved spine + rounded vertebrae
    for vy_a, vy_b in [(-0.20, -0.02), (-0.02, 0.18), (0.18, 0.38), (0.38, 0.56), (0.56, 0.68)]:
        add(cap_sdf(float(spine_x(vy_a)), vy_a, float(spine_x(vy_b)), vy_b, 0.044))
    for vy in np.linspace(-0.09, 0.56, 7):
        add(ell_sdf(float(spine_x(vy)), float(vy), 0.068, 0.026), 0.04)

    # 5 crisp curved ribcage pairs wrapping front-to-sternum
    for i, ry in enumerate([-0.03, 0.095, 0.22, 0.34, 0.45]):
        cx_s = float(spine_x(ry))
        span = 0.37 - abs(i - 1.5) * 0.046
        for sx in (-1.0, 1.0):
            add(cap_sdf(cx_s, ry, cx_s + sx * span * 0.72, ry - 0.02, 0.034))
            add(cap_sdf(cx_s + sx * span * 0.72, ry - 0.02, cx_s + sx * span * 0.90, ry + 0.048, 0.031))
            add(cap_sdf(cx_s + sx * span * 0.90, ry + 0.048, cx_s + sx * span * 0.50, ry + 0.092, 0.024))

    # Collarbone, zapped splayed arms + tiny fingers, pelvis, legs + splayed toes!
    for sx in (-1.0, 1.0):
        add(cap_sdf(float(spine_x(-0.09)) + sx * 0.04, -0.09, sx * 0.41, -0.01, 0.028))
        add(cap_sdf(sx * 0.41, -0.01, sx * 0.55, 0.14, 0.025))
        for fy, fx_o in [(0.23, 0.08), (0.26, 0.01), (0.24, -0.06)]:
            add(cap_sdf(sx * 0.55, 0.14, sx * (0.55 + fx_o), fy, 0.013))
        add(ell_sdf(float(spine_x(0.62)) + sx * 0.16, 0.63, 0.145, 0.08), 0.08)
        add(cap_sdf(float(spine_x(0.62)) + sx * 0.19, 0.66, sx * 0.27, 0.79, 0.030))
        add(cap_sdf(sx * 0.27, 0.79, sx * 0.24, 0.87, 0.026))
        for tx in (-0.065, 0.0, 0.065):
            add(cap_sdf(sx * 0.24, 0.87, sx * (0.27 + tx), 0.925, 0.012))

    # Cut out expressive wide-eyed sockets, nose cavity, ear hollows, pelvis holes
    cuts = np.maximum.reduce([
        ell_sdf(-0.135, -0.47, 0.098, 0.106) * 0.12,
        ell_sdf(0.135, -0.47, 0.098, 0.106) * 0.12,
        ell_sdf(0.0, -0.34, 0.040, 0.033) * 0.08,
        ell_sdf(-0.26, -0.69, 0.056, 0.048) * 0.08,
        ell_sdf(0.26, -0.69, 0.056, 0.048) * 0.08,
        ell_sdf(float(spine_x(0.62)) - 0.17, 0.63, 0.056, 0.033) * 0.08,
        ell_sdf(float(spine_x(0.62)) + 0.17, 0.63, 0.056, 0.033) * 0.08,
    ])
    final_sdf = np.minimum(bone, -cuts)
    mask_hi = smoothstep(-0.006, 0.006, final_sdf)
    core_hi = smoothstep(0.002, 0.028, final_sdf)

    mask_lo = downsample_box(mask_hi, ss)
    core_lo = downsample_box(core_hi, ss)
    glow_inner = clamp01(fft_blur(mask_lo, 4.5) * 1.45)
    glow_outer = clamp01(fft_blur(mask_lo, 11.0) * 1.05)

    alpha = clamp01(mask_lo + glow_inner * 0.65 + glow_outer * 0.36)
    c_cyan = np.array([0.08, 0.88, 1.00], np.float32)
    c_ice = np.array([0.62, 0.97, 1.00], np.float32)
    c_white = np.array([0.98, 1.00, 1.00], np.float32)
    rgb = lerp_col(c_cyan, c_ice, clamp01(glow_inner * 0.5 + mask_lo * 0.6))
    rgb = lerp_col(rgb, c_white, clamp01(core_lo * 0.92 + mask_lo * 0.18))

    # Strict 0-alpha margin at edges
    margin = 4
    alpha[:margin, :] = 0.0; alpha[-margin:, :] = 0.0; alpha[:, :margin] = 0.0; alpha[:, -margin:] = 0.0
    rgba = np.concatenate([clamp01(rgb), alpha[:, :, None]], axis=-1)
    save_png(os.path.join(TEX_DIR, "TEX_XRay_Ribs.png"), (rgba * 255.0 + 0.5).astype(np.uint8))


# ---------------------------------------------------------------------------
# 8. VFX SPRITES (256x256 RGBA, strict 0 alpha on ALL edges!)
# ---------------------------------------------------------------------------

def _kill_border(rgba, pad=6):
    h, w = rgba.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    dx = np.minimum(xx, w - 1 - xx) / float(pad)
    dy = np.minimum(yy, h - 1 - yy) / float(pad)
    fade = np.clip(np.minimum(dx, dy), 0.0, 1.0)
    rgba[:, :, 3] *= fade
    rgba[:2, :, 3] = 0.0; rgba[-2:, :, 3] = 0.0; rgba[:, :2, 3] = 0.0; rgba[:, -2:, 3] = 0.0
    return rgba


def make_vfx_soft_puff():
    n = 256
    rng = np.random.default_rng(3101)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    u = (xx - (n - 1) * 0.5) / (n * 0.5)
    v = (yy - (n - 1) * 0.5) / (n * 0.5)
    r = np.sqrt(u * u + v * v)

    # Organic layered multi-lobe smoke puff billow (never a boring fuzzy circle!)
    lobes = [
        (0.00, 0.02, 0.34, 0.90),
        (-0.20, -0.06, 0.27, 0.72),
        (0.22, -0.04, 0.26, 0.74),
        (-0.08, -0.22, 0.25, 0.68),
        (0.12, -0.18, 0.23, 0.60),
        (-0.14, 0.18, 0.24, 0.62),
        (0.16, 0.16, 0.25, 0.60),
    ]
    puff = np.zeros((n, n), dtype=np.float32)
    for lx, ly, lr, la in lobes:
        d = np.sqrt((u - lx) ** 2 + (v - ly) ** 2) / lr
        puff = np.maximum(puff, np.exp(-d * d * 2.3) * la)

    wisp = fft_fbm(rng, n, n, octaves=((3.0, 1.0), (6.5, 0.58), (14.0, 0.32), (28.0, 0.14)))
    edge_fade = smoothstep(0.92, 0.36, r)
    alpha = clamp01(puff * (0.68 + 0.62 * wisp) * edge_fade * 1.15)

    # Gentle top-left sunlit volumetric shading so particle puffs look fluffy & dimensional!
    lit = clamp01(0.84 - u * 0.14 - v * 0.20 + (wisp - 0.5) * 0.22)
    rgb = np.stack([lit, lit * 0.995, clamp01(lit * 0.985 + 0.015)], axis=-1)
    rgba = _kill_border(np.concatenate([rgb, alpha[:, :, None]], axis=-1), pad=10)
    save_png(os.path.join(TEX_DIR, "TEX_VFX_SoftPuff.png"), (clamp01(rgba) * 255.0 + 0.5).astype(np.uint8))


def make_vfx_wind_ribbon():
    n = 256
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    u = xx / (n - 1)          # [0..1] left->right
    v = (yy / (n - 1)) * 2.0 - 1.0  # [-1..1]

    # Graceful S-sweeping primary wind ribbon + 2 delicate wispy parallel slipstreams
    taper1 = np.maximum(0.0, np.sin(u * math.pi)) ** 1.25
    wave1 = 0.20 * np.sin(u * math.pi * 2.0 - 0.25)
    w1 = 0.035 + 0.11 * taper1
    r1 = np.exp(-((np.abs(v - wave1) / w1) ** 2) * 2.2) * taper1

    u2 = np.clip((u - 0.08) / 0.84, 0.0, 1.0)
    taper2 = np.maximum(0.0, np.sin(u2 * math.pi)) ** 1.45
    wave2 = -0.32 + 0.14 * np.sin(u * math.pi * 2.5 + 0.9)
    r2 = np.exp(-((np.abs(v - wave2) / (0.025 + 0.06 * taper2)) ** 2) * 2.4) * taper2 * 0.65

    u3 = np.clip((u - 0.14) / 0.78, 0.0, 1.0)
    taper3 = np.maximum(0.0, np.sin(u3 * math.pi)) ** 1.6
    wave3 = 0.36 + 0.12 * np.sin(u * math.pi * 1.8 - 1.2)
    r3 = np.exp(-((np.abs(v - wave3) / (0.020 + 0.045 * taper3)) ** 2) * 2.6) * taper3 * 0.48

    # Soft horizontal end-edge kill
    end_fade = smoothstep(0.02, 0.14, u) * smoothstep(0.98, 0.86, u) * smoothstep(0.98, 0.72, np.abs(v))
    bright = clamp01((r1 + r2 * 0.85 + r3 * 0.75) * 1.12)
    alpha = clamp01(bright * end_fade)
    rgb = np.stack([
        0.84 + 0.16 * bright,
        0.95 + 0.05 * bright,
        np.ones_like(bright),
    ], axis=-1)
    rgba = _kill_border(np.concatenate([rgb, alpha[:, :, None]], axis=-1), pad=8)
    save_png(os.path.join(TEX_DIR, "TEX_VFX_WindRibbon.png"), (clamp01(rgba) * 255.0 + 0.5).astype(np.uint8))


def make_vfx_droplet():
    ss = 2
    n = 256 * ss
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    u = (xx - (n - 1) * 0.5) / (n * 0.38)
    v_norm = (yy - n * 0.09) / (n * 0.82)
    t = np.clip(v_norm, 0.0, 1.0)
    half_w = np.where((v_norm > 0.0) & (v_norm < 1.0), 0.98 * (np.maximum(0.0, np.sin(t * math.pi)) ** 0.58) * (t ** 0.55), 0.0)
    inside = half_w - np.abs(u)
    alpha = np.where((v_norm > 0.0) & (v_norm < 1.0), smoothstep(-0.015, 0.015, inside), 0.0)

    rim = np.clip(inside / np.maximum(0.08, half_w), 0.0, 1.0)
    deep_top = smoothstep(0.65, 0.10, v_norm)
    lower_caustic = np.exp(-(((u - 0.06) / 0.44) ** 2 + ((v_norm - 0.80) / 0.13) ** 2)) * 0.55
    edge_dark = np.exp(-((1.0 - rim) * 5.2) ** 2) * 0.28
    # Razor-crisp curved specular streak + secondary tiny glint dot
    sp_arc = np.exp(-(((u + 0.34 - (v_norm - 0.58) ** 2 * 1.4) / 0.095) ** 2 + ((v_norm - 0.60) / 0.16) ** 2) * 1.8) * 0.96
    sp_dot = np.exp(-(((u + 0.18) / 0.055) ** 2 + ((v_norm - 0.40) / 0.055) ** 2) * 2.2) * 0.82
    spec = clamp01(sp_arc + sp_dot)

    rgb = np.stack([
        0.10 + 0.16 * rim + 0.32 * lower_caustic - 0.08 * deep_top - edge_dark * 0.4 + spec * 0.85,
        0.54 + 0.28 * rim + 0.22 * lower_caustic - 0.12 * deep_top - edge_dark * 0.3 + spec * 0.42,
        0.88 + 0.10 * rim + 0.08 * lower_caustic - edge_dark * 0.10 + spec * 0.12,
    ], axis=-1)
    rgba = downsample_box(np.concatenate([clamp01(rgb), alpha[:, :, None]], axis=-1), ss)
    rgba = _kill_border(rgba, pad=8)
    save_png(os.path.join(TEX_DIR, "TEX_VFX_Droplet.png"), (clamp01(rgba) * 255.0 + 0.5).astype(np.uint8))


def make_vfx_spark():
    ss = 2
    n = 256 * ss
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    u = (xx - (n - 1) * 0.5) / (n * 0.46)
    v = (yy - (n - 1) * 0.5) / (n * 0.46)
    r = np.sqrt(u * u + v * v)

    # Sharp bright 4-point electric star flare + subtle angled diagonal micro-spikes + hot core!
    spike_h = np.exp(-np.abs(v) * (20.0 + 18.0 * np.abs(u))) * np.exp(-np.abs(u) * 2.1)
    spike_v = np.exp(-np.abs(u) * (20.0 + 18.0 * np.abs(v))) * np.exp(-np.abs(v) * 2.1)
    d1 = np.abs(u - v) * 0.7071
    d2 = np.abs(u + v) * 0.7071
    diag = (np.exp(-d1 * 28.0) + np.exp(-d2 * 28.0)) * np.exp(-(r ** 2) * 8.5) * 0.48
    core = np.exp(-(r ** 2) * 22.0) * 1.35
    halo = np.exp(-(r ** 2) * 5.2) * 0.40

    val = clamp01(core + spike_h + spike_v + diag + halo)
    edge_kill = smoothstep(0.96, 0.46, r)
    alpha = clamp01(val * edge_kill)
    hot = clamp01(core * 0.95 + (spike_h + spike_v) * 0.45)
    rgb = np.stack([
        0.92 + 0.08 * hot,
        0.92 + 0.08 * hot,
        0.58 + 0.42 * hot,
    ], axis=-1)
    rgba = downsample_box(np.concatenate([clamp01(rgb), alpha[:, :, None]], axis=-1), ss)
    rgba = _kill_border(rgba, pad=8)
    save_png(os.path.join(TEX_DIR, "TEX_VFX_Spark.png"), (clamp01(rgba) * 255.0 + 0.5).astype(np.uint8))


def make_vfx_dust_mote():
    """128x128 RGBA soft glowing bokeh dust speck for ambient floating air particles."""
    n = 128
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    u = (xx - (n - 1) * 0.5) / (n * 0.46)
    v = (yy - (n - 1) * 0.5) / (n * 0.46)
    r = np.sqrt(u * u + v * v)

    core = np.exp(-(r ** 2) * 28.0) * 0.95
    bokeh_disc = smoothstep(0.56, 0.34, r) * 0.40
    bokeh_ring = np.exp(-((r - 0.44) / 0.11) ** 2) * 0.16
    halo = np.exp(-(r ** 2) * 4.5) * 0.30
    alpha = clamp01((core + bokeh_disc + bokeh_ring + halo) * smoothstep(0.96, 0.62, r))
    rgb = np.stack([
        np.ones_like(r),
        0.95 + 0.05 * core,
        0.84 + 0.16 * core,
    ], axis=-1)
    rgba = _kill_border(np.concatenate([rgb, alpha[:, :, None]], axis=-1), pad=6)
    save_png(os.path.join(TEX_DIR, "TEX_VFX_DustMote.png"), (clamp01(rgba) * 255.0 + 0.5).astype(np.uint8))


# ---------------------------------------------------------------------------
# 9. NEW SHOWROOM & PROP SEAMLESS PBR TEXTURES
# ---------------------------------------------------------------------------

def make_showroom_floor():
    """Polished dark slate-concrete studio floor (512x512 seamless + normal)."""
    n = 512
    rng = np.random.default_rng(7101)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / n

    trowel = fft_fbm(rng, n, n, octaves=((1.8, 1.0), (4.0, 0.62), (9.0, 0.35)))
    agg_mid = fft_fbm(rng, n, n, octaves=((20.0, 1.0), (44.0, 0.6)))
    agg_fine = fft_fbm(rng, n, n, octaves=((75.0, 1.0), (140.0, 0.55)))
    specks_dark = draw_periodic_specks(rng, n, 380, 0.0012, 0.0036)
    specks_pale = draw_periodic_specks(rng, n, 260, 0.0010, 0.0028)
    micro_scuffs = draw_periodic_fibers(rng, n, 110, (14, 48), 0.75, base_angle=0.25, spread=1.4)

    # 2x2 architectural polished concrete expansion panel seams (subtle bevel + slightly different panel pours!)
    panels = 2
    px = xx * panels
    py = yy * panels
    ipx = np.floor(px).astype(np.int32)
    ipy = np.floor(py).astype(np.int32)
    fpx = px - ipx
    fpy = py - ipy
    panel_shift = rng.uniform(-0.025, 0.025, (panels, panels)).astype(np.float32)[ipy, ipx]

    seam_d = np.minimum(np.minimum(fpx, 1.0 - fpx), np.minimum(fpy, 1.0 - fpy))
    seam_groove = 1.0 - smoothstep(0.003, 0.010, seam_d)
    seam_bevel = smoothstep(0.004, 0.024, seam_d)

    # Moody dark slate-concrete (bright enough to clearly separate dark props & cast crisp contact shadows!)
    c_dark = np.array([0.165, 0.180, 0.205], np.float32)
    c_mid = np.array([0.235, 0.252, 0.282], np.float32)
    c_hi = np.array([0.305, 0.322, 0.352], np.float32)
    m = clamp01(0.55 * trowel + 0.27 * agg_mid + 0.18 * agg_fine + panel_shift)
    col = np.where(m[:, :, None] < 0.5, lerp_col(c_dark, c_mid, m / 0.5), lerp_col(c_mid, c_hi, (m - 0.5) / 0.5))

    col -= specks_dark[:, :, None] * 0.048
    col += specks_pale[:, :, None] * 0.042
    col += micro_scuffs[:, :, None] * np.array([0.048, 0.050, 0.052])[None, None, :]
    # Subtle baked bevel rim + recessed dark panel joint AO
    col *= (0.88 + 0.12 * seam_bevel)[:, :, None]
    col = col * (1.0 - seam_groove[:, :, None] * 0.62) + np.array([0.06, 0.065, 0.075])[None, None, :] * (seam_groove[:, :, None] * 0.62)

    height = (
        (trowel - 0.5) * 0.22
        + (agg_mid - 0.5) * 0.16
        + (agg_fine - 0.5) * 0.14
        - seam_groove * 0.72
        + seam_bevel * 0.12
        - micro_scuffs * 0.10
    )
    save_png(os.path.join(TEX_DIR, "TEX_Showroom_Floor.png"), (clamp01(col) * 255.0 + 0.5).astype(np.uint8))
    save_png(os.path.join(TEX_DIR, "TEX_Showroom_Floor_Normal.png"), height_to_normal(height, strength=4.0))


def make_wood_oak():
    """Warm varnished golden-oak woodgrain (512x512 seamless + normal) for traps, stands, plinths."""
    n = 512
    rng = np.random.default_rng(8101)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / n

    # 2 crafted wide oak planks seamlessly joined with slight vertical offset & tone shift
    planks = 2
    pidx = np.floor(yy * planks).astype(np.int32)
    fpy = (yy * planks) - pidx
    plank_seam = 1.0 - smoothstep(0.004, 0.013, np.minimum(fpy, 1.0 - fpy))
    plank_offset = np.where(pidx == 0, 0.0, 0.43)
    plank_tone = np.where(pidx == 0, 0.0, -0.045)

    # Organic calm straight-to-cathedral oak growth rings (realistic varnished furniture planks!)
    wx, wy = warp_field_periodic(rng, n, amp=0.028, cutoff=1.8)
    ring_coord = (
        (yy + plank_offset + wy * 0.48) * 16.0
        + 0.65 * np.sin((xx + plank_offset + wx * 0.35) * 2.0 * math.pi * 1.0)
        + 0.18 * np.sin((xx * 2.0 + wy * 0.8) * 2.0 * math.pi)
    )
    # Soft asymmetric oak earlywood/latewood ring profile
    ph = np.mod(ring_coord, 1.0)
    rings = smoothstep(0.0, 0.72, ph) * (1.0 - smoothstep(0.76, 1.0, ph) * 0.78)
    rings = 1.0 - rings

    # Fine longitudinal open oak pores & delicate pale medullary ray flecks!
    pores = fft_bandpass(rng, n, n, fx_sigma=6.0, fy_sigma=170.0, hp_frac=0.28)
    pores_mask = smoothstep(0.75, 2.3, -pores)
    grain_fib = fft_bandpass(rng, n, n, fx_sigma=10.0, fy_sigma=185.0)
    grain_fib = clamp01(grain_fib * 0.18 + 0.5)
    rays = fft_bandpass(rng, n, n, fx_sigma=42.0, fy_sigma=22.0)
    rays_mask = smoothstep(1.3, 2.6, rays) * 0.14

    # Subtle oak wood tone mottling
    mottle = fft_fbm(rng, n, n, octaves=((2.5, 1.0), (6.0, 0.45)))

    c_dark = np.array([0.36, 0.20, 0.09], np.float32)
    c_mid = np.array([0.62, 0.39, 0.19], np.float32)
    c_light = np.array([0.78, 0.56, 0.31], np.float32)

    t = clamp01(0.50 * (1.0 - rings) + 0.28 * grain_fib + 0.22 * mottle + plank_tone)
    col = np.where(t[:, :, None] < 0.52, lerp_col(c_dark, c_mid, t / 0.52), lerp_col(c_mid, c_light, (t - 0.52) / 0.48))
    col *= (1.0 - pores_mask[:, :, None] * 0.34)
    col += rays_mask[:, :, None] * np.array([0.24, 0.18, 0.10])[None, None, :]
    # Subtle bevel darkening at horizontal plank seam
    col = col * (1.0 - plank_seam[:, :, None] * 0.65) + np.array([0.14, 0.075, 0.035])[None, None, :] * (plank_seam[:, :, None] * 0.65)

    height = (
        (1.0 - rings) * 0.24
        + (grain_fib - 0.5) * 0.18
        - pores_mask * 0.36
        - plank_seam * 0.68
    )
    save_png(os.path.join(TEX_DIR, "TEX_Wood_Oak.png"), (clamp01(col) * 255.0 + 0.5).astype(np.uint8))
    save_png(os.path.join(TEX_DIR, "TEX_Wood_Oak_Normal.png"), height_to_normal(height, strength=3.8))


def make_brushed_metal():
    """Fine horizontally brushed stainless steel (512x512 seamless + normal) — neutral tintable silver."""
    n = 512
    rng = np.random.default_rng(9101)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / n

    # Dense ultra-fine machined horizontal brush hairlines + subtle sheet sheen gradient
    brush_fine = fft_bandpass(rng, n, n, fx_sigma=2.2, fy_sigma=245.0, hp_frac=0.14)
    brush_micro = fft_bandpass(rng, n, n, fx_sigma=7.5, fy_sigma=255.0, hp_frac=0.20)
    roll_band = 0.5 + 0.5 * np.sin((yy * 2.0 + 0.3) * 2.0 * math.pi)
    patina = fft_fbm(rng, n, n, octaves=((2.0, 1.0), (5.0, 0.45)))
    scratches = draw_periodic_fibers(rng, n, 70, (16, 62), 0.65, base_angle=0.02, spread=0.22)

    # Silky neutral slightly cool stainless steel (cleanly tintable to brass/copper/gunmetal in URP!)
    val = clamp01(0.64 + brush_fine * 0.036 + brush_micro * 0.028 + (roll_band - 0.5) * 0.065 + (patina - 0.5) * 0.065)
    rgb = np.stack([val * 0.96, val * 0.985, val * 1.02], axis=-1)
    rgb += scratches[:, :, None] * np.array([0.055, 0.056, 0.060])[None, None, :]

    height = brush_fine * 0.20 + brush_micro * 0.15 + scratches * 0.18
    save_png(os.path.join(TEX_DIR, "TEX_Brushed_Metal.png"), (clamp01(rgb) * 255.0 + 0.5).astype(np.uint8))
    save_png(os.path.join(TEX_DIR, "TEX_Brushed_Metal_Normal.png"), height_to_normal(height, strength=2.4))


# ---------------------------------------------------------------------------
# 10. HERO PIP HAMSTER TEXTURE (512x512 RGB — preserves EXACT 2x2 UV quadrants!)
# ---------------------------------------------------------------------------

def _point_in_poly_mask(u_grid, v_grid, poly):
    inside = np.zeros(u_grid.shape, dtype=bool)
    n = len(poly)
    for i in range(n):
        x1, y1 = poly[i]
        x2, y2 = poly[(i + 1) % n]
        cond = ((y1 > v_grid) != (y2 > v_grid)) & (
            u_grid < (x2 - x1) * (v_grid - y1) / ((y2 - y1) + 1e-12) + x1
        )
        inside ^= cond
    return inside


def make_hamster_pip():
    """512x512 stylized-realistic plush Syrian hamster fur atlas matching @models UV layout:
      - TL [0.02..0.48, 0.52..0.98]: Plush warm cream fur (belly/muzzle/cheeks/saddle/paws), vertical strokes
      - TR [0.52..0.98, 0.52..0.98]: Rich golden-orange Syrian coat fur, vertical strokes + warm variation
      - BL [0.02..0.48, 0.02..0.48]: Soft rosy pink (inner ears, nose, toe pads)
      - BR [0.52..0.98, 0.02..0.48]: Deep glossy espresso-black eye filling entire BR quadrant with
                                     catchlight at (u=0.68, v=0.33) & secondary glint at (u=0.81, v=0.18).
    """
    n = 512
    q = n // 2
    out = np.zeros((n, n, 3), dtype=np.float32)
    yy, xx = np.mgrid[0:q, 0:q].astype(np.float32)
    u = xx / q
    v = yy / q

    def soft_border(tile, pad=10):
        edge_col = tile[14:q - 14, 14:q - 14].mean(axis=(0, 1))
        d = np.minimum(np.minimum(xx, q - 1 - xx), np.minimum(yy, q - 1 - yy))
        t = smoothstep(1.0, float(pad), d)
        return tile * t[:, :, None] + edge_col[None, None, :] * (1.0 - t[:, :, None])

    def vertical_fur(seed, angle_rad=0.06):
        r = np.random.default_rng(seed)
        # Vertical directional fur tufts (high fx_sigma, low fy_sigma -> streaks running top-to-bottom)
        tuft = fft_bandpass(r, q, q, fx_sigma=16.0, fy_sigma=4.2, angle=angle_rad, hp_frac=0.15)
        fine = fft_bandpass(r, q, q, fx_sigma=62.0, fy_sigma=11.0, angle=angle_rad, hp_frac=0.12)
        micro = fft_bandpass(r, q, q, fx_sigma=118.0, fy_sigma=22.0, angle=angle_rad)
        soft = fft_fbm(r, q, q, octaves=((2.5, 1.0), (5.5, 0.45)))
        strands = draw_periodic_fibers(r, q, 620, (10, 26), 0.9, base_angle=math.pi * 0.5 + angle_rad, spread=0.18)
        return clamp01(0.50 + tuft * 0.12 + fine * 0.14 + micro * 0.08 + (soft - 0.5) * 0.24 + (strands - 0.16) * 0.22)

    # 1. TOP-LEFT: Soft warm cream belly, muzzle, cheeks, saddle, paws
    fc = vertical_fur(1011, 0.05)
    tl = np.where(
        fc[:, :, None] < 0.52,
        lerp_col(np.array([0.83, 0.76, 0.68], np.float32), np.array([0.94, 0.90, 0.84], np.float32), fc / 0.52),
        lerp_col(np.array([0.94, 0.90, 0.84], np.float32), np.array([0.99, 0.97, 0.94], np.float32), (fc - 0.52) / 0.48),
    )
    out[:q, :q] = soft_border(tl, 10)

    # 2. TOP-RIGHT: Warm golden-orange Syrian hamster coat (rich cinnamon base -> golden mid -> sunlit tips)
    fg = vertical_fur(2022, -0.05)
    c_deep = np.array([0.59, 0.30, 0.095], np.float32)
    c_mid = np.array([0.85, 0.51, 0.175], np.float32)
    c_tip = np.array([0.97, 0.74, 0.36], np.float32)
    tr = np.where(
        fg[:, :, None] < 0.50,
        lerp_col(c_deep, c_mid, fg / 0.50),
        lerp_col(c_mid, c_tip, (fg - 0.50) / 0.50),
    )
    out[:q, q:] = soft_border(tr, 10)

    # 3. BOTTOM-LEFT: Velvety soft rosy pink (inner ears, nose, toe pads)
    r_p = np.random.default_rng(3033)
    soft_p = fft_fbm(r_p, q, q, octaves=((2.5, 1.0), (5.5, 0.45), (12.0, 0.22)))
    peach_fine = fft_fbm(r_p, q, q, octaves=((36.0, 1.0), (72.0, 0.5)))
    dist_c = np.sqrt((u - 0.5) ** 2 + (v - 0.5) ** 2)
    blush = clamp01(1.0 - dist_c * 1.45) * 0.35
    bl = lerp_col(np.array([0.86, 0.54, 0.46], np.float32), np.array([0.98, 0.75, 0.68], np.float32), clamp01(soft_p * 0.68 + peach_fine * 0.16 + blush))
    out[q:, :q] = soft_border(bl, 10)

    # 4. BOTTOM-RIGHT: Rich deep espresso-black glossy eye filling ENTIRE quadrant!
    # Blender UV coords for each pixel in BR quadrant: u in [0.5..1.0], v in [0.5..0.0]
    u_full = 0.5 + (xx + 0.5) / n
    v_full = 0.5 - (yy + 0.5) / n

    eye_dark = np.array([0.032, 0.020, 0.016], np.float32)
    eye_iris = np.array([0.135, 0.075, 0.048], np.float32)
    eye_rim = np.array([0.015, 0.010, 0.008], np.float32)

    # Subtle glossy spherical dome warmth centered at (0.75, 0.25) darkening to pure espresso at borders
    dr = np.sqrt((u_full - 0.75) ** 2 + (v_full - 0.25) ** 2) / 0.22
    iris_band = np.exp(-((dr - 0.46) / 0.26) ** 2) * 0.62
    br = lerp_col(eye_dark, eye_iris, iris_band)
    # Dark glossy lower-outer falloff + subtle lower bounce reflection arc
    lower_bounce = np.exp(-(((u_full - 0.78) / 0.11) ** 2 + ((v_full - 0.14) / 0.055) ** 2)) * 0.28
    br += lower_bounce[:, :, None] * np.array([0.28, 0.20, 0.16])[None, None, :]
    border_fade = smoothstep(0.015, 0.055, np.minimum(np.minimum(u_full - 0.5, 1.0 - u_full), np.minimum(v_full, 0.5 - v_full)))
    br = lerp_col(eye_rim, br, border_fade)

    # Primary crisp glossy catchlight centered at (u=0.68, v=0.33), soft tilted oval
    dx1 = (u_full - 0.68)
    dy1 = (v_full - 0.33)
    ca, sa = math.cos(0.32), math.sin(0.32)
    rx1 = (dx1 * ca + dy1 * sa) / 0.036
    ry1 = (-dx1 * sa + dy1 * ca) / 0.044
    d1 = np.sqrt(rx1 * rx1 + ry1 * ry1)
    glint1 = smoothstep(1.08, 0.72, d1) * 0.99 + np.exp(-d1 * d1 * 1.4) * 0.22

    # Tiny crisp secondary glint at (u=0.81, v=0.18)
    d2 = np.sqrt(((u_full - 0.81) / 0.020) ** 2 + ((v_full - 0.18) / 0.020) ** 2)
    glint2 = smoothstep(1.05, 0.62, d2) * 0.92 + np.exp(-d2 * d2 * 1.6) * 0.18

    glint = clamp01(np.maximum(glint1, glint2)) * border_fade
    br = lerp_col(br, np.array([0.98, 0.99, 1.0], np.float32), glint)
    out[q:, q:] = clamp01(br)

    save_png(PIP_TEX_PATH, (clamp01(out) * 255.0 + 0.5).astype(np.uint8))


def main():
    make_cardboard_dry()
    make_cardboard_wet()
    make_cardboard_reinforced()
    make_kitchen_tile()
    make_glue_amber()
    make_water_ripple()
    make_blood_splat()
    make_tv_static()
    make_xray_ribs()
    make_vfx_soft_puff()
    make_vfx_wind_ribbon()
    make_vfx_droplet()
    make_vfx_spark()
    make_vfx_dust_mote()
    make_showroom_floor()
    make_wood_oak()
    make_brushed_metal()
    make_hamster_pip()
    print("[PBR] ALL 25 textures generated successfully!")


if __name__ == "__main__":
    main()

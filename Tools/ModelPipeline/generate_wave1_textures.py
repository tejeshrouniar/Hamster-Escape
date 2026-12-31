"""Generate upgraded Pip hamster texture, transparent VFX textures, and puzzle/death textures
for Wave 1A using Blender's bundled Python + numpy.

Outputs:
  - Assets/_Project/Art/Characters/Hamster/Textures/TEX_Hamster_Pip.png (256x256 RGB, preserving exact 2x2 UV palette quadrants!)
  - Assets/_Project/Art/Textures/SqueakOut/TEX_VFX_SoftPuff.png (128x128 RGBA)
  - Assets/_Project/Art/Textures/SqueakOut/TEX_VFX_WindRibbon.png (256x64 RGBA)
  - Assets/_Project/Art/Textures/SqueakOut/TEX_VFX_Droplet.png (64x64 RGBA)
  - Assets/_Project/Art/Textures/SqueakOut/TEX_VFX_Spark.png (64x64 RGBA)
  - Assets/_Project/Art/Textures/SqueakOut/TEX_Glue_Amber.png (512x512 RGB seamless)
  - Assets/_Project/Art/Textures/SqueakOut/TEX_Glue_Amber_Normal.png (512x512 RGB seamless tangent-space normal)
  - Assets/_Project/Art/Textures/SqueakOut/TEX_Water_Ripple.png (256x256 RGBA seamless)
  - Assets/_Project/Art/Textures/SqueakOut/TEX_Water_Ripple_Normal.png (256x256 RGB seamless tangent-space normal)
  - Assets/_Project/Art/Textures/SqueakOut/TEX_XRay_Ribs.png (256x256 RGBA)
  - Tools/ModelPipeline/previews/pip_texture_comparison.png (before/after texture comparison)
  - Tools/ModelPipeline/previews/wave1_textures_sheet.png (overview grid of all new textures over dark slate!)
"""
import math
import os
import struct
import zlib
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
TEX_DIR = os.path.join(ROOT, "Assets/_Project/Art/Textures/SqueakOut")
PIP_TEX_PATH = os.path.join(ROOT, "Assets/_Project/Art/Characters/Hamster/Textures/TEX_Hamster_Pip.png")
PREV_DIR = os.path.join(ROOT, "Tools/ModelPipeline/previews")
os.makedirs(TEX_DIR, exist_ok=True)
os.makedirs(PREV_DIR, exist_ok=True)


def save_png(path, img_uint8):
    h, w, c = img_uint8.shape
    color_type = 6 if c == 4 else 2
    raw = b"".join(b"\x00" + img_uint8[y].tobytes() for y in range(h))

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    ihdr = struct.pack(">IIBBBBB", w, h, 8, color_type, 0, 0, 0)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", zlib.compress(raw, 6)) + chunk(b"IEND", b"")
    with open(path, "wb") as f:
        f.write(png)
    print(f"[Tex] Saved {os.path.relpath(path, ROOT)} ({w}x{h} {'RGBA' if c == 4 else 'RGB'})")


def downsample_box(img, factor):
    h, w, c = img.shape
    return img.reshape(h // factor, factor, w // factor, factor, c).mean(axis=(1, 3))


def height_to_normal(height, strength=5.0):
    gy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * 0.5
    gx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * 0.5
    # OpenGL tangent-space normal convention (+Y up = PNG row decreasing) matching Unity flipGreenChannel=0
    nx, ny, nz = -gx * strength, gy * strength, np.ones_like(height)
    inv_len = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz + 1e-8)
    rgb = np.stack([(nx * inv_len * 0.5 + 0.5), (ny * inv_len * 0.5 + 0.5), (nz * inv_len * 0.5 + 0.5)], axis=-1)
    return (np.clip(rgb, 0, 1) * 255).astype(np.uint8)


def tileable_fft_fbm(rng, h, w, octaves=((3.0, 1.0), (6.0, 0.5), (12.0, 0.28), (24.0, 0.14))):
    """Truly isotropic, seamless periodic FBM noise via FFT Gaussian-band filtering.
    Completely eliminates diagonal sine/cosine diamond grids!"""
    fy = np.fft.fftfreq(h) * h
    fx = np.fft.fftfreq(w) * w
    freq_r2 = fy[:, None] ** 2 + fx[None, :] ** 2
    acc = np.zeros((h, w), dtype=np.float32)
    wsum = 0.0
    for cutoff, amp in octaves:
        white = rng.normal(0.0, 1.0, (h, w)).astype(np.float32)
        filt = np.exp(-freq_r2 / (2.0 * (cutoff ** 2)))
        filt[0, 0] = 0.0
        layer = np.real(np.fft.ifft2(np.fft.fft2(white) * filt)).astype(np.float32)
        std = float(np.std(layer))
        if std > 1e-6:
            layer /= std
        acc += layer * amp
        wsum += amp
    acc /= max(1e-6, wsum)
    # Normalize smoothly into [0, 1] using soft clamp around ±2.3 sigma
    return np.clip(acc * 0.24 + 0.5, 0.0, 1.0)


def tileable_voronoi_warped(rng, n, num_pts=22, warp_amp=0.055, warp_freq=3.5):
    """Wrap-around toroidal Voronoi F1 and smooth F2-F1 cellular distances with organic FFT domain warp."""
    pts_x = rng.uniform(0.0, 1.0, num_pts)
    pts_y = rng.uniform(0.0, 1.0, num_pts)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / n
    wx = (tileable_fft_fbm(rng, n, n, octaves=((warp_freq, 1.0), (warp_freq * 2.0, 0.4))) - 0.5) * 2.0 * warp_amp
    wy = (tileable_fft_fbm(rng, n, n, octaves=((warp_freq, 1.0), (warp_freq * 2.0, 0.4))) - 0.5) * 2.0 * warp_amp
    xw = np.mod(xx + wx, 1.0)
    yw = np.mod(yy + wy, 1.0)

    f1 = np.full((n, n), 10.0, dtype=np.float32)
    f2 = np.full((n, n), 10.0, dtype=np.float32)
    for px, py in zip(pts_x, pts_y):
        dx = np.abs(xw - px)
        dx = np.minimum(dx, 1.0 - dx)
        dy = np.abs(yw - py)
        dy = np.minimum(dy, 1.0 - dy)
        d = np.sqrt(dx * dx + dy * dy)
        closer = d < f1
        f2 = np.where(closer, f1, np.minimum(f2, d))
        f1 = np.where(closer, d, f1)
    return f1, f2 - f1


def point_in_poly_mask(u_grid, v_grid, poly):
    """Vectorized even-odd point-in-polygon mask for UV polygon highlighting."""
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
    """Upgrade TEX_Hamster_Pip.png from 32x32 flat 4-color block to 256x256 plush stylized fur atlas.
    Preserves EXACT 2x2 UV quadrant mapping verified against SM_Hamster_Pip_Forward.fbx:
      - PNG Top-Left     (v>=0.5, u<0.5): Cream/white belly, muzzle, paws (#E7DBD2 base)
      - PNG Top-Right    (v>=0.5, u>=0.5): Warm golden-amber fur (#C4823D base)
      - PNG Bottom-Left  (v<0.5, u<0.5): Rosy peach/pink inner ear, nose, toes (#F2B891 base)
      - PNG Bottom-Right (v<0.5, u>=0.5): Glossy dark espresso eyes (#1B130E base)
    Visible front/outer eye faces in SM_Hamster_Pip_Forward.fbx (Blender V=0 bottom, V=1 top):
      - poly 120 (R front, nrm -Y): [(0.5965, 0.052), (0.6280, 0.0605), (0.6094, 0.1553), (0.5780, 0.1468)]
      - poly 124 (R outer, nrm +X-Y): [(0.5780, 0.2604), (0.6608, 0.2604), (0.6722, 0.3552), (0.5894, 0.3552)]
      - poly 126 (L front, nrm -Y): [(0.7145, 0.052), (0.7330, 0.1468), (0.7015, 0.1553), (0.6830, 0.0605)]
      - poly 130 (L outer, nrm -X-Y): [(0.8659, 0.2604), (0.8545, 0.3552), (0.7717, 0.3552), (0.7831, 0.2604)]
    """
    n = 256
    q = n // 2
    rng = np.random.default_rng(777)
    out = np.zeros((n, n, 3), dtype=np.float32)

    yy, xx = np.mgrid[0:q, 0:q].astype(np.float32)
    u = xx / q
    v = yy / q

    def soft_clamp_border(tile, mean_blend_px=3):
        """Seamless wrap guard matching quadrant average on outermost 2px so no square frame shows."""
        edge_col = tile[4:q - 4, 4:q - 4].mean(axis=(0, 1))
        dist_edge = np.minimum(np.minimum(xx, q - 1 - xx), np.minimum(yy, q - 1 - yy))
        t = np.clip((dist_edge - 0.5) / float(mean_blend_px), 0.0, 1.0)
        return tile * t[:, :, None] + edge_col[None, None, :] * (1.0 - t[:, :, None])

    def fur_strokes(seed, angle_rad=0.20):
        r = np.random.default_rng(seed)
        raw = r.normal(0.0, 1.0, (q, q)).astype(np.float32)
        fy = np.fft.fftfreq(q)[:, None]
        fx = np.fft.fftfreq(q)[None, :]
        ca, sa = math.cos(angle_rad), math.sin(angle_rad)
        fxr = fx * ca - fy * sa
        fyr = fx * sa + fy * ca
        filt = np.exp(-((fxr * 13.0) ** 2 + (fyr * 42.0) ** 2))
        fine = np.real(np.fft.ifft2(np.fft.fft2(raw) * filt)).astype(np.float32)
        fine = np.clip((fine / max(1e-6, float(np.std(fine)))) * 0.24 + 0.5, 0.0, 1.0)
        soft = tileable_fft_fbm(r, q, q, octaves=((2.2, 1.0), (5.0, 0.45)))
        return np.clip(0.50 + (fine - 0.5) * 0.62 + (soft - 0.5) * 0.36, 0.0, 1.0)

    # 1. TOP-LEFT (PNG rows 0..127, cols 0..127): Soft plush cream belly / muzzle / paws
    fur_c = fur_strokes(101, 0.12)
    cream_dark = np.array([0.85, 0.78, 0.71])
    cream_light = np.array([0.97, 0.94, 0.89])
    tl = cream_dark[None, None, :] + (cream_light - cream_dark)[None, None, :] * fur_c[:, :, None]
    out[:q, :q] = soft_clamp_border(tl, 3)

    # 2. TOP-RIGHT (PNG rows 0..127, cols 128..255): Warm golden-amber Syrian hamster fur!
    fur_g = fur_strokes(202, -0.15)
    fur_deep = np.array([0.64, 0.35, 0.12])
    fur_mid = np.array([0.86, 0.55, 0.22])
    fur_tip = np.array([0.96, 0.73, 0.38])
    t = fur_g[:, :, None]
    tr = np.where(
        t < 0.52,
        fur_deep[None, None, :] + (fur_mid - fur_deep)[None, None, :] * (t / 0.52),
        fur_mid[None, None, :] + (fur_tip - fur_mid)[None, None, :] * ((t - 0.52) / 0.48),
    )
    out[:q, q:] = soft_clamp_border(tr, 3)

    # 3. BOTTOM-LEFT (PNG rows 128..255, cols 0..127): Smooth velvety rosy peach inner ear / nose / toes
    soft_p = tileable_fft_fbm(rng, q, q, octaves=((2.0, 1.0), (4.5, 0.45), (9.0, 0.2)))
    peach_edge = np.array([0.91, 0.63, 0.52])
    peach_rosy = np.array([0.98, 0.78, 0.69])
    bl = peach_edge[None, None, :] + (peach_rosy - peach_edge)[None, None, :] * soft_p[:, :, None]
    out[q:, :q] = soft_clamp_border(bl, 3)

    # 4. BOTTOM-RIGHT (PNG rows 128..255, cols 128..255): Glossy dark espresso eyes with exact catchlights on FRONT/OUTER faces!
    eye_base = np.array([0.06, 0.04, 0.032])
    eye_warm = np.array([0.15, 0.10, 0.08])
    u_full = 0.5 + (xx + 0.5) / n   # [0.5 .. 1.0]
    v_full = 0.5 - (yy + 0.5) / n   # [0.5 .. 0.0] (Blender V=0 is bottom row!)

    sheen = np.sin(u * math.pi) * np.sin(v * math.pi)
    br = eye_base[None, None, :] + (eye_warm - eye_base)[None, None, :] * (sheen[:, :, None] * 0.28)

    # Exact visible front & outer-front eye quads from SM_Hamster_Pip_Forward.fbx!
    # Paint crisp cartoon white specular catchlight inside the upper corner of each visible quad (clamped strictly inside polygon).
    visible_eye_quads = [
        # (poly, glint_offset_frac_u, glint_offset_frac_v, radius_u, radius_v, intensity)
        # Main crisp upper-left catchlight on front eye quads (120, 126) + subtle tiny lower sparkle on outer quads (124, 130)
        ([(0.5965, 0.052), (0.6280, 0.0605), (0.6094, 0.1553), (0.5780, 0.1468)], 0.58, 0.72, 0.0092, 0.0170, 0.98),  # poly 120 R-front (main)
        ([(0.5780, 0.2604), (0.6608, 0.2604), (0.6722, 0.3552), (0.5894, 0.3552)], 0.26, 0.28, 0.0070, 0.0095, 0.62),  # poly 124 R-outer (secondary)
        ([(0.7145, 0.052), (0.7330, 0.1468), (0.7015, 0.1553), (0.6830, 0.0605)], 0.52, 0.72, 0.0092, 0.0170, 0.98),  # poly 126 L-front (main)
        ([(0.8659, 0.2604), (0.8545, 0.3552), (0.7717, 0.3552), (0.7831, 0.2604)], 0.74, 0.28, 0.0070, 0.0095, 0.62),  # poly 130 L-outer (secondary)
    ]
    glint = np.zeros((q, q), dtype=np.float32)
    for poly, fu, fv, ru, rv, gs in visible_eye_quads:
        mask = point_in_poly_mask(u_full, v_full, poly)
        us = [p[0] for p in poly]
        vs = [p[1] for p in poly]
        gu = min(us) + (max(us) - min(us)) * fu
        gv = min(vs) + (max(vs) - min(vs)) * fv
        d2 = ((u_full - gu) / ru) ** 2 + ((v_full - gv) / rv) ** 2
        dot = np.exp(-d2 * 1.45) * gs
        # Crisp bright dot clipped strictly inside this visible eye face!
        dot = np.where(d2 < 0.72, np.maximum(dot, gs), dot)
        glint = np.maximum(glint, np.where(mask, dot, 0.0))

    br = br * (1.0 - glint[:, :, None]) + np.array([0.97, 0.98, 1.0])[None, None, :] * glint[:, :, None]
    out[q:, q:] = np.clip(br, 0.0, 1.0)
    # Safe 2px solid dark border on quadrant seams
    out[q:q + 2, q:] = eye_base
    out[q:, q:q + 2] = eye_base

    out_u8 = (np.clip(out, 0, 1) * 255).astype(np.uint8)
    save_png(PIP_TEX_PATH, out_u8)

    # Save side-by-side comparison preview (old 32x32 flat quadrants vs upgraded 256x256!)
    comp = np.full((300, 560, 3), [34, 38, 46], dtype=np.uint8)
    old_block = np.zeros((256, 256, 3), dtype=np.uint8)
    old_block[:128, :128] = [231, 219, 210]
    old_block[:128, 128:] = [196, 130, 61]
    old_block[128:, :128] = [242, 184, 145]
    old_block[128:, 128:] = [27, 19, 14]
    comp[22:278, 16:272] = old_block
    comp[22:278, 288:544] = out_u8
    save_png(os.path.join(PREV_DIR, "pip_texture_comparison.png"), comp)
    return out_u8


def make_vfx_soft_puff():
    n = 128
    rng = np.random.default_rng(31)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    cx, cy = (n - 1) * 0.5, (n - 1) * 0.5
    r = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2) / (n * 0.45)
    cloud = tileable_fft_fbm(rng, n, n, octaves=((2.5, 1.0), (5.5, 0.5), (11.0, 0.25)))
    gauss = np.exp(-(r ** 2) * 2.4)
    edge_kill = np.clip(1.0 - r, 0.0, 1.0) ** 1.5
    alpha = np.clip(gauss * edge_kill * (0.76 + 0.44 * cloud) * 1.18, 0.0, 1.0)
    alpha[:2, :] = 0; alpha[-2:, :] = 0; alpha[:, :2] = 0; alpha[:, -2:] = 0
    rgb = np.full((n, n, 3), 1.0, dtype=np.float32)
    shade = np.clip(0.86 + 0.14 * (1.0 - r) + 0.09 * (cloud - 0.5), 0.78, 1.0)
    rgb *= shade[:, :, None]
    rgba = np.concatenate([rgb, alpha[:, :, None]], axis=-1)
    arr = (np.clip(rgba, 0, 1) * 255).astype(np.uint8)
    save_png(os.path.join(TEX_DIR, "TEX_VFX_SoftPuff.png"), arr)
    return arr


def make_vfx_wind_ribbon():
    w, h = 256, 64
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / (w - 1)
    v = (yy / (h - 1)) * 2.0 - 1.0
    # Primary sleek sinusoidal airflow ribbon + delicate parallel trailing wisp!
    taper = np.maximum(0.0, np.sin(u * math.pi)) ** 1.3
    wave1 = 0.16 * np.sin(u * math.pi * 2.0)
    d1 = np.abs(v - wave1)
    w1 = 0.11 + 0.28 * taper
    core1 = np.exp(-((d1 / np.maximum(0.04, w1 * 0.52)) ** 2) * 2.4) * taper

    taper2 = np.maximum(0.0, np.sin(np.clip((u - 0.12) / 0.80, 0.0, 1.0) * math.pi)) ** 1.5
    wave2 = -0.34 + 0.10 * np.sin(u * math.pi * 2.6 + 1.0)
    d2 = np.abs(v - wave2)
    core2 = np.exp(-((d2 / 0.10) ** 2) * 2.2) * taper2 * 0.58

    alpha = np.clip((core1 + core2) * 1.12, 0.0, 1.0)
    alpha[:2, :] = 0; alpha[-2:, :] = 0; alpha[:, :3] = 0; alpha[:, -3:] = 0
    bright = np.clip(core1 + core2, 0.0, 1.0)
    rgb = np.stack([
        0.86 + 0.14 * bright,
        0.95 + 0.05 * bright,
        np.ones_like(bright),
    ], axis=-1)
    rgba = np.concatenate([rgb, alpha[:, :, None]], axis=-1)
    arr = (np.clip(rgba, 0, 1) * 255).astype(np.uint8)
    save_png(os.path.join(TEX_DIR, "TEX_VFX_WindRibbon.png"), arr)
    return arr


def make_vfx_droplet():
    """4x supersampled (256x256 -> 64x64) glossy teardrop with silky antialiased edges."""
    ss = 4
    n = 64 * ss
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    u = (xx - (n - 1) * 0.5) / (n * 0.42)
    v_norm = (yy - n * 0.10) / (n * 0.80)
    t = np.clip(v_norm, 0.0, 1.0)
    half_w = np.where((v_norm > 0.0) & (v_norm < 1.0), 1.04 * (np.maximum(0.0, np.sin(t * math.pi)) ** 0.58) * (t ** 0.52), 0.0)
    inside = half_w - np.abs(u)
    alpha = np.clip(inside * 26.0 + 0.5, 0.0, 1.0)
    alpha = np.where((v_norm > 0.0) & (v_norm < 1.0), alpha, 0.0)

    # Rich sky-cyan -> deep aqua body gradient + crisp curved specular highlight crescent
    rim = np.clip(inside / np.maximum(0.10, half_w), 0.0, 1.0)
    edge_dark = np.exp(-((1.0 - rim) * 5.0) ** 2) * 0.18
    spec_main = np.exp(-(((u + 0.28) / 0.14) ** 2 + ((v_norm - 0.61) / 0.13) ** 2) * 1.4) * 0.95
    spec_dot = np.exp(-(((u + 0.14) / 0.07) ** 2 + ((v_norm - 0.43) / 0.06) ** 2) * 1.8) * 0.65
    spec = np.clip(spec_main + spec_dot, 0.0, 1.0)
    # Soft bottom inner caustic glow
    caust = np.exp(-((u - 0.08) / 0.42) ** 2 - ((v_norm - 0.82) / 0.14) ** 2) * 0.34
    rgb = np.stack([
        0.16 + 0.30 * rim + 0.22 * caust + spec * 0.78 - edge_dark * 0.5,
        0.64 + 0.24 * rim + 0.18 * caust + spec * 0.34 - edge_dark * 0.4,
        0.92 + 0.08 * rim + 0.08 * caust - edge_dark * 0.15,
    ], axis=-1)
    rgba_hi = np.concatenate([np.clip(rgb, 0, 1), alpha[:, :, None]], axis=-1)
    rgba = downsample_box(rgba_hi, ss)
    rgba[:1, :, 3] = 0; rgba[-1:, :, 3] = 0; rgba[:, :1, 3] = 0; rgba[:, -1:, 3] = 0
    arr = (np.clip(rgba, 0, 1) * 255).astype(np.uint8)
    save_png(os.path.join(TEX_DIR, "TEX_VFX_Droplet.png"), arr)
    return arr


def make_vfx_spark():
    """4x supersampled (256x256 -> 64x64) bright 4-point star flare."""
    ss = 4
    n = 64 * ss
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    u = (xx - (n - 1) * 0.5) / (n * 0.46)
    v = (yy - (n - 1) * 0.5) / (n * 0.46)
    r = np.sqrt(u * u + v * v)
    spike_h = np.exp(-np.abs(v) * 11.5) * np.exp(-np.abs(u) * 2.0)
    spike_v = np.exp(-np.abs(u) * 11.5) * np.exp(-np.abs(v) * 2.0)
    diag = np.exp(-np.abs(u - v) * 14.0) * np.exp(-(r ** 2) * 5.0) * 0.48
    diag += np.exp(-np.abs(u + v) * 14.0) * np.exp(-(r ** 2) * 5.0) * 0.48
    core = np.exp(-(r ** 2) * 13.0) * 1.2
    halo = np.exp(-(r ** 2) * 4.0) * 0.42
    val = np.clip(core + spike_h + spike_v + diag + halo, 0.0, 1.0)
    edge_kill = np.clip(1.0 - r * 0.98, 0.0, 1.0) ** 0.85
    alpha = np.clip(val * edge_kill, 0.0, 1.0)
    rgb = np.stack([
        np.ones_like(val),
        np.clip(0.86 + 0.14 * core, 0, 1),
        np.clip(0.50 + 0.50 * core, 0, 1),
    ], axis=-1)
    rgba = downsample_box(np.concatenate([rgb, alpha[:, :, None]], axis=-1), ss)
    rgba[:1, :, 3] = 0; rgba[-1:, :, 3] = 0; rgba[:, :1, 3] = 0; rgba[:, -1:, 3] = 0
    arr = (np.clip(rgba, 0, 1) * 255).astype(np.uint8)
    save_png(os.path.join(TEX_DIR, "TEX_VFX_Spark.png"), arr)
    return arr


def make_glue_amber():
    """Thick glossy honey-amber adhesive with organic domain-warped Voronoi blobs, wavy ripples & bubbles."""
    n = 512
    rng = np.random.default_rng(505)
    f1, edge = tileable_voronoi_warped(rng, n, num_pts=20, warp_amp=0.065, warp_freq=3.0)
    fbm_low = tileable_fft_fbm(rng, n, n, octaves=((2.5, 1.0), (5.0, 0.55)))
    fbm_hi = tileable_fft_fbm(rng, n, n, octaves=((9.0, 1.0), (18.0, 0.45)))

    # Bold thick honey mounds & viscous ridge pulls
    domes = np.clip(1.0 - f1 * 3.8, 0.0, 1.0) ** 1.25
    ridges = np.exp(-((edge * 11.5) ** 2)) * 0.55
    # Flowing viscous swirl bands
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / n
    swirl = np.sin((xx * 2.0 + yy * 1.0 + fbm_low * 1.4) * 2.0 * math.pi * 2.0) * 0.5 + 0.5
    height = np.clip(0.38 * domes + 0.28 * fbm_low + 0.12 * fbm_hi + 0.22 * ridges + 0.12 * swirl, 0.0, 1.0)
    height = np.clip((height - 0.18) / 0.72, 0.0, 1.0)

    # Rich amber subsurface depth gradient (deep burnt caramel pools -> glossy bright honey crests)
    deep = np.array([0.42, 0.16, 0.01])
    amber = np.array([0.84, 0.48, 0.03])
    gold = np.array([1.00, 0.79, 0.16])
    h_exp = height[:, :, None]
    col = np.where(
        h_exp < 0.50,
        deep[None, None, :] + (amber - deep)[None, None, :] * (h_exp / 0.50),
        amber[None, None, :] + (gold - amber)[None, None, :] * ((h_exp - 0.50) / 0.50),
    )

    # Glossy trapped air bubbles (varied sizes, wrap-around safe highlight dots!)
    bub_h = np.zeros((n, n), dtype=np.float32)
    spec = np.zeros((n, n), dtype=np.float32)
    for _ in range(34):
        bx, by = rng.uniform(0, 1), rng.uniform(0, 1)
        br = rng.uniform(0.010, 0.036)
        dx = xx - bx
        dx = np.where(dx > 0.5, dx - 1.0, np.where(dx < -0.5, dx + 1.0, dx))
        dy = yy - by
        dy = np.where(dy > 0.5, dy - 1.0, np.where(dy < -0.5, dy + 1.0, dy))
        d = np.sqrt(dx * dx + dy * dy) / br
        bub_h = np.maximum(bub_h, np.where(d < 1.0, np.sqrt(np.maximum(0.0, 1.0 - d * d)) * 0.28, 0.0))
        ring = np.exp(-((d - 0.86) / 0.15) ** 2) * 0.24
        sdx = (dx + br * 0.28) / (br * 0.24)
        sdy = (dy + br * 0.28) / (br * 0.24)
        dot = np.exp(-(sdx * sdx + sdy * sdy)) * 0.55
        spec = np.maximum(spec, ring + dot)

    # Soft sheen on ridge crests
    crest_spec = (np.clip((height - 0.68) / 0.32, 0.0, 1.0) ** 2.0) * 0.22
    col = np.clip(col + (spec + crest_spec)[:, :, None] * np.array([1.0, 0.94, 0.68])[None, None, :], 0.0, 1.0)
    col_u8 = (col * 255).astype(np.uint8)
    norm_u8 = height_to_normal(height + bub_h, strength=8.0)
    save_png(os.path.join(TEX_DIR, "TEX_Glue_Amber.png"), col_u8)
    save_png(os.path.join(TEX_DIR, "TEX_Glue_Amber_Normal.png"), norm_u8)
    return col_u8, norm_u8


def make_water_ripple():
    """Smooth organic domain-warped pool caustics + flowing seamless ripples (NO sharp polygonal tiles!)."""
    n = 256
    rng = np.random.default_rng(606)
    # Heavily warped Voronoi gives curved organic water caustic webs instead of straight polygon edges!
    _, edge1 = tileable_voronoi_warped(rng, n, num_pts=14, warp_amp=0.095, warp_freq=2.6)
    _, edge2 = tileable_voronoi_warped(rng, n, num_pts=18, warp_amp=0.085, warp_freq=3.4)
    fbm = tileable_fft_fbm(rng, n, n, octaves=((2.5, 1.0), (5.5, 0.5), (10.0, 0.2)))

    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / n
    # Seamless dual sinusoidal swell waves (100% tileable across boundaries, zero lonely clipped circle!)
    wave_a = np.sin((xx * 2.0 + yy * 1.0 + fbm * 0.85) * 2.0 * math.pi) * 0.5 + 0.5
    wave_b = np.sin((xx * -1.0 + yy * 2.0 - fbm * 0.75) * 2.0 * math.pi) * 0.5 + 0.5
    ripples = 0.5 * wave_a + 0.5 * wave_b

    # Silky delicate curved caustic web threads (dominant vibrant aqua water, NOT cow-spots!)
    c1 = np.exp(-((edge1 * 22.0) ** 2))
    c2 = np.exp(-((edge2 * 26.0) ** 2)) * 0.52
    caustics = np.clip(c1 + c2, 0.0, 1.0)
    caustics = caustics ** 1.15

    height = np.clip(0.50 * ripples + 0.34 * fbm + 0.16 * caustics, 0.0, 1.0)

    deep_aqua = np.array([0.05, 0.42, 0.68])
    mid_aqua = np.array([0.16, 0.74, 0.92])
    foam_white = np.array([0.88, 0.98, 1.00])
    col = deep_aqua[None, None, :] + (mid_aqua - deep_aqua)[None, None, :] * (height[:, :, None] * 0.92)
    col = col + (foam_white - col) * np.clip(caustics * 0.72 + (ripples ** 3.5) * 0.14, 0.0, 0.85)[:, :, None]
    alpha = np.clip(0.66 + 0.22 * caustics + 0.08 * ripples, 0.60, 0.94)
    rgba = np.concatenate([np.clip(col, 0, 1), alpha[:, :, None]], axis=-1)
    rgba_u8 = (rgba * 255).astype(np.uint8)
    norm_u8 = height_to_normal(height + caustics * 0.18, strength=5.0)
    save_png(os.path.join(TEX_DIR, "TEX_Water_Ripple.png"), rgba_u8)
    save_png(os.path.join(TEX_DIR, "TEX_Water_Ripple_Normal.png"), norm_u8)
    return rgba_u8, norm_u8


def make_xray_ribs():
    """4x supersampled (1024x1024 -> 256x256) glowing cyan/white cartoon hamster skeleton silhouette (RGBA)."""
    ss = 4
    n = 256 * ss
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    u = (xx - (n - 1) * 0.5) / (n * 0.5)  # [-1, 1]
    v = (yy - (n - 1) * 0.5) / (n * 0.5)  # [-1 top, +1 bottom]

    def ellipse(cu, cv, rx, ry):
        return (((u - cu) / rx) ** 2 + ((v - cv) / ry) ** 2) <= 1.0

    def capsule(ax, ay, bx, by, r):
        pax, pay = u - ax, v - ay
        bax, bay = bx - ax, by - ay
        h = np.clip((pax * bax + pay * bay) / (bax * bax + bay * bay + 1e-8), 0.0, 1.0)
        return ((pax - bax * h) ** 2 + (pay - bay * h) ** 2) <= r * r

    bone = np.zeros((n, n), dtype=np.float32)
    # Cute oversized chubby-cheeked hamster skull + round ear arches + upper jaw
    bone = np.maximum(bone, ellipse(0.0, -0.46, 0.35, 0.25).astype(np.float32))
    bone = np.maximum(bone, ellipse(-0.19, -0.37, 0.20, 0.14).astype(np.float32))  # puff cheek L
    bone = np.maximum(bone, ellipse(0.19, -0.37, 0.20, 0.14).astype(np.float32))   # puff cheek R
    bone = np.maximum(bone, ellipse(-0.27, -0.69, 0.105, 0.095).astype(np.float32))
    bone = np.maximum(bone, ellipse(0.27, -0.69, 0.105, 0.095).astype(np.float32))
    # Cute buck teeth!
    bone = np.maximum(bone, capsule(-0.04, -0.22, -0.04, -0.14, 0.026).astype(np.float32))
    bone = np.maximum(bone, capsule(0.04, -0.22, 0.04, -0.14, 0.026).astype(np.float32))

    # Spine column + rounded vertebrae bumps
    bone = np.maximum(bone, capsule(0.0, -0.18, 0.0, 0.68, 0.048).astype(np.float32))
    for vy in np.linspace(-0.08, 0.56, 7):
        bone = np.maximum(bone, ellipse(0.0, vy, 0.072, 0.028).astype(np.float32))

    # 5 cartoon curved rib pairs
    for i, ry in enumerate([-0.03, 0.09, 0.21, 0.33, 0.45]):
        span = 0.37 - abs(i - 1.5) * 0.048
        for sx in (-1.0, 1.0):
            bone = np.maximum(bone, capsule(0.0, ry, sx * span * 0.72, ry - 0.015, 0.036).astype(np.float32))
            bone = np.maximum(bone, capsule(sx * span * 0.72, ry - 0.015, sx * span * 0.92, ry + 0.05, 0.033).astype(np.float32))
            bone = np.maximum(bone, capsule(sx * span * 0.92, ry + 0.05, sx * span * 0.54, ry + 0.09, 0.026).astype(np.float32))

    # Collarbone, bent cartoon arms + tiny splayed fingers
    for sx in (-1.0, 1.0):
        bone = np.maximum(bone, capsule(sx * 0.05, -0.09, sx * 0.40, -0.01, 0.030).astype(np.float32))
        bone = np.maximum(bone, capsule(sx * 0.40, -0.01, sx * 0.54, 0.16, 0.028).astype(np.float32))
        bone = np.maximum(bone, capsule(sx * 0.54, 0.16, sx * 0.62, 0.25, 0.014).astype(np.float32))
        bone = np.maximum(bone, capsule(sx * 0.54, 0.16, sx * 0.55, 0.27, 0.014).astype(np.float32))
        bone = np.maximum(bone, capsule(sx * 0.54, 0.16, sx * 0.48, 0.25, 0.014).astype(np.float32))
        # Butterfly pelvis + bent femur + splayed tiny skeleton feet!
        bone = np.maximum(bone, ellipse(sx * 0.17, 0.63, 0.15, 0.082).astype(np.float32))
        bone = np.maximum(bone, capsule(sx * 0.20, 0.67, sx * 0.28, 0.80, 0.032).astype(np.float32))
        bone = np.maximum(bone, capsule(sx * 0.28, 0.80, sx * 0.24, 0.88, 0.028).astype(np.float32))
        for tx in (-0.06, 0.0, 0.06):
            bone = np.maximum(bone, capsule(sx * 0.24, 0.88, sx * (0.28 + tx), 0.93, 0.013).astype(np.float32))

    # Hollow out expressive eye sockets, nose heart, ear holes, pelvis holes
    holes = (
        ellipse(-0.135, -0.46, 0.095, 0.102) |
        ellipse(0.135, -0.46, 0.095, 0.102) |
        ellipse(0.0, -0.33, 0.040, 0.034) |
        ellipse(-0.27, -0.69, 0.055, 0.048) |
        ellipse(0.27, -0.69, 0.055, 0.048) |
        ellipse(-0.18, 0.63, 0.058, 0.034) |
        ellipse(0.18, 0.63, 0.058, 0.034)
    )
    bone = np.where(holes, 0.0, bone)

    # Downsample bone mask cleanly BEFORE computing soft electric-cyan glow (fast & ultra smooth!)
    bone_lo = downsample_box(bone[:, :, None], ss)[:, :, 0]

    def blur1d(arr, radius=6):
        acc = np.zeros_like(arr)
        wsum = 0.0
        for d in range(-radius, radius + 1):
            wt = math.exp(-(d * d) / (2.0 * (radius * 0.45) ** 2))
            acc += np.roll(arr, d, axis=1) * wt
            wsum += wt
        return acc / wsum

    glow = blur1d(bone_lo, 6)
    glow = blur1d(glow.T, 6).T
    glow_soft = blur1d(glow, 10)
    glow_soft = blur1d(glow_soft.T, 10).T

    alpha = np.clip(bone_lo * 1.0 + glow * 0.72 + glow_soft * 0.40, 0.0, 1.0)
    cyan = np.array([0.14, 0.92, 1.00])
    white = np.array([0.94, 1.00, 1.00])
    t = np.clip(bone_lo * 0.92 + glow * 0.10, 0.0, 1.0)[:, :, None]
    rgb = cyan[None, None, :] * (1.0 - t) + white[None, None, :] * t
    alpha[:2, :] = 0; alpha[-2:, :] = 0; alpha[:, :2] = 0; alpha[:, -2:] = 0
    rgba = np.concatenate([np.clip(rgb, 0, 1), alpha[:, :, None]], axis=-1)
    arr = (rgba * 255).astype(np.uint8)
    save_png(os.path.join(TEX_DIR, "TEX_XRay_Ribs.png"), arr)
    return arr


def composite_over_bg(tex_arr, target_h, target_w, bg=(38, 44, 54)):
    """Bilinear resize for preview sheet so 64px icons aren't misrepresented by nearest-neighbor aliasing."""
    h, w, c = tex_arr.shape
    ys = np.linspace(0, h - 1, target_h, dtype=np.float32)
    xs = np.linspace(0, w - 1, target_w, dtype=np.float32)
    y0 = np.floor(ys).astype(np.int32); y1 = np.minimum(y0 + 1, h - 1); wy = (ys - y0)[:, None, None]
    x0 = np.floor(xs).astype(np.int32); x1 = np.minimum(x0 + 1, w - 1); wx = (xs - x0)[None, :, None]
    f = tex_arr.astype(np.float32)
    top = f[y0][:, x0] * (1.0 - wx) + f[y0][:, x1] * wx
    bot = f[y1][:, x0] * (1.0 - wx) + f[y1][:, x1] * wx
    resized = top * (1.0 - wy) + bot * wy
    if c == 4:
        a = resized[:, :, 3:4] / 255.0
        bg_arr = np.array(bg, dtype=np.float32)[None, None, :]
        out = resized[:, :, :3] * a + bg_arr * (1.0 - a)
        return np.clip(out, 0, 255).astype(np.uint8)
    return np.clip(resized, 0, 255).astype(np.uint8)


def build_preview_sheet(pip_u8, puff, wind, drop, spark, glue, glue_n, water, water_n, xray):
    sheet = np.full((600, 1280, 3), [28, 32, 40], dtype=np.uint8)
    tiles = [
        (pip_u8, 20, 20, 240, 240),
        (puff, 280, 20, 200, 200),
        (wind, 500, 80, 320, 80),
        (drop, 840, 20, 180, 180),
        (spark, 1040, 20, 180, 180),
        (glue, 20, 290, 240, 240),
        (glue_n, 280, 290, 240, 240),
        (water, 540, 290, 240, 240),
        (water_n, 800, 290, 240, 240),
        (xray, 1060, 290, 200, 200),
    ]
    for arr, x, y, tw, th in tiles:
        patch = composite_over_bg(arr, th, tw, bg=(38, 44, 54))
        sheet[y:y + th, x:x + tw] = patch
    save_png(os.path.join(PREV_DIR, "wave1_textures_sheet.png"), sheet)


if __name__ == "__main__":
    pip_u8 = make_hamster_pip()
    puff = make_vfx_soft_puff()
    wind = make_vfx_wind_ribbon()
    drop = make_vfx_droplet()
    spark = make_vfx_spark()
    glue, glue_n = make_glue_amber()
    water, water_n = make_water_ripple()
    xray = make_xray_ribs()
    build_preview_sheet(pip_u8, puff, wind, drop, spark, glue, glue_n, water, water_n, xray)
    print("[Tex] Wave 1A textures complete!")

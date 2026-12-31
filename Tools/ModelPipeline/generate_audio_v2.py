#!/usr/bin/env python3
"""Studio-grade procedural foley & SFX synthesizer (v2) for Hamster-Escape (Squeak Out).

Run with Blender's bundled Python (has numpy 2.3.x):
    /snap/blender/current/5.3/python/bin/python3.13 Tools/ModelPipeline/generate_audio_v2.py
(or: blender --background --python Tools/ModelPipeline/generate_audio_v2.py)

Generates/upgrades ALL 25 mono 16-bit PCM WAV files at 32 kHz in
Assets/_Project/Audio/SqueakOut/ (preserving all 19 existing filenames in place
so Unity .meta GUIDs never break, plus 6 new game-feel SFX).
"""

import math
import os
import wave
import numpy as np

SR = 32000
OUT_DIR = "/home/justy/Documents/GitHub/Hamster-Escape/Assets/_Project/Audio/SqueakOut"
PEAK_DBFS = -1.0
PEAK_LIN = 10.0 ** (PEAK_DBFS / 20.0)

EXISTING_19 = [
    "sfx_blender_whir.wav",
    "sfx_blood_splat.wav",
    "sfx_book_slam.wav",
    "sfx_cardboard_rip.wav",
    "sfx_chew_crunch.wav",
    "sfx_electric_zap.wav",
    "sfx_glue_squelch.wav",
    "sfx_hairdryer_pop.wav",
    "sfx_hand_slam.wav",
    "sfx_reinforced_thud.wav",
    "sfx_roomba_bonk.wav",
    "sfx_sad_kazoo.wav",
    "sfx_squeak_happy.wav",
    "sfx_squeak_scared.wav",
    "sfx_thunder_boom.wav",
    "sfx_tv_scare.wav",
    "sfx_vacuum_roar.wav",
    "sfx_water_drip.wav",
    "sfx_wheel_spin.wav",
]

NEW_6 = [
    "sfx_footstep_patter.wav",
    "sfx_jump_boing.wav",
    "sfx_land_soft.wav",
    "sfx_plug_click.wav",
    "sfx_mouse_snap.wav",
    "sfx_ui_tap.wav",
]

LOOP_FILES = {
    "sfx_blender_whir.wav",
    "sfx_vacuum_roar.wav",
    "sfx_tv_scare.wav",
    "sfx_hairdryer_pop.wav",
}


# ---------------------------------------------------------------------------
# Core DSP Primitives
# ---------------------------------------------------------------------------

def t_arr(dur):
    n = int(round(SR * dur))
    return np.arange(n, dtype=np.float64) / SR


def phase_from_freq(freq_arr):
    return 2.0 * np.pi * np.cumsum(freq_arr) / SR


def polyblep_saw(freq_arr):
    """Band-limited-ish sawtooth via PolyBLEP correction."""
    dt = np.asarray(freq_arr, dtype=np.float64) / SR
    phase = np.mod(np.cumsum(dt), 1.0)
    y = 2.0 * phase - 1.0
    m1 = phase < dt
    t1 = phase[m1] / np.maximum(dt[m1], 1e-12)
    y[m1] -= t1 + t1 - t1 * t1 - 1.0
    m2 = phase > (1.0 - dt)
    t2 = (phase[m2] - 1.0) / np.maximum(dt[m2], 1e-12)
    y[m2] -= t2 * t2 + t2 + t2 + 1.0
    return y


def periodic_saw(n, cycles, harmonics=24, phase0=0.0):
    """Strictly periodic band-limited sawtooth over exactly n samples."""
    k = np.arange(n, dtype=np.float64) / n
    y = np.zeros(n, dtype=np.float64)
    nyq_h = int((SR * 0.45) / (max(1e-6, cycles) * SR / n))
    hmax = max(1, min(harmonics, nyq_h))
    for h in range(1, hmax + 1):
        sign = 1.0 if (h % 2 == 1) else -1.0
        y += (sign / h) * np.sin(2.0 * np.pi * h * cycles * k + h * phase0)
    return y * (2.0 / np.pi)


def colored_noise(rng, n, slope=0.0, circular=False):
    """FFT-shaped noise: slope=0 white, -0.5 pink, -1.0 brown."""
    pad = n if circular else (1 << int(math.ceil(math.log2(max(2, n * 2)))))
    x = rng.standard_normal(pad)
    if slope == 0.0:
        return x[:n].copy()
    spec = np.fft.rfft(x)
    freqs = np.fft.rfftfreq(pad, d=1.0 / SR)
    weight = np.zeros_like(freqs)
    nz = freqs > 0
    weight[nz] = np.power(freqs[nz] / 1000.0, slope)
    weight[0] = 0.0
    # Roll off extreme subsonic energy for cleanliness
    weight *= np.clip(freqs / 25.0, 0.0, 1.0)
    y = np.fft.irfft(spec * weight, n=pad)[:n]
    std = np.std(y)
    return y / max(std, 1e-9)


def fft_filter(x, low_hz=None, high_hz=None, roll_oct=0.35, circular=False):
    """Smooth zero-phase FFT bandpass/lowpass/highpass (circular=True for loops)."""
    n = len(x)
    pad = n if circular else (1 << int(math.ceil(math.log2(max(2, n + 2048)))))
    spec = np.fft.rfft(x, n=pad)
    freqs = np.fft.rfftfreq(pad, d=1.0 / SR)
    gain = np.ones_like(freqs)
    if low_hz is not None and low_hz > 0:
        lo_a = low_hz * (2.0 ** (-roll_oct))
        lo_b = low_hz * (2.0 ** (roll_oct * 0.5))
        u = np.clip((freqs - lo_a) / max(1e-6, lo_b - lo_a), 0.0, 1.0)
        gain *= 0.5 - 0.5 * np.cos(np.pi * u)
    if high_hz is not None:
        hi_a = high_hz * (2.0 ** (-roll_oct * 0.5))
        hi_b = high_hz * (2.0 ** roll_oct)
        u = np.clip((freqs - hi_a) / max(1e-6, hi_b - hi_a), 0.0, 1.0)
        gain *= 0.5 + 0.5 * np.cos(np.pi * u)
    gain[0] = 0.0 if (low_hz is not None and low_hz > 0) else gain[0]
    y = np.fft.irfft(spec * gain, n=pad)[:n]
    return y


def svf_filter(x, cutoff_hz, q=1.5, mode="bp"):
    """Chamberlin-style oversampled (2x) State Variable Filter supporting swept cutoff & Q."""
    n = len(x)
    if np.isscalar(cutoff_hz):
        fc_arr = np.full(n, float(cutoff_hz), dtype=np.float64)
    else:
        fc_arr = np.asarray(cutoff_hz, dtype=np.float64)
    if np.isscalar(q):
        q_arr = np.full(n, float(q), dtype=np.float64)
    else:
        q_arr = np.asarray(q, dtype=np.float64)

    fc_arr = np.clip(fc_arr, 20.0, SR * 0.44)
    damp_arr = 1.0 / np.clip(q_arr, 0.35, 25.0)
    # 2x oversampling improves stability and smoothness for high resonance/cutoff
    f_arr = 2.0 * np.sin(np.pi * fc_arr / (SR * 2.0))

    y = np.empty(n, dtype=np.float64)
    low = 0.0
    band = 0.0
    for i in range(n):
        inp = float(x[i])
        f = float(f_arr[i])
        d = float(damp_arr[i])
        # sub-step 1
        high = inp - low - d * band
        band += f * high
        low += f * band
        # sub-step 2
        high = inp - low - d * band
        band += f * high
        low += f * band
        # soft state clamp prevents runaway under extreme modulation
        if band > 16.0:
            band = 16.0
        elif band < -16.0:
            band = -16.0
        if low > 16.0:
            low = 16.0
        elif low < -16.0:
            low = -16.0
        if mode == "lp":
            y[i] = low
        elif mode == "hp":
            y[i] = high
        elif mode == "notch":
            y[i] = low + high
        else:
            y[i] = band
    return y


def svf_circular(x, cutoff_hz, q=1.5, mode="bp", warmup_frac=0.25):
    """Run SVF seamlessly on a loop by warming up from the tail."""
    n = len(x)
    w = min(n, max(512, int(n * warmup_frac)))
    if np.isscalar(cutoff_hz):
        fc_ext = cutoff_hz
    else:
        fc_ext = np.concatenate([cutoff_hz[-w:], cutoff_hz])
    if np.isscalar(q):
        q_ext = q
    else:
        q_ext = np.concatenate([q[-w:], q])
    x_ext = np.concatenate([x[-w:], x])
    return svf_filter(x_ext, fc_ext, q_ext, mode=mode)[w:]


def ad_env(n, attack_s=0.005, decay_s=0.12, power=1.0):
    """Clean raised-cosine attack + exponential decay envelope."""
    a_n = max(1, int(SR * attack_s))
    idx = np.arange(n, dtype=np.float64)
    env = np.exp(-idx / max(1.0, SR * decay_s))
    if a_n < n:
        atk = 0.5 - 0.5 * np.cos(np.pi * np.arange(a_n, dtype=np.float64) / a_n)
        env[:a_n] *= atk
    if power != 1.0:
        env = np.power(np.maximum(env, 0.0), power)
    return env


def modal_impact(t, modes, pitch_droop=0.0, droop_tau=0.015):
    """Physical modal resonator sum: modes = [(freq_hz, amp, decay_s, phase), ...]."""
    y = np.zeros_like(t)
    droop_int = pitch_droop * droop_tau * (1.0 - np.exp(-t / max(1e-5, droop_tau))) if pitch_droop != 0.0 else 0.0
    for item in modes:
        f, amp, tau = item[0], item[1], item[2]
        ph = item[3] if len(item) > 3 else 0.0
        y += amp * np.sin(2.0 * np.pi * f * (t + droop_int) + ph) * np.exp(-t / max(1e-5, tau))
    return y


def karplus_strong(rng, n, freq_hz, decay=0.996, brightness=0.55, pluck_len_ms=4.0, pitch_end_hz=None):
    """Plucked/twanged steel spring waveguide with optional tension pitch glide."""
    y = np.zeros(n, dtype=np.float64)
    pluck_n = max(8, int(SR * pluck_len_ms * 0.001))
    exc = fft_filter(rng.standard_normal(pluck_n + 64), low_hz=250.0, high_hz=6500.0)[:pluck_n]
    exc *= np.hanning(pluck_n)

    max_d = int(SR / max(40.0, min(freq_hz, pitch_end_hz or freq_hz))) + 8
    buf = np.zeros(max_d, dtype=np.float64)
    buf[:min(pluck_n, max_d)] = exc[:min(pluck_n, max_d)]
    wp = 0
    prev = 0.0
    for i in range(n):
        if pitch_end_hz is not None:
            u = i / max(1, n - 1)
            f_cur = freq_hz * ((pitch_end_hz / freq_hz) ** (u ** 0.7))
        else:
            f_cur = freq_hz
        d = np.clip(SR / max(40.0, f_cur), 2.0, max_d - 2.0)
        rp = wp - d
        if rp < 0:
            rp += max_d
        r0 = int(rp)
        frac = rp - r0
        r1 = (r0 + 1) % max_d
        val = (1.0 - frac) * buf[r0] + frac * buf[r1]
        lp = brightness * val + (1.0 - brightness) * prev
        prev = val
        out = lp * decay
        buf[wp] = out
        y[i] = val
        wp = (wp + 1) % max_d
    return y


def room_reverb(x, wet=0.18, decay=0.45, damp=0.42, size=1.0):
    """Compact Schroeder room reverb (4 damped combs + 2 series allpass diffusers)."""
    n = len(x)
    comb_ms = [17.3, 23.1, 29.7, 37.9]
    ap_ms = [5.1, 7.7]
    acc = np.zeros(n, dtype=np.float64)
    for idx, ms in enumerate(comb_ms):
        d = max(8, int(SR * ms * 0.001 * size))
        g = min(0.86, decay * (0.94 + 0.02 * idx))
        buf = np.zeros(d, dtype=np.float64)
        lp = 0.0
        p = 0
        out = np.empty(n, dtype=np.float64)
        for i in range(n):
            v = buf[p]
            lp = (1.0 - damp) * v + damp * lp
            buf[p] = float(x[i]) + g * lp
            out[i] = v
            p = (p + 1) % d
        acc += out * 0.25

    sig = acc
    for ms in ap_ms:
        d = max(4, int(SR * ms * 0.001 * size))
        g = 0.5
        buf = np.zeros(d, dtype=np.float64)
        p = 0
        out = np.empty(n, dtype=np.float64)
        for i in range(n):
            b = buf[p]
            inp = float(sig[i])
            w = inp + g * b
            out[i] = b - g * w
            buf[p] = w
            p = (p + 1) % d
        sig = out

    return (1.0 - wet) * x + wet * sig


def saturate(x, drive=1.6, bias=0.08):
    """Asymmetric soft tube saturation (adds subtle warm even+odd harmonics)."""
    norm = math.tanh(drive)
    return (np.tanh(drive * x + bias) - math.tanh(bias)) / max(norm, 1e-6)


def equal_power_loop(x, xfade_s=0.14):
    """Wrap-blend tail onto head via equal-power cosine/sine crossfade."""
    xf = min(len(x) // 4, max(64, int(SR * xfade_s)))
    body_len = len(x) - xf
    out = x[:body_len].copy()
    theta = np.linspace(0.0, np.pi * 0.5, xf, endpoint=False)
    fade_in = np.sin(theta)
    fade_out = np.cos(theta)
    # Tail x[body_len:] fades OUT while head x[:xf] fades IN -> continuous across wrap!
    out[:xf] = x[:xf] * fade_in + x[body_len:] * fade_out
    return out


def crackle_train(rng, n, rate_hz, decay_ms=2.5, amp_pow=1.8):
    """Sparse Poisson impulse train with exponential micro-grain envelopes."""
    p = np.clip(rate_hz / SR, 0.0, 0.5)
    hits = rng.random(n) < p
    y = np.zeros(n, dtype=np.float64)
    idx = np.flatnonzero(hits)
    g_len = max(4, int(SR * decay_ms * 0.004))
    g_env = np.exp(-np.arange(g_len) / max(1.0, SR * decay_ms * 0.001))
    for i in idx:
        amp = (rng.random() ** amp_pow) * (1.0 if rng.random() > 0.35 else -1.0)
        end = min(n, i + g_len)
        y[i:end] += amp * g_env[:end - i]
    return y


def add_at(dst, src, start_s, gain=1.0):
    i0 = int(round(start_s * SR))
    if i0 >= len(dst) or i0 + len(src) <= 0:
        return
    s0 = max(0, -i0)
    d0 = max(0, i0)
    cnt = min(len(dst) - d0, len(src) - s0)
    if cnt > 0:
        dst[d0:d0 + cnt] += src[s0:s0 + cnt] * gain


def master_and_save(name, y, is_loop=False, fade_in_s=0.0018, fade_out_s=0.018, soft_drive=1.0):
    """Clean DC, soft-limit/warmth, fade zero-crossings, normalize to -1.0 dBFS, save PCM16."""
    y = np.asarray(y, dtype=np.float64)
    assert np.all(np.isfinite(y)), f"NaN/Inf in {name}!"

    # Remove DC offset + clean subsonic rumble (< 28 Hz) so phone speakers & headroom stay crisp
    y = y - np.mean(y)
    y = fft_filter(y, low_hz=28.0, high_hz=None, roll_oct=0.4, circular=is_loop)
    y = y - np.mean(y)

    # Gentle loudness/crest control if requested
    rms = math.sqrt(float(np.mean(y * y)) + 1e-12)
    if soft_drive > 1.01 and rms > 1e-6:
        y = np.tanh((y / (rms * 3.5)) * soft_drive)

    if not is_loop:
        # Ultra-short zero-click fade in & smooth cosine fade out
        fi = min(len(y) // 6, max(4, int(SR * fade_in_s)))
        fo = min(len(y) // 3, max(16, int(SR * fade_out_s)))
        y[:fi] *= 0.5 - 0.5 * np.cos(np.pi * np.arange(fi) / fi)
        y[-fo:] *= 0.5 + 0.5 * np.cos(np.pi * np.arange(fo) / fo)
        y[0] = 0.0
        y[-1] = 0.0
    else:
        # Make absolutely sure DC removal didn't leave anything unbalanced, keep wrap untouched
        # Apply micro 2-sample smoothing ONLY if boundary jump is large relative to step RMS
        step_rms = math.sqrt(float(np.mean(np.diff(y) ** 2)) + 1e-12)
        jump = abs(float(y[0] - y[-1]))
        if jump > step_rms * 2.5:
            m = 16
            blend = 0.5 * (y[0] + y[-1])
            for k in range(m):
                w = (1.0 - k / m) ** 2
                y[k] = y[k] * (1.0 - w * 0.5) + blend * (w * 0.5)
                y[-1 - k] = y[-1 - k] * (1.0 - w * 0.5) + blend * (w * 0.5)

    peak = float(np.max(np.abs(y)))
    assert peak > 1e-6, f"Silent signal in {name}!"
    y = y * (PEAK_LIN / peak)

    # Final safety clip check
    y = np.clip(y, -0.999, 0.999)
    pcm = np.round(y * 32767.0).astype("<i2")

    path = os.path.join(OUT_DIR, name)
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    return path, y


# ---------------------------------------------------------------------------
# 19 Upgraded Existing SFX
# ---------------------------------------------------------------------------

def gen_blender_whir():
    # Metallic motor surge + choppy blade slicing resonance, seamless loop (1.60s)
    rng = np.random.default_rng(101)
    dur = 1.60
    n = int(round(SR * dur))
    xf = 0.22
    n_ext = n + int(round(SR * xf))
    u = np.arange(n, dtype=np.float64) / n

    # Periodic motor speed ramp/load surge (2 rev-surges over 1.60s -> seamlessly loops!)
    surge = 0.5 - 0.5 * np.cos(2.0 * np.pi * 2.0 * u)
    # Periodic integer-cycle base tones modulated by smooth phase wobble (zero wrap jump!)
    wob = 0.35 * np.sin(2.0 * np.pi * 2.0 * u) - 0.14 * np.sin(2.0 * np.pi * 4.0 * u)
    base_cyc = 248  # ~155 Hz
    ph = 2.0 * np.pi * (base_cyc * u + wob * 3.0)
    motor = (
        0.46 * np.sin(ph)
        + 0.32 * np.sin(2.0 * ph + 0.3)
        + 0.22 * np.sin(3.0 * ph + 0.8)
        + 0.16 * np.sin(4.0 * ph + 1.2)
        + 0.12 * np.sin(6.0 * ph)
        + 0.08 * np.sin(9.0 * ph)
    )
    # Secondary impeller whine (strictly periodic: 1096 cycles ~ 685 Hz)
    whine = (
        0.22 * np.sin(2.0 * np.pi * (1096 * u + wob * 6.0))
        + 0.14 * np.sin(2.0 * np.pi * (1740 * u + wob * 9.0))
    )
    # Choppy blade slicing noise (periodic 32-chop/loop = 20 Hz chop + 16-chop slurry wobble)
    n_noise = colored_noise(rng, n_ext, slope=-0.35, circular=True)
    slice_raw = equal_power_loop(n_noise, xf)
    chop_env = 0.38 + 0.62 * np.power(0.5 + 0.5 * np.sin(2.0 * np.pi * 32.0 * u), 1.8)
    chop_env *= 0.72 + 0.28 * surge
    # Swept metallic pitcher resonance
    fc = 1150.0 + 950.0 * surge + 260.0 * np.sin(2.0 * np.pi * 16.0 * u)
    slice_res = svf_circular(slice_raw, fc, q=3.2, mode="bp") * chop_env * 0.95
    slice_air = fft_filter(slice_raw, low_hz=2600.0, high_hz=8500.0, circular=True) * chop_env * 0.42

    # Tiny crunchy ice/blade micro-ticks
    ticks_ext = crackle_train(rng, n_ext, rate_hz=48.0, decay_ms=1.8, amp_pow=2.2)
    ticks = fft_filter(equal_power_loop(ticks_ext, xf), low_hz=1800.0, high_hz=7200.0, circular=True) * (0.45 + 0.55 * surge) * 0.48

    mix = (motor * 0.44 + whine * (0.18 + 0.22 * surge) + slice_res * 0.85 + slice_air + ticks)
    mix = saturate(mix, drive=1.85, bias=0.06)
    mix = fft_filter(mix, low_hz=55.0, high_hz=9200.0, circular=True)
    return mix


def gen_blood_splat():
    # Juicy layered wet slap + low thump + tiny droplet scatter
    rng = np.random.default_rng(102)
    t = t_arr(0.55)
    n = len(t)

    # Low fleshy impact thump
    f_body = 165.0 * np.exp(-t * 16.0) + 42.0
    thump = np.sin(phase_from_freq(f_body)) * ad_env(n, 0.002, 0.085) * 0.85

    # Juicy wet slap + sparkle
    wet_n = colored_noise(rng, n, slope=-0.42)
    am = 0.35 + 0.65 * np.abs(np.sin(2.0 * np.pi * (34.0 * t + 1.8 * np.sin(2.0 * np.pi * 7.0 * t))))
    slap = fft_filter(wet_n, low_hz=450.0, high_hz=4200.0) * am * ad_env(n, 0.002, 0.13) * 1.25
    snap = fft_filter(colored_noise(rng, n, slope=0.05), low_hz=1500.0, high_hz=7800.0) * ad_env(n, 0.001, 0.025) * 1.25

    # Viscous resonant gloop sweep
    glop_fc = 260.0 + 920.0 * np.exp(-((t - 0.05) / 0.055) ** 2) + 210.0 * np.sin(2.0 * np.pi * 24.0 * t)
    glop = svf_filter(wet_n, glop_fc, q=5.2, mode="bp") * ad_env(n, 0.006, 0.19) * 1.25

    # Droplet scatter (18 tiny liquid plinks)
    drops = np.zeros(n, dtype=np.float64)
    for k in range(18):
        dt_start = 0.035 + rng.uniform(0.0, 0.42)
        dl = rng.uniform(0.025, 0.058)
        td = t_arr(dl)
        f0 = rng.uniform(680.0, 2650.0)
        fd = f0 * (1.0 + rng.uniform(0.35, 0.85) * (1.0 - np.exp(-td / 0.015)))
        pl = np.sin(phase_from_freq(fd)) * ad_env(len(td), 0.0012, dl * 0.34)
        add_at(drops, pl, dt_start, gain=rng.uniform(0.06, 0.22) * (1.0 - dt_start / 0.56))

    mix = thump + slap + snap + glop * 0.65 + drops
    mix = saturate(mix, drive=1.55, bias=0.05)
    return room_reverb(mix, wet=0.14, decay=0.35, damp=0.45, size=0.8)


def gen_book_slam():
    # Air whoosh / paper flap -> deep wooden deck thud -> hardcover crack -> settle flap
    rng = np.random.default_rng(103)
    t = t_arr(0.65)
    n = len(t)
    mix = np.zeros(n, dtype=np.float64)

    # Pre-slam page flutter air whoosh (0.00 - 0.095s)
    tw = t_arr(0.11)
    wn = colored_noise(rng, len(tw), slope=-0.2)
    wfc = 320.0 + 1800.0 * (tw / 0.11) ** 2
    whoosh = svf_filter(wn, wfc, q=1.4, mode="bp") * (0.55 + 0.45 * np.sin(2.0 * np.pi * 46.0 * tw))
    whoosh *= np.sin(np.pi * np.clip(tw / 0.11, 0.0, 1.0)) ** 1.4
    add_at(mix, whoosh, 0.0, gain=0.55)

    # Primary wooden deck thud + sub punch (at 0.088s)
    ts = t_arr(0.56)
    f_sub = 108.0 * np.exp(-ts * 19.0) + 46.0
    sub = np.sin(phase_from_freq(f_sub)) * ad_env(len(ts), 0.0015, 0.085) * 0.58
    wood = modal_impact(ts, [
        (82.0, 0.38, 0.095),
        (138.0, 0.48, 0.085),
        (225.0, 0.52, 0.064),
        (365.0, 0.44, 0.044),
        (580.0, 0.30, 0.028),
    ], pitch_droop=0.14, droop_tau=0.012) * ad_env(len(ts), 0.001, 0.24)
    # Crisp flat hardcover crack (cuts clearly on phone speakers!)
    crack_n = colored_noise(rng, len(ts), slope=0.0)
    crack = fft_filter(crack_n, low_hz=550.0, high_hz=5600.0) * ad_env(len(ts), 0.0008, 0.022) * 1.85
    add_at(mix, sub + wood * 1.15 + crack, 0.088, gain=1.05)

    # Secondary tiny edge-bounce tap + paper flutter settle (at 0.19s)
    tb = t_arr(0.32)
    bounce = modal_impact(tb, [(108.0, 0.24, 0.05), (210.0, 0.16, 0.03)]) * ad_env(len(tb), 0.001, 0.12)
    bn = colored_noise(rng, len(tb), slope=-0.1)
    flap = svf_filter(bn, 1300.0 + 900.0 * np.exp(-tb * 10.0), q=1.8, mode="bp")
    flap *= (0.4 + 0.6 * np.abs(np.sin(2.0 * np.pi * 24.0 * tb))) * ad_env(len(tb), 0.008, 0.11)
    add_at(mix, bounce * 0.65 + flap * 0.45, 0.19, gain=0.8)

    mix = saturate(mix, drive=1.45, bias=0.04)
    return room_reverb(mix, wet=0.20, decay=0.44, damp=0.48, size=1.05)


def gen_cardboard_rip():
    # Fibrous tearing bandpass noise + jagged micro-tears + hollow box pop
    rng = np.random.default_rng(104)
    t = t_arr(0.52)
    n = len(t)

    # Jagged corrugated rip texture
    raw = colored_noise(rng, n, slope=-0.15)
    crk = crackle_train(rng, n, rate_hz=190.0, decay_ms=2.2, amp_pow=1.2)
    jagged = 0.25 + 0.75 * np.power(0.5 + 0.5 * np.sin(2.0 * np.pi * (28.0 * t + 14.0 * t * t)), 1.5)
    tear_env = ad_env(n, 0.012, 0.28) * np.clip((0.40 - t) / 0.08, 0.1, 1.0) * jagged

    mid_fc = 820.0 + 780.0 * (t / 0.52) + 280.0 * np.sin(2.0 * np.pi * 17.0 * t)
    hi_fc = 2400.0 + 2200.0 * (t / 0.52)
    mid_tear = svf_filter(raw, mid_fc, q=2.6, mode="bp") * tear_env * 1.15
    hi_fibers = svf_filter(raw * 0.6 + crk * 1.5, hi_fc, q=1.8, mode="bp") * tear_env * 0.85

    mix = mid_tear + hi_fibers
    # Hollow cardboard box pop at 0.34s as flap rips free
    tp = t_arr(0.18)
    pop = modal_impact(tp, [
        (142.0, 0.65, 0.042),
        (238.0, 0.45, 0.028),
        (410.0, 0.22, 0.018),
    ], pitch_droop=0.18, droop_tau=0.01) * ad_env(len(tp), 0.001, 0.08)
    pop_n = fft_filter(colored_noise(rng, len(tp), slope=0.0), low_hz=900.0, high_hz=4500.0) * ad_env(len(tp), 0.0008, 0.014) * 0.7
    add_at(mix, pop + pop_n, 0.34, gain=0.95)

    mix = saturate(mix, drive=1.5, bias=0.05)
    return room_reverb(mix, wet=0.13, decay=0.30, damp=0.55, size=0.7)


def gen_chew_crunch():
    # Snappy double-bite dry cardboard crunch, crisp transient
    rng = np.random.default_rng(105)
    n = int(round(SR * 0.28))
    mix = np.zeros(n, dtype=np.float64)

    for start_s, gain, pitch_mul in ((0.004, 1.0, 1.0), (0.118, 0.82, 1.18)):
        tb = t_arr(0.13)
        nb = len(tb)
        crk = crackle_train(rng, nb, rate_hz=320.0, decay_ms=1.6, amp_pow=1.1)
        ns = colored_noise(rng, nb, slope=0.05)
        env = ad_env(nb, 0.0012, 0.026) * (0.65 + 0.35 * np.abs(np.sin(2.0 * np.pi * 68.0 * tb)))
        crisp = fft_filter(ns * 0.85 + crk * 2.1, low_hz=950.0 * pitch_mul, high_hz=7200.0) * env
        # Hollow dry cardboard micro-snap (gives tooth-bite crispness + box body)
        box = modal_impact(tb, [
            (295.0 * pitch_mul, 0.46, 0.022),
            (610.0 * pitch_mul, 0.38, 0.015),
            (1080.0 * pitch_mul, 0.22, 0.010),
        ]) * ad_env(nb, 0.0008, 0.034)
        add_at(mix, crisp * 1.05 + box * 0.95, start_s, gain=gain)

    return saturate(mix, drive=1.35, bias=0.03)


def gen_electric_zap():
    # 60/120Hz buzz + crackling erratic arc snaps + tiny fizz
    rng = np.random.default_rng(106)
    t = t_arr(0.72)
    n = len(t)

    # Mains 60/120/180 Hz buzz with arc jitter
    jitter = rng.standard_normal(n) * 0.25
    hum_ph = 2.0 * np.pi * (60.0 * t + 0.0009 * np.cumsum(jitter) * 60.0)
    buzz = (
        0.45 * np.sign(np.sin(hum_ph))
        + 0.55 * polyblep_saw(120.0 + 38.0 * np.sin(2.0 * np.pi * 60.0 * t) + 18.0 * jitter)
    )
    arc_gate = np.power(np.clip(0.35 + 0.75 * np.sin(2.0 * np.pi * 21.0 * t + 2.5 * np.sin(2.0 * np.pi * 6.5 * t)), 0.0, 1.0), 1.4)
    # Cutouts for authentic erratic arcing
    for gs, gd in ((0.18, 0.035), (0.37, 0.045), (0.52, 0.025)):
        i0, i1 = int(gs * SR), min(n, int((gs + gd) * SR))
        arc_gate[i0:i1] *= 0.18
    buzz_f = fft_filter(saturate(buzz * 1.7, drive=3.0, bias=0.14), low_hz=95.0, high_hz=3200.0)
    buzz_f *= arc_gate * ad_env(n, 0.002, 0.36)

    # High-voltage erratic arc snaps (stronger mid-range bite)
    snaps = crackle_train(rng, n, rate_hz=155.0, decay_ms=2.8, amp_pow=0.95)
    snaps_bp = fft_filter(snaps, low_hz=620.0, high_hz=7200.0) * ad_env(n, 0.001, 0.32) * 2.1

    # Crisp opening discharge chirp + restrained ozone fizz tail
    tc = t_arr(0.09)
    chirp = np.sin(phase_from_freq(2400.0 * np.exp(-tc * 22.0) + 220.0)) * ad_env(len(tc), 0.0008, 0.032) * 0.55
    fizz = fft_filter(colored_noise(rng, n, slope=0.05), low_hz=2600.0, high_hz=9500.0) * ad_env(n, 0.004, 0.34) * 0.20

    mix = buzz_f * 1.35 + snaps_bp * 0.95 + fizz
    add_at(mix, chirp, 0.004, gain=1.0)
    return room_reverb(saturate(mix, drive=1.9, bias=0.04), wet=0.10, decay=0.28, damp=0.40, size=0.6)


def gen_glue_squelch():
    # Sticky wet suction pull + comedic bubble pops
    rng = np.random.default_rng(107)
    t = t_arr(0.58)
    n = len(t)

    # Accelerating micro-adhesion peel snaps (0.00 - 0.33s)
    peel = np.zeros(n, dtype=np.float64)
    cur = 0.008
    while cur < 0.33:
        pl = rng.uniform(0.006, 0.014)
        tp = t_arr(pl)
        tick = colored_noise(rng, len(tp), slope=0.2) * ad_env(len(tp), 0.0006, pl * 0.35)
        add_at(peel, tick, cur, gain=rng.uniform(0.45, 1.0))
        cur += rng.uniform(0.009, 0.026) * (1.15 - 2.0 * cur)

    wet_n = colored_noise(rng, n, slope=-0.35) * 0.7 + peel * 1.4
    u = np.clip(t / 0.34, 0.0, 1.0)
    pull_env = np.sin(np.pi * np.clip(t / 0.36, 0.0, 1.0)) ** 0.7
    f1 = 260.0 + 540.0 * u + 120.0 * np.sin(2.0 * np.pi * 19.0 * t)
    f2 = 880.0 + 960.0 * u + 220.0 * np.sin(2.0 * np.pi * 23.0 * t)
    squelch = (
        svf_filter(wet_n, f1, q=6.5, mode="bp") * 0.85
        + svf_filter(wet_n, f2, q=5.8, mode="bp") * 0.65
    ) * pull_env

    # Wet suction-cup pop + two smaller bubble pops
    mix = squelch * 1.05
    for start_s, f_lo, f_hi, dl, gain in (
        (0.34, 210.0, 680.0, 0.075, 0.88),
        (0.42, 520.0, 1220.0, 0.048, 0.56),
        (0.485, 760.0, 1520.0, 0.042, 0.44),
    ):
        tb = t_arr(dl)
        fb = f_lo + (f_hi - f_lo) * (1.0 - np.exp(-tb / (dl * 0.38)))
        bub = (np.sin(phase_from_freq(fb)) + 0.18 * np.sin(2.0 * phase_from_freq(fb))) * ad_env(len(tb), 0.0018, dl * 0.34)
        add_at(mix, bub, start_s, gain=gain)

    mix = saturate(mix, drive=1.4, bias=0.05)
    return room_reverb(mix, wet=0.14, decay=0.30, damp=0.45, size=0.65)


def gen_hairdryer_pop():
    # Hot whoosh surge + metallic coil pop/sizzle (loop-friendly bed!)
    rng = np.random.default_rng(108)
    dur = 0.90
    n = int(round(SR * dur))
    xf = 0.16
    n_ext = n + int(round(SR * xf))
    u = np.arange(n, dtype=np.float64) / n

    # Seamless hot airflow whoosh bed + subtle blower motor whine (integer cycles!)
    air_raw = equal_power_loop(colored_noise(rng, n_ext, slope=-0.45, circular=True), xf)
    surge = 0.58 + 0.42 * np.sin(2.0 * np.pi * u) ** 2
    fc_air = 650.0 + 780.0 * surge
    whoosh = svf_circular(air_raw, fc_air, q=1.35, mode="bp") * (0.65 + 0.45 * surge)
    whoosh_hi = fft_filter(air_raw, low_hz=1800.0, high_hz=7200.0, circular=True) * (0.35 + 0.25 * surge)
    fan_hum = (
        0.22 * np.sin(2.0 * np.pi * 126 * u)   # 140 Hz exact
        + 0.14 * np.sin(2.0 * np.pi * 252 * u) # 280 Hz
        + 0.09 * np.sin(2.0 * np.pi * 378 * u)
    ) * (0.6 + 0.4 * surge)

    mix = whoosh * 0.48 + whoosh_hi * 0.22 + fan_hum * 0.28

    # Metallic coil tink-pop + thermal puff + crackling sizzle (dynamic pop above bed!)
    tp = t_arr(0.26)
    coil_ping = modal_impact(tp, [
        (1680.0, 0.72, 0.062),
        (2740.0, 0.50, 0.045),
        (3910.0, 0.32, 0.028),
    ]) * ad_env(len(tp), 0.0008, 0.14)
    fwoomp = np.sin(phase_from_freq(240.0 * np.exp(-tp * 15.0) + 75.0)) * ad_env(len(tp), 0.0012, 0.075) * 1.15
    pop_air = fft_filter(colored_noise(rng, len(tp), slope=-0.2), low_hz=350.0, high_hz=4500.0) * ad_env(len(tp), 0.001, 0.065) * 1.45
    add_at(mix, coil_ping * 0.95 + fwoomp + pop_air * 0.9, 0.14, gain=1.35)

    # Hot coil sizzle crackle (0.16 - 0.62s)
    ts = t_arr(0.46)
    sizz = crackle_train(rng, len(ts), rate_hz=185.0, decay_ms=1.7, amp_pow=1.3)
    sizz_f = fft_filter(sizz, low_hz=2800.0, high_hz=11000.0) * ad_env(len(ts), 0.01, 0.19) * 1.35
    add_at(mix, sizz_f, 0.16, gain=0.95)

    mix = saturate(mix, drive=1.45, bias=0.05)
    return mix


def gen_hand_slam():
    # Ominous sub drop + fleshy palm slap + dusty shockwave
    rng = np.random.default_rng(109)
    t = t_arr(0.80)
    n = len(t)
    mix = np.zeros(n, dtype=np.float64)

    # Incoming palm air rush (0.00 - 0.055s)
    tw = t_arr(0.07)
    wn = colored_noise(rng, len(tw), slope=-0.3)
    whoosh = svf_filter(wn, 1400.0 - 950.0 * (tw / 0.07), q=1.5, mode="bp") * (tw / 0.07) ** 1.6
    add_at(mix, whoosh, 0.0, gain=0.45)

    # Main impact at 0.052s
    ti = t_arr(0.74)
    ni = len(ti)
    f_sub = 122.0 * np.exp(-ti * 12.0) + 38.0
    sub_ph = phase_from_freq(f_sub)
    sub = (np.sin(sub_ph) + 0.42 * np.sin(2.0 * sub_ph)) * ad_env(ni, 0.0018, 0.18) * 0.78

    # Fleshy palm slap + skin crack (bold midrange smack!)
    in_n = colored_noise(rng, ni, slope=-0.2)
    palm = modal_impact(ti, [
        (210.0, 0.62, 0.038),
        (385.0, 0.56, 0.026),
        (680.0, 0.44, 0.019),
    ], pitch_droop=0.16, droop_tau=0.009) * ad_env(ni, 0.001, 0.095)
    crack = fft_filter(in_n, low_hz=720.0, high_hz=4800.0) * ad_env(ni, 0.0007, 0.024) * 2.15

    # Dusty shockwave rumble & expanding air hiss
    shock = fft_filter(colored_noise(rng, ni, slope=-0.75), low_hz=45.0, high_hz=280.0) * ad_env(ni, 0.006, 0.28) * 1.15
    dust = fft_filter(colored_noise(rng, ni, slope=-0.15), low_hz=580.0, high_hz=3800.0) * ad_env(ni, 0.015, 0.24) * 0.92

    add_at(mix, sub + palm * 1.05 + crack + shock * 0.78 + dust, 0.052, gain=1.0)
    mix = saturate(mix, drive=1.75, bias=0.06)
    return room_reverb(mix, wet=0.24, decay=0.52, damp=0.45, size=1.2)


def gen_reinforced_thud():
    # Dull hollow double-tap rejection knock
    rng = np.random.default_rng(110)
    n = int(round(SR * 0.34))
    mix = np.zeros(n, dtype=np.float64)

    for start_s, gain, pitch_mul in ((0.006, 1.0, 1.0), (0.148, 0.78, 0.88)):
        tk = t_arr(0.17)
        knock = modal_impact(tk, [
            (126.0 * pitch_mul, 0.52, 0.044),
            (218.0 * pitch_mul, 0.62, 0.034),
            (360.0 * pitch_mul, 0.46, 0.024),
            (615.0 * pitch_mul, 0.28, 0.016),
        ], pitch_droop=0.10, droop_tau=0.008) * ad_env(len(tk), 0.0012, 0.085)
        tap = fft_filter(colored_noise(rng, len(tk), slope=-0.25), low_hz=420.0, high_hz=2200.0) * ad_env(len(tk), 0.001, 0.014) * 0.90
        add_at(mix, knock + tap, start_s, gain=gain)

    return room_reverb(saturate(mix, drive=1.35, bias=0.03), wet=0.12, decay=0.26, damp=0.58, size=0.6)


def gen_roomba_bonk():
    # Hollow plastic bumper bonk + little servo whine chirp
    rng = np.random.default_rng(111)
    n = int(round(SR * 0.36))
    mix = np.zeros(n, dtype=np.float64)

    # Hollow ABS plastic bumper impact
    tb = t_arr(0.16)
    plastic = modal_impact(tb, [
        (188.0, 0.62, 0.040),
        (345.0, 0.48, 0.028),
        (535.0, 0.28, 0.019),
        (810.0, 0.14, 0.012),
    ], pitch_droop=0.19, droop_tau=0.011) * ad_env(len(tb), 0.001, 0.085)
    # Bumper microswitch click
    sw = fft_filter(colored_noise(rng, len(tb), slope=0.05), low_hz=1800.0, high_hz=6400.0) * ad_env(len(tb), 0.0005, 0.007) * 0.95
    add_at(mix, plastic + sw, 0.004, gain=1.0)

    # Tiny robot servo whine chirp ("bwoop-bweep!")
    ts = t_arr(0.24)
    u = ts / 0.24
    u_hi = np.maximum(0.0, (u - 0.45) / 0.55)
    f_servo = np.where(u < 0.45, 820.0 - 220.0 * (u / 0.45), 600.0 + 920.0 * (u_hi ** 0.85))
    f_servo += 26.0 * np.sin(2.0 * np.pi * 48.0 * ts)
    ph = phase_from_freq(f_servo)
    servo = (0.58 * np.sin(ph) + 0.30 * np.sin(2.0 * ph) + 0.16 * polyblep_saw(f_servo * 0.5))
    servo = fft_filter(servo, low_hz=350.0, high_hz=4400.0) * ad_env(len(ts), 0.008, 0.15)
    add_at(mix, servo, 0.055, gain=0.58)

    return room_reverb(saturate(mix, drive=1.4, bias=0.04), wet=0.12, decay=0.25, damp=0.5, size=0.65)


def gen_sad_kazoo():
    # Funny brassy buzz-reed descending "womp-womp-wooomp" comedy sting!
    rng = np.random.default_rng(112)
    n = int(round(SR * 1.55))
    mix = np.zeros(n, dtype=np.float64)

    # (start, dur, f_start, f_end, vib_hz, vib_depth, gain)
    notes = [
        (0.015, 0.255, 233.1, 221.0, 5.5, 2.2, 0.90),  # womp
        (0.315, 0.255, 214.0, 202.0, 5.8, 3.0, 0.94),  # womp
        (0.615, 0.860, 196.0, 146.0, 6.4, 9.5, 1.00),  # wooooomp~
    ]
    for st, dur, f0, f1, vh, vd, gain in notes:
        tn = t_arr(dur)
        nn = len(tn)
        u = tn / dur
        glide = f0 + (f1 - f0) * (u ** 1.35)
        vib = vd * (0.2 + 0.8 * u) * np.sin(2.0 * np.pi * vh * tn)
        freq = glide + vib
        ph = phase_from_freq(freq)
        # Authentic kazoo waxed-paper membrane buzz: saw + asymmetric clipped sine + brass harmonics
        raw = 0.55 * polyblep_saw(freq) + 0.55 * np.sin(ph) + 0.35 * np.sin(2.0 * ph)
        buzz = saturate(raw, drive=2.8, bias=0.22)
        # Breathy puff on onset
        puff = fft_filter(colored_noise(rng, nn, slope=-0.2), low_hz=450.0, high_hz=2800.0) * ad_env(nn, 0.006, 0.045) * 0.22
        src = buzz + puff
        # Nasal kazoo vocal formants (extra brassy wax-paper buzz in upper mid!)
        body = (
            svf_filter(src, 520.0 + 90.0 * (1.0 - u), q=3.2, mode="bp") * 0.68
            + svf_filter(src, 1340.0 - 160.0 * u, q=3.8, mode="bp") * 0.68
            + svf_filter(src, 2480.0, q=3.2, mode="bp") * 0.58
        )
        # Cute round "wa-womp" attack envelope
        atk = np.sin(np.pi * 0.5 * np.clip(tn / 0.028, 0.0, 1.0)) ** 1.2
        rel = np.clip((dur - tn) / (0.045 if dur < 0.4 else 0.14), 0.0, 1.0) ** 1.4
        env = atk * rel * (0.9 + 0.1 * np.exp(-tn * 8.0))
        add_at(mix, body * env, st, gain=gain)

    return room_reverb(mix, wet=0.14, decay=0.35, damp=0.46, size=0.8)


def gen_squeak_happy():
    # Cute lively pitched hamster double-chirp
    rng = np.random.default_rng(113)
    n = int(round(SR * 0.34))
    mix = np.zeros(n, dtype=np.float64)

    chirps = [
        (0.006, 0.115, 1480.0, 2980.0, 2420.0, 0.90),
        (0.142, 0.160, 1860.0, 3920.0, 3180.0, 1.00),
    ]
    for st, dur, f0, fpeak, fend, gain in chirps:
        tc = t_arr(dur)
        u = tc / dur
        # Smooth arched cute pitch curve
        u_dn = np.maximum(0.0, (u - 0.55) / 0.45)
        arc = np.where(
            u < 0.55,
            f0 + (fpeak - f0) * np.sin(np.pi * 0.5 * (u / 0.55)),
            fpeak + (fend - fpeak) * (u_dn ** 1.2),
        )
        sparkle = 65.0 * np.sin(2.0 * np.pi * 32.0 * tc) * u
        ph = phase_from_freq(arc + sparkle)
        sig = 0.78 * np.sin(ph) + 0.22 * np.sin(2.0 * ph + 0.3) + 0.07 * np.sin(3.0 * ph)
        breath = fft_filter(colored_noise(rng, len(tc), slope=0.1), low_hz=2600.0, high_hz=7600.0) * 0.12
        # Tiny rodent mouth-click onset
        click = fft_filter(colored_noise(rng, len(tc), slope=0.2), low_hz=3200.0, high_hz=8500.0) * ad_env(len(tc), 0.0006, 0.004) * 0.28
        env = np.sin(np.pi * u) ** 0.72
        voiced = svf_filter(sig + breath, arc * 1.02, q=2.2, mode="bp") * 0.65 + sig * 0.55
        add_at(mix, voiced * env + click, st, gain=gain)

    return room_reverb(mix, wet=0.09, decay=0.22, damp=0.5, size=0.55)


def gen_squeak_scared():
    # Tiny panicked warbling high squeak
    rng = np.random.default_rng(114)
    t = t_arr(0.42)
    n = len(t)
    u = t / 0.42

    # Sharp startle pitch spike then shaking downward squeal
    base = 2150.0 + 1950.0 * np.exp(-((u - 0.14) / 0.12) ** 2) - 920.0 * (u ** 1.15)
    warble = (260.0 + 190.0 * np.exp(-u * 2.5)) * np.sin(2.0 * np.pi * (31.0 * t + 1.5 * np.sin(2.0 * np.pi * 6.0 * t)))
    jitter = fft_filter(rng.standard_normal(n), low_hz=5.0, high_hz=42.0) * 85.0
    freq = np.clip(base + warble + jitter, 900.0, 5600.0)
    ph = phase_from_freq(freq)

    # Strained tiny voice harmonics + panicked breathy air rasp
    voice = 0.68 * np.sin(ph) + 0.30 * np.sin(2.0 * ph) + 0.16 * np.sin(3.0 * ph)
    voice = saturate(voice, drive=1.45, bias=0.08)
    rasp = fft_filter(colored_noise(rng, n, slope=0.1), low_hz=2800.0, high_hz=8800.0) * 0.24

    env = ad_env(n, 0.006, 0.24) * np.clip((0.415 - t) / 0.06, 0.0, 1.0)
    # Rapid panicked amplitude flutter
    env *= 0.78 + 0.22 * np.sin(2.0 * np.pi * 31.0 * t + 0.6)
    mix = (voice + rasp) * env

    # Quick panicked inhale chirp at t=0
    tin = t_arr(0.025)
    inh = fft_filter(colored_noise(rng, len(tin), slope=0.2), low_hz=3500.0, high_hz=9000.0) * np.hanning(len(tin)) * 0.3
    add_at(mix, inh, 0.0, gain=1.0)
    return room_reverb(mix, wet=0.11, decay=0.26, damp=0.45, size=0.6)


def gen_thunder_boom():
    # Dramatic sharp lightning crack + chest-shaking boom + rolling storm rumble
    rng = np.random.default_rng(115)
    t = t_arr(2.40)
    n = len(t)
    mix = np.zeros(n, dtype=np.float64)

    # Double-stroke lightning crack (bold mid-high snap!)
    for st, gain in ((0.008, 1.15), (0.068, 0.78)):
        tc = t_arr(0.24)
        cn = colored_noise(rng, len(tc), slope=0.05)
        crack = fft_filter(cn, low_hz=380.0, high_hz=8800.0) * ad_env(len(tc), 0.001, 0.042)
        snap = crackle_train(rng, len(tc), rate_hz=135.0, decay_ms=3.2, amp_pow=0.95)
        snap = fft_filter(snap, low_hz=680.0, high_hz=7600.0) * ad_env(len(tc), 0.0008, 0.065)
        add_at(mix, crack * 1.15 + snap * 1.5, st, gain=gain)

    # Low impact boom (translated harmonics for phone speakers!)
    tb = t_arr(1.3)
    f_sub = 98.0 * np.exp(-tb * 7.5) + 38.0
    sub_ph = phase_from_freq(f_sub)
    boom = (0.72 * np.sin(sub_ph) + 0.48 * np.sin(2.0 * sub_ph) + 0.28 * np.sin(3.0 * sub_ph))
    boom *= ad_env(len(tb), 0.008, 0.34)
    add_at(mix, boom, 0.018, gain=0.92)

    # Rolling echoed distant rumble swells (0.04 - 2.38s)
    brown = colored_noise(rng, n, slope=-0.95)
    pink = colored_noise(rng, n, slope=-0.50)
    swell = (
        0.55 * np.exp(-((t - 0.14) / 0.18) ** 2)
        + 0.72 * np.exp(-((t - 0.56) / 0.28) ** 2)
        + 0.58 * np.exp(-((t - 1.05) / 0.35) ** 2)
        + 0.40 * np.exp(-((t - 1.62) / 0.40) ** 2)
    )
    swell *= ad_env(n, 0.012, 1.35)
    # Slowly darken cutoff as echo travels across sky
    fc_roll = 140.0 + 780.0 * np.exp(-t * 1.8) + 180.0 * swell
    rumble = svf_filter(brown * 1.4 + pink * 0.55, fc_roll, q=0.95, mode="lp") * swell * 1.8
    mix += rumble

    mix = saturate(mix, drive=1.65, bias=0.04)
    return room_reverb(mix, wet=0.28, decay=0.72, damp=0.52, size=1.8)


def gen_tv_scare():
    # CRT degauss whine + eerie mains buzz + gritty static burst, SEAMLESS LOOP (1.20s)
    rng = np.random.default_rng(116)
    dur = 1.20
    n = int(round(SR * dur))
    xf = 0.20
    n_ext = n + int(round(SR * xf))
    u = np.arange(n, dtype=np.float64) / n

    # CRT mains buzz (strict integer cycles: 60Hz=72, 120Hz=144, 180Hz=216)
    hum = (
        0.34 * np.sin(2.0 * np.pi * 72 * u)
        + 0.28 * np.sin(2.0 * np.pi * 144 * u + 0.4)
        + 0.16 * np.sin(2.0 * np.pi * 216 * u + 0.9)
    )
    # Haunting CRT flyback harmonic shimmer (kept gentle & periodic ~ 3.2 kHz / 6.4 kHz)
    fly = (
        0.10 * np.sin(2.0 * np.pi * 3840 * u)
        + 0.05 * np.sin(2.0 * np.pi * 7680 * u)
    )
    # Eerie degauss warble coil sweep (2 cycles per loop)
    deg_wob = np.sin(2.0 * np.pi * 2.0 * u)
    deg_ph = 2.0 * np.pi * (384 * u + 22.0 * deg_wob)
    degauss = (0.30 * np.sin(deg_ph) + 0.16 * np.sin(2.0 * deg_ph)) * (0.55 + 0.45 * np.sin(2.0 * np.pi * 2.0 * u + 0.3) ** 2)

    # Gritty TV snow static with periodic sync-bar flutter & 3 eerie surge bursts
    st_raw = equal_power_loop(colored_noise(rng, n_ext, slope=0.1, circular=True), xf)
    crk = equal_power_loop(crackle_train(rng, n_ext, rate_hz=110.0, decay_ms=1.5, amp_pow=1.3), xf)
    sync_am = 0.65 + 0.35 * np.sin(2.0 * np.pi * 72.0 * u)
    surge = (
        0.48
        + 0.52 * np.exp(-((u - 0.22) / 0.08) ** 2)
        + 0.42 * np.exp(-((u - 0.60) / 0.06) ** 2)
        + 0.55 * np.exp(-((u - 0.86) / 0.07) ** 2)
    )
    static_bp = fft_filter(st_raw, low_hz=550.0, high_hz=8800.0, circular=True) * sync_am * surge * 0.72
    crk_bp = fft_filter(crk, low_hz=1400.0, high_hz=11000.0, circular=True) * surge * 0.85

    mix = hum * 0.50 + fly + degauss * 0.62 + static_bp + crk_bp
    return saturate(mix, drive=1.65, bias=0.04)


def gen_vacuum_roar():
    # Rich turbine suction hum + swirling air-rush bandpass, SEAMLESS LOOP (2.00s)
    rng = np.random.default_rng(117)
    dur = 2.00
    n = int(round(SR * dur))
    xf = 0.30
    n_ext = n + int(round(SR * xf))
    u = np.arange(n, dtype=np.float64) / n

    # Dual slightly detuned turbine impellers (strictly periodic in 2.00s!)
    # 264 cycles = 132 Hz, 268 cycles = 134 Hz -> organic 2 Hz suction beat!
    sway = 0.5 - 0.5 * np.cos(2.0 * np.pi * 2.0 * u)
    wob = 0.8 * np.sin(2.0 * np.pi * 2.0 * u)
    ph1 = 2.0 * np.pi * (264 * u + wob)
    ph2 = 2.0 * np.pi * (268 * u - wob * 0.6)
    turbine = (
        0.48 * np.sin(ph1) + 0.34 * np.sin(ph2)
        + 0.30 * np.sin(2.0 * ph1 + 0.2) + 0.20 * np.sin(2.0 * ph2)
        + 0.16 * np.sin(3.0 * ph1 + 0.6) + 0.10 * np.sin(4.0 * ph1)
        + 0.18 * np.sin(2.0 * np.pi * 132 * u)  # 66 Hz chassis sub hum
    )
    # High-speed nozzle whine harmonic
    whine = 0.13 * np.sin(2.0 * np.pi * (1056 * u + wob * 3.0)) + 0.08 * np.sin(2.0 * np.pi * (1584 * u + wob * 4.0))

    # Swirling hose air-rush bandpass
    pink_raw = equal_power_loop(colored_noise(rng, n_ext, slope=-0.42, circular=True), xf)
    hose_fc = 580.0 + 360.0 * sway + 140.0 * np.sin(2.0 * np.pi * 6.0 * u)
    hose = svf_circular(pink_raw, hose_fc, q=2.4, mode="bp") * (0.72 + 0.28 * sway)
    intake = fft_filter(pink_raw, low_hz=1250.0, high_hz=6400.0, circular=True) * (0.58 + 0.26 * sway)
    low_rush = fft_filter(pink_raw, low_hz=75.0, high_hz=320.0, circular=True) * 0.55

    mix = turbine * 0.45 + whine * 0.55 + hose * 0.90 + intake * 0.52 + low_rush * 0.55
    mix = saturate(mix, drive=1.55, bias=0.04)
    return fft_filter(mix, low_hz=45.0, high_hz=8500.0, circular=True)


def gen_water_drip():
    # Resonant glassy porcelain droplet plink (Minnaert bubble pitch rise!)
    rng = np.random.default_rng(118)
    t = t_arr(0.32)
    n = len(t)

    # Classic rising Minnaert bubble frequency
    f_bub = 820.0 * (1.0 + 0.95 * (1.0 - np.exp(-t / 0.024)))
    ph = phase_from_freq(f_bub)
    bubble = (np.sin(ph) + 0.14 * np.sin(2.0 * ph + 0.2)) * ad_env(n, 0.0022, 0.056)

    # Subtle secondary micro-plink echo of surface ring
    t2 = t_arr(0.18)
    f2 = 1650.0 * (1.0 + 0.45 * (1.0 - np.exp(-t2 / 0.018)))
    bub2 = np.sin(phase_from_freq(f2)) * ad_env(len(t2), 0.0018, 0.030) * 0.26

    # Glassy porcelain basin harmonic ping
    basin = modal_impact(t, [
        (2290.0, 0.16, 0.038),
        (3680.0, 0.09, 0.024),
    ]) * ad_env(n, 0.001, 0.06)

    # Tiny wet impact click
    splash = fft_filter(colored_noise(rng, n, slope=0.1), low_hz=2400.0, high_hz=7200.0) * ad_env(n, 0.0007, 0.006) * 0.24

    mix = bubble * 1.05 + basin + splash
    add_at(mix, bub2, 0.042, gain=1.0)
    return room_reverb(mix, wet=0.20, decay=0.40, damp=0.38, size=0.85)


def gen_wheel_spin():
    # Rhythmic tiny metal bearing squeak + rapid cage clatter (4 revs in 0.48s)
    rng = np.random.default_rng(119)
    n = int(round(SR * 0.48))
    mix = np.zeros(n, dtype=np.float64)

    hits = (0.015, 0.130, 0.248, 0.366)
    for idx, st in enumerate(hits):
        # Metal wire-cage clatter tick (adds crisp mid mechanical body!)
        tc = t_arr(0.068)
        pm = 1.0 + 0.05 * (idx % 2)
        clack = modal_impact(tc, [
            (480.0 * pm, 0.46, 0.016),
            (920.0 * pm, 0.38, 0.012),
            (1880.0 * pm, 0.34, 0.012),
            (2960.0 * pm, 0.24, 0.009),
        ]) * ad_env(len(tc), 0.0007, 0.020)
        rat = fft_filter(colored_noise(rng, len(tc), slope=0.0), low_hz=500.0, high_hz=3800.0) * ad_env(len(tc), 0.0006, 0.011) * 0.65
        add_at(mix, clack + rat, st, gain=1.0 - 0.07 * idx)

        # Cute rhythmic metal bearing squeak ("eeek!") with crisp silent gap between revs
        ts = t_arr(0.058)
        u = ts / 0.058
        fsq = (2340.0 + 380.0 * np.sin(np.pi * u) + 85.0 * np.sin(2.0 * np.pi * 45.0 * ts)) * (0.97 + 0.04 * (idx % 2))
        ph = phase_from_freq(fsq)
        sq = (0.72 * np.sin(ph) + 0.22 * np.sin(2.0 * ph))
        sq = svf_filter(sq, fsq, q=5.0, mode="bp") * np.sin(np.pi * u) ** 1.35
        add_at(mix, sq, st + 0.024, gain=0.46 - 0.04 * idx)

    return room_reverb(mix, wet=0.09, decay=0.20, damp=0.45, size=0.55)


# ---------------------------------------------------------------------------
# 6 New Game-Feel SFX
# ---------------------------------------------------------------------------

def gen_footstep_patter():
    # Light rapid tiny hamster paw taps for running (4 cute soft steps!)
    rng = np.random.default_rng(201)
    n = int(round(SR * 0.32))
    mix = np.zeros(n, dtype=np.float64)
    steps = (
        (0.008, 1.00, 1.00),
        (0.086, 0.84, 1.12),
        (0.164, 0.94, 0.95),
        (0.242, 0.78, 1.18),
    )
    for st, gain, pm in steps:
        tp = t_arr(0.062)
        pad = np.sin(phase_from_freq(240.0 * pm * np.exp(-tp * 32.0) + 96.0)) * ad_env(len(tp), 0.001, 0.017) * 0.68
        scritch = fft_filter(colored_noise(rng, len(tp), slope=-0.1), low_hz=820.0 * pm, high_hz=4800.0) * ad_env(len(tp), 0.0008, 0.015) * 0.78
        add_at(mix, pad + scritch, st, gain=gain)
    return room_reverb(mix, wet=0.08, decay=0.18, damp=0.55, size=0.5)


def gen_jump_boing():
    # Tiny agile springy hop puff (charming, light, modern — not goofy cartoon!)
    rng = np.random.default_rng(202)
    t = t_arr(0.22)
    n = len(t)
    u = t / 0.22

    # Crisp upward elastic pitch hop
    f_hop = 215.0 + 445.0 * (1.0 - np.exp(-t / 0.048))
    hop = (np.sin(phase_from_freq(f_hop)) + 0.16 * np.sin(2.0 * phase_from_freq(f_hop))) * ad_env(n, 0.003, 0.055) * 0.82

    # Airy paw push-off whoosh
    wn = colored_noise(rng, n, slope=-0.2)
    puff = svf_filter(wn, 480.0 + 1850.0 * u, q=1.5, mode="bp") * ad_env(n, 0.002, 0.042) * 0.92
    # Tiny toe-spring flick
    flick = modal_impact(t, [(680.0, 0.18, 0.014), (1190.0, 0.10, 0.009)]) * ad_env(n, 0.001, 0.025)

    return room_reverb(hop + puff + flick, wet=0.08, decay=0.20, damp=0.5, size=0.5)


def gen_land_soft():
    # Soft cushioned landing pat
    rng = np.random.default_rng(203)
    n = int(round(SR * 0.20))
    mix = np.zeros(n, dtype=np.float64)

    for st, gain, pm in ((0.004, 1.0, 1.0), (0.030, 0.42, 1.15)):
        tl = t_arr(0.14)
        thud = np.sin(phase_from_freq(155.0 * pm * np.exp(-tl * 26.0) + 58.0)) * ad_env(len(tl), 0.002, 0.032) * 0.88
        fur = fft_filter(colored_noise(rng, len(tl), slope=-0.35), low_hz=450.0, high_hz=2600.0) * ad_env(len(tl), 0.0015, 0.024) * 0.58
        add_at(mix, thud + fur, st, gain=gain)
    return room_reverb(mix, wet=0.09, decay=0.20, damp=0.55, size=0.55)


def gen_plug_click():
    # Crisp heavy plastic/brass outlet plug-in snap + hum chirp!
    rng = np.random.default_rng(204)
    n = int(round(SR * 0.38))
    mix = np.zeros(n, dtype=np.float64)

    # Phase 1: brass prong slide-in scrape (0.00 - 0.048s)
    tz = t_arr(0.052)
    scrape = svf_filter(colored_noise(rng, len(tz), slope=0.05), 2400.0 + 1800.0 * (tz / 0.052), q=3.2, mode="bp")
    scrape *= np.sin(np.pi * tz / 0.052) * 0.48
    add_at(mix, scrape, 0.002, gain=1.0)

    # Phase 2: tactile ABS shell clack + brass leaf-spring snap (0.048s)
    tc = t_arr(0.14)
    clack = modal_impact(tc, [
        (390.0, 0.58, 0.022),
        (760.0, 0.46, 0.016),
        (1460.0, 0.34, 0.010),
        (3180.0, 0.24, 0.008),
    ], pitch_droop=0.08, droop_tau=0.006) * ad_env(len(tc), 0.0006, 0.045)
    snap = fft_filter(colored_noise(rng, len(tc), slope=0.1), low_hz=1800.0, high_hz=8200.0) * ad_env(len(tc), 0.0005, 0.007) * 0.85
    add_at(mix, clack + snap, 0.048, gain=1.05)

    # Phase 3: power-on micro contact spark + satisfying warm hum chirp
    th = t_arr(0.28)
    hum = (0.36 * np.sin(2.0 * np.pi * 120.0 * th) + 0.18 * np.sin(2.0 * np.pi * 240.0 * th)) * ad_env(len(th), 0.012, 0.10)
    f_ch = 520.0 + 180.0 * (1.0 - np.exp(-th / 0.04))
    chime = (np.sin(phase_from_freq(f_ch)) + 0.2 * np.sin(2.0 * phase_from_freq(f_ch))) * ad_env(len(th), 0.006, 0.075) * 0.30
    spark = crackle_train(rng, len(th), rate_hz=110.0, decay_ms=1.0, amp_pow=1.5)
    spark = fft_filter(spark, low_hz=2600.0, high_hz=10000.0) * ad_env(len(th), 0.001, 0.018) * 0.7
    add_at(mix, hum + chime + spark, 0.068, gain=0.95)

    return room_reverb(saturate(mix, drive=1.4, bias=0.04), wet=0.11, decay=0.24, damp=0.45, size=0.6)


def gen_mouse_snap():
    # Terrifying crisp high-tension spring twang + brutal wood slap!
    rng = np.random.default_rng(205)
    n = int(round(SR * 0.62))
    mix = np.zeros(n, dtype=np.float64)

    # Layer 1: Karplus-Strong high-tension coiled steel spring release twang (at 0.002s, resonant sustain!)
    tw_n = int(round(SR * 0.58))
    twang = karplus_strong(rng, tw_n, freq_hz=440.0, decay=0.9965, brightness=0.78, pluck_len_ms=3.5, pitch_end_hz=285.0)
    twang2 = karplus_strong(rng, tw_n, freq_hz=980.0, decay=0.9945, brightness=0.84, pluck_len_ms=2.2, pitch_end_hz=760.0)
    tw_mix = fft_filter(twang * 1.4 + twang2 * 0.75, low_hz=220.0, high_hz=6800.0) * ad_env(tw_n, 0.0008, 0.25)
    add_at(mix, tw_mix, 0.002, gain=1.25)

    # Layer 2: Brutal steel bail slamming oak plank (at 0.020s)
    ts = t_arr(0.56)
    oak = modal_impact(ts, [
        (142.0, 0.58, 0.068),
        (248.0, 0.68, 0.056),
        (445.0, 0.56, 0.042),
        (760.0, 0.42, 0.032),
        (1420.0, 0.44, 0.048),  # steel wire ring sustain
        (2280.0, 0.34, 0.036),
        (3620.0, 0.22, 0.020),
    ], pitch_droop=0.12, droop_tau=0.008) * ad_env(len(ts), 0.0006, 0.24)
    slap_crack = fft_filter(colored_noise(rng, len(ts), slope=0.05), low_hz=780.0, high_hz=9200.0) * ad_env(len(ts), 0.0004, 0.020) * 1.65
    punch = np.sin(phase_from_freq(190.0 * np.exp(-ts * 24.0) + 58.0)) * ad_env(len(ts), 0.0008, 0.055) * 0.65
    add_at(mix, oak + slap_crack + punch, 0.020, gain=1.10)

    # Tiny wire-bail micro-rebounds
    for st, gain in ((0.058, 0.34), (0.092, 0.18)):
        tr = t_arr(0.08)
        rb = modal_impact(tr, [(420.0, 0.4, 0.015), (1950.0, 0.35, 0.016), (3400.0, 0.2, 0.010)])
        add_at(mix, rb, st, gain=gain)

    mix = saturate(mix, drive=1.8, bias=0.05)
    return room_reverb(mix, wet=0.16, decay=0.38, damp=0.40, size=0.85)


def gen_ui_tap():
    # Clean subtle warm wooden/soft UI click for Android buttons
    rng = np.random.default_rng(206)
    t = t_arr(0.11)
    n = len(t)
    # Rounded warm marimba/woodblock pip
    f = 540.0 * np.exp(-t * 14.0) + 365.0
    pip = (np.sin(phase_from_freq(f)) + 0.18 * np.sin(2.0 * phase_from_freq(f))) * ad_env(n, 0.0014, 0.019)
    # Subtle soft finger-click transient
    clk = fft_filter(colored_noise(rng, n, slope=-0.1), low_hz=1100.0, high_hz=4200.0) * ad_env(n, 0.0006, 0.004) * 0.32
    return room_reverb(pip + clk, wet=0.06, decay=0.16, damp=0.55, size=0.4)


# ---------------------------------------------------------------------------
# Build Registry & Verification
# ---------------------------------------------------------------------------

GENERATORS = [
    ("sfx_blender_whir.wav", gen_blender_whir, True, 1.0),
    ("sfx_blood_splat.wav", gen_blood_splat, False, 1.05),
    ("sfx_book_slam.wav", gen_book_slam, False, 1.05),
    ("sfx_cardboard_rip.wav", gen_cardboard_rip, False, 1.0),
    ("sfx_chew_crunch.wav", gen_chew_crunch, False, 1.05),
    ("sfx_electric_zap.wav", gen_electric_zap, False, 1.05),
    ("sfx_glue_squelch.wav", gen_glue_squelch, False, 1.0),
    ("sfx_hairdryer_pop.wav", gen_hairdryer_pop, True, 0.9),
    ("sfx_hand_slam.wav", gen_hand_slam, False, 1.15),
    ("sfx_reinforced_thud.wav", gen_reinforced_thud, False, 1.0),
    ("sfx_roomba_bonk.wav", gen_roomba_bonk, False, 1.0),
    ("sfx_sad_kazoo.wav", gen_sad_kazoo, False, 1.05),
    ("sfx_squeak_happy.wav", gen_squeak_happy, False, 1.0),
    ("sfx_squeak_scared.wav", gen_squeak_scared, False, 1.0),
    ("sfx_thunder_boom.wav", gen_thunder_boom, False, 1.1),
    ("sfx_tv_scare.wav", gen_tv_scare, True, 1.0),
    ("sfx_vacuum_roar.wav", gen_vacuum_roar, True, 1.0),
    ("sfx_water_drip.wav", gen_water_drip, False, 1.0),
    ("sfx_wheel_spin.wav", gen_wheel_spin, False, 1.0),
    # 6 new game-feel SFX
    ("sfx_footstep_patter.wav", gen_footstep_patter, False, 1.35),
    ("sfx_jump_boing.wav", gen_jump_boing, False, 1.0),
    ("sfx_land_soft.wav", gen_land_soft, False, 1.0),
    ("sfx_plug_click.wav", gen_plug_click, False, 1.05),
    ("sfx_mouse_snap.wav", gen_mouse_snap, False, 1.15),
    ("sfx_ui_tap.wav", gen_ui_tap, False, 1.0),
]


def verify_all():
    print("\n=== AUDIO v2 VERIFICATION REPORT ===")
    total_bytes = 0
    all_ok = True
    expected = set(EXISTING_19 + NEW_6)
    actual_wavs = {f for f in os.listdir(OUT_DIR) if f.endswith(".wav")}
    if actual_wavs != expected:
        print(f"[FAIL] File set mismatch! missing={expected - actual_wavs} extra={actual_wavs - expected}")
        all_ok = False

    print(f"{'FILE':26s} {'DUR':>5s} {'KB':>6s} {'PEAK':>7s} {'RMS':>7s} {'CENT':>6s} {'DC':>8s} {'EDGE/SEAM'}")
    for fname in sorted(expected):
        path = os.path.join(OUT_DIR, fname)
        sz = os.path.getsize(path)
        total_bytes += sz
        with wave.open(path, "rb") as wf:
            ch = wf.getnchannels()
            sw = wf.getsampwidth()
            sr = wf.getframerate()
            nf = wf.getnframes()
            raw = wf.readframes(nf)
        if ch != 1 or sw != 2 or sr != SR or nf == 0:
            print(f"[FAIL] Bad WAV header for {fname}: ch={ch} sw={sw} sr={sr} nf={nf}")
            all_ok = False
        pcm = np.frombuffer(raw, dtype="<i2").astype(np.float64) / 32767.0
        finite = np.all(np.isfinite(pcm))
        clips = int(np.sum(np.abs(pcm) >= 0.9999))
        peak = float(np.max(np.abs(pcm)))
        peak_db = 20.0 * math.log10(max(peak, 1e-12))
        rms = math.sqrt(float(np.mean(pcm * pcm)) + 1e-12)
        rms_db = 20.0 * math.log10(rms)
        dc = float(np.mean(pcm))
        # Spectral centroid (Hz)
        spec = np.abs(np.fft.rfft(pcm))
        freqs = np.fft.rfftfreq(len(pcm), d=1.0 / SR)
        cent = float(np.sum(freqs * spec) / max(np.sum(spec), 1e-12))
        if fname in LOOP_FILES:
            step_rms = math.sqrt(float(np.mean(np.diff(pcm) ** 2)) + 1e-12)
            seam = abs(float(pcm[0] - pcm[-1]))
            ratio = seam / step_rms
            edge_str = f"LOOP seam={seam:.4f} ({ratio:.2f}x rms_step)"
            if ratio > 3.0:
                print(f"  [WARN] Loop seam ratio high on {fname}: {ratio:.2f}x")
                all_ok = False
        else:
            edge = max(abs(float(pcm[0])), abs(float(pcm[-1])))
            edge_str = f"end={edge:.5f}"
            if edge > 0.002:
                print(f"  [WARN] Non-zero one-shot edge on {fname}: {edge:.5f}")
                all_ok = False
        if not finite or clips > 0 or peak_db > -0.5 or abs(dc) > 0.005:
            print(f"  [FAIL] {fname}: finite={finite} clips={clips} peak_db={peak_db:.2f} dc={dc:.5f}")
            all_ok = False
        print(f"{fname:26s} {nf/SR:4.2f}s {sz/1024:5.1f} {peak_db:6.2f}d {rms_db:6.2f}d {cent:5.0f}H {dc:+.5f} {edge_str}")

    mb = total_bytes / (1024.0 * 1024.0)
    print(f"\nTOTAL: {len(actual_wavs)} files | {total_bytes:,} bytes | {mb:.3f} MB (target < 2.200 MB)")
    if mb >= 2.2:
        print("[FAIL] Total folder size exceeded 2.2 MB!")
        all_ok = False
    print(f"STATUS: {'PASS' if all_ok else 'FAIL'}")
    return all_ok


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    for name, fn, is_loop, drive in GENERATORS:
        sig = fn()
        # Longer smooth tail fade on dramatic reverbs, crisp short fade on snappy taps
        fi = 0.0012 if name in ("sfx_chew_crunch.wav", "sfx_mouse_snap.wav", "sfx_plug_click.wav", "sfx_ui_tap.wav") else 0.0018
        fo = 0.045 if name in ("sfx_thunder_boom.wav", "sfx_hand_slam.wav", "sfx_sad_kazoo.wav") else 0.016
        master_and_save(name, sig, is_loop=is_loop, fade_in_s=fi, fade_out_s=fo, soft_drive=drive)
        print(f"[AudioV2] Generated {name}")
    ok = verify_all()
    if not ok:
        raise SystemExit(1)


if __name__ == "__main__":
    main()

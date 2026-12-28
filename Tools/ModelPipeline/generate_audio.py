"""Synthesize a complete, royalty-free, itch.io-safe .wav audio suite for Squeak Out
(4 Act music loops + 18 expressive SFX) using Blender's bundled numpy + stdlib wave."""
import os
import wave
import numpy as np

SR = 22050
OUT_DIR = "/home/justy/Documents/GitHub/Hamster-Escape/Assets/_Project/Audio/SqueakOut"
os.makedirs(OUT_DIR, exist_ok=True)


def save_wav(name, samples):
    s = np.clip(samples, -0.98, 0.98)
    pcm = (s * 32767.0).astype(np.int16)
    path = os.path.join(OUT_DIR, name)
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    print(f"[Audio] Saved {name} ({len(samples) / SR:.2f}s)")


def t_arr(dur):
    return np.linspace(0.0, dur, int(SR * dur), endpoint=False)


def env_ad(n, a=0.01, d=0.15):
    a_n = max(1, int(SR * a))
    e = np.exp(-np.linspace(0, 1, n) / max(0.01, d))
    e[:a_n] *= np.linspace(0, 1, a_n)
    return e


def make_music_act1():
    # Cheerful bouncy ukulele-plucked major progression loop (8s)
    notes = [261.63, 329.63, 392.00, 523.25, 293.66, 369.99, 440.00, 587.33,
             329.63, 392.00, 493.88, 659.25, 349.23, 440.00, 523.25, 392.00]
    step = 0.25
    out = np.zeros(int(SR * step * len(notes) * 2), dtype=np.float32)
    for rep in range(2):
        for i, freq in enumerate(notes):
            start = int((rep * len(notes) + i) * step * SR)
            tt = t_arr(step * 1.4)
            sig = (np.sin(2 * np.pi * freq * tt) + 0.4 * np.sin(2 * np.pi * freq * 2 * tt) + 0.15 * np.sin(2 * np.pi * freq * 3 * tt))
            sig *= env_ad(len(tt), 0.005, 0.35) * 0.26
            end = min(len(out), start + len(sig))
            out[start:end] += sig[:end - start]
    save_wav("mus_act1_sunny.wav", out)


def make_music_act2():
    # Eerie slowed, slightly detuned music-box lullaby loop (8s)
    notes = [329.63, 392.00, 311.13, 293.66, 261.63, 293.66, 246.94, 220.00]
    step = 0.85
    out = np.zeros(int(SR * step * len(notes)), dtype=np.float32)
    for i, freq in enumerate(notes):
        f = freq * (0.985 if i % 2 else 1.012)
        start = int(i * step * SR)
        tt = t_arr(step * 1.6)
        sig = np.sin(2 * np.pi * f * tt) + 0.35 * np.sin(2 * np.pi * f * 2.02 * tt)
        sig *= env_ad(len(tt), 0.015, 0.52) * 0.28
        end = min(len(out), start + len(sig))
        out[start:end] += sig[:end - start]
    save_wav("mus_act2_lullaby.wav", out)


def make_music_act3():
    # Low refrigerator drone + unsettling clock ticks (6s loop)
    tt = t_arr(6.0)
    drone = 0.18 * np.sin(2 * np.pi * 55 * tt) + 0.12 * np.sin(2 * np.pi * 110.5 * tt) + 0.06 * np.sin(2 * np.pi * 165 * tt)
    for s in range(6):
        idx = int(s * SR)
        tk = t_arr(0.06)
        freq = 1650 if s % 2 == 0 else 1380
        tick = np.sin(2 * np.pi * freq * tk) * env_ad(len(tk), 0.001, 0.12) * 0.32
        drone[idx:idx + len(tick)] += tick
    save_wav("mus_act3_kitchen.wav", drone)


def make_music_act4():
    # Warm triumphant swelling chord fanfare (5s)
    tt = t_arr(5.0)
    swell = np.clip(tt / 1.2, 0, 1) * np.exp(-np.maximum(0, tt - 2.6) / 1.8)
    chord = sum(np.sin(2 * np.pi * f * tt) for f in (261.63, 329.63, 392.00, 523.25, 659.25)) / 5.0
    save_wav("mus_act4_choir.wav", chord * swell * 0.65)


def make_sfx():
    rng = np.random.default_rng(12)

    # Single flat hilarious deadpan kazoo note
    tt = t_arr(1.25)
    f = 220 - 18 * tt + 4 * np.sin(2 * np.pi * 7 * tt)
    phase = 2 * np.pi * np.cumsum(f) / SR
    kazoo = np.sign(np.sin(phase)) * 0.35 + 0.45 * np.sin(phase * 2) + 0.25 * np.sin(phase * 3)
    save_wav("sfx_sad_kazoo.wav", kazoo * env_ad(len(tt), 0.04, 0.72) * 0.55)

    # Ominous thunder boom
    tt = t_arr(1.8)
    noise = rng.normal(0, 1, len(tt))
    sub = np.sin(2 * np.pi * (68 - 22 * tt) * tt) * 0.7
    smooth = np.convolve(noise, np.ones(45) / 45.0, mode="same")
    save_wav("sfx_thunder_boom.wav", (sub + smooth * 1.4) * env_ad(len(tt), 0.015, 0.45) * 0.85)

    # Cute happy & scared squeaks
    tt = t_arr(0.24)
    p = 2 * np.pi * np.cumsum(1400 + 2400 * np.sin(tt * np.pi / 0.24)) / SR
    save_wav("sfx_squeak_happy.wav", np.sin(p) * env_ad(len(tt), 0.01, 0.5) * 0.45)

    tt = t_arr(0.32)
    p = 2 * np.pi * np.cumsum(2600 - 1100 * tt / 0.32 + 240 * np.sin(2 * np.pi * 24 * tt)) / SR
    save_wav("sfx_squeak_scared.wav", np.sin(p) * env_ad(len(tt), 0.008, 0.45) * 0.55)

    # Cardboard chew crunch & rip
    tt = t_arr(0.18)
    n = rng.normal(0, 1, len(tt)) * (np.sin(2 * np.pi * 32 * tt) > 0)
    save_wav("sfx_chew_crunch.wav", n * env_ad(len(tt), 0.005, 0.4) * 0.55)

    tt = t_arr(0.42)
    n = rng.normal(0, 1, len(tt)) * (0.4 + 0.6 * np.sin(2 * np.pi * 14 * tt))
    save_wav("sfx_cardboard_rip.wav", n * env_ad(len(tt), 0.01, 0.55) * 0.6)

    tt = t_arr(0.2)
    save_wav("sfx_reinforced_thud.wav", np.sin(2 * np.pi * 115 * tt) * env_ad(len(tt), 0.004, 0.22) * 0.75)

    # Crimson blood splat + squish
    tt = t_arr(0.45)
    n = rng.normal(0, 1, len(tt))
    lp = np.convolve(n, np.ones(18) / 18.0, mode="same")
    body = np.sin(2 * np.pi * (190 * np.exp(-tt * 7)) * tt)
    save_wav("sfx_blood_splat.wav", (lp * 1.9 + body * 0.65) * env_ad(len(tt), 0.005, 0.32) * 0.85)

    # Giant hand slam
    tt = t_arr(0.6)
    n = rng.normal(0, 1, len(tt))
    slap = (np.sin(2 * np.pi * (140 * np.exp(-tt * 9)) * tt) + 0.7 * n * np.exp(-tt * 18))
    save_wav("sfx_hand_slam.wav", slap * env_ad(len(tt), 0.004, 0.35) * 0.9)

    # Water drip plip
    tt = t_arr(0.22)
    p = 2 * np.pi * np.cumsum(620 + 920 * tt / 0.22) / SR
    save_wav("sfx_water_drip.wav", np.sin(p) * env_ad(len(tt), 0.005, 0.28) * 0.55)

    # Wheel squeak spin
    tt = t_arr(0.28)
    p = 2 * np.pi * np.cumsum(1850 + 380 * np.sin(2 * np.pi * 11 * tt)) / SR
    save_wav("sfx_wheel_spin.wav", np.sin(p) * env_ad(len(tt), 0.015, 0.55) * 0.35)

    # Blender roar
    tt = t_arr(1.2)
    n = rng.normal(0, 0.5, len(tt))
    saw = np.mod(tt * (180 + 260 * tt), 1.0) * 2 - 1
    save_wav("sfx_blender_whir.wav", (saw * 0.45 + n * 0.5) * env_ad(len(tt), 0.05, 0.85) * 0.7)

    # Vacuum suction roar
    tt = t_arr(1.4)
    n = np.convolve(rng.normal(0, 1, len(tt)), np.ones(12) / 12.0, mode="same")
    hum = np.sin(2 * np.pi * 130 * tt) * 0.35
    save_wav("sfx_vacuum_roar.wav", (n * 0.9 + hum) * env_ad(len(tt), 0.08, 0.9) * 0.65)

    # Electric zap
    tt = t_arr(0.55)
    saw = np.sign(np.sin(2 * np.pi * (420 + 180 * np.sin(2 * np.pi * 38 * tt)) * tt))
    save_wav("sfx_electric_zap.wav", saw * env_ad(len(tt), 0.005, 0.38) * 0.55)

    # Hair dryer ding + pop!
    tt = t_arr(0.65)
    ding = np.sin(2 * np.pi * 1920 * tt) * env_ad(len(tt), 0.002, 0.45) * 0.5
    pop_i = int(SR * 0.25)
    pt = t_arr(0.14)
    ding[pop_i:pop_i + len(pt)] += np.sin(2 * np.pi * (280 * np.exp(-pt * 18)) * pt) * env_ad(len(pt), 0.001, 0.25) * 0.9
    save_wav("sfx_hairdryer_pop.wav", ding)

    # Glue sticky squelch
    tt = t_arr(0.45)
    p = 2 * np.pi * np.cumsum(300 + 260 * np.sin(2 * np.pi * 12 * tt)) / SR
    save_wav("sfx_glue_squelch.wav", np.sin(p) * env_ad(len(tt), 0.01, 0.48) * 0.5)

    # TV scare static burst
    tt = t_arr(0.7)
    n = rng.normal(0, 1, len(tt))
    save_wav("sfx_tv_scare.wav", (n * 0.6 + np.sin(2 * np.pi * 880 * tt) * 0.35) * env_ad(len(tt), 0.002, 0.42) * 0.85)

    # Book slam + mousetrap snap
    tt = t_arr(0.5)
    thud = np.sin(2 * np.pi * (95 * np.exp(-tt * 8)) * tt) * 0.95 + rng.normal(0, 0.4, len(tt)) * np.exp(-tt * 28)
    save_wav("sfx_book_slam.wav", thud * env_ad(len(tt), 0.002, 0.3) * 0.9)

    # Soft plastic Roomba bonk
    tt = t_arr(0.22)
    save_wav("sfx_roomba_bonk.wav", np.sin(2 * np.pi * (240 * np.exp(-tt * 14)) * tt) * env_ad(len(tt), 0.002, 0.22) * 0.65)


if __name__ == "__main__":
    make_music_act1()
    make_music_act2()
    make_music_act3()
    make_music_act4()
    make_sfx()
    print("[Audio] All Squeak Out WAV files synthesized!")

#!/usr/bin/env python3
"""Generate SFX + ambience WAVs for Vessel Explorer (pure stdlib).

Output: VesselExplorer/Assets/_Project/Audio/{Sfx,Ambience}/*.wav
Deterministic; safe to re-run (overwrites in place).
"""
import argparse
from array import array
import sys
import math
import os
import random
import struct
import wave

SR = 44100
OUT_ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                        "..", "VesselExplorer", "Assets", "_Project", "Audio")


def write_wav(path, samples, right=None):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    channels = [samples] if right is None else [samples, right]
    frames = b"".join(
        struct.pack("<h", max(-32767, min(32767, int(c * 32767))))
        for i in range(len(samples))
        for c in [ch[i] for ch in channels])
    with wave.open(path, "wb") as w:
        w.setnchannels(len(channels))
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(frames)
    print("wrote", path, f"{len(samples)/SR:.2f}s")


def env(t, attack, release, total):
    """Linear attack + exponential-ish release envelope."""
    if t < attack:
        return t / attack
    return math.exp(-(t - attack) / release * 4.0)


def tone(freq, dur, amp=0.5, attack=0.01, release=0.15, sweep_to=None, harmonic=0.0):
    n = int(dur * SR)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / SR
        f = freq if sweep_to is None else freq + (sweep_to - freq) * (t / dur)
        phase += 2 * math.pi * f / SR
        s = math.sin(phase) + harmonic * math.sin(2 * phase)
        out.append(s * amp * env(t, attack, release, dur))
    return out


def mix(*tracks):
    n = max(len(t) for t in tracks)
    out = [0.0] * n
    for t in tracks:
        for i, s in enumerate(t):
            out[i] += s
    return normalize(out)


def concat(*tracks):
    out = []
    for t in tracks:
        out.extend(t)
    return normalize(out)


def normalize(samples, peak=0.7):
    m = max(1e-9, max(abs(s) for s in samples))
    k = peak / m
    return [s * k for s in samples]


def noise(dur, seed=7):
    rng = random.Random(seed)
    return [rng.uniform(-1, 1) for _ in range(int(dur * SR))]


def lowpass(samples, cutoff_hz, loop=False):
    """One-pole lowpass. loop=True: crossfade tail into head for seamless loop."""
    a = 1.0 - math.exp(-2 * math.pi * cutoff_hz / SR)
    out = []
    y = 0.0
    for s in samples:
        y += a * (s - y)
        out.append(y)
    if loop and len(out) > SR // 4:
        fade = SR // 2  # 0.5s crossfade tail -> head
        for i in range(fade):
            t = i / fade
            out[i] = out[i] * t + out[len(out) - fade + i] * (1 - t)
        out = out[: len(out) - fade]
    return normalize(out, 0.5)


def sine_drone(freq, dur, amp):
    return [amp * math.sin(2 * math.pi * freq * i / SR) for i in range(int(dur * SR))]


# --------------------------------------------------------------------- SFX

def gen_sfx(out):
    # select: soft glassy blip
    write_wav(os.path.join(out, "select.wav"),
              mix(tone(660, 0.10, 0.45, 0.005, 0.06), tone(990, 0.10, 0.20, 0.005, 0.06)))

    # grab: soft click/thock
    click = lowpass(noise(0.05, 3), 900)
    thock = tone(170, 0.09, 0.5, 0.002, 0.05)
    write_wav(os.path.join(out, "grab.wav"), mix(click, thock))

    # correct: C6-E6-G6 chime
    write_wav(os.path.join(out, "correct.wav"), concat(
        tone(1046, 0.12, 0.4, 0.004, 0.05), tone(1318, 0.12, 0.4, 0.004, 0.05),
        tone(1568, 0.22, 0.45, 0.004, 0.12)))

    # wrong: low descending buzz
    write_wav(os.path.join(out, "wrong.wav"), mix(
        tone(220, 0.30, 0.4, 0.004, 0.18, sweep_to=140, harmonic=0.4),
        tone(110, 0.30, 0.25, 0.004, 0.18)))

    # quest_done: rising three-note sparkle
    write_wav(os.path.join(out, "quest_done.wav"), concat(
        tone(784, 0.14, 0.4, 0.004, 0.06), tone(988, 0.14, 0.4, 0.004, 0.06),
        tone(1318, 0.30, 0.45, 0.004, 0.16)))

    # challenge_complete: short fanfare
    write_wav(os.path.join(out, "challenge_complete.wav"), concat(
        tone(523, 0.16, 0.4, 0.004, 0.06), tone(659, 0.16, 0.4, 0.004, 0.06),
        tone(784, 0.16, 0.4, 0.004, 0.06),
        mix(tone(1046, 0.55, 0.45, 0.004, 0.30), tone(1318, 0.55, 0.25, 0.004, 0.30),
            tone(784, 0.55, 0.2, 0.004, 0.30))))

    # teleport: airy sweep down
    sweep = tone(880, 0.35, 0.3, 0.02, 0.2, sweep_to=220)
    air = lowpass(noise(0.35, 11), 1200)
    write_wav(os.path.join(out, "teleport.wav"), mix(sweep, [a * 0.5 for a in air]))

    # swallow: descending gulp
    write_wav(os.path.join(out, "swallow.wav"), mix(
        tone(300, 0.32, 0.5, 0.01, 0.2, sweep_to=90),
        lowpass(noise(0.12, 5), 500)))

    # heartbeat: lub-dub
    lub = tone(58, 0.18, 0.7, 0.004, 0.08)
    dub = tone(50, 0.14, 0.5, 0.003, 0.06)
    gap = [0.0] * int(0.24 * SR)
    write_wav(os.path.join(out, "heartbeat.wav"), concat(lub, gap, dub))


# ----------------------------------------------------------------- ambience

def gen_ambience(out):
    # lab: quiet HVAC hum + soft filtered noise (seamless 6s loop)
    dur = 6.0
    hum = sine_drone(55, dur, 0.10)
    hum2 = sine_drone(110, dur, 0.03)
    air = lowpass(noise(dur, 21), 300, loop=True)
    write_wav(os.path.join(out, "ambience_lab.wav"),
              mix(hum, hum2, [a * 0.5 for a in air]))

    gen_vessel(out)


VESSEL_FRAMES = 12 * SR
TAU = 2 * math.pi


def circular_lowpass(samples, hz):
    """Solve y[-1] = y[VESSEL_FRAMES-1] for this periodic input, keeping all VESSEL_FRAMES samples."""
    decay = math.exp(-TAU * hz / SR)
    gain = 1 - decay
    y = 0.0
    for x in samples:
        y = decay * y + gain * x
    y /= 1 - decay ** len(samples)
    out = []
    for x in samples:
        y = decay * y + gain * x
        out.append(y)
    return out


def flow(seed, phase):
    rng = random.Random(seed)
    air = [rng.uniform(-1, 1) for _ in range(VESSEL_FRAMES)]
    # Soften the upper tail of the 140 Hz one-pole filter.
    air = circular_lowpass(circular_lowpass(air, 140), 650)
    mean = sum(air) / VESSEL_FRAMES
    # Preserve the approximate side level of the original stereo mix.
    return [2.1 * (x - mean) * (0.30 + 0.16 * math.sin(2*TAU*i/VESSEL_FRAMES + phase))
            for i, x in enumerate(air)]


def heartbeat():
    out = [0.0] * VESSEL_FRAMES
    for j in range(11):
        start = round(0.25 * SR + j * VESSEL_FRAMES / 11)
        for delay, hz, amp, duration, attack, release in (
            (0, 52, 0.10, 0.16, 0.004, 0.07),
            (0.22, 46, 0.06, 0.12, 0.003, 0.05),
        ):
            for i in range(round(duration * SR)):
                t = i / SR
                env = t / attack if t < attack else math.exp(-4 * (t-attack) / release)
                env *= min(1.0, (duration-t) / 0.005)
                out[(start + round(delay * SR) + i) % VESSEL_FRAMES] += amp * env * math.sin(TAU*hz*t)
    return out


def gen_vessel(out):
    """Render 11 consistent double beats over a continuous 12-second bed."""
    pulse = heartbeat()
    left, right = flow(71, 0), flow(87, 2.1)
    stereo = array('d')
    for i in range(VESSEL_FRAMES):
        a = TAU * 44 * i / SR
        drone = 0.60 * math.sin(a) + 0.1875 * math.sin(2*a) + 0.075 * math.sin(3*a)
        center = drone * (0.82 + 0.18 * math.sin(TAU*i/VESSEL_FRAMES)) + pulse[i]
        stereo.extend((center + left[i], center + right[i]))
    # Match the v2 file's average RMS for comparison, using one stereo gain.
    rms = math.sqrt(sum(x*x for x in stereo) / len(stereo))
    gain = min(10 ** (-18.62/20) / rms, 0.40 / max(map(abs, stereo)))
    pcm = array('h', (round(x * gain * 32767) for x in stereo))
    if sys.byteorder != 'little':
        pcm.byteswap()
    os.makedirs(out, exist_ok=True)
    path = os.path.join(out, "ambience_vessel.wav")
    with wave.open(path, "wb") as output:
        output.setparams((2, 2, SR, VESSEL_FRAMES, "NONE", "not compressed"))
        output.writeframes(pcm.tobytes())
    print("wrote", path, "12.00s stereo")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--vessel-only", action="store_true", help="Leave the lab and SFX untouched")
    args = parser.parse_args()
    if args.vessel_only:
        gen_vessel(os.path.join(OUT_ROOT, "Ambience"))
    else:
        gen_sfx(os.path.join(OUT_ROOT, "Sfx"))
        gen_ambience(os.path.join(OUT_ROOT, "Ambience"))

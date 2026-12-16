"""Turret sound effects, synthesised (SFX-TURRET-SERVO, SFX-TURRET-CLICK, SFX-TURRET-SHOT).

Run: python3 tools/audio/turret_sounds.py   ->  assets/audio/turret_servo.wav, turret_click.wav, turret_shot.wav
44.1 kHz, 16-bit mono. Deterministic (fixed random seed) so re-running gives identical files.
"""
import wave
from pathlib import Path

import numpy as np

RATE = 44100
OUT = Path(__file__).resolve().parents[2] / "assets" / "audio"
rng = np.random.default_rng(7)


def write(name, samples, peak=0.89):
    samples = samples / max(1e-9, np.max(np.abs(samples))) * peak
    data = (np.clip(samples, -1, 1) * 32767).astype("<i2")
    OUT.mkdir(parents=True, exist_ok=True)
    with wave.open(str(OUT / name), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(data.tobytes())
    print(OUT / name)


def envelope(n, attack, release):
    env = np.ones(n)
    a, r = int(attack * RATE), int(release * RATE)
    env[:a] = np.linspace(0, 1, a)
    env[n - r:] *= np.linspace(1, 0, r)
    return env


def lowpass(x, cutoff):
    # One-pole low-pass, good enough for shaping noise.
    a = np.exp(-2 * np.pi * cutoff / RATE)
    y = np.empty_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc = (1 - a) * v + a * acc
        y[i] = acc
    return y


def servo(seconds=0.5):
    """Electric servo whirr: a motor hum gliding up in pitch, with gear-noise texture."""
    n = int(seconds * RATE)
    t = np.arange(n) / RATE
    freq = 170 + 90 * (t / seconds) ** 0.7
    phase = 2 * np.pi * np.cumsum(freq) / RATE
    hum = sum(np.sin(phase * k) / k for k in range(1, 7))           # buzzy harmonic stack
    gears = lowpass(rng.standard_normal(n), 2500) * (0.6 + 0.4 * np.sin(phase * 0.5))
    return (hum * 0.8 + gears * 0.5) * envelope(n, 0.03, 0.12)


def click():
    """Ratchet click: a tiny noise snap plus a short metallic ping."""
    n = int(0.03 * RATE)
    t = np.arange(n) / RATE
    snap = rng.standard_normal(n) * np.exp(-t * 900)
    ping = np.sin(2 * np.pi * 3100 * t) * np.exp(-t * 300) * 0.6
    return snap + ping


def shot(seconds=1.3):
    """Gunshot: sharp crack, low body thump, and a short rumbling tail."""
    n = int(seconds * RATE)
    t = np.arange(n) / RATE
    crack = rng.standard_normal(n) * np.exp(-t * 60)
    thump = np.sin(2 * np.pi * (55 + 40 * np.exp(-t * 25)) * t) * np.exp(-t * 9) * 1.4
    rumble = lowpass(rng.standard_normal(n), 400) * np.exp(-t * 3.5) * 2.5
    return np.tanh((crack + thump + rumble) * 1.6)  # a little saturation for punch


if __name__ == "__main__":
    write("turret_servo.wav", servo())
    write("turret_click.wav", click(), peak=0.7)
    write("turret_shot.wav", shot(), peak=0.95)

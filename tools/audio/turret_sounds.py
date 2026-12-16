"""Turret sound effects, synthesised (SFX-TURRET-SERVO, -STOP, -CLICK, -SHOT).

Run: python3 tools/audio/turret_sounds.py   ->  assets/audio/turret_servo.wav, turret_stop.wav,
     turret_click.wav, turret_shot.wav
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


def servo(seconds=1.6):
    """Heavy servo motor drone: a low hum (~62 Hz) that spins up quickly, a soft gear whine and a slow
    gear-tooth chug. Long enough for any turn; the game cuts it off (with a short fade) when the turret
    stops, and plays turret_stop.wav over the cut."""
    n = int(seconds * RATE)
    t = np.arange(n) / RATE
    freq = 62 - 22 * np.exp(-t / 0.05)                               # spin-up 40 -> 62 Hz
    phase = 2 * np.pi * np.cumsum(freq) / RATE
    hum = lowpass(sum(np.sin(phase * k) / k for k in range(1, 11)), 900)
    whine = np.sin(phase * 7.0) * 0.12                                # gearbox whine, ~430 Hz
    chug = 0.85 + 0.15 * np.sin(2 * np.pi * 6 * t)                    # slow gear-tooth pulse
    grind = lowpass(lowpass(rng.standard_normal(n), 500), 500) * 1.2
    return (hum + whine + grind) * chug * envelope(n, 0.06, 0.02)


def stop():
    """The turret settling: the motor winding down, a heavy metal clunk and a short ring."""
    n = int(0.6 * RATE)
    t = np.arange(n) / RATE
    wind = np.sin(2 * np.pi * np.cumsum(62 - 40 * np.minimum(t / 0.15, 1)) / RATE) * np.exp(-t * 25) * 0.5
    thud = np.sin(2 * np.pi * (70 + 30 * np.exp(-t * 40)) * t) * np.exp(-t * 18) * 1.3
    clank = sum(np.sin(2 * np.pi * f * t) * a for f, a in ((410, 0.5), (1090, 0.3), (1830, 0.15))) * np.exp(-t * 14)
    knock = lowpass(lowpass(rng.standard_normal(n), 1200), 1200) * 2 * np.exp(-t * 120) * 1.2
    return np.tanh((wind + thud + clank + knock) * 1.3)


def click():
    """Gear detent: a dull tick, lower and softer than a ratchet."""
    n = int(0.04 * RATE)
    t = np.arange(n) / RATE
    snap = lowpass(rng.standard_normal(n), 2000) * np.exp(-t * 600)
    ping = np.sin(2 * np.pi * 650 * t) * np.exp(-t * 180) * 0.7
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
    write("turret_stop.wav", stop(), peak=0.85)
    write("turret_click.wav", click(), peak=0.6)
    write("turret_shot.wav", shot(), peak=0.95)

"""
Generator proceduralnych dźwięków Quantum Room (czysty Python, bez zależności).

Uruchomienie (z katalogu projektu):
    py Tools/generate_audio.py
Pliki WAV (44,1 kHz, 16 bit, mono) trafiają do Assets/_Project/Audio/Generated.
Dźwięki są placeholderami do prototypu – można je później podmienić na nagrania.
"""
import math
import os
import random
import struct
import wave

SR = 44100
OUT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project", "Audio", "Generated")
TAU = 2 * math.pi


# ───────────────────────── narzędzia ─────────────────────────

def n_samples(seconds):
    return int(seconds * SR)


def silence(seconds):
    return [0.0] * n_samples(seconds)


def sine(freq, seconds, amp=1.0, phase=0.0):
    w = TAU * freq / SR
    return [amp * math.sin(w * i + phase) for i in range(n_samples(seconds))]


def glide(f0, f1, seconds, amp=1.0, harmonics=(1.0,)):
    out, ph = [], 0.0
    n = n_samples(seconds)
    for i in range(n):
        f = f0 + (f1 - f0) * i / n
        ph += TAU * f / SR
        out.append(amp * sum(h * math.sin(ph * (k + 1)) for k, h in enumerate(harmonics)))
    return out


def noise(seconds, rng, amp=1.0):
    return [amp * rng.uniform(-1.0, 1.0) for _ in range(n_samples(seconds))]


def lowpass(x, fc):
    a = 1.0 - math.exp(-TAU * fc / SR)
    y, out = 0.0, []
    for s in x:
        y += a * (s - y)
        out.append(y)
    return out


def highpass(x, fc):
    lp = lowpass(x, fc)
    return [s - l for s, l in zip(x, lp)]


def bandpass(x, lo, hi):
    return lowpass(highpass(x, lo), hi)


def envelope(x, attack, decay_time_constant=None, release=0.0):
    """Atak liniowy, potem zanik wykładniczy (stała czasu w s) i liniowe wygaszenie na końcu."""
    n = len(x)
    a = max(1, n_samples(attack))
    r = n_samples(release)
    out = []
    for i, s in enumerate(x):
        g = min(1.0, i / a)
        if decay_time_constant and i >= a:
            g *= math.exp(-(i - a) / (decay_time_constant * SR))
        if r and i > n - r:
            g *= (n - i) / r
        out.append(s * g)
    return out


def mix(*tracks, offsets=None):
    offsets = offsets or [0.0] * len(tracks)
    length = max(n_samples(o) + len(t) for t, o in zip(tracks, offsets))
    out = [0.0] * length
    for t, o in zip(tracks, offsets):
        start = n_samples(o)
        for i, s in enumerate(t):
            out[start + i] += s
    return out


def gain(x, g):
    return [s * g for s in x]


def normalize(x, peak=0.9):
    m = max(1e-9, max(abs(s) for s in x))
    return [s * peak / m for s in x]


def make_loop(x, crossfade):
    """Bezszwowa pętla: koniec nakładany płynnie na początek."""
    c = n_samples(crossfade)
    body = x[:-c]
    tail = x[-c:]
    for i in range(c):
        t = i / c
        body[i] = body[i] * t + tail[i] * (1 - t)
    return body


def write(name, x, peak=0.9):
    x = normalize(x, peak)
    path = os.path.join(OUT_DIR, name + ".wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1.0, min(1.0, s)) * 32767)) for s in x))
    print(f"  {name}.wav  ({len(x) / SR:.2f} s)")


# ───────────────────────── dźwięki ─────────────────────────

def amb_room_hum(rng):
    secs, xf = 10.0, 1.0
    total = secs + xf
    hum = mix(sine(50, total, 0.25), sine(100, total, 0.12), sine(150, total, 0.05))
    vent = lowpass(noise(total, rng), 350)
    vent = [s * (0.8 + 0.2 * math.sin(TAU * 0.1 * i / SR)) for i, s in enumerate(vent)]
    return make_loop(mix(hum, gain(normalize(vent, 1.0), 0.35)), xf)


def fluorescent_buzz(rng):
    secs, xf = 4.0, 0.5
    total = secs + xf
    harmonics = [1.0 / k if k % 2 else 0.4 / k for k in range(1, 14)]
    buzz = glide(100, 100, total, 1.0, harmonics)
    crackle = [rng.uniform(-1, 1) if rng.random() < 0.0008 else 0.0 for _ in range(n_samples(total))]
    crackle = highpass(crackle, 2000)
    return make_loop(mix(gain(buzz, 0.5), gain(crackle, 2.0)), xf)


def cryostat_pump(rng):
    period, cycles = 0.7, 6
    out = []
    for _ in range(cycles):
        thump = envelope(sine(55, period, 1.0), 0.005, 0.06)
        hiss = bandpass(noise(period, rng), 1800, 6000)
        hiss = [s * math.sin(math.pi * min(1.0, i / (0.45 * SR))) ** 2 if i < 0.45 * SR else 0.0
                for i, s in enumerate(hiss)]
        out += mix(gain(thump, 0.8), gain(hiss, 0.5))
    return out


def ui_type(rng):
    click = envelope(highpass(noise(0.025, rng), 2500), 0.0005, 0.004)
    blip = envelope(sine(3000, 0.025, 0.3), 0.0005, 0.005)
    return mix(click, blip)


def ui_beep(rng):
    tone = mix(sine(1320, 0.09, 1.0), sine(2640, 0.09, 0.15))
    return envelope(tone, 0.004, 0.05, release=0.01)


def ui_confirm(rng):
    a = envelope(sine(880, 0.07), 0.003, 0.05, release=0.01)
    b = envelope(sine(1320, 0.11), 0.003, 0.07, release=0.02)
    return mix(a, b, offsets=[0.0, 0.07])


def measure_drone(rng):
    secs = 1.8
    tone = glide(110, 440, secs, 1.0, (1.0, 0.3, 0.15))
    n = len(tone)
    tone = [s * (0.6 + 0.4 * math.sin(TAU * (4 + 14 * i / n) * i / SR)) for i, s in enumerate(tone)]
    swell = bandpass(noise(secs, rng), 400, 3000)
    out = mix(gain(tone, 0.6), gain(normalize(swell, 1.0), 0.25))
    return [s * (i / n) ** 1.5 for i, s in enumerate(envelope(out, 0.05, release=0.03))]


def result_success(rng):
    notes = [envelope(sine(f, 1.0, 1.0), 0.004, 0.35) for f in (660, 990, 1320)]
    return mix(*notes, offsets=[0.0, 0.06, 0.12])


def result_fail(rng):
    harmonics = [1.0 / k if k % 2 else 0.0 for k in range(1, 12)]
    pulse = envelope(glide(140, 135, 0.18, 1.0, harmonics), 0.005, release=0.03)
    return mix(pulse, pulse, offsets=[0.0, 0.26])


def door_unlock(rng):
    thump = envelope(mix(sine(80, 0.3, 1.0), lowpass(noise(0.3, rng), 500)), 0.002, 0.07)
    click = envelope(highpass(noise(0.02, rng), 3000), 0.0005, 0.004)
    clack = envelope(bandpass(noise(0.08, rng), 800, 4000), 0.001, 0.015)
    return mix(gain(click, 0.6), thump, gain(clack, 0.7), offsets=[0.0, 0.03, 0.25])


def door_slide(rng):
    secs = 1.6
    rumble = bandpass(noise(secs, rng), 120, 700)
    n = len(rumble)
    rumble = [s * math.sin(math.pi * i / n) ** 0.7 for i, s in enumerate(rumble)]
    whine = glide(220, 330, secs, 0.15, (1.0, 0.4))
    whine = [s * math.sin(math.pi * i / n) for i, s in enumerate(whine)]
    stop = envelope(mix(sine(70, 0.25, 1.0), lowpass(noise(0.25, rng), 400)), 0.002, 0.05)
    return mix(gain(normalize(rumble, 1.0), 0.6), whine, gain(stop, 0.8), offsets=[0.0, 0.0, secs - 0.05])


def light_out(rng):
    pop = envelope(highpass(noise(0.04, rng), 1500), 0.0005, 0.01)
    crackle = [rng.uniform(-1, 1) if rng.random() < 0.004 else 0.0 for _ in range(n_samples(0.35))]
    crackle = highpass(crackle, 1500)
    hum_down = envelope(glide(100, 35, 0.7, 1.0, (1.0, 0.5, 0.25)), 0.002, 0.25)
    return mix(pop, gain(crackle, 1.5), gain(hum_down, 0.5), offsets=[0.0, 0.02, 0.0])


def footstep(rng, variant):
    fc = 500 + variant * 120 + rng.uniform(-60, 60)
    body = envelope(lowpass(noise(0.18, rng), fc), 0.003, 0.035)
    thump = envelope(sine(75 + variant * 6, 0.18, 1.0), 0.003, 0.03)
    scuff = envelope(bandpass(noise(0.08, rng), 1500, 5000), 0.01, 0.02)
    return mix(body, gain(thump, 0.6), gain(scuff, 0.12), offsets=[0.0, 0.0, 0.02])


def stinger_low(rng):
    secs = 4.0
    drone = mix(sine(40, secs, 0.5), sine(41.5, secs, 0.5), sine(58.3, secs, 0.25), sine(3100, secs, 0.02))
    swell = lowpass(noise(secs, rng), 250)
    out = mix(drone, gain(normalize(swell, 1.0), 0.3))
    n = len(out)
    attack = int(1.5 * SR)
    return [s * (i / attack if i < attack else math.exp(-(i - attack) / (0.9 * SR))) for i, s in enumerate(out)]


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    rng = random.Random(1234)  # deterministycznie – te same pliki przy każdym uruchomieniu
    print("Generuję dźwięki do", os.path.normpath(OUT_DIR))

    write("amb_room_hum", amb_room_hum(rng), 0.7)
    write("amb_fluorescent_buzz", fluorescent_buzz(rng), 0.6)
    write("amb_cryostat_pump", cryostat_pump(rng), 0.7)
    write("ui_type", ui_type(rng), 0.5)
    write("ui_beep", ui_beep(rng), 0.6)
    write("ui_confirm", ui_confirm(rng), 0.6)
    write("sfx_measure_drone", measure_drone(rng), 0.8)
    write("sfx_result_success", result_success(rng), 0.7)
    write("sfx_result_fail", result_fail(rng), 0.7)
    write("sfx_door_unlock", door_unlock(rng), 0.9)
    write("sfx_door_slide", door_slide(rng), 0.8)
    write("sfx_door_denied", result_fail(rng), 0.6)
    write("sfx_light_out", light_out(rng), 0.9)
    write("sfx_stinger_low", stinger_low(rng), 0.9)
    for v in range(4):
        write(f"step_{v + 1}", footstep(rng, v), 0.8)


if __name__ == "__main__":
    main()

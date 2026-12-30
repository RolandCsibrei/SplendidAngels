#!/usr/bin/env python3
"""Makes every sound and piece of music in the game from scratch.

Needs numpy, and ffmpeg for the music. Run it from anywhere:
    python3 tools/make_audio.py
"""
import subprocess
import wave
from pathlib import Path

import numpy as np

RATE = 32000
AUDIO = Path(__file__).resolve().parent.parent / "godot_game/splendid-angels/audio"
random = np.random.default_rng(7)


def times(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def midi(note):
    return 440.0 * 2 ** ((note - 69) / 12)


def smooth(signal, width):
    """A cheap low-pass filter."""
    return np.convolve(signal, np.ones(width) / width, mode="same")


# ---- Instruments ----

def piano(note, seconds, loud=1.0):
    t = times(seconds + 1.2)
    f = midi(note)
    out = np.zeros_like(t)
    for h in range(1, 9):
        stretch = h * np.sqrt(1 + 0.0004 * h * h)
        if f * stretch < RATE / 2.2:
            out += np.sin(2 * np.pi * f * stretch * t + h) * np.exp(-t * (1.3 + 0.75 * h) * (f / 330) ** 0.4) / h ** 1.35
    out *= np.minimum(1, t / 0.004)
    out *= np.where(t > seconds, np.exp(-(t - seconds) * 6), 1)
    return out * 0.42 * loud


def violin(note, seconds, loud=1.0):
    t = times(seconds + 0.18)
    f = midi(note)
    vibrato = 0.0055 * np.sin(2 * np.pi * 5.6 * t) * np.clip((t - 0.12) / 0.25, 0, 1)
    phase = 2 * np.pi * f * (t + np.cumsum(vibrato) / RATE)
    out = np.zeros_like(t)
    for h in range(1, 15):
        if f * h < RATE / 2.2:
            # Two body resonances give it a wooden sound.
            body = 0.35 + np.exp(-((f * h - 480) / 260) ** 2) + 0.8 * np.exp(-((f * h - 2700) / 900) ** 2)
            out += np.sin(phase * h) * body / h ** 0.95
    out += smooth(random.normal(size=len(t)), 6) * 0.05
    out *= np.minimum(1, t / 0.07) * np.clip((seconds + 0.18 - t) / 0.18, 0, 1)
    return out * 0.2 * loud


def bass(note, seconds, loud=1.0):
    t = times(seconds)
    f = midi(note)
    out = np.sin(2 * np.pi * f * t) + 0.45 * np.sin(4 * np.pi * f * t) + 0.12 * np.sin(6 * np.pi * f * t)
    return out * np.minimum(1, t / 0.01) * np.exp(-t * 1.6) * np.clip((seconds - t) / 0.05, 0, 1) * 0.32 * loud


def pad(note, seconds, loud=1.0):
    t = times(seconds + 0.5)
    f = midi(note)
    out = sum(np.sin(2 * np.pi * f * d * t + d) + 0.3 * np.sin(4 * np.pi * f * d * t) for d in (0.997, 1.0, 1.003))
    return out * np.clip(t / 0.4, 0, 1) * np.clip((seconds + 0.5 - t) / 0.5, 0, 1) * 0.045 * loud


def pluck(note, seconds, loud=1.0):
    t = times(seconds + 0.3)
    f = midi(note)
    out = sum(np.sin(2 * np.pi * f * h * t) * np.exp(-t * (5 + 3 * h)) / h for h in range(1, 6))
    return out * np.minimum(1, t / 0.003) * 0.25 * loud


def kick(loud=1.0):
    t = times(0.25)
    return np.sin(2 * np.pi * (48 * t + 9 * (1 - np.exp(-t * 30)))) * np.exp(-t * 14) * 0.7 * loud


def brush(loud=1.0, length=0.09):
    t = times(length * 2)
    noise = random.normal(size=len(t))
    return (noise - smooth(noise, 5)) * np.exp(-t / length * 3) * 0.11 * loud


# ---- Music ----

MAJOR, MINOR, DORIAN = (0, 2, 4, 5, 7, 9, 11), (0, 2, 3, 5, 7, 8, 10), (0, 2, 3, 5, 7, 9, 10)


def degree(key, scale, step):
    return key + scale[step % 7] + 12 * (step // 7)


def compose(name, key, scale, tempo, chords, melody, lead, beat="soft", drive=False):
    """chords: one scale step per bar. melody: per bar, (step or None, beats) pairs. The end wraps into the start."""
    beat_seconds = 60 / tempo
    length = int(len(chords) * 4 * beat_seconds * RATE)
    mix = np.zeros(length)

    def put(at_beat, sound):
        start = int(at_beat * beat_seconds * RATE)
        index = (start + np.arange(len(sound))) % length
        np.add.at(mix, index, sound)

    for bar, root in enumerate(chords):
        at = bar * 4
        tones = [degree(key, scale, root + s) for s in (0, 2, 4)]
        for tone in tones:
            put(at, pad(tone - 12, 4 * beat_seconds))
        put(at, bass(tones[0] - 24, 1.8 * beat_seconds))
        put(at + 2, bass((tones[2] if bar % 2 else tones[0]) - 24, 1.8 * beat_seconds, 0.8))
        pattern = (0, 1, 2, 1, 0, 2, 1, 2) if drive else (0, 2, 1, 2)
        for i, which in enumerate(pattern):
            put(at + i * 4 / len(pattern), pluck(tones[which] + (12 if i % 3 == 2 else 0), 0.4 * beat_seconds, 0.75))
        if beat == "strong":
            for b in (0, 1.5, 2, 3.5) if drive else (0, 2):
                put(at + b, kick())
            for b in range(8):
                put(at + b / 2, brush(1.3 if b % 4 == 2 else 0.7))
        elif beat == "soft":
            put(at, kick(0.5))
            for b in (1, 2, 3):
                put(at + b, brush(0.8))
        at_beat = at
        for step, beats in melody[bar % len(melody)]:
            if step is not None:
                for player in lead:
                    put(at_beat, player(degree(key, scale, step) + 12, beats * beat_seconds * 0.95))
            at_beat += beats

    # A small hall.
    wet = np.zeros(length)
    for delay, amount in ((0.031, 0.2), (0.047, 0.17), (0.083, 0.13), (0.131, 0.1), (0.197, 0.07), (0.29, 0.05)):
        wet += np.roll(mix, int(delay * RATE)) * amount
    mix = mix + smooth(wet, 4)
    mix = np.tanh(mix / np.abs(mix).max() * 1.5) * 0.72
    raw = (mix * 32767).astype("<i2").tobytes()
    target = AUDIO / "music" / f"{name}.ogg"
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "s16le", "-ar", str(RATE), "-ac", "1", "-i", "-",
                    "-c:a", "libvorbis", "-q:a", "3", "-map_metadata", "-1", str(target)], input=raw, check=True)
    print(f"{target.name}: {length / RATE:.0f} s")


THEME = [[(4, 1.5), (5, .5), (4, 1), (2, 1)], [(3, 1), (4, 1), (1, 2)], [(2, 1.5), (3, .5), (4, 1), (6, 1)], [(5, 3), (None, 1)],
         [(7, 1.5), (6, .5), (5, 1), (4, 1)], [(5, 1), (4, 1), (2, 2)], [(3, 1), (2, 1), (1, 1), (3, 1)], [(2, 3), (None, 1)]]
STREET = [[(0, .5), (2, .5), (4, 1), (4, .5), (5, .5), (4, 1)], [(3, 1), (2, .5), (1, .5), (2, 2)], [(0, .5), (2, .5), (4, 1), (6, 1), (5, 1)], [(4, 3), (None, 1)],
          [(7, 1), (6, .5), (5, .5), (6, 1), (4, 1)], [(5, 1), (4, .5), (3, .5), (4, 2)], [(3, .5), (4, .5), (3, .5), (2, .5), (1, 1), (4, 1)], [(0, 3), (None, 1)]]
RIVER = [[(4, 2), (3, 1), (2, 1)], [(3, 3), (None, 1)], [(2, 1), (3, 1), (4, 1), (7, 1)], [(6, 3), (None, 1)],
         [(5, 1.5), (4, .5), (3, 1), (5, 1)], [(4, 2), (2, 2)], [(1, 1), (2, 1), (3, 1), (1, 1)], [(0, 3), (None, 1)]]
TOWER = [[(None, 1), (4, 1), (7, 1), (6, 1)], [(4, 3), (None, 1)], [(None, 1), (3, 1), (5, 1), (4, 1)], [(2, 3), (None, 1)],
         [(None, 1), (4, 1), (7, 1), (8, 1)], [(9, 2), (7, 2)], [(6, 1), (5, 1), (4, 1), (2, 1)], [(4, 3), (None, 1)]]
BOSS = [[(0, .5), (0, .5), (4, 1), (3, .5), (2, .5), (3, 1)], [(4, .5), (4, .5), (7, 1), (6, 2)], [(0, .5), (0, .5), (4, 1), (5, .5), (4, .5), (3, 1)], [(2, 1), (1, 1), (0, 2)],
        [(7, 1), (6, .5), (5, .5), (6, 1), (4, 1)], [(5, 1), (4, .5), (3, .5), (4, 2)], [(3, .5), (4, .5), (5, .5), (6, .5), (7, 1), (8, 1)], [(7, 2), (4, 2)]]


def music():
    both = [lambda n, s: violin(n, s, 0.7), lambda n, s: piano(n - 12, s, 0.8)]
    compose("title", 60, MAJOR, 84, [0, 3, 5, 4, 0, 3, 4, 0] * 2, THEME, both)
    compose("ending", 62, MAJOR, 76, [0, 4, 5, 3, 0, 4, 3, 0] * 2, THEME, both, "none")
    for name, lead in (("violin", [violin]), ("piano", [piano])):
        compose(f"station_{name}", 57, DORIAN, 112, [0, 3, 0, 4, 5, 3, 6, 0] * 2, STREET, lead, "strong")
        compose(f"river_{name}", 55, MINOR, 92, [0, 5, 3, 4, 3, 0, 6, 0] * 2, RIVER, lead)
        compose(f"tower_{name}", 61, MINOR, 88, [0, 5, 3, 0, 0, 5, 3, 4] * 2, TOWER, lead, "soft", True)
        compose(f"boss_{name}", 50, MINOR, 138, [0, 0, 5, 4, 0, 3, 5, 4] * 3, BOSS, lead, "strong", True)


# ---- Effects ----

def save(name, sound, loud=0.8):
    sound = np.asarray(sound, dtype=float)
    fade = min(len(sound), int(0.01 * RATE))
    sound[-fade:] *= np.linspace(1, 0, fade)
    sound = sound / max(1e-6, np.abs(sound).max()) * loud
    with wave.open(str(AUDIO / "effects" / f"{name}.wav"), "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes((sound * 32767).astype("<i2").tobytes())


def sweep(start, end, seconds, fall=6.0, shape=np.sin):
    t = times(seconds)
    f = start * (end / start) ** (t / seconds)
    return shape(2 * np.pi * np.cumsum(f) / RATE) * np.exp(-t * fall)


def hiss(seconds, width, fall=8.0):
    t = times(seconds)
    return smooth(random.normal(size=len(t)), width) * np.sqrt(width) * np.exp(-t * fall) * np.minimum(1, t / 0.01)


def melody(player, notes, gap, seconds):
    out = np.zeros(int((gap * len(notes) + seconds + 1.4) * RATE))
    for i, note in enumerate(notes):
        sound = player(note, seconds)
        at = int(i * gap * RATE)
        out[at:at + len(sound)] += sound[:len(out) - at]
    return out


def layer(*sounds):
    out = np.zeros(max(map(len, sounds)))
    for sound in sounds:
        out[:len(sound)] += sound
    return out


def buzz(x):
    return np.tanh(3 * np.sin(x))


def effects():
    save("click", sweep(900, 700, 0.06, 40), 0.35)
    save("refuse", sweep(220, 160, 0.16, 10, buzz), 0.3)
    save("jump", sweep(300, 620, 0.16, 12), 0.35)
    save("whoosh", hiss(0.32, 9, 9) * np.hanning(int(0.32 * RATE)), 0.45)
    save("hurt", layer(sweep(420, 140, 0.28, 9, buzz) * 0.6, hiss(0.2, 4, 18) * 0.4), 0.55)
    save("faint", melody(piano, [67, 63, 60, 55], 0.17, 0.4), 0.6)
    save("needle", layer(sweep(2400, 1300, 0.09, 30), hiss(0.08, 2, 40) * 0.3), 0.3)
    save("stitch", melody(pluck, [76, 79, 83], 0.07, 0.1), 0.5)
    save("violin_attack", layer(violin(81, 0.32), violin(84.4, 0.32) * 0.8, hiss(0.2, 3, 14) * 0.12), 0.6)
    save("violin_help", melody(violin, [67, 71, 74], 0.24, 0.42), 0.55)
    save("draw", hiss(0.3, 3, 5) * (0.6 + 0.4 * np.sin(2 * np.pi * 13 * times(0.3))), 0.35)
    save("piano_attack", melody(piano, [72, 76, 79], 0.055, 0.2), 0.5)
    save("piano_help", layer(*(piano(n, 0.9) for n in (60, 64, 67, 72))), 0.65)
    save("fire", layer(hiss(0.5, 12, 6), sweep(160, 60, 0.4, 7) * 0.7), 0.6)
    save("warm", layer(*(pad(n, 0.5) for n in (64, 68, 71))), 0.5)
    save("bubble", sweep(260, 760, 0.3, 5) * (1 + 0.4 * np.sin(2 * np.pi * 21 * times(0.3))), 0.4)
    save("vines", melody(pluck, [55, 59, 62, 67, 71], 0.05, 0.12), 0.5)
    save("hit", layer(sweep(260, 90, 0.12, 20, buzz) * 0.6, hiss(0.08, 3, 30) * 0.5), 0.45)
    save("soothe", layer(sweep(700, 880, 0.22, 11), sweep(1050, 1320, 0.22, 13) * 0.5), 0.3)
    save("ting", layer(sweep(1900, 1880, 0.25, 14), sweep(2950, 2900, 0.25, 18) * 0.6), 0.3)
    save("shatter", layer(hiss(0.5, 2, 9), *(sweep(f, f * 0.97, 0.4, 11) * 0.3 for f in (1870, 2510, 3330, 4170))), 0.5)
    save("clang", layer(*(sweep(f, f, 0.9, 5 + i) * 0.5 for i, f in enumerate((310, 497, 811, 1240)))), 0.55)
    save("door", layer(sweep(110, 170, 0.5, 4, buzz) * 0.3, melody(pluck, [67, 72], 0.14, 0.2)), 0.5)
    save("lamp", melody(pluck, [72, 79, 84], 0.09, 0.3), 0.5)
    save("sketch", melody(pluck, [79, 86], 0.08, 0.2), 0.45)
    save("helped", melody(piano, [67, 72, 76], 0.09, 0.3), 0.55)
    save("freed_calm", melody(piano, [64, 67, 72, 76], 0.07, 0.4), 0.55)
    save("freed_fight", layer(hiss(0.45, 6, 8), sweep(500, 70, 0.4, 6, buzz) * 0.4, melody(pluck, [64, 71], 0.1, 0.2)), 0.55)
    save("splendour", melody(pluck, [72, 76, 79, 84, 88], 0.06, 0.4), 0.55)
    save("level_up", melody(piano, [60, 64, 67, 72, 76, 79], 0.08, 0.5), 0.65)
    save("mission_done", layer(melody(piano, [60, 67, 72, 76], 0.16, 0.9), melody(violin, [72, 76, 79], 0.22, 0.7)), 0.65)
    save("mutter", hiss(0.45, 14, 4) * (0.5 + 0.5 * np.sin(2 * np.pi * 9 * times(0.45))) ** 2, 0.45)
    save("echo", layer(sweep(520, 480, 0.3, 9, buzz) * 0.4, np.roll(sweep(520, 480, 0.3, 14, buzz), 3200) * 0.2), 0.35)
    save("glob", sweep(170, 420, 0.18, 9), 0.45)
    save("puff", hiss(0.5, 22, 6), 0.45)
    save("beam", sweep(980, 340, 0.24, 9, buzz), 0.28)
    save("grow", layer(sweep(70, 190, 0.7, 2.5, buzz) * 0.6, hiss(0.7, 18, 3) * 0.5), 0.6)
    save("hush", hiss(1.0, 3, 2.2) * np.hanning(int(1.0 * RATE)), 0.4)
    save("claw", layer(hiss(0.14, 2, 20), np.roll(hiss(0.14, 2, 24), 1200)), 0.4)
    t = times(0.5)
    meow = np.interp(t, [0, 0.12, 0.3, 0.5], [520, 860, 760, 480])
    phase = 2 * np.pi * np.cumsum(meow) / RATE
    save("meow", sum(np.sin(phase * h) / h ** 1.2 for h in range(1, 7)) * np.sin(np.pi * t / 0.5) ** 0.7, 0.45)
    bark = layer(sweep(520, 230, 0.13, 13, buzz), hiss(0.1, 4, 20) * 0.5)
    save("bark", np.concatenate([bark, np.zeros(int(0.07 * RATE)), bark]), 0.45)


if __name__ == "__main__":
    for folder in ("music", "effects"):
        (AUDIO / folder).mkdir(parents=True, exist_ok=True)
    effects()
    music()

"""Composes DinoFight's original soundtrack: chip leads over tribal drums. Needs NumPy.
Run from the project root:  py Tools/audio/build_music.py"""
import os, wave
from concurrent.futures import ProcessPoolExecutor
import numpy as np

SR = 44100
OUT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "DinoFight", "Audio", "Music"))
NOTES = {n: i for i, n in enumerate(("C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"))}


def hz(name):
    return 440.0 * 2 ** ((NOTES[name[:-1]] + 12 * (int(name[-1]) + 1) - 69) / 12)


def shift(name, semis):
    k = NOTES[name[:-1]] + 12 * int(name[-1]) + semis
    return list(NOTES)[k % 12] + str(k // 12)


def env(n, a, d, s, r):
    t = np.arange(n) / SR; total = n / SR
    e = np.minimum(1, t / a) * (s + (1 - s) * np.exp(-t / d))
    return e * np.clip((total - t) / r, 0, 1)


def pulse(f, n, duty=.5, vib=0.0):
    t = np.arange(n) / SR
    phase = np.cumsum(f * (1 + vib * np.sin(2 * np.pi * 5.5 * t) * np.clip(t * 4 - .6, 0, 1))) / SR
    out = np.zeros(n)
    for k in range(1, 24):                       # band-limited: no aliasing hiss
        if k * f > 9000: break
        out += np.sin(np.pi * k * duty) / k * np.cos(2 * np.pi * k * phase)
    return out * .9


def tri(f, n):
    t = np.arange(n) * f / SR
    return 2 * np.abs(2 * (t % 1) - 1) - 1


def bell(f, n):
    t = np.arange(n) / SR
    return np.sin(2 * np.pi * f * t + 1.8 * np.exp(-t * 6) * np.sin(2 * np.pi * f * 3.01 * t))


def guitar(f, n, muted):
    """Distorted power chord: root, fifth and octave through one overdrive, as an amplifier does."""
    t = np.arange(n) / SR
    x = sum(np.sin(2 * np.pi * f * r * d * k * t + k * r) / k for r, d in ((1, 1), (1.5, 1.002), (2, .998)) for k in range(1, 9))
    x = np.tanh(x * 2.6 * (np.exp(-t * 16) if muted else np.exp(-t * 1.6)))
    spectrum = np.fft.rfft(x); freq = np.fft.rfftfreq(n, 1 / SR)
    return np.fft.irfft(spectrum / (1 + (freq / (1900 if muted else 3200)) ** 4) * (freq > 70), n)


def horn(f, n):
    t = np.arange(n) / SR; bright = .35 + .65 * np.minimum(1, t / .09)
    return sum(np.sin(2 * np.pi * f * k * t + .18 * np.sin(2 * np.pi * 5 * t) * np.clip(t * 2 - .5, 0, 1)) * bright ** (k - 1) / k ** 1.25 for k in range(1, 9)) * .6


RNG = np.random.default_rng(65)


def drum(kind):
    n = int(SR * {"kick": .22, "tom": .26, "tomhi": .2, "snare": .16, "hat": .05, "shaker": .07, "log": .1, "crash": 1.3}[kind]); t = np.arange(n) / SR
    noise = RNG.uniform(-1, 1, n)
    if kind == "kick": return np.sin(2 * np.pi * (48 * t + 9 * (1 - np.exp(-t * 28)))) * np.exp(-t * 15) * 1.1
    if kind == "tom": return (np.sin(2 * np.pi * (92 * t + 4 * (1 - np.exp(-t * 20)))) + .12 * noise * np.exp(-t * 60)) * np.exp(-t * 13)
    if kind == "tomhi": return (np.sin(2 * np.pi * (150 * t + 4 * (1 - np.exp(-t * 20)))) + .12 * noise * np.exp(-t * 60)) * np.exp(-t * 16)
    if kind == "snare": return (np.diff(noise, prepend=0) * .5 + noise * .35) * np.exp(-t * 24) + np.sin(2 * np.pi * 190 * t) * np.exp(-t * 30) * .5
    if kind == "log": return (np.sin(2 * np.pi * 620 * t) + .6 * np.sin(2 * np.pi * 930 * t)) * np.exp(-t * 55)
    if kind == "crash": return np.diff(noise, prepend=0) * (np.exp(-t * 3.2) + np.exp(-t * 30)) * .5
    return np.diff(noise, prepend=0) * np.exp(-t * (70 if kind == "hat" else 38)) * .5


class Song:
    def __init__(self, bpm, bars):
        self.step = 60 / bpm / 4; self.len = int(round(bars * 16 * self.step * SR)); self.mix = np.zeros((self.len, 2))

    def add(self, x, step, gain, pan=0.0):
        """Everything wraps around, so tails cross the loop point without a click."""
        i = (int(step * self.step * SR) + np.arange(len(x))) % self.len
        np.add.at(self.mix, (i, 0), x * gain * np.sqrt((1 - pan) / 2)); np.add.at(self.mix, (i, 1), x * gain * np.sqrt((1 + pan) / 2))

    def note(self, voice, name, step, steps, gain, pan=0.0):
        n = int(steps * self.step * SR); f = hz(name)
        x = {"lead": lambda: pulse(f, n, .25, .005) * env(n, .006, .25, .55, .03),
             "soft": lambda: pulse(f, n, .5, .004) * env(n, .02, .4, .5, .06),
             "arp": lambda: pulse(f, n, .125) * env(n, .003, .07, .15, .02),
             "bass": lambda: (tri(f, n) + .25 * pulse(f, n, .5)) * env(n, .004, .3, .6, .02),
             "bell": lambda: bell(f, int(n * 2)) * env(int(n * 2), .002, .3, .05, .1),
             "horn": lambda: horn(f, n) * env(n, .02, .4, .7, .05),
             "chord": lambda: guitar(f, n, False) * env(n, .003, 1, .8, .02),
             "chug": lambda: guitar(f, n, True) * env(n, .002, .1, .5, .01)}[voice]()
        self.add(x, step, gain, pan)
        if voice in ("lead", "bell", "soft", "horn"):     # tempo echo
            self.add(x, step + 3, gain * .28, -pan or .5); self.add(x, step + 6, gain * .12, pan or -.5)

    def drums(self, kind, pattern, bars, gain, pan=0.0):
        for b in bars:
            for i, c in enumerate(pattern):
                if c != ".": self.add(drum(kind), b * 16 + i * 16 / len(pattern), gain * (1 if c == "X" else .55), pan)

    def melody(self, voice, text, start, gain, pan=0.0, transpose=0):
        """'E4:4 -:2 G4:2' = note:sixteenths, '-' rests."""
        s = start
        for tok in text.split():
            name, d = tok.split(":"); d = float(d)
            if name != "-": self.note(voice, shift(name, transpose), s, d * .94, gain, pan)
            s += d

    def save(self, name):
        x = np.tanh(self.mix * 1.15); x *= .8 / np.abs(x).max()
        os.makedirs(OUT, exist_ok=True)
        with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
            w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype("<i2").tobytes())
        return f"{name}: {self.len / SR:.1f}s rms {20 * np.log10(np.sqrt((x ** 2).mean())):.1f} dB"


def chords(song, prog, voice, bars_each, gain, pattern, octave=0):
    for b, ch in enumerate(prog):
        for bar in range(bars_each):
            for i, k in enumerate(pattern):
                if k is None: continue
                song.note(voice, shift(ch[k % len(ch)], 12 * (k // len(ch)) + 12 * octave), (b * bars_each + bar) * 16 + i * 16 / len(pattern), 16 / len(pattern), gain, .45 if i % 2 else -.45)


def bassline(song, roots, rhythm, gain):
    for b, r in enumerate(roots):
        for i, c in enumerate(rhythm):
            if c != ".": song.note("bass", shift(r, 12 if c == "o" else 7 if c == "5" else 0), b * 16 + i, 1.7, gain)


def gallop(song, roots, pattern, start, gain):
    """One guitar per side. X rings, x is palm-muted."""
    for b, root in enumerate(roots):
        for i, c in enumerate(pattern):
            if c == ".": continue
            steps = next((k for k in range(1, 16 - i) if pattern[i + k] != "."), 16 - i) if c == "X" else 1
            for pan in (-.75, .75): song.note("chord" if c == "X" else "chug", root, (start + b) * 16 + i + (.06 if pan > 0 else 0), steps * .95, gain, pan)


def title():
    """Battle call for the title screen: galloping guitars, double kick and a lead that never rests. The fastest track of the game."""
    s = Song(172, 24)
    verse = "A2 A2 F2 G2 A2 A2 F2 E2".split(); chorus = "F2 G2 A2 C3 F2 G2 E2 E2".split(); bridge = "A2 F2 G2 E2".split(); climb = "F2 G2 A2 E2".split()
    gallop(s, verse, "X.xxxxX.xxX.xxX.", 0, .15); gallop(s, chorus, "X...X.xxX...X.xx", 8, .16)
    gallop(s, bridge, "X..X..X.xxxxxxxx", 16, .16); gallop(s, climb, "xxxxxxxxxxxxxxxx", 20, .17)
    for b, root in enumerate(verse + chorus + bridge + climb):
        for i in range(0, 16, 2): s.note("bass", shift(root, -12), b * 16 + i, 1.7, .3)
    call = "A4:2 C5:2 E5:2 A5:4 G5:2 E5:2 G5:2 A5:3 G5:3 E5:2 D5:2 C5:2 D5:2 E5:2 "
    lead = call + "F5:3 E5:3 C5:2 A4:4 C5:4 D5:3 B4:3 G4:2 B4:2 D5:2 G5:4 " + call + "F5:2 G5:2 A5:2 C6:4 A5:2 F5:2 A5:2 G#5:6 E5:2 B5:4 G#5:4"
    s.melody("lead", lead, 0, .17); s.melody("horn", lead, 0, .08, -.3, -12)
    anthem = ("A5:6 F5:2 C5:4 F5:4 B5:6 G5:2 D5:4 G5:4 C6:6 B5:2 A5:4 E5:4 G5:6 E5:2 C5:4 E5:4 "
              "F5:4 A5:4 C6:6 A5:2 D6:6 B5:2 G5:4 B5:4 E6:8 D6:2 C6:2 B5:2 A5:2 G#5:4 B5:4 E6:8")
    s.melody("horn", anthem, 128, .17, .15, -12); s.melody("lead", anthem, 128, .13, -.15)
    for b, ch in enumerate([("F4", "A4", "C5"), ("G4", "B4", "D5"), ("A4", "C5", "E5"), ("G4", "C5", "E5"), ("F4", "A4", "C5"), ("G4", "B4", "D5"), ("E4", "G#4", "B4"), ("E4", "G#4", "B4")]):
        for i in range(16): s.note("arp", ch[(0, 1, 2, 1)[i % 4]], (8 + b) * 16 + i, 1, .08, .5 if i % 2 else -.5)
    for b, ch in enumerate([("A4", "C5", "E5", "A5"), ("F4", "A4", "C5", "F5"), ("G4", "B4", "D5", "G5"), ("E4", "G#4", "B4", "E5")]):
        for i, k in enumerate((0, 1, 2, 3, 2, 1, 2, 3, 0, 1, 2, 3, 3, 2, 1, 0)): s.note("lead", ch[k], (16 + b) * 16 + i, .9, .13, .2)
    s.melody("lead", "A4:2 C5:2 F5:2 A5:2 C6:4 A5:4 B4:2 D5:2 G5:2 B5:2 D6:4 B5:4 C5:2 E5:2 A5:2 C6:2 E6:4 C6:4 B5:2 G#5:2 E5:2 G#5:2 B5:2 D6:2 E6:4", 320, .17)
    s.drums("kick", "X.xxX.xxX.xxX.xx", range(16), .5); s.drums("snare", "....X.......X..x", range(16), .42); s.drums("hat", "x.X.x.X.x.X.x.X.", range(16), .15, .3)
    s.drums("kick", "X..X..X.X...X...", range(16, 20), .55); s.drums("tom", "x.xxX.x.x.xxX.xX", range(16, 20), .42, -.4); s.drums("tomhi", "..X..X.x..X..X.x", range(16, 20), .32, .4)
    s.drums("kick", "X.X.X.X.X.X.X.X.", range(20, 24), .5); s.drums("snare", "X...X...X...X...", range(20, 22), .36); s.drums("snare", "X.X.X.X.X.X.X.X.", (22,), .36); s.drums("snare", "xxxxxxxxXXXXXXXX", (23,), .4)
    s.drums("tom", "............X.XX", (3, 7, 11, 15), .45, -.3); s.drums("crash", "X...............", (0, 4, 8, 12, 16, 20), .3, .2); return s.save("title")


def menu():
    s = Song(104, 16); p = [("C4", "E4", "G4"), ("A3", "C4", "E4"), ("F3", "A3", "C4"), ("G3", "B3", "D4")] * 4
    chords(s, p, "arp", 1, .13, [0, 1, 2, 3, 2, 1, 2, 4]); bassline(s, ["C2", "A1", "F1", "G1"] * 4, "X..X..X.o..X..5.", .34)
    tune = "E5:3 G5:3 A5:2 G5:4 E5:4 C5:3 D5:3 E5:2 A4:8 F4:3 A4:3 C5:2 D5:4 C5:4 B4:3 D5:3 G5:2 D5:8 E5:3 G5:3 C6:2 B5:4 G5:4 A5:3 G5:3 E5:2 C5:8 A4:3 C5:3 F5:2 E5:4 D5:4 G4:3 B4:3 D5:2 C5:8"
    s.melody("bell", tune, 0, .2); s.melody("lead", tune, 128, .15, .1)
    s.drums("log", "x..x..x...x.x...", range(16), .2, .4); s.drums("shaker", "x.X.x.X.x.X.x.X.", range(16), .12, -.3)
    s.drums("kick", "X.......X.x.....", range(4, 16), .5); s.drums("tom", "....x.......x.xx", range(4, 16), .35, -.3); return s.save("menu")


def jungle():
    s = Song(138, 16); p = [("E4", "G4", "B4"), ("E4", "G4", "B4"), ("C4", "E4", "G4"), ("D4", "F#4", "A4")] * 4
    chords(s, p, "arp", 1, .1, [0, 2, 1, 2, 3, 2, 1, 2] * 2); bassline(s, ["E1", "E1", "C2", "D2"] * 4, "X..XX.o.X..X5.o.", .36)
    a = "E5:2 -:1 E5:1 G5:2 A5:2 B5:4 A5:2 G5:2 E5:2 -:2 D5:2 E5:2 G5:4 E5:4 C5:2 -:1 C5:1 E5:2 G5:2 C6:4 B5:2 G5:2 A5:2 F#5:2 D5:2 F#5:2 A5:4 B5:4"
    b = "B5:3 A5:3 G5:2 E5:4 G5:4 B5:3 D6:3 B5:2 A5:4 G5:4 C6:3 B5:3 G5:2 E5:4 G5:4 A5:3 B5:3 A5:2 F#5:4 D5:4"
    s.melody("lead", a, 0, .17); s.melody("lead", a, 64, .17); s.melody("lead", b, 128, .17); s.melody("lead", a, 192, .17); s.melody("soft", b, 128, .07, .3, -12)
    s.drums("kick", "X...X...X...X...", range(16), .55); s.drums("tom", "..x..X....x..Xx.", range(16), .42, -.4); s.drums("tomhi", "x..x....x..x..xx", range(16), .3, .4)
    s.drums("snare", "....X.......X...", range(4, 16), .32); s.drums("shaker", "xxXxxxXxxxXxxxXx", range(16), .1, .2); s.drums("log", "X.x..x..X.x..x..", range(8, 16), .16, .5); return s.save("jungle")


def volcano():
    s = Song(152, 16); p = [("D4", "F4", "A4"), ("A#3", "D4", "F4"), ("G3", "A#3", "D4"), ("A3", "C#4", "E4")] * 4
    chords(s, p, "arp", 1, .1, [0, 1, 2, 3, 4, 3, 2, 1] * 2); bassline(s, ["D2", "A#1", "G1", "A1"] * 4, "X.XoX.XoX.XoX5Xo", .34)
    a = "D5:3 F5:3 A5:2 G#5:2 A5:6 A#5:3 A5:3 F5:2 D5:8 G5:3 A#5:3 D6:2 C6:2 A#5:6 A5:3 G5:3 E5:2 C#5:4 E5:4"
    b = "D6:2 C6:2 A5:2 F5:2 D5:4 F5:4 F6:2 D6:2 A#5:2 F5:2 D5:4 A#5:4 D6:2 A#5:2 G5:2 D5:2 G5:4 A#5:4 E6:2 C#6:2 A5:2 E5:2 C#6:4 A5:4"
    s.melody("lead", a, 0, .16); s.melody("lead", a, 64, .16); s.melody("lead", b, 128, .16); s.melody("lead", a, 192, .16); s.melody("soft", a, 192, .08, -.3, -12)
    s.drums("kick", "X..xX...X.x.X...", range(16), .58); s.drums("snare", "....X.......X..x", range(16), .36); s.drums("hat", "x.X.x.X.x.X.x.XX", range(16), .14, .3)
    s.drums("tom", "x.....x...x...xX", range(16), .36, -.4); return s.save("volcano")


def glacier():
    s = Song(126, 16); p = [("A3", "C4", "E4"), ("F3", "A3", "C4"), ("C4", "E4", "G4"), ("G3", "B3", "D4")] * 4
    chords(s, p, "bell", 1, .055, [0, 2, 4, 3, 5, 4, 2, 1] * 2, 1); bassline(s, ["A1", "F1", "C2", "G1"] * 4, "X...X.o...X.5...", .36)
    a = "A5:4 E5:2 A5:2 B5:4 C6:4 A5:4 F5:2 A5:2 C6:8 G5:4 E5:2 G5:2 C6:4 E6:4 D6:4 B5:2 G5:2 B5:8"
    b = "E6:3 D6:3 C6:2 A5:4 C6:4 F5:3 A5:3 C6:2 A5:8 G5:3 C6:3 E6:2 D6:4 C6:4 B5:3 A5:3 G5:2 B5:8"
    s.melody("bell", a, 0, .16); s.melody("lead", a, 64, .13); s.melody("lead", b, 128, .14); s.melody("bell", b, 128, .09, .3); s.melody("lead", a, 192, .14)
    s.drums("kick", "X.....x.X.......", range(16), .52); s.drums("snare", "....X.......X...", range(4, 16), .28); s.drums("hat", "x.x.x.x.x.x.x.xx", range(16), .12, -.3); s.drums("tomhi", "......x..x....x.", range(16), .26, .4); return s.save("glacier")


def results():
    s = Song(112, 8); p = [("C4", "E4", "G4"), ("F3", "A3", "C4"), ("G3", "B3", "D4"), ("C4", "E4", "G4")] * 2
    chords(s, p, "arp", 1, .12, [0, 1, 2, 3, 4, 3, 2, 1]); bassline(s, ["C2", "F1", "G1", "C2"] * 2, "X..X..X.o...X.5.", .34)
    s.melody("lead", "G4:2 C5:2 E5:2 G5:4 E5:2 G5:4 A5:3 G5:3 F5:2 A5:8 B5:3 A5:3 G5:2 D5:4 G5:4 E5:4 G5:4 C6:8", 0, .17); s.melody("bell", "C6:4 G5:4 E5:4 G5:4 A5:4 F5:4 C5:8 D5:4 G5:4 B5:4 D6:4 C6:16", 64, .16)
    s.drums("kick", "X...x...X...x...", range(8), .5); s.drums("snare", "....X.......X.xx", range(8), .28); s.drums("log", "x..x..x.x..x..x.", range(8), .2, .4); return s.save("results")


def render(name): return globals()[name]()


if __name__ == "__main__":
    with ProcessPoolExecutor(6) as pool: print("\n".join(pool.map(render, ("title", "menu", "jungle", "volcano", "glacier", "results"))))

"""Draws every interface, item and effect sprite of DinoFight, pixel by pixel.
Run from the project root:  py Tools/art/build_ui.py [preview_folder]"""
import json, math, os, random, sys
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ART = os.path.join(ROOT, "Assets", "DinoFight", "Art")
INK, PLUM, DUSK, STONE, BONE, CREAM = "#17121f", "#2a2138", "#443356", "#7d6a86", "#e6c99a", "#fff1d0"
AMBER, ORANGE, RED, WINE = "#ffc24b", "#f2803a", "#d9433f", "#7a1e30"
LEAF, MOSS, SKY, BLUE, NAVY = "#8fd14f", "#3f8f4a", "#8fe3ff", "#3f9be0", "#24407a"
VIOLET, GRAPE = "#b266e0", "#5c2f86"


def rgb(c, a=255):
    return (int(c[1:3], 16), int(c[3:5], 16), int(c[5:7], 16), a) if isinstance(c, str) else c


class Pix:
    def __init__(self, w, h):
        self.im = Image.new("RGBA", (w, h)); self.w, self.h = w, h

    def put(self, x, y, c):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < self.w and 0 <= y < self.h: self.im.putpixel((x, y), rgb(c) if c else (0, 0, 0, 0))

    def rect(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): self.put(x, y, c)

    def disc(self, cx, cy, r, c, hole=0.0, ry=None):
        ry = ry or r
        for y in range(self.h):
            for x in range(self.w):
                d = math.hypot((x - cx) / max(r, .01), (y - cy) / max(ry, .01))
                if hole <= d <= 1: self.put(x, y, c)

    def line(self, x0, y0, x1, y1, c, w=1):
        n = int(max(abs(x1 - x0), abs(y1 - y0))) + 1
        for i in range(n + 1):
            t = i / n; x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
            for a in range(w):
                for b in range(w): self.put(x + a - (w - 1) / 2, y + b - (w - 1) / 2, c)

    def outline(self, c=INK):
        src = self.im.copy()
        for y in range(self.h):
            for x in range(self.w):
                if src.getpixel((x, y))[3]: continue
                if any(0 <= x + a < self.w and 0 <= y + b < self.h and src.getpixel((x + a, y + b))[3] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    self.put(x, y, c)
        return self

    def art(self, x, y, rows, pal):
        for j, r in enumerate(rows):
            for i, ch in enumerate(r):
                if ch in pal: self.put(x + i, y + j, pal[ch])
        return self


# ---------------------------------------------------------------- font
F = {
"A":"01110 11011 11011 11111 11011 11011 11011","B":"11110 11011 11011 11110 11011 11011 11110","C":"01111 11000 11000 11000 11000 11000 01111",
"D":"11110 11011 11011 11011 11011 11011 11110","E":"1111 1100 1100 1110 1100 1100 1111","F":"1111 1100 1100 1110 1100 1100 1100",
"G":"01111 11000 11000 11011 11011 11011 01111","H":"11011 11011 11011 11111 11011 11011 11011","I":"11 11 11 11 11 11 11",
"J":"0011 0011 0011 0011 0011 1011 0110","K":"11011 11011 11110 11100 11110 11011 11011","L":"1100 1100 1100 1100 1100 1100 1111",
"M":"1100011 1110111 1111111 1101011 1100011 1100011 1100011","N":"110011 111011 111111 110111 110011 110011 110011","O":"01110 11011 11011 11011 11011 11011 01110",
"P":"11110 11011 11011 11110 11000 11000 11000","Q":"01110 11011 11011 11011 11011 11110 01101","R":"11110 11011 11011 11110 11110 11011 11011",
"S":"01111 11000 11000 01110 00011 00011 11110","T":"111111 001100 001100 001100 001100 001100 001100","U":"11011 11011 11011 11011 11011 11011 01110",
"V":"11011 11011 11011 11011 11011 01110 00100","W":"1100011 1100011 1100011 1101011 1111111 1110111 1100011","X":"11011 11011 01110 00100 01110 11011 11011",
"Y":"110011 110011 011110 001100 001100 001100 001100","Z":"11111 00011 00110 01100 11000 11000 11111",
"0":"01110 11011 11011 11011 11011 11011 01110","1":"0110 1110 0110 0110 0110 0110 1111","2":"11110 00011 00011 01110 11000 11000 11111","3":"11110 00011 00011 01110 00011 00011 11110",
"4":"11011 11011 11011 11111 00011 00011 00011","5":"11111 11000 11110 00011 00011 11011 01110","6":"01110 11000 11110 11011 11011 11011 01110","7":"11111 00011 00110 00110 01100 01100 01100",
"8":"01110 11011 11011 01110 11011 11011 01110","9":"01110 11011 11011 01111 00011 00011 01110",
".":"00 00 00 00 00 11 11",",":"00 00 00 00 11 11 10",":":"00 11 11 00 11 11 00","!":"11 11 11 11 11 00 11","¡":"11 00 11 11 11 11 11","?":"11110 00011 00011 01110 01100 00000 01100",
"¿":"00110 00000 00110 01110 11000 11000 01111","-":"0000 0000 0000 1111 0000 0000 0000","+":"000000 001100 001100 111111 001100 001100 000000","/":"00011 00011 00110 00100 01100 11000 11000",
"'":"11 11 01 00 00 00 00","(":"011 110 110 110 110 110 011",")":"110 011 011 011 011 011 110","%":"11001 11011 00110 00100 01100 11011 10011","<":"0001 0011 0110 1100 0110 0011 0001",">":"1000 1100 0110 0011 0110 1100 1000",
"·":"00 00 00 11 11 00 00","←":"000100 001100 011111 111111 011111 001100 000100","→":"001000 001100 111110 111111 111110 001100 001000","↑":"0001000 0011100 0111110 1111111 0011100 0011100 0011100","↓":"0011100 0011100 0011100 1111111 0111110 0011100 0001000","\"":"11011 11011 01001 00000 00000 00000 00000","@":"0111110 1100011 1101111 1101011 1101111 1100000 0111110","&":"01100 11010 11010 01100 11011 11010 01101"}


def font():
    glyphs = {k: (v.split(), 0) for k, v in F.items()}
    for base, ch, mark in (("A", "Á", "a"), ("E", "É", "a"), ("I", "Í", "a"), ("O", "Ó", "a"), ("U", "Ú", "a"), ("N", "Ñ", "n"), ("U", "Ü", "u")):
        rows = F[base].split(); w = len(rows[0])
        top = {"a": "0" * (w - 2 - (w - 2) // 2) + "11" + "0" * ((w - 2) // 2), "n": ("01110" + "0" * w)[:w], "u": ("11011" + "0" * w)[:w]}[mark]
        if mark == "a":
            # Tilde inclinada en dos filas para que no parezca un punto.
            left = (w - 3) // 2
            glyphs[ch] = (["0" * (left + 1) + "11" + "0" * (w - left - 3), "0" * left + "11" + "0" * (w - left - 2), "0" * w] + rows, 3)
        else: glyphs[ch] = ([top, "0" * w] + rows, 2)
    im = Pix(128, 64); x = y = 1; data = []
    for ch, (rows, rise) in glyphs.items():
        w = len(rows[0])
        if x + w + 1 > 128: x, y = 1, y + 11
        for j, r in enumerate(rows):
            for i, c in enumerate(r):
                if c == "1": im.put(x + i, y + j, "#ffffff")
        data.append({"c": ch, "x": x, "y": y, "w": w, "h": len(rows), "rise": rise}); x += w + 1
    # white transparent background avoids dark fringes
    save("UI", "font", im)
    with open(os.path.join(ART, "UI", "font.json"), "w", encoding="utf8") as fh: json.dump({"glyphs": data}, fh, ensure_ascii=False, indent=0)
    return glyphs


SAVED = []
def save(folder, name, pix):
    os.makedirs(os.path.join(ART, folder), exist_ok=True)
    im = pix.im if isinstance(pix, Pix) else pix
    im.save(os.path.join(ART, folder, name + ".png")); SAVED.append((folder + "/" + name, im))


def strip(folder, name, frames):
    w, h = frames[0].w, frames[0].h
    out = Image.new("RGBA", (w * len(frames), h))
    for i, f in enumerate(frames): out.paste(f.im, (i * w, 0))
    save(folder, name, out)


# ---------------------------------------------------------------- interface
WOOD = ("#2e1a1c", "#5a3226", "#7d4a30", "#a3683c", "#d39a58")
ROCK = ("#352c47", "#5a4f70", "#81759a", "#ada2bd", "#d9d0dc")
SAND = ("#6b4a3c", "#a87c56", "#cfa572", "#e8c890", "#fff0c8")
EMBER = ("#8a2f1c", "#d85f28", "#f28a34", "#ffb84c", "#fff0b0")


def notch(p, steps):
    """Cuts stair-stepped corners and closes them with an ink edge."""
    m, n = p.w - 1, p.h - 1
    for j, cut in enumerate(steps):
        for i in range(cut):
            for x, y in ((i, j), (m - i, j), (i, n - j), (m - i, n - j)): p.put(x, y, None)
    src = p.im.copy()
    for y in range(p.h):
        for x in range(p.w):
            if src.getpixel((x, y))[3] and any(not (0 <= x + a < p.w and 0 <= y + b < p.h) or not src.getpixel((x + a, y + b))[3]
                                               for a in (-1, 0, 1) for b in (-1, 0, 1)): p.put(x, y, INK)
    return p


def slab(size, ramp, floor, specks, seed, frame=7, corner=None):
    """Tileable stone slab: carved blocks around a sunken, speckled floor."""
    rnd = random.Random(seed); p = Pix(size, size); m = size - 1; k = 12
    dark, low, mid, light, high = ramp
    p.rect(0, 0, m, m, mid)
    for y in range(size):
        for x in range(size):
            edge = min(x, y, m - x, m - y)
            if edge >= frame: p.put(x, y, floor); continue
            r = rnd.random()
            if r < .10: p.put(x, y, low)
            elif r < .18: p.put(x, y, light)
    # chiselled light from the top left, shade towards the bottom right
    p.rect(1, 1, m - 1, 1, high); p.rect(1, 1, 1, m - 1, light); p.rect(1, 2, m - 1, 2, light)
    p.rect(1, m - 1, m - 1, m - 1, dark); p.rect(m - 1, 1, m - 1, m - 1, low); p.rect(1, m - 2, m - 1, m - 2, low)
    # joints between blocks, inside the tiled stretch
    for q in (k + 9,):
        for d in range(1, frame - 1):
            p.put(q, d, dark); p.put(q + 1, d, light); p.put(q + 2, m - d, dark); p.put(q + 3, m - d, light)
            p.put(d, q + 3, dark); p.put(d, q + 4, light); p.put(m - d, q, dark); p.put(m - d, q + 1, light)
    # sunken floor
    f = frame; p.rect(f - 1, f - 1, m - f + 1, m - f + 1, INK); p.rect(f, f, m - f, m - f, floor)
    p.rect(f, f, m - f, f, specks[1]); p.rect(f, f, f, m - f, specks[1])
    for _ in range(9):
        x, y = rnd.randint(k, m - k - 2), rnd.randint(k, m - k - 1); c = specks[0]
        p.rect(x, y, x + rnd.randint(1, 2), y, c); p.put(x, y + 1, specks[1])
    if corner:
        for cx, cy in ((5, 5), (m - 5, 5), (5, m - 5), (m - 5, m - 5)):
            p.rect(cx - 3, cy - 2, cx + 3, cy + 2, INK); p.rect(cx - 2, cy - 3, cx + 2, cy + 3, INK)
            p.rect(cx - 2, cy - 2, cx + 2, cy + 2, corner[1]); p.rect(cx - 2, cy - 2, cx + 1, cy - 1, corner[0]); p.put(cx - 1, cy - 1, "#ffffff"); p.rect(cx - 1, cy + 2, cx + 2, cy + 2, corner[2])
    return notch(p, (3, 2, 1))


def plank(ramp, seed):
    """Tileable wooden board with grain, worn ends and pegs."""
    rnd = random.Random(seed); w, h = 40, 22; p = Pix(w, h); dark, low, mid, light, high = ramp
    p.rect(0, 0, w - 1, h - 1, mid)
    for y in range(3, h - 3):
        x = -rnd.randint(0, 9)
        while x < w:
            run = rnd.randint(5, 13)
            if y % 3 == 0: p.rect(max(x, 0), y, min(x + run, w - 1), y, low)
            elif y % 3 == 1 and rnd.random() < .4: p.rect(max(x, 0), y, min(x + run // 2, w - 1), y, light)
            x += run + rnd.randint(2, 6)
    p.rect(1, 1, w - 2, 1, high); p.rect(1, 2, w - 2, 2, light); p.rect(1, h - 3, w - 2, h - 3, low); p.rect(1, h - 2, w - 2, h - 2, dark)
    p.rect(1, 1, 1, h - 3, light); p.rect(w - 2, 2, w - 2, h - 2, low)
    for x in (4, w - 6): p.rect(x, h // 2 - 1, x + 1, h // 2, dark); p.put(x, h // 2 - 1, high)
    return notch(p, (2, 1))


def interface():
    save("UI", "panel", slab(48, ROCK, "#241b31", ("#30253f", "#1a1325"), 4, corner=(AMBER, ORANGE, "#8a4a1c")))
    save("UI", "panel_light", slab(32, SAND, "#574263", ("#66507a", "#3c2c4a"), 9, frame=4))
    save("UI", "button", plank(WOOD, 3))
    save("UI", "button_focus", plank(EMBER, 3))
    # scoreboard plate, bone tag and slot for item toggles
    save("UI", "hud_plate", slab(32, ROCK, "#241b31", ("#2c2239", "#1a1325"), 6, frame=3))
    p = Pix(16, 13); p.rect(0, 0, 15, 12, "#ffffff"); p.rect(1, 10, 14, 11, "#b4aebf"); p.rect(1, 1, 14, 1, "#ffffff"); p.rect(1, 2, 14, 9, "#e4dfe8"); save("UI", "tag", notch(p, (2, 1)))
    p = Pix(28, 28)
    for i in range(20):
        for w in range(3): p.put(4 + i + w - 1, 4 + i, RED); p.put(23 - i + w - 1, 4 + i, RED)
    save("UI", "crossed", p.outline())
    # hollow selection frame, tinted per player
    p = Pix(24, 24); p.rect(0, 0, 23, 23, "#ffffff"); p.rect(3, 3, 20, 20, None)
    for x, y in ((0, 0), (23, 0), (0, 23), (23, 23)): p.put(x, y, None)
    p.rect(9, 0, 14, 2, None); p.rect(9, 21, 14, 23, None); p.rect(0, 9, 2, 14, None); p.rect(21, 9, 23, 14, None)
    save("UI", "cursor", p)
    # health bar: frame, fill, slanted end
    p = Pix(16, 14); p.rect(0, 0, 15, 13, INK); p.rect(1, 1, 14, 12, BONE); p.rect(1, 1, 14, 1, CREAM); p.rect(2, 2, 13, 11, INK); p.rect(3, 3, 12, 10, "#3a1c2c")
    for x, y in ((0, 0), (15, 0), (0, 13), (15, 13)): p.put(x, y, None)
    save("UI", "bar_frame", p)
    p = Pix(8, 8); p.rect(0, 0, 7, 7, "#e0e0e0"); p.rect(0, 0, 7, 1, "#ffffff"); p.rect(0, 6, 7, 7, "#a8a8b4"); save("UI", "bar_fill", p)
    p = Pix(8, 8); p.rect(0, 0, 7, 7, "#ffffff"); save("UI", "white", p)
    p = Pix(7, 5); p.rect(0, 0, 6, 4, "#ffffff"); p.rect(0, 4, 6, 4, "#b8b8c8"); [p.put(x, y, None) for x, y in ((0, 0), (6, 0), (0, 4), (6, 4))]; save("UI", "pip", p)
    # stock egg
    save("UI", "stock", Pix(11, 13).art(1, 1, ["...aaa...", "..aabba..", ".aabbaaa.", ".aaaaaaa.", "aaaaacca.", "aaccaccaa", "aaccaaaaa", "aaaaaaaca", ".aaaaaac.", ".caaaacc.", "..ccccc.."], {"a": CREAM, "b": "#ffffff", "c": BONE}).outline())
    # surprise egg: random fighter
    p = Pix(32, 32); p.disc(15.5, 18.5, 8, "#c9a7ff", ry=9.5); p.disc(15, 18, 7.2, "#efe2ff", ry=8.8)
    for x, y, r in ((9.5, 14, 1.6), (21.5, 13.5, 1.5), (10.5, 24, 1.8), (21.5, 23.5, 1.6)): p.disc(x, y, r, "#8a5cd0")
    for j, r in enumerate(F["?"].split()):
        for i, c in enumerate(r):
            if c == "1": p.rect(13 + i, 15 + j, 13 + i, 15 + j, "#4a2a80")
    save("UI", "mystery", p.outline())
    # pointer
    save("UI", "pointer", Pix(9, 11).art(1, 1, ["aa.....", "aaaa...", "aaaaaa.", "aaaaaaa", "baaaaab", "bbaab..", "bbb....", "b......"], {"a": AMBER, "b": ORANGE}).outline())
    # key cap (9-slice) and pad buttons
    p = Pix(15, 16); p.rect(0, 1, 14, 14, INK); p.rect(1, 0, 13, 15, INK); p.rect(1, 1, 13, 14, "#b59a86"); p.rect(1, 1, 13, 11, CREAM); p.rect(1, 11, 13, 11, BONE); save("UI", "key", p)
    for name, col, dark in (("pad_a", LEAF, MOSS), ("pad_b", RED, WINE), ("pad_x", BLUE, NAVY), ("pad_y", AMBER, ORANGE)):
        p = Pix(17, 17); p.disc(8, 8, 8.2, INK); p.disc(8, 8, 7.2, dark); p.disc(8, 7, 6.4, col)
        g = F[name[-1].upper()].split()
        for j, r in enumerate(g):
            for i, c in enumerate(r):
                if c == "1": p.put(8 - len(r) // 2 + i, 4 + j, "#ffffff")
        save("UI", name, p)
    p = Pix(19, 19); p.disc(9, 9, 9.2, INK); p.disc(9, 9, 8.2, STONE); p.disc(9, 9, 6, INK); p.disc(9, 8, 5, DUSK); p.disc(9, 7, 3, STONE); save("UI", "pad_stick", p)
    for name in ("LB", "RB", "RT", "LT"):
        p = Pix(23, 15); p.rect(1, 1, 21, 13, INK); p.rect(0, 3, 22, 11, INK); p.rect(2, 2, 20, 12, STONE); p.rect(2, 2, 20, 9, BONE)
        x = 5
        for ch in name:
            for j, r in enumerate(F[ch].split()):
                for i, c in enumerate(r):
                    if c == "1": p.put(x + i, 3 + j, INK)
            x += len(F[ch].split()[0]) + 1
        save("UI", "pad_" + name.lower(), p)
    p = Pix(13, 13); p.disc(6, 6, 6.2, INK); p.disc(6, 6, 5, STONE); [p.rect(3, y, 9, y, CREAM) for y in (4, 6, 8)]; save("UI", "pad_start", p)


def logo(glyphs):
    """Chunky two-line title: scaled letters, warm bands, stone side and bite marks."""
    rnd = random.Random(7)
    def word(text, scale, bands, side):
        w = sum(len(glyphs[c][0][0]) + 1 for c in text) * scale + 8; h = 7 * scale + 14
        mask = [[0] * w for _ in range(h)]; x = 4
        for k, c in enumerate(text):
            rows = glyphs[c][0]; dy = (k % 2) * 2
            for j, r in enumerate(rows):
                for i, b in enumerate(r):
                    if b == "1":
                        for a in range(scale):
                            for d in range(scale): mask[4 + dy + j * scale + d][x + i * scale + a] = 1
            x += (len(rows[0]) + 1) * scale
        # round outer corners and carve bites
        for _ in range(2):
            kill = [(xx, y) for y in range(1, h - 1) for xx in range(1, w - 1) if mask[y][xx] and
                    (not mask[y - 1][xx] or not mask[y + 1][xx]) and (not mask[y][xx - 1] or not mask[y][xx + 1])]
            for xx, y in kill: mask[y][xx] = 0
        p = Pix(w, h)
        for d in range(5, 0, -1):
            for y in range(h):
                for xx in range(w):
                    if mask[y][xx]: p.put(xx, y + d, side[0] if d > 1 else side[1])
        for y in range(h):
            for xx in range(w):
                if mask[y][xx]:
                    t = (y - 4) / (7 * scale + 2) * len(bands); b = min(len(bands) - 1, max(0, int(t)))
                    if t - int(t) > .75 and (xx + y) % 2 and b + 1 < len(bands): b += 1
                    p.put(xx, y, bands[b])
                    if not mask[y - 1][xx]: p.put(xx, y, "#ffffff")
        return p.outline(INK).outline(INK)
    a = word("DINO", 7, ["#fff6c8", AMBER, "#ff9c3a", ORANGE], (WINE, "#a83232"))
    b = word("FIGHT", 7, ["#d8ffd0", LEAF, "#5cb84a", MOSS], ("#173a34", "#245c44"))
    out = Pix(max(a.w, b.w) + 24, a.h + b.h - 8)
    out.im.alpha_composite(b.im, (24, a.h - 8)); out.im.alpha_composite(a.im, (0, 0))
    # three claw marks across the title
    for k in range(3):
        for i in range(26):
            x, y = out.w - 58 + k * 13 - i * .45, 10 + i * 1.4
            width = 3 if 6 < i < 20 else 2 if 2 < i < 24 else 1
            for q in range(width):
                if out.im.getpixel((int(x) + q, int(y)))[3]: out.put(int(x) + q, int(y), INK)
    save("UI", "logo", out)


# ---------------------------------------------------------------- items and markers
def items():
    save("Items", "meat", Pix(20, 20).art(2, 2, [".....rrrrr......", "...rrppprrr.....", "..rppwpppprr....", ".rrpwwppppprr...", ".rppwpppppprr...", ".rpppppprpprr...", ".rpppprrppprr...", ".rrppppppprrr...", "..rrpppprrrr....", "...rrrrrrrbb....", "....rrrrr.bbb...", "...........bbbb.", "...........bbbbb", "............bbbb", ".............bb."], {"r": "#a83838", "p": "#e8705c", "w": "#ffc0a0", "b": CREAM}).outline())
    p = Pix(20, 20); p.disc(9.5, 12, 6.5, RED); p.disc(8, 10, 3, ORANGE); p.disc(7.5, 9.5, 1.2, CREAM)
    p.art(6, 1, ["...g....", "..gg.gg.", ".gggggg.", "gg.gg.gg"], {"g": LEAF}); save("Items", "chili", p.outline())
    p = Pix(20, 20); p.disc(9.5, 8.5, 7.2, VIOLET, ry=6); p.rect(1, 10, 18, 15, None); p.rect(3, 9, 16, 10, GRAPE); p.rect(7, 11, 12, 16, CREAM); p.rect(11, 11, 12, 16, BONE)
    p.disc(6, 6, 1.6, "#f0c8ff"); p.disc(12, 5, 1.3, "#f0c8ff"); p.disc(10, 8, 1.1, "#f0c8ff"); save("Items", "mushroom", p.outline())
    p = Pix(20, 20); p.disc(9.5, 9.5, 7, ORANGE, ry=8); p.disc(9, 9, 5.8, AMBER, ry=6.8); p.disc(7.5, 6.5, 2, CREAM)
    p.art(7, 8, ["k.k.k", ".kkk.", "kkkkk", ".kkk.", "k.k.k"], {"k": "#8a4a1c"}); save("Items", "amber", p.outline())
    # falling star with its trail
    p = Pix(20, 20)
    for i in range(9): p.line(17 - i, 1 + i, 18, 6 + i * .3, (RED, ORANGE, AMBER)[i % 3], 2)
    for i in range(8): p.line(16 - i * .8, 3 + i * .9, 13 - i, 2 + i, (ORANGE, AMBER, CREAM)[i % 3], 1)
    p.disc(7, 12.5, 5.6, "#4a3040"); p.disc(6.4, 11.8, 4.4, "#7a5560"); p.disc(5, 10.5, 1.6, "#b08890"); p.disc(8.5, 14, 1.4, "#4a3040"); p.disc(5, 14.5, .9, "#4a3040")
    save("Items", "meteor", p.outline())
    # cracked egg with lava inside
    p = Pix(20, 20); p.disc(9.5, 11, 6.4, "#4a3848", ry=7.4); p.disc(8.6, 10, 4.8, "#6e5668", ry=5.8); p.disc(7, 7.5, 1.4, "#a08898")
    p.art(4, 8, ["a..........", "aa...a...a.", ".ob.aba.ab.", "..aab.aab..", "...a...b...", "...ao......", "....a......"], {"a": AMBER, "o": ORANGE, "b": RED}); p.rect(9, 1, 10, 3, CREAM); p.put(11, 1, AMBER); p.put(12, 0, RED)
    save("Items", "bomb", p.outline())
    # frozen fern crystal
    p = Pix(20, 20)
    for k in range(6):
        a = k * math.pi / 3 + math.pi / 6; x, y = 9.5 + math.cos(a) * 7.6, 9.5 + math.sin(a) * 7.6; p.line(9.5, 9.5, x, y, SKY, 2)
        for t in (.55, .8):
            for d in (-.7, .7): p.line(9.5 + (x - 9.5) * t, 9.5 + (y - 9.5) * t, 9.5 + (x - 9.5) * t + math.cos(a + d) * 2.6, 9.5 + (y - 9.5) * t + math.sin(a + d) * 2.6, "#ffffff")
    p.disc(9.5, 9.5, 2, "#ffffff"); save("Items", "frost", p.outline(NAVY).outline() if False else p.outline(NAVY))
    BN = {"a": CREAM, "b": BONE, "c": "#b08a68"}
    save("Items", "bone", Pix(20, 20).art(3, 3, [".........aa...", "........aaaa..", "........aaaaaa", "........aaaaaa", ".......aabaab.", "......aab.....", ".....aab......", "....aab.......", ".baaab........", "aaaaab........", "aaaabb........", ".baaab........", "..aab.........", "...b.........."], BN).outline())
    # ancient feather
    p = Pix(20, 20)
    for i in range(14):
        w = 4.2 * math.sin(min(1, (i + 1) / 11) * math.pi * .8) + .6; x, y = 16 - i, 2 + i
        for q in range(int(w * 2) + 1):
            o = q / 2 - w / 2; p.put(x + o, y + o, "#2fb8a8" if o < -.3 else "#5ce0c0" if i % 4 else "#c8fff0"); p.put(x + o + 1, y + o, "#2fb8a8" if o < -.3 else "#5ce0c0")
    p.line(17, 1, 2, 17, CREAM); save("Items", "feather", p.outline())
    # armoured shell
    p = Pix(20, 20); p.disc(9.5, 12, 8, "#4c7a3c", ry=8); p.disc(9.5, 11, 6.8, "#74a84a", ry=6.6); p.rect(0, 15, 19, 19, None); p.rect(1, 14, 18, 15, BONE); p.rect(2, 16, 17, 16, "#b08a68")
    for x, y in ((5, 10), (9, 7), (13, 10), (9, 11)): p.art(x - 1, y - 1, [".a.", "aab", "bbb"], {"a": CREAM, "b": BONE})
    save("Items", "shell", p.outline())
    # great fang on a cord
    p = Pix(20, 20); p.art(3, 1, ["l.........l..", "ll.......ll..", ".ll.....ll...", "..lrrrrrl....", "..rrrrrrr....", "..aaaaaab....", "..aaaaaab....", "..waaaaab....", "...waaabb....", "...waaab.....", "....waab.....", "....waab.....", ".....wab.....", ".....wab.....", "......wb.....", "......w......"], {"l": "#8a4a1c", "r": RED, "a": CREAM, "b": BONE, "w": "#ffffff"}); save("Items", "fang", p.outline())
    # fern shoot
    p = Pix(20, 20); p.line(5, 18, 9, 9, MOSS, 2); p.line(9, 9, 13, 5, MOSS, 2)
    for i in range(6):
        t = i / 5; x, y = 5 + 8 * t, 17 - 12 * t; n = 5 - i * .5
        p.line(x, y, x - n, y - n * .35, LEAF); p.line(x, y, x + n, y + n * .1, LEAF); p.put(x - n, y - n * .35 + 1, MOSS); p.put(x + n, y + n * .1 + 1, MOSS)
    p.disc(14, 4.5, 2.6, LEAF, hole=.5); p.put(14, 4, CREAM); save("Items", "fern", p.outline())
    p = Pix(15, 18); p.art(1, 1, ["....aa.....".replace(".", ".")], {})
    for y in range(14):
        half = y * .45
        for x in range(15):
            if abs(x - 7) <= half: p.put(x, 15 - y if False else 1 + y, AMBER)
    for y in range(5, 10): p.rect(6, y, 7, y, INK)
    p.rect(6, 12, 7, 13, INK); save("Items", "warning", p.outline())


# ---------------------------------------------------------------- effects
def star(p, cx, cy, r, inner, points, c, rot=0.0):
    for y in range(p.h):
        for x in range(p.w):
            dx, dy = x - cx, y - cy; d = math.hypot(dx, dy)
            a = ((math.atan2(dy, dx) + rot) / (2 * math.pi) * points) % 1; k = abs(a - .5) * 2
            if d <= inner + (r - inner) * k ** 2: p.put(x, y, c)


def effects():
    def burst(size, frames, cols, points, ring):
        out = []
        for i in range(frames):
            t = i / (frames - 1); p = Pix(size, size); c = size / 2 - .5; r = size / 2 - 1
            if t < .6:
                k = (.55 + t * .75) * r
                star(p, c, c, k, k * .32, points, cols[0], .3); star(p, c, c, k * .78, k * .26, points, cols[1], .3); star(p, c, c, k * .5, k * .2, points, cols[2], .3)
                if t > .3: p.disc(c, c, k * (t - .1) * .8, None)
            if ring: p.disc(c, c, r * (.35 + t * .65), cols[1] if t < .6 else cols[0], hole=.86 if t < .6 else .93)
            for q in range(points):
                a = q / points * math.tau + .3; d = r * (.4 + .6 * t)
                s = 1 if t > .6 else 2
                p.rect(int(c + math.cos(a) * d), int(c + math.sin(a) * d), int(c + math.cos(a) * d) + s - 1, int(c + math.sin(a) * d) + s - 1, cols[2 if t < .7 else 1])
            out.append(p)
        return out
    strip("Vfx", "hit_light", burst(32, 5, (ORANGE, AMBER, "#ffffff"), 6, False))
    strip("Vfx", "hit_heavy", burst(48, 7, (RED, AMBER, "#ffffff"), 8, True))
    strip("Vfx", "guard_hit", burst(32, 5, (BLUE, SKY, "#ffffff"), 6, True))
    strip("Vfx", "parry", burst(48, 7, ("#2fb8a8", "#a8fff0", "#ffffff"), 4, True))
    strip("Vfx", "ko", burst(96, 9, (RED, ORANGE, CREAM), 12, True))

    def puffs(size, frames, cols, seeds, rise, grow=1.0, flat=False):
        out = []; rnd = random.Random(seeds)
        ps = [(rnd.uniform(-1, 1), rnd.uniform(-.6 if not flat else 0, .6 if not flat else .1), rnd.uniform(.5, 1)) for _ in range(9)]
        for i in range(frames):
            t = i / (frames - 1); p = Pix(size, size); c = size / 2 - .5
            base = size - 6 if flat else c
            for layer, col in enumerate(cols):
                for dx, dy, s in ps:
                    r = size * .17 * s * (math.sin(min(1, t * 1.5 + .25) * math.pi * .72)) * grow - layer * size * .045
                    if t > .55: r *= (1 - (t - .55) / .5)
                    if r > .6: p.disc(c + dx * size * (.16 + .24 * t), base + dy * size * (.16 + .2 * t) - rise * t * size - layer, r, col)
            out.append(p)
        return out
    strip("Vfx", "dust", puffs(24, 6, ("#a08a78", "#d8c4a0", CREAM), 3, .12, 1.05, True))
    strip("Vfx", "explosion", puffs(64, 9, ("#4a2430", RED, ORANGE, AMBER, CREAM), 5, .1, 1.45))

    ring = []
    for i in range(5):
        p = Pix(32, 16); t = i / 4; p.disc(15.5, 7.5, 5 + 10 * t, "#ffffff" if t < .5 else SKY, hole=.72 + .16 * t, ry=2 + 4 * t); ring.append(p)
    strip("Vfx", "jump_ring", ring)

    def bits(size, frames, cols, seed, gravity, shape):
        rnd = random.Random(seed); parts = [(rnd.uniform(0, math.tau), rnd.uniform(.5, 1), rnd.choice(cols), rnd.randint(0, 2)) for _ in range(12)]; out = []
        for i in range(frames):
            t = i / (frames - 1); p = Pix(size, size); c = size / 2
            for a, s, col, k in parts:
                x = c + math.cos(a) * s * t * size * .46; y = c + math.sin(a) * s * t * size * .4 + gravity * t * t * size * .4
                big = t < .65
                if shape == "plus":
                    if (i + k) % 3 == 2: continue
                    p.put(x, y, "#ffffff"); [p.put(x + dx, y + dy, col) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))]
                    if big and k == 0: [p.put(x + dx, y + dy, col) for dx, dy in ((2, 0), (-2, 0), (0, 2), (0, -2))]
                elif shape == "bubble": p.disc(x, y, 2.6 - 1.4 * t + k * .3, col); p.put(x - 1, y - 1, "#f0c8ff")
                else:
                    n = 4 if big else 2
                    for q in range(n): p.rect(int(x - q / 2), int(y + q), int(x + (n - q) / 2), int(y + q), col)
                    p.put(x, y, "#ffffff")
            out.append(p.outline(INK) if shape == "shard" else p)
        return out
    strip("Vfx", "sparkle", bits(40, 8, (AMBER, LEAF, CREAM), 4, -.6, "plus"))
    strip("Vfx", "poison", bits(40, 8, (VIOLET, GRAPE), 6, -.7, "bubble"))
    strip("Vfx", "ice_burst", bits(48, 7, (SKY, BLUE, "#d8f6ff"), 8, .5, "shard"))
    strip("Vfx", "egg_shell", bits(40, 7, (CREAM, BONE), 9, .8, "shard"))

    # projectiles
    out = []
    for i in range(4):
        p = Pix(24, 24); w = math.sin(i / 4 * math.tau)
        for q in range(4): p.disc(9 - q * 2.4, 11.5 + math.sin(i * 1.6 + q) * 1.6, 5.2 - q * 1.1, BLUE)
        p.disc(14, 11.5, 6.4 + w * .4, NAVY, ry=6.4 - w * .4); p.disc(14, 11.5, 5.4 + w * .4, BLUE, ry=5.4 - w * .4); p.disc(14.6, 11, 3.8, SKY); p.disc(16, 9.4, 1.4, "#ffffff")
        for q in range(3): p.put(3 - (i + q) % 3, 6 + q * 5, SKY)
        out.append(p)
    strip("Vfx", "water", out)
    out = []
    for i in range(4):
        p = Pix(24, 24); rnd = random.Random(20 + i)
        for q in range(6):
            x = 3 + q * 3.4; h = (6 + 11 * math.sin((q + 1) / 7 * math.pi)) * (.85 + .15 * ((i + q) % 2))
            for y in range(int(h)):
                half = 1.9 * (1 - y / h) + .3
                p.rect(int(round(x - half)), 21 - y, int(round(x + half)), 21 - y, ("#5a3226", "#8a5a38", "#c08a50")[min(2, (q + i) % 3)]); p.put(x - half, 21 - y, BONE)
        for _ in range(7): x, y = rnd.randint(1, 21), rnd.randint(1, 12); p.rect(x, y, x + 1, y + 1, rnd.choice((AMBER, BONE, "#8a5a38")))
        out.append(p.outline())
    strip("Vfx", "quake", out)

    # one signature flash per dinosaur
    out = []
    for i in range(7):
        t = i / 6; p = Pix(48, 48)
        for q in range(9):
            a = -math.pi * (q + .5) / 9; d = 6 + 18 * t; r = 3.4 * (1 - t) + .8
            p.disc(23.5 + math.cos(a) * d, 32 + math.sin(a) * d * .9 + 12 * t * t, r, BLUE if q % 2 else SKY); p.put(23 + math.cos(a) * d, 31 + math.sin(a) * d * .9 + 12 * t * t, "#ffffff")
        p.disc(23.5, 34, 8 + 13 * t, SKY, hole=.82 + .1 * t, ry=3 + 3 * t); out.append(p)
    strip("Vfx", "splash", out)
    out = []
    for i in range(7):
        gap = (15, 11, 6, 1, 0, 0, 0)[i]; p = Pix(48, 48); fade = i >= 5
        for side in (-1, 1):
            for q in range(5):
                x = 8 + q * 7.6; n = 15 - abs(q - 2) * 1.5; base = 23.5 + side * (gap + 14)
                for y in range(int(n)):
                    if fade and (int(x) + y + i) % 2: continue
                    half = 3.4 * (1 - y / n); yy = base - side * y
                    p.rect(int(round(x - half)), int(yy), int(round(x + half)), int(yy), CREAM); p.put(x + half, yy, BONE)
                if not fade: p.rect(int(x) - 4, int(base) - (0 if side > 0 else 2), int(x) + 4, int(base) + (2 if side > 0 else 0), RED)
        if i in (3, 4): star(p, 23.5, 23.5, 21, 5, 8, "#ffffff", .2)
        out.append(p.outline() if not fade else p)
    strip("Vfx", "fangs", out)
    out = []; rnd = random.Random(14); shards = [(rnd.uniform(-1, 1), rnd.uniform(.5, 1), rnd.randint(2, 4)) for _ in range(12)]
    for i in range(8):
        t = i / 7; p = Pix(80, 40)
        for dx, h, s in shards:
            x = 39.5 + dx * (14 + 24 * t); y = 34 - h * 30 * math.sin(min(1, t * 1.15) * math.pi)
            q = s if t < .7 else s - 1; p.rect(int(x), int(y), int(x) + q, int(y) + q, "#8a5a38"); p.rect(int(x), int(y), int(x) + q - 1, int(y), BONE)
        for q in range(7):
            d = 38 * min(1, t * 1.6) * (q - 3) / 3; p.disc(39.5 + d, 36, (5 - abs(q - 3) * .7) * (1 - t) + .5, "#d8c4a0", ry=3.4 * (1 - t) + .4)
        out.append(p.outline())
    strip("Vfx", "rubble", out)
    out = []
    for i in range(6):
        p = Pix(64, 32); rnd = random.Random(40 + i)
        for k, (col, w) in enumerate(((LEAF, 3), ("#eaffb0", 2), ("#ffffff", 1))):
            rnd = random.Random(40 + i); x, y = 1, 16
            while x < 62 - i * 2:
                nx, ny = x + rnd.randint(6, 11), 16 + rnd.randint(-9 + i, 9 - i); p.line(x, y, min(nx, 62), ny, col, max(1, w - i // 2)); x, y = nx, ny
        if i >= 4:
            for y in range(32):
                for x in range(64):
                    if (x + y) % 2: p.put(x, y, None)
        out.append(p)
    strip("Vfx", "bolt", out)

    bone = Pix(24, 24).art(3, 8, ["aa..........aa....", "aaaa.......aaaa...", ".aaaaaaaaaaaaab...", ".aaabbbbbbbbaab...", "aaab.......aaab...", "aab.........ab...."], {"a": CREAM, "b": BONE}).im
    out = []
    for i in range(4):
        p = Pix(24, 24); q = bone if i % 2 == 0 else Pix(24, 24).im
        if i % 2: # diagonal drawn by hand: a 45 degree rotation would break its pixels
            p.line(6, 17, 17, 6, CREAM, 3); p.line(7, 18, 18, 7, BONE, 1)
            for x, y in ((4, 16), (7, 19), (16, 4), (19, 7)): p.disc(x, y, 2.2, CREAM); p.put(x + 1, y + 1, BONE)
        else: p.im.alpha_composite(q)
        if i >= 2: p.im = p.im.transpose(Image.ROTATE_90) if i == 2 else p.im.transpose(Image.FLIP_LEFT_RIGHT)
        out.append(p.outline())
    strip("Vfx", "boomerang", out)
    out = []
    for i in range(7):
        t = i / 6; p = Pix(80, 80)
        for k, col in enumerate(("#ffffff", "#ff9cf4", "#d64fd0")):
            d = 38 * min(1, t * 1.15) - k * 6
            if d > 2:
                for y in range(80):
                    for x in range(80):
                        a = math.atan2(y - 39.5, x - 39.5); e = math.hypot(x - 39.5, y - 39.5) - d - 1.3 * math.sin(a * 12 + i)
                        if abs(e) < 1.5 * (1 - t * .55) and not (t > .6 and (x + y) % 2): p.put(x, y, col)
        out.append(p)
    strip("Vfx", "roar", out)
    out = []; rnd = random.Random(31); flakes = [(rnd.random(), rnd.uniform(-1, 1), rnd.randint(1, 3)) for _ in range(26)]
    for i in range(7):
        t = i / 6; p = Pix(72, 32)
        for s0, side, size in flakes:
            d = (s0 * .5 + t) * 62
            if d < 4 or d > 68 or (t > .7 and size == 1): continue
            y = 15.5 + side * (2 + d * .19); c = (SKY, "#d8f6ff", "#ffffff")[size - 1]
            if size == 3: [p.put(4 + d + a, y + b, c) for a, b in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1), (2, 0), (-2, 0))]
            else: p.disc(4 + d, y, 3.6 * (1 - t * .5) if size == 1 else 2, c)
        out.append(p)
    strip("Vfx", "frost_breath", out)
    out = []; rnd = random.Random(52); wisps = [(rnd.uniform(0, math.tau), rnd.uniform(.4, 1)) for _ in range(12)]
    for i in range(7):
        t = i / 6; p = Pix(48, 48)
        for col, k in (("#1b1426", 0), ("#3d2a5c", 1.6), ("#8a5cd0", 3.4)):
            for a, s0 in wisps:
                rad = 7.5 * s0 * (1 - t * .9) - k
                if rad > .5: p.disc(23.5 + math.cos(a + t) * 17 * t * s0, 24 + math.sin(a + t) * 15 * t * s0 - 5 * t, rad, col)
        out.append(p)
    strip("Vfx", "shadow", out)

    # guard: a faceted amber dome in front of the dinosaur
    out = []
    for i in range(4):
        p = Pix(36, 36); c = 17.5
        for y in range(36):
            for x in range(36):
                d = math.hypot(x - c, y - c)
                if 15.2 < d <= 16.8: p.put(x, y, SKY)
                elif 14.2 < d <= 15.2: p.put(x, y, "#ffffff" if (x + y + i * 9) % 36 < 14 else BLUE)
                elif d <= 14.2:
                    hexa = (x + (y // 6 % 2) * 4) % 8 == 0 and y % 6 < 4 or y % 6 == 5 and (x + (y // 6 % 2) * 4) % 8 in (0, 1, 7)
                    shine = 0 <= (x - y + i * 18 + 60) % 72 < 7
                    p.put(x, y, rgb("#ffffff", 150) if shine else rgb(SKY, 120) if hexa else rgb(BLUE, 46))
        out.append(p)
    strip("Vfx", "shield", out)


if __name__ == "__main__":
    g = font(); interface(); logo(g); items(); effects()
    print(len(SAVED), "sprites")
    if len(sys.argv) > 1:
        W = 1500; x = y = row = 0; sheet = Image.new("RGBA", (W, 2100), (86, 104, 124, 255))
        for n, im in SAVED:
            k = 3 if im.width < 400 else 2
            b = im.resize((im.width * k, im.height * k), Image.NEAREST)
            if x + b.width > W: x, y, row = 0, y + row + 6, 0
            sheet.alpha_composite(b, (x, y)) if y + b.height < 2100 and b.width <= W else None
            x += b.width + 6; row = max(row, b.height)
        sheet.save(os.path.join(sys.argv[1], "ui_preview.png"))

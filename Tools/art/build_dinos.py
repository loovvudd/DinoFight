"""Builds the DinoFight fighter sheets from the ORIGINAL dinosaur frames.

Every new pose is made by moving whole rows, rotating by quarter turns or repainting the eyes and
jaw of an original frame, so silhouettes, palettes and outlines stay the ones in Assets/NewSprites.

The roster uses the LONG-SNOUT dinosaurs: the "male" folder. For doux, mort, tard and vita that folder
lacks the idle, walk, kick, hurt and run frames, which come from the version 1.1 sheets.

Run from the project root:  py Tools/art/build_dinos.py [preview_folder]
"""
import json, os, sys
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Assets", "NewSprites", "download", "male")
SHEETS = os.path.join(ROOT, "Assets", "NewSprites", "dinoCharactersVersion1.1", "sheets")
SHEET_RANGES = {"idle": (0, 3), "move": (4, 10), "kick": (10, 13), "hurt": (13, 17), "dash": (18, 24)}
OUT = os.path.join(ROOT, "Assets", "DinoFight", "Art", "Characters")
ROSTER = ["doux", "mort", "tard", "vita", "cole", "kira", "kuro", "mono"]
CELL, OX, OY = 32, 4, 8          # a 24 px source frame sits here inside the 32 px cell
FOOT = 20 + OY                   # last row of the feet
WHITE = (255, 255, 255, 255)


def load(dino, folder, name):
    path = os.path.join(SRC, dino, folder, name + ".png")
    if not os.path.exists(path):
        im = Image.open(os.path.join(SHEETS, f"DinoSprites - {dino}.png")).convert("RGBA")
        span = range(*SHEET_RANGES[name])
    else:
        im = Image.open(path).convert("RGBA")
        span = range(im.width // 24)
    frames = []
    for i in span:
        cell = Image.new("RGBA", (CELL, CELL))
        cell.paste(im.crop((i * 24, 0, i * 24 + 24, 24)), (OX, OY))
        frames.append(cell)
    return frames


def shift(im, dx=0, dy=0):
    out = Image.new("RGBA", im.size)
    out.paste(im, (dx, dy))
    return out


def outline_color(im):
    px = [p for p in im.get_flattened_data() if p[3]]
    return min(px, key=lambda p: p[0] + p[1] + p[2])


def skin_color(im):
    """Main colour of the snout: the most frequent colour right of the eyes."""
    box = eye_box(im)
    x0 = box[2] + 1 if box else 18
    count = {}
    for y in range(CELL):
        for x in range(x0, CELL):
            p = im.getpixel((x, y))
            if p[3] and p != WHITE and p != outline_color(im) and y < (box[3] + 4 if box else 20):
                count[p] = count.get(p, 0) + 1
    return max(count, key=count.get)


def eye_box(im):
    pts = [(x, y) for y in range(CELL) for x in range(CELL) if im.getpixel((x, y)) == WHITE]
    if not pts:
        return None
    xs, ys = [p[0] for p in pts], [p[1] for p in pts]
    return min(xs), min(ys), max(xs), max(ys)


def eyes(im, kind):
    box = eye_box(im)
    if not box:
        return im
    out, dark, skin = im.copy(), outline_color(im), skin_color(im)
    x0, y0, x1, y1 = box
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            out.putpixel((x, y), skin)
    mid = (y0 + y1) // 2
    cx = (x0 + x1) // 2
    if kind == "closed":
        marks = [(cx - 1, mid + 1), (cx, mid + 1), (cx + 1, mid + 1)]
    elif kind == "happy":
        marks = [(cx - 1, mid + 1), (cx, mid), (cx + 1, mid + 1)]
    else:  # dizzy
        marks = [(cx - 1, mid - 1), (cx + 1, mid - 1), (cx, mid), (cx - 1, mid + 1), (cx + 1, mid + 1)]
    for p in marks:
        out.putpixel(p, dark)
    return out


def squash(im, rows):
    """Removes belly rows: everything above drops, the feet stay planted."""
    out = im
    for i in range(rows):
        cut = 14 + OY + i
        top = out.crop((0, 0, CELL, cut))
        new = Image.new("RGBA", im.size)
        new.paste(out.crop((0, cut + 1, CELL, CELL)), (0, cut + 1))
        new.paste(top, (0, 1))
        out = new
    return out


def stretch(im, rows):
    """Repeats the row above the tail: everything above rises, the feet stay planted."""
    out = im
    for _ in range(rows):
        cut = 13 + OY
        new = Image.new("RGBA", im.size)
        new.paste(out.crop((0, 1, CELL, cut + 1)), (0, 0))
        new.paste(out.crop((0, cut, CELL, CELL)), (0, cut))
        out = new
    return out


def head_shift(im, dx, dy=0, neck=12):
    """Slides the head over the body (lag / wobble)."""
    cut = neck + OY
    out = Image.new("RGBA", im.size)
    out.paste(im.crop((0, cut, CELL, CELL)), (0, cut))
    head = im.crop((0, 0, CELL, cut))
    out.alpha_composite(head, (max(dx, 0), max(dy, 0)), (max(-dx, 0), max(-dy, 0)))
    return out


def turn(im, quarter):
    """Quarter turns around the centre of the body: lossless for pixel art."""
    box = im.getbbox()
    cut = im.crop(box).rotate(-90 * quarter, expand=True)
    cx, cy = 16, 20
    out = Image.new("RGBA", im.size)
    x = min(max(cx - cut.width // 2, 0), CELL - cut.width)
    y = min(max(cy - cut.height // 2, 0), CELL - cut.height)
    out.paste(cut, (x, y))
    return out


def open_jaw(im, gap=2):
    """Drops the lower jaw and shows mouth and teeth between both halves of the snout."""
    box = eye_box(im)
    dark = outline_color(im)
    right = im.getbbox()[2] - 1
    x0 = box[2] - 1
    # bottom outline of the snout: last dark row in the column two pixels before the nose
    col = right - 2
    bottom = max(y for y in range(box[1], box[3] + 7) if im.getpixel((col, y)) == dark)
    out = im.copy()
    jaw = im.crop((x0, bottom - 1, right + 1, bottom + 1))
    for y in range(bottom - 1, bottom - 1 + gap):
        for x in range(x0, right + 1):
            out.putpixel((x, y), (122, 30, 48, 255))
        out.putpixel((right, y), (0, 0, 0, 0))
        out.putpixel((x0, y), dark)
    for x in range(x0 + 1, right):
        if (right - x) % 2 == 1:
            out.putpixel((x, bottom - 1), WHITE)
    for y in range(jaw.height):
        for x in range(jaw.width - 1):
            p = jaw.getpixel((x, y))
            if p[3]:
                out.putpixel((x0 + x, bottom - 1 + gap + y), p)
    out.putpixel((right - 1, bottom - 1 + gap), dark)
    return out


def stars(im, phase):
    out = im.copy()
    top = im.getbbox()[1] - 3
    path = [(-8, 1), (-4, 3), (4, 3), (8, 1), (4, -1), (-4, -1)]
    for k in range(2):
        dx, dy = path[(phase + k * 3) % 6]
        x, y = 16 + dx, top + dy
        for ax, ay in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
            if 0 <= x + ax < CELL and 0 <= y + ay < CELL:
                out.putpixel((x + ax, y + ay), (255, 214, 74, 255) if ax or ay else WHITE)
    return out


def build(dino):
    b = {n: load(dino, "base", n) for n in ("idle", "move", "dash", "bite", "kick", "jump", "avoid", "hurt", "dead")}
    e = {n: load(dino, "egg", n) for n in ("move", "crack", "hatch")}
    g = load(dino, "ghost", "idle")
    idle, tuck = b["idle"], squash(b["idle"][0], 3)
    hurt = b["hurt"][1]
    ball = eyes(tuck, "closed")
    # name: (frames, fps, loop)
    return {
        # original animations
        "idle": (idle, 5, True),
        "walk": (b["move"], 12, True),
        "run": (b["dash"], 16, True),
        "kick": ([b["avoid"][1], b["avoid"][2], b["kick"][1], b["kick"][2], b["kick"][2], idle[0]], 18, False),
        "hurt": ([b["hurt"][2], hurt, b["hurt"][3]], 14, False),
        "ko": (b["dead"][1:], 9, False),
        "egg": (e["move"], 7, True),
        "hatch": (e["crack"] + e["hatch"], 10, False),
        "ghost": (g, 6, True),
        # new animations
        "bite": ([b["avoid"][1], open_jaw(b["bite"][1]), open_jaw(b["bite"][2]), b["bite"][2], b["bite"][1]], 20, False),
        "rise": ([stretch(b["move"][2], 1), stretch(b["move"][2], 2)], 10, False),
        "fall": ([stretch(b["move"][4], 1), stretch(b["move"][4], 2)], 8, True),
        "land": ([squash(idle[0], 3), squash(idle[0], 1)], 14, False),
        "uppercut": ([squash(idle[0], 3), squash(b["avoid"][1], 4), stretch(b["kick"][2], 2), stretch(b["kick"][2], 1),
                      stretch(idle[0], 1), idle[0]], 18, False),
        "airspin": ([turn(ball, q) for q in (0, 1, 2, 3)], 20, True),
        "stomp": ([turn(ball, 3), squash(b["avoid"][2], 2), stretch(idle[0], 1), stretch(idle[0], 2)], 16, False),
        "guard": ([squash(b["avoid"][1], 1), squash(b["avoid"][2], 2)], 24, False),
        "guardhit": ([shift(eyes(squash(b["avoid"][2], 3), "closed"), -1), eyes(squash(b["avoid"][2], 2), "closed")], 14, False),
        "tumble": ([turn(hurt, -q) for q in (0, 1, 2, 3)], 14, True),
        "dizzy": ([stars(eyes(head_shift(squash(idle[0], 1), dx), "dizzy"), i) for i, dx in enumerate((-1, 0, 1, 1, 0, -1))], 8, True),
        "victory": ([squash(idle[0], 2), shift(eyes(stretch(b["move"][2], 1), "happy"), 0, -3),
                     shift(eyes(stretch(b["move"][4], 1), "happy"), 0, -5), shift(eyes(stretch(b["move"][2], 1), "happy"), 0, -3),
                     eyes(squash(idle[0], 2), "happy"), eyes(idle[0], "happy")], 9, True),
    }


def main():
    os.makedirs(OUT, exist_ok=True)
    preview = sys.argv[1] if len(sys.argv) > 1 else None
    for dino in ROSTER:
        anims = build(dino)
        cols = max(len(a[0]) for a in anims.values())
        sheet = Image.new("RGBA", (cols * CELL, len(anims) * CELL))
        meta = {"cell": CELL, "footRow": FOOT, "clips": []}
        for row, (name, (frames, fps, loop)) in enumerate(anims.items()):
            for i, f in enumerate(frames):
                sheet.paste(f, (i * CELL, row * CELL))
            meta["clips"].append({"name": name, "row": row, "frames": len(frames), "fps": fps, "loop": loop})
        sheet.save(os.path.join(OUT, dino + ".png"))
        with open(os.path.join(OUT, dino + ".json"), "w") as fh:
            json.dump(meta, fh, indent=1)
        if preview:
            bg = Image.new("RGBA", sheet.size, (86, 104, 124, 255))
            bg.alpha_composite(sheet)
            bg.resize((sheet.width * 4, sheet.height * 4), Image.NEAREST).save(os.path.join(preview, dino + "_sheet.png"))
        print(dino, sheet.size, len(anims), "clips")


if __name__ == "__main__":
    main()

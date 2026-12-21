"""Generate every pixel sprite for direction E (Pixel Arcade).

Sprites are tiny native-resolution PNGs (1 px = 1 art pixel). The page scales them up with
image-rendering: pixelated. Run: python tools/gen_sprites.py  (from the E-pixel-arcade folder).
"""
import os
from PIL import Image

OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "assets")

THEMES = {
    "dark": {"red": "#FF4D6D", "blue": "#3DA9FF", "yellow": "#FFE14D", "purple": "#C77DFF",
             "green": "#3DFFA2", "orange": "#FF9A3D", "teal": "#46B8C6", "ink": "#0A0E1A",
             "off": "#3A4258", "white": "#FFFFFF"},
    "light": {"red": "#F0435F", "blue": "#2F8FE8", "yellow": "#EFA300", "purple": "#A15BEB",
              "green": "#13B07A", "orange": "#F07A1A", "teal": "#1E9AAA", "ink": "#1B2233",
              "off": "#B8C0D0", "white": "#FFFFFF"},
}


def hexrgba(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def draw(rows, pal, name):
    h = len(rows)
    w = max(len(r) for r in rows)
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if c in pal and pal[c] is not None:
                im.putpixel((x, y), pal[c])
    im.save(os.path.join(OUT, name + ".png"))


def outline(rows, ch="X", out="o"):
    """Pad by one and add a 1 px outline around every non-blank pixel."""
    h, w = len(rows), max(len(r) for r in rows)
    g = [["." for _ in range(w + 2)] for _ in range(h + 2)]
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if c != ".":
                g[y + 1][x + 1] = c
    res = [row[:] for row in g]
    for y in range(h + 2):
        for x in range(w + 2):
            if g[y][x] == ".":
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        yy, xx = y + dy, x + dx
                        if 0 <= yy < h + 2 and 0 <= xx < w + 2 and g[yy][xx] != ".":
                            res[y][x] = out
    return ["".join(r) for r in res]


HEART = [".XX.XX.", "XXXXXXX", "XXXXXXX", "XXXXXXX", ".XXXXX.", "..XXX..", "...X..."]
DIAMOND = ["...X...", "..XXX..", ".XXXXX.", "XXXXXXX", ".XXXXX.", "..XXX..", "...X..."]
PLUS = ["..XXX..", "..XXX..", "XXXXXXX", "XXXXXXX", "XXXXXXX", "..XXX..", "..XXX.."]
GLYPH = {"red": HEART, "blue": DIAMOND, "yellow": PLUS}
MIX = {"purple": ("red", "blue"), "orange": ("red", "yellow"), "green": ("blue", "yellow")}


def add_shine(rows):
    """Put a 1 px white highlight on the first filled pixel of the top row."""
    rows = [list(r) for r in rows]
    for y in range(len(rows)):
        for x in range(len(rows[y])):
            if rows[y][x] == "X":
                rows[y][x] = "W"
                return ["".join(r) for r in rows]
    return ["".join(r) for r in rows]


def fused(a, b):
    """Left half of glyph a joined to right half of glyph b, with a 1 px light seam."""
    A, B = GLYPH[a], GLYPH[b]
    rows = []
    for y in range(7):
        rows.append(A[y][:4] + B[y][3:])
    rows = [r[:3] + ("S" if r[3] == "X" else r[3]) + r[4:] for r in rows]
    return rows


CHEVRON = ["XX...", ".XX..", "..XX.", "...XX", "..XX.", ".XX..", "XX..."]

BOLT = ["....XX", "...XX.", "..XX..", ".XXXX.", "...XX.", "..XX..", ".XX...", "XX...."]

SOURCE = [
    "CCCCCCCCCCC",
    "C.........C",
    "C.....WW..C",
    "C....WW...C",
    "C...WW....C",
    "C..WWWW...C",
    "C....WW...C",
    "C...WW....C",
    "C..WW.....C",
    "C.........C",
    "CCCCCCCCCCC",
]

LAMP_OFF = [
    "...XXXXX...",
    "..X.....X..",
    ".X.......X.",
    ".X.......X.",
    ".X.......X.",
    "..X.....X..",
    "...X...X...",
    "...XXXXX...",
    "...GGGGG...",
    "...GGGGG...",
    "....GGG....",
]
LAMP_ON = [
    "R....R....R",
    ".R.XXXXX.R.",
    "..XWWCCCX..",
    ".XWCCCCCCX.",
    "RXCCCCCCCXR",
    ".XCCCCCCCX.",
    "..XCCCCCX..",
    "...XCCCX...",
    "...GGGGG...",
    "...GGGGG...",
    "....GGG....",
]

STAR = [
    "....X....",
    "....X....",
    "...XXX...",
    "XXXXXXXXX",
    ".XXXXXXX.",
    "..XXXXX..",
    "..XX.XX..",
    ".XX...XX.",
    ".X.....X.",
]
STAR_EMPTY = [
    "....X....",
    "....X....",
    "...X.X...",
    "XXXX.XXXX",
    ".X.....X.",
    "..X...X..",
    "..X.X.X..",
    ".XX...XX.",
    ".X.....X.",
]

UNDO = [
    "...X.......",
    "..XX.......",
    ".XXXXXXX...",
    "XXXXXXXXX..",
    ".XXX....XX.",
    "..XX.....XX",
    "...X.....XX",
    ".........XX",
    "........XX.",
    "...XXXXXX..",
    "...XXXXX...",
]
BULB = [
    "...XXXXX...",
    "..XXXXXXX..",
    ".XXWWXXXXX.",
    ".XXWXXXXXX.",
    ".XXXXXXXXX.",
    "..XXXXXXX..",
    "...XXXXX...",
    "...GGGGG...",
    "...GGGGG...",
    "....GGG....",
]

# EXPERT badge: a pixel shield with a crown and a ribbon tail.
BADGE = [
    "..Y.Y.Y.Y..",
    "..YYYYYYY..",
    "..YYYYYYY..",
    "TTTTTTTTTTT",
    "TWWTTTTTTTT",
    "TWTTTYTTTTT",
    "TTTTYYYTTTT",
    "TTTYYYYYTTT",
    ".TTTYYYTTT.",
    ".TTTTYTTTT.",
    "..TTTTTTT..",
    "...TTTTT...",
    "....TTT....",
    ".....T.....",
]

CROSS = ["XX...XX", "XXX.XXX", ".XXXXX.", "..XXX..", ".XXXXX.", "XXX.XXX", "XX...XX"]
CHECK = ["......XX", ".....XXX", "XX..XXX.", "XXXXXX..", ".XXXX...", "..XX...."]
OP_PLUS = ["..XX..", "..XX..", "XXXXXX", "XXXXXX", "..XX..", "..XX.."]
OP_EQ = ["XXXXXX", "XXXXXX", "......", "XXXXXX", "XXXXXX"]
OP_ARROW = ["...X...", "...XX..", "XXXXXX.", "XXXXXXX", "XXXXXX.", "...XX..", "...X..."]

HAND = [
    "....XX......",
    "...XWWX.....",
    "...XWWX.....",
    "...XWWXXX...",
    "...XWWXWWXX.",
    ".XXXWWXWWXWX",
    "XWWXWWWWWXWX",
    "XWWXWWWWWWWX",
    ".XWWWWWWWWWX",
    "..XWWWWWWWWX",
    "..XWWWWWWWX.",
    "...XWWWWWWX.",
    "....XXXXXX..",
]

RETICLE = [
    "XXXX.......XXXX",
    "X.............X",
    "X.............X",
    "X.............X",
    "...............",
    "...............",
    "...............",
    "...............",
    "...............",
    "...............",
    "...............",
    "X.............X",
    "X.............X",
    "X.............X",
    "XXXX.......XXXX",
]

MOVES = [
    "..XXXXX..",
    ".X.....XX",
    "X......XX",
    "X.....XXX",
    "X........",
    "X.......X",
    ".X.....X.",
    "..XXXXX..",
]

# Lumi, 16x16: a dark rounded block with a rim; faces differ only in the eyes and mouth.
LUMI_BASE = [
    "..RRRRRRRRRRRR..",
    ".RBBBBBBBBBBBBR.",
    "RBBBBBBBBBBBBBBR",
    "RBBBBBBBBBBBBBBR",
    "RBBBBBBBBBBBBBBR",
    "RBBBBBBBBBBBBBBR",
    "RBBBBBBBBBBBBBBR",
    "RBBBBBBBBBBBBBBR",
    "RBBBBBBBBBBBBBBR",
    "RBBBBBBBBBBBBBBR",
    "RBBBBBBBBBBBBBBR",
    "RBBBBBBBBBBBBBBR",
    "RBBBBBBBBBBBBBBR",
    ".RBBBBBBBBBBBBR.",
    "..RRRRRRRRRRRR..",
    "...RR......RR...",
]
LUMI_FACES = {
    # eyes as (x, y) lists, mouth list
    "idle": ([(4, 5), (5, 5), (4, 6), (5, 6), (10, 5), (11, 5), (10, 6), (11, 6)],
             [(6, 10), (7, 10), (8, 10), (9, 10)]),
    "blink": ([(3, 6), (4, 6), (5, 6), (6, 6), (9, 6), (10, 6), (11, 6), (12, 6)],
              [(6, 10), (7, 10), (8, 10), (9, 10)]),
    "look": ([(6, 5), (7, 5), (6, 6), (7, 6), (12, 5), (13, 5), (12, 6), (13, 6)],
             [(8, 10), (9, 10), (10, 10)]),
    "happy": ([(3, 6), (4, 5), (5, 5), (6, 6), (9, 6), (10, 5), (11, 5), (12, 6)],
              [(5, 9), (6, 10), (7, 10), (8, 10), (9, 10), (10, 9)]),
    "wow": ([(4, 4), (5, 4), (4, 5), (5, 5), (4, 6), (5, 6), (10, 4), (11, 4), (10, 5), (11, 5),
             (10, 6), (11, 6)],
            [(7, 9), (8, 9), (7, 10), (8, 10), (7, 11), (8, 11)]),
}

BUBBLE = [
    ".XXXXXXXXXXXXX.",
    "XWWWWWWWWWWWWWX",
    "XWWWWWWWWWWWWWX",
    "XWWWWWWWWWWWWWX",
    "XWWWWWWWWWWWWWX",
    "XWWWWWWWWWWWWWX",
    "XWWWWWWWWWWWWWX",
    "XWWWWWWWWWWWWWX",
    "XWWWWWWWWWWWWWX",
    "XWWWWWWWWWWWWWX",
    ".XXXXWWXXXXXXX.",
    "....XWX........",
    "....XX.........",
]
EMOTE_CONTENT = {
    "heart": [(x + 4, y + 2, "R") for y, r in enumerate(HEART) for x, c in enumerate(r) if c == "X"],
    "bang": [(7, y, "K") for y in range(2, 7)] + [(6, y, "K") for y in range(2, 7)]
            + [(6, 8, "K"), (7, 8, "K")],
    "arrow": [(x + 4, y + 2, "K") for y, r in enumerate(OP_ARROW) for x, c in enumerate(r) if c == "X"],
}


DIGITS = {
    "0": ".XXX.|X...X|X..XX|X.X.X|XX..X|X...X|.XXX.",
    "1": "..X..|.XX..|..X..|..X..|..X..|..X..|.XXX.",
    "2": ".XXX.|X...X|....X|...X.|..X..|.X...|XXXXX",
    "3": "XXXXX|...X.|..X..|...X.|....X|X...X|.XXX.",
    "4": "...X.|..XX.|.X.X.|X..X.|XXXXX|...X.|...X.",
    "5": "XXXXX|X....|XXXX.|....X|....X|X...X|.XXX.",
    "6": "..XX.|.X...|X....|XXXX.|X...X|X...X|.XXX.",
    "7": "XXXXX|....X|...X.|..X..|.X...|.X...|.X...",
    "8": ".XXX.|X...X|X...X|.XXX.|X...X|X...X|.XXX.",
    "9": ".XXX.|X...X|X...X|.XXXX|....X|...X.|.XX..",
    "slash": "....X|....X|...X.|..X..|.X...|X....|X....",
}


def main():
    os.makedirs(OUT, exist_ok=True)
    for t, P in THEMES.items():
        ink = hexrgba(P["ink"])
        white = hexrgba(P["white"])
        for d, s in DIGITS.items():
            draw(s.split("|"), {"X": white if t == "dark" else ink}, f"digit_{d}_fg_{t}")
            draw(s.split("|"), {"X": hexrgba(P["red"])}, f"digit_{d}_red_{t}")
        for col, rows in GLYPH.items():
            draw(outline(add_shine(rows)), {"X": hexrgba(P[col]), "W": white, "o": ink},
                 f"glyph_{col}_{t}")
        for mix, (a, b) in MIX.items():
            draw(outline(fused(a, b)), {"X": hexrgba(P[mix]), "S": white, "o": ink},
                 f"glyph_{mix}_{t}")
        for col in ("red", "blue", "yellow", "purple", "orange", "green", "teal", "white"):
            draw(outline(CHEVRON), {"X": hexrgba(P[col]), "o": ink}, f"chev_{col}_{t}")
        for col in ("red", "blue", "yellow", "purple", "orange", "green"):
            src = [r.replace(".", "F") for r in SOURCE]
            draw(src, {"C": white, "F": hexrgba(P[col]), "W": white}, f"source_{col}_{t}")
            draw(LAMP_OFF, {"X": hexrgba(P[col]), "G": hexrgba(P["off"])}, f"lamp_{col}_off_{t}")
            draw(LAMP_ON, {"X": white, "W": white, "C": hexrgba(P[col]), "G": hexrgba(P["off"]),
                           "R": hexrgba(P[col])}, f"lamp_{col}_on_{t}")
        draw(outline(STAR), {"X": hexrgba("#FFD23F"), "o": ink}, f"star_full_{t}")
        draw(outline(STAR_EMPTY), {"X": hexrgba(P["off"]), "o": None}, f"star_empty_{t}")
        draw(UNDO, {"X": hexrgba(P["teal"])}, f"icon_undo_{t}")
        draw(BULB, {"X": hexrgba("#FFD23F"), "W": white, "G": hexrgba(P["off"])}, f"icon_hint_{t}")
        draw(MOVES, {"X": hexrgba(P["teal"])}, f"icon_moves_{t}")
        draw(outline(BADGE), {"T": hexrgba(P["teal"]), "Y": hexrgba("#FFD23F"), "W": white, "o": ink},
             f"badge_expert_{t}")
        draw(outline(CROSS), {"X": hexrgba(P["red"]), "o": ink}, f"mark_cross_{t}")
        draw(outline(CHECK), {"X": hexrgba(P["green"]), "o": ink}, f"mark_check_{t}")
        fg = white if t == "dark" else ink
        draw(OP_PLUS, {"X": fg}, f"op_plus_{t}")
        draw(OP_EQ, {"X": fg}, f"op_eq_{t}")
        draw(OP_ARROW, {"X": fg}, f"op_arrow_{t}")
        draw(RETICLE, {"X": fg}, f"reticle_{t}")
    # Theme-free sprites
    draw(HAND, {"X": hexrgba("#0A0E1A"), "W": hexrgba("#FFFFFF")}, "hand_point")
    for face, (eyes, mouth) in LUMI_FACES.items():
        rows = [list(r) for r in LUMI_BASE]
        for (x, y) in eyes:
            rows[y][x] = "E"
        for (x, y) in mouth:
            rows[y][x] = "E"
        draw(["".join(r) for r in rows],
             {"R": hexrgba("#2C3550"), "B": hexrgba("#0B0F1A"), "E": hexrgba("#7FF3FF")},
             f"lumi_{face}")
    for name, pix in EMOTE_CONTENT.items():
        rows = [list(r) for r in BUBBLE]
        for (x, y, c) in pix:
            rows[y][x] = c
        draw(["".join(r) for r in rows],
             {"X": hexrgba("#0A0E1A"), "W": hexrgba("#FFFFFF"), "R": hexrgba("#FF4D6D"),
              "K": hexrgba("#0A0E1A")}, f"emote_{name}")


if __name__ == "__main__":
    main()

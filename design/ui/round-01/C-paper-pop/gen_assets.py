"""Generates every SVG asset of direction C "Paper Pop" into ./assets.
Cut-paper stickers (white border, paper grain), wobbly hand-drawn ink icons, callout bubbles.
Run: python gen_assets.py
"""
import math, os, random

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "assets")
os.makedirs(OUT, exist_ok=True)

INK = "#2A2238"
PAPER = "#FFF7E8"
WHITE = "#FFFFFF"
COL = {
    "dark": dict(red="#FF4D6D", blue="#3DA9FF", yellow="#FFE14D", purple="#C77DFF", green="#3DFFA2", orange="#FF9A3D"),
    "light": dict(red="#F0435F", blue="#2F8FE8", yellow="#EFA300", purple="#A15BEB", green="#13B07A", orange="#F27E1F"),
}
MIX = dict(purple=("flame", "drop"), orange=("flame", "sun"), green=("drop", "sun"))
BASE_SHAPE = dict(red="flame", blue="drop", yellow="sun")


def f(v):
    return f"{v:.1f}"


def catmull(pts, closed=True, t=0.5):
    """Smooth polyline -> cubic bezier path."""
    n = len(pts)
    if n < 2:
        return ""
    d = f"M{f(pts[0][0])},{f(pts[0][1])}"
    rng = range(n) if closed else range(n - 1)
    for i in rng:
        p0 = pts[(i - 1) % n] if (closed or i > 0) else pts[i]
        p1 = pts[i]
        p2 = pts[(i + 1) % n]
        p3 = pts[(i + 2) % n] if (closed or i + 2 < n) else p2
        c1 = (p1[0] + (p2[0] - p0[0]) * t / 3, p1[1] + (p2[1] - p0[1]) * t / 3)
        c2 = (p2[0] - (p3[0] - p1[0]) * t / 3, p2[1] - (p3[1] - p1[1]) * t / 3)
        d += f" C{f(c1[0])},{f(c1[1])} {f(c2[0])},{f(c2[1])} {f(p2[0])},{f(p2[1])}"
    return d + (" Z" if closed else "")


def jitter(pts, amt, seed):
    r = random.Random(seed)
    return [(x + r.uniform(-amt, amt), y + r.uniform(-amt, amt)) for x, y in pts]


def subdivide(pts, step, closed=True):
    out = []
    n = len(pts)
    rng = range(n) if closed else range(n - 1)
    for i in rng:
        a, b = pts[i], pts[(i + 1) % n]
        L = math.dist(a, b)
        k = max(1, int(L / step))
        for j in range(k):
            out.append((a[0] + (b[0] - a[0]) * j / k, a[1] + (b[1] - a[1]) * j / k))
    if not closed:
        out.append(pts[-1])
    return out


def grain_defs(fid="grain", freq=0.85, op=0.22):
    return (f'<filter id="{fid}" x="0" y="0" width="100%" height="100%">'
            f'<feTurbulence type="fractalNoise" baseFrequency="{freq}" numOctaves="3" seed="7"/>'
            f'<feColorMatrix values="0 0 0 0 0.35  0 0 0 0 0.28  0 0 0 0 0.2  0 0 0 {op*3:.2f} -{op:.2f}"/>'
            f'</filter>')


def svg(w, h, body, defs=""):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}">'
            f'<defs>{defs}</defs>{body}</svg>')


def save(name, content):
    with open(os.path.join(OUT, name), "w", encoding="utf-8") as fh:
        fh.write(content)


def sticker(paths, fill, w=200, h=200, border=16, extra="", grain=True):
    """paths: list of d strings forming one sticker. White paper border, colour fill, grain."""
    shape = "".join(f'<path d="{d}"/>' for d in paths)
    defs = f'<clipPath id="c">{shape}</clipPath>' + grain_defs()
    body = (f'<g fill="{WHITE}" stroke="{WHITE}" stroke-width="{border*2}" stroke-linejoin="round">{shape}</g>'
            f'<g fill="{fill}">{shape}</g>'
            + extra
            + (f'<rect width="{w}" height="{h}" clip-path="url(#c)" filter="url(#grain)"/>' if grain else ""))
    return svg(w, h, body, defs)


def ink_stroke(pts, width=8, closed=False, seed=1, color=INK, paper=False, fill="none", smooth=True):
    """Uneven hand-drawn stroke: two passes with different jitter and width."""
    out = ""
    a = jitter(pts, 1.6, seed)
    b = jitter(pts, 2.2, seed + 50)
    da = catmull(a, closed) if smooth else "M" + " L".join(f"{f(x)},{f(y)}" for x, y in a) + (" Z" if closed else "")
    db = catmull(b, closed) if smooth else "M" + " L".join(f"{f(x)},{f(y)}" for x, y in b) + (" Z" if closed else "")
    if paper:
        out += f'<path d="{da}" fill="{fill}" stroke="{WHITE}" stroke-width="{width + 18}" stroke-linecap="round" stroke-linejoin="round"/>'
    if fill != "none":
        out += f'<path d="{da}" fill="{fill}"/>'
    out += f'<path d="{da}" fill="none" stroke="{color}" stroke-width="{width}" stroke-linecap="round" stroke-linejoin="round"/>'
    out += f'<path d="{db}" fill="none" stroke="{color}" stroke-width="{width * 0.45:.1f}" stroke-linecap="round" stroke-linejoin="round" opacity="0.7"/>'
    return out


def circle_pts(cx, cy, r, n=24, rx=None):
    rx = rx or r
    return [(cx + rx * math.cos(2 * math.pi * i / n), cy + r * math.sin(2 * math.pi * i / n)) for i in range(n)]


# ---------------- colour shape stickers ----------------
def flame_pts(dx=0, dy=0, s=1.0):
    p = [(100, 14), (116, 52), (138, 40), (140, 78), (162, 108), (160, 150), (136, 182), (100, 190),
         (64, 182), (40, 150), (42, 112), (58, 84), (72, 100), (80, 58)]
    return [(100 + (x - 100) * s + dx, 100 + (y - 100) * s + dy) for x, y in p]


def drop_pts(dx=0, dy=0, s=1.0):
    p = [(100, 12)]
    for i in range(1, 20):
        a = math.pi * (-0.15 + 1.3 * i / 20)
        p.append((100 + 62 * math.cos(a), 128 + 58 * math.sin(a)))
    p = [(100, 12), (126, 54), (152, 92)] + [(100 + 60 * math.cos(math.radians(a)), 130 + 58 * math.sin(math.radians(a)))
                                             for a in range(-20, 210, 20)] + [(48, 92), (74, 54)]
    return [(100 + (x - 100) * s + dx, 100 + (y - 100) * s + dy) for x, y in p]


def sun_d(dx=0, dy=0, s=1.0, seed=3):
    r = random.Random(seed)
    pts = []
    for i in range(18):
        a = 2 * math.pi * i / 18 - math.pi / 2
        rad = (86 if i % 2 == 0 else 58) + r.uniform(-4, 4)
        pts.append((100 + rad * math.cos(a) * s + dx, 100 + rad * math.sin(a) * s + dy))
    return "M" + " L".join(f"{f(x)},{f(y)}" for x, y in pts) + " Z"


def shape_d(kind, dx=0, dy=0, s=1.0, seed=1):
    if kind == "flame":
        return catmull(jitter(flame_pts(dx, dy, s), 2, seed))
    if kind == "drop":
        return catmull(jitter(drop_pts(dx, dy, s), 1.5, seed))
    return sun_d(dx, dy, s, seed)


def highlight(kind):
    # small lighter paper scrap on the sticker
    return f'<ellipse cx="78" cy="112" rx="12" ry="22" fill="#FFFFFF" opacity="0.35" transform="rotate(20 78 112)"/>'


for theme, cols in COL.items():
    for colname, kind in BASE_SHAPE.items():
        save(f"sticker-{kind}-{theme}.svg", sticker([shape_d(kind, seed=4)], cols[colname], extra=highlight(kind)))
    for mixname, (k1, k2) in MIX.items():
        d1 = shape_d(k1, -24, 0, 0.66, seed=5)
        d2 = shape_d(k2, 24, 6, 0.66, seed=6)
        seam = (f'<path d="{d1}" fill="none" stroke="#FFFFFF" stroke-width="3" stroke-dasharray="7 7" opacity="0.55"/>'
                f'<path d="{d2}" fill="none" stroke="#FFFFFF" stroke-width="3" stroke-dasharray="7 7" opacity="0.55"/>')
        save(f"sticker-mix-{mixname}-{theme}.svg", sticker([d1, d2], cols[mixname], extra=seam))

    # lit lamp (disc with rays) per colour
    for colname, c in cols.items():
        rays = ""
        for i in range(8):
            a = 2 * math.pi * i / 8 + 0.2
            p1 = (100 + 62 * math.cos(a), 100 + 62 * math.sin(a))
            p2 = (100 + 88 * math.cos(a), 100 + 88 * math.sin(a))
            rays += ink_stroke([p1, ((p1[0] + p2[0]) / 2 + 2, (p1[1] + p2[1]) / 2), p2], width=9, seed=i + 10, color=c, paper=True)
        disc = ink_stroke(circle_pts(100, 100, 44, 18), width=7, closed=True, seed=3, paper=True, fill=c)
        core = f'<circle cx="100" cy="100" r="18" fill="#FFFFFF" opacity="0.75"/>'
        save(f"lamp-on-{colname}-{theme}.svg", svg(200, 200, rays + disc + core))

    # wire strips
    wpts = [(20 + i * 20, 30 + 12 * math.sin(i * 0.9)) for i in range(15)]
    for colname, c in cols.items():
        d = catmull(jitter(wpts, 1.5, 9), closed=False)
        body = (f'<path d="{d}" fill="none" stroke="#FFFFFF" stroke-width="30" stroke-linecap="round"/>'
                f'<path d="{d}" fill="none" stroke="{c}" stroke-width="16" stroke-linecap="round"/>')
        save(f"wire-{colname}-{theme}.svg", svg(320, 60, body))

# paper (unpowered) wire
wpts = [(20 + i * 20, 30 + 12 * math.sin(i * 0.9)) for i in range(15)]
d = catmull(jitter(wpts, 1.5, 9), closed=False)
save("wire-paper.svg", svg(320, 60,
     f'<path d="{d}" fill="none" stroke="#FFFFFF" stroke-width="30" stroke-linecap="round"/>'
     f'<path d="{d}" fill="none" stroke="#D8CFBE" stroke-width="16" stroke-linecap="round" stroke-dasharray="2 10"/>'
     f'<path d="{d}" fill="none" stroke="#CFC5B2" stroke-width="10" stroke-linecap="round"/>'))

# ---------------- ink icons (single version; they sit on paper) ----------------
# lamp off: hollow ring like the board lamp
save("lamp-off.svg", svg(200, 200,
     ink_stroke(circle_pts(100, 100, 44, 18), width=8, closed=True, seed=21, paper=True, fill="#E8DFCC")
     + ink_stroke(circle_pts(100, 100, 16, 10), width=5, closed=True, seed=22)))

# bolt (power source mark, laid on a colour sticker)
bolt = [(108, 20), (62, 104), (96, 104), (80, 180), (140, 88), (104, 88), (124, 20)]
save("icon-bolt.svg", svg(200, 200, ink_stroke(bolt, width=7, closed=True, seed=31, fill="#FFFFFF", smooth=False)))

# hint bulb
bulb = [(100, 30), (132, 42), (146, 72), (138, 102), (122, 122), (120, 140), (80, 140), (78, 122), (62, 102), (54, 72), (68, 42)]
hint = (ink_stroke(bulb, width=8, closed=True, seed=41, paper=True, fill="#FFE9A8")
        + ink_stroke([(82, 156), (118, 156)], width=8, seed=42)
        + ink_stroke([(88, 172), (112, 172)], width=8, seed=43)
        + ink_stroke([(90, 112), (100, 86), (110, 112)], width=5, seed=44)
        + ink_stroke([(30, 60), (14, 54)], width=6, seed=45) + ink_stroke([(170, 60), (186, 54)], width=6, seed=46)
        + ink_stroke([(100, 14), (100, 2)], width=6, seed=47))
save("icon-hint.svg", svg(200, 200, hint))

# undo arrow
arc = [(100 + 52 * math.cos(math.radians(a)), 110 + 46 * math.sin(math.radians(a))) for a in range(40, -200, -20)]
undo = (ink_stroke(arc, width=12, seed=51, paper=True)
        + ink_stroke([(26, 96), (48, 132), (84, 116)], width=12, seed=52, paper=False))
save("icon-undo.svg", svg(200, 200, undo))

# scribble X
save("icon-x.svg", svg(200, 200,
     ink_stroke([(36, 40), (100, 96), (166, 164)], width=16, seed=61, color="#E0303A", paper=True)
     + ink_stroke([(160, 34), (104, 98), (40, 166)], width=16, seed=62, color="#E0303A", paper=True)))

# tick
save("icon-tick.svg", svg(200, 200, ink_stroke([(34, 104), (80, 150), (170, 44)], width=18, seed=71, color="#1F9E5A", paper=True)))

# tap hand (pointing finger)
hand = [(84, 16), (100, 12), (114, 20), (116, 96), (132, 88), (150, 96), (164, 106), (176, 120), (176, 156),
        (160, 186), (100, 192), (68, 172), (40, 130), (34, 110), (48, 104), (70, 122), (80, 120), (80, 30)]
handsvg = (ink_stroke(hand, width=8, closed=True, seed=81, paper=True, fill="#FFE4CF")
           + ink_stroke([(116, 100), (118, 130)], width=5, seed=82) + ink_stroke([(146, 100), (146, 132)], width=5, seed=83))
save("icon-tap-hand.svg", svg(200, 200, handsvg))

# curvy arrow (look here)
arr = [(20, 170), (50, 120), (96, 100), (130, 70), (160, 30)]
arrow = (ink_stroke(arr, width=12, seed=91, paper=True)
         + ink_stroke([(124, 34), (162, 26), (170, 64)], width=12, seed=92, paper=True))
save("icon-arrow.svg", svg(200, 200, arrow))

# scribble ring (around a target), loops 1.25 turns
ring = [(100 + (88 - i * 0.6) * math.cos(2 * math.pi * i / 22 * 1.0 - 0.4), 100 + (80 - i * 0.5) * math.sin(2 * math.pi * i / 22 * 1.0 - 0.4)) for i in range(28)]
save("scribble-ring.svg", svg(200, 200, ink_stroke(ring, width=7, seed=101, color="#FFFFFF")
                              + ink_stroke(jitter(ring, 4, 3), width=4, seed=102, color="#46B8C6")))

# rotate (move) icon
rot = [(100 + 56 * math.cos(math.radians(a)), 100 + 56 * math.sin(math.radians(a))) for a in range(-60, 230, 22)]
save("icon-moves.svg", svg(200, 200, ink_stroke(rot, width=12, seed=111, paper=True)
                           + ink_stroke([(112, 30), (130, 52), (104, 70)], width=12, seed=112)))

# flag (target number)
flagpts = [(70, 40), (110, 30), (150, 48), (180, 40), (176, 100), (146, 108), (110, 92), (70, 102)]
save("icon-flag.svg", svg(200, 200, ink_stroke([(66, 30), (62, 184)], width=10, seed=121, paper=True)
                          + ink_stroke(flagpts, width=7, closed=True, seed=122, paper=True, fill="#46B8C6")))

# stars
def star_pts(cx, cy, R, r, seed):
    rr = random.Random(seed)
    return [(cx + (R if i % 2 == 0 else r) * math.cos(-math.pi / 2 + i * math.pi / 5) + rr.uniform(-3, 3),
             cy + (R if i % 2 == 0 else r) * math.sin(-math.pi / 2 + i * math.pi / 5) + rr.uniform(-3, 3)) for i in range(10)]

sp = star_pts(100, 106, 86, 38, 5)
sd = "M" + " L".join(f"{f(x)},{f(y)}" for x, y in sp) + " Z"
save("star-full.svg", sticker([sd], "#FFC83D", extra='<path d="M70,80 L92,72" stroke="#fff" stroke-width="8" stroke-linecap="round" opacity="0.6"/>'))
save("star-empty.svg", svg(200, 200, f'<path d="{sd}" fill="#000" opacity="0.12"/>'
                           f'<path d="{sd}" fill="none" stroke="{INK}" stroke-width="6" stroke-dasharray="14 10" stroke-linejoin="round"/>'))

# EXPERT badge: scalloped rosette + crown + ribbon tails
sc = []
for i in range(56):
    a = 2 * math.pi * i / 56
    rad = 70 + (8 if (i // 2) % 2 == 0 else 0)
    sc.append((100 + rad * math.cos(a), 92 + rad * math.sin(a)))
sc_d = catmull(sc)
tailL = "M70,140 L44,206 L66,196 L78,214 L98,150 Z"
tailR = "M130,140 L156,206 L134,196 L122,214 L102,150 Z"
crown = [(62, 112), (58, 66), (80, 86), (100, 56), (120, 86), (142, 66), (138, 112)]
badge_extra = (f'<path d="{tailL}" fill="#E8475F"/>'
               f'<path d="{tailR}" fill="#3BA7B5"/>'
               f'<path d="{sc_d}" fill="#F5B82E"/>'
               f'<circle cx="100" cy="92" r="54" fill="#FFD966"/>'
               + ink_stroke(crown, width=6, closed=True, seed=131, fill="#FFF3C4", smooth=False)
               + '<circle cx="100" cy="52" r="6" fill="#E8475F"/>')
badge_shape = [sc_d, tailL, tailR]
shape = "".join(f'<path d="{d}"/>' for d in badge_shape)
save("badge-expert.svg", svg(200, 220,
     f'<g fill="#fff" stroke="#fff" stroke-width="28" stroke-linejoin="round">{shape}</g>' + badge_extra
     + f'<rect width="200" height="220" clip-path="url(#c)" filter="url(#grain)"/>',
     f'<clipPath id="c">{shape}</clipPath>' + grain_defs()))

# puppet stick with split pin
stick = "M88,20 L112,18 L116,396 L86,398 Z"
save("puppet-stick.svg", svg(200, 420,
     f'<path d="{stick}" fill="#fff" stroke="#fff" stroke-width="16" stroke-linejoin="round"/>'
     f'<path d="{stick}" fill="#C8955E"/>'
     + ink_stroke([(96, 60), (98, 180), (95, 300)], width=3, seed=141, color="#8A5E34")
     + ink_stroke([(106, 90), (108, 240), (106, 370)], width=3, seed=142, color="#8A5E34")
     + '<circle cx="100" cy="34" r="16" fill="#D9D9E0" stroke="#7B7B88" stroke-width="4"/>'
     + '<path d="M92,34 L108,34" stroke="#7B7B88" stroke-width="4"/>'))

# paper confetti scrap
for i, c in enumerate(["#FF8FA3", "#7CC8FF", "#FFE27A"]):
    pts = jitter([(20, 30), (80, 18), (86, 60), (26, 74)], 6, 150 + i)
    d = "M" + " L".join(f"{f(x)},{f(y)}" for x, y in pts) + " Z"
    save(f"confetti-{i}.svg", svg(100, 90, f'<path d="{d}" fill="#fff" stroke="#fff" stroke-width="10" stroke-linejoin="round"/><path d="{d}" fill="{c}"/>'))


# ---------------- callout bubbles (full-panel coordinates 1080x1920) ----------------
def bubble(name, box, tip, base_x, seed):
    x0, y0, x1, y1 = box
    r = 70
    # rounded-rect perimeter as points
    pts = []
    corners = [(x1 - r, y0 + r, -90), (x1 - r, y1 - r, 0), (x0 + r, y1 - r, 90), (x0 + r, y0 + r, 180)]
    for cx, cy, a0 in corners:
        for k in range(0, 91, 30):
            a = math.radians(a0 + k)
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    pts = subdivide(pts, 60)
    rng = random.Random(seed)
    cxm, cym = (x0 + x1) / 2, (y0 + y1) / 2
    wob = []
    for (x, y) in pts:
        dx, dy = x - cxm, y - cym
        L = math.hypot(dx, dy) or 1
        k = rng.uniform(-9, 9)
        wob.append((x + dx / L * k, y + dy / L * k))
    body_d = catmull(wob)
    # tail: from two base points on the box edge toward tip
    tx, ty = tip
    if ty > y1:
        b1, b2 = (base_x - 60, y1 - 30), (base_x + 60, y1 - 30)
    else:
        b1, b2 = (base_x - 60, y0 + 30), (base_x + 60, y0 + 30)
    mid1 = ((b1[0] + tx) / 2 - 18, (b1[1] + ty) / 2)
    mid2 = ((b2[0] + tx) / 2 + 10, (b2[1] + ty) / 2)
    tail_d = (f"M{f(b1[0])},{f(b1[1])} Q{f(mid1[0])},{f(mid1[1])} {f(tx)},{f(ty)} "
              f"Q{f(mid2[0])},{f(mid2[1])} {f(b2[0])},{f(b2[1])} Z")
    shape = f'<path d="{body_d}"/><path d="{tail_d}"/>'
    defs = f'<clipPath id="c">{shape}</clipPath>' + grain_defs(freq=0.7, op=0.28)
    body = (f'<g fill="#fff" stroke="#fff" stroke-width="22" stroke-linejoin="round">{shape}</g>'
            f'<g fill="{PAPER}">{shape}</g>'
            f'<rect width="1080" height="1920" clip-path="url(#c)" filter="url(#grain)"/>'
            # torn inner edge line (hand drawn)
            f'<path d="{catmull(jitter(wob, 3, seed + 1))}" fill="none" stroke="#E6D7BC" stroke-width="4" '
            f'transform="translate({f(cxm*0.03)},{f(cym*0.03)}) scale(0.97)"/>')
    save(name, svg(1080, 1920, body, defs))


bubble("bubble-a.svg", (130, 360, 950, 760), (354, 860), 340, 201)
bubble("bubble-b.svg", (130, 1330, 950, 1700), (441, 1280), 430, 202)
bubble("bubble-c.svg", (130, 330, 950, 720), (355, 196), 400, 203)
bubble("bubble-d1.svg", (130, 1290, 950, 1660), (380, 1712), 380, 204)
bubble("bubble-d2.svg", (150, 320, 970, 720), (930, 212), 820, 205)

print("assets:", len(os.listdir(OUT)))

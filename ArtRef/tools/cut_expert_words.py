"""Cuts the 1.6.0 Expert words (ArtRef/raw40_expert_words.png, made by gen_expert_words.ps1) into letter sprites
like the existing expert_* ones: one 817x848 cell per letter, the letter centred, its cap height matched to the
current words. Writes expert_<lang>_<i>.png and expert_<lang>_<i>_hot.png into Art/UI/Expert and prints each
letter's x in canvas units from the word centre, for UiV2Builder.ExpertWords.

The art is neon on black. The glow and the cream outline become colour plus alpha (the black is the empty
background); the dark letter fill is kept opaque. The fill is found with the even-odd rule: an area enclosed by
the bright outline is fill when an odd number of outline lines lies between it and the outside, so the holes
in O, P and R stay see-through.

Usage: python ArtRef/tools/cut_expert_words.py
"""
import json
import os

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.join(os.path.dirname(__file__), '..', '..')
RAW = os.path.join(ROOT, 'ArtRef', 'raw40_expert_words.png')
OUT = os.path.join(ROOT, 'Assets', 'CircuitCube', 'Art', 'UI', 'Expert')
CELL_W, CELL_H = 817, 848      # the existing letter textures
TEXEL = 1.35                   # texture px per canvas unit
FADE = 10.0                    # raw px over which a neighbour's glow fades out
OUTLINE = 170                  # max channel above this is the cream outline

# (lang, rows of the raw image holding the word, target cap height in texture px)
# EXPERT is 116 px tall in its cells, the 7-letter XUẤT SẮC 98: words of 5 letters match the first, of 7 the
# second; the two square CJK characters stand a little taller so their strokes read at the same weight.
WORDS = [
    ('de', (40, 300), 116),
    ('es', (330, 580), 98),
    ('it', (610, 870), 98),
    ('ja', (880, 1190), 140),
    ('ko', (1200, 1500), 140),
]


def to_lin(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def to_srgb(c):
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(np.clip(c, 0, 1), 1 / 2.4) - 0.055)


def fill_mask(rgb):
    """Dark areas inside the glyph outline, by the even-odd rule over the outline lines."""
    line = rgb.max(2) > OUTLINE
    line = ndimage.binary_closing(line, iterations=1)
    areas, n = ndimage.label(~line)
    outside = set(np.unique(np.concatenate([areas[0], areas[-1], areas[:, 0], areas[:, -1]]))) - {0}
    # depth of each area: outline lines crossed from the outside. Areas and lines form a graph (a line touches the
    # areas on both of its sides); a walk from the outside adds one per line it crosses.
    lines, nl = ndimage.label(line, structure=np.ones((3, 3)))
    sides = {}
    for k, sl in enumerate(ndimage.find_objects(lines), start=1):
        y0, y1 = max(sl[0].start - 3, 0), sl[0].stop + 3
        x0, x1 = max(sl[1].start - 3, 0), sl[1].stop + 3
        ring = ndimage.binary_dilation(lines[y0:y1, x0:x1] == k, iterations=2)
        sides[k] = set(np.unique(areas[y0:y1, x0:x1][ring])) - {0}
    depth = {a: 0 for a in outside}
    todo = list(outside)
    while todo:
        a = todo.pop(0)
        for k, touching in sides.items():
            if a in touching:
                for b in touching:
                    if b not in depth:
                        depth[b] = depth[a] + 1
                        todo.append(b)
    odd = [a for a, k in depth.items() if k % 2 == 1]
    fill = np.isin(areas, odd)
    # small specks enclosed by accident are not fill
    lab, m = ndimage.label(fill)
    sizes = ndimage.sum(fill, lab, range(1, m + 1))
    return np.isin(lab, [i + 1 for i, s in enumerate(sizes) if s >= 40])


def to_rgba(rgb):
    """Neon on black as colour plus alpha (blended in linear space, as Unity does), the fill opaque."""
    s = rgb.astype(float) / 255.0
    lin = to_lin(s)
    a = np.clip(lin.max(2), 0, 1)
    col = np.where(a[..., None] > 1e-4, lin / np.maximum(a[..., None], 1e-4), 0)
    out = np.dstack([to_srgb(np.clip(col, 0, 1)), a])
    fill = fill_mask(rgb)
    out[fill, :3] = s[fill]
    out[fill, 3] = 1.0
    return (out * 255 + 0.5).astype(np.uint8)


def letters_of(bright, lang):
    """Column ranges of the letters: runs of outline columns split by clear gaps (CJK: two characters)."""
    cols = bright.any(0)
    runs, start = [], None
    for x, on in enumerate(list(cols) + [False]):
        if on and start is None:
            start = x
        elif not on and start is not None:
            runs.append([start, x - 1])
            start = None
    # merge pieces of one character (CJK radicals, I's serifs) that sit closer than a letter gap
    gap = 14 if lang in ("ja", "ko") else 0   # Latin letters: R and T sit only 4 px apart
    merged = [runs[0]]
    for r in runs[1:]:
        if r[0] - merged[-1][1] <= gap:
            merged[-1][1] = r[1]
        else:
            merged.append(r)
    if lang in ('ja', 'ko'):
        # two characters: split at the widest gap
        while len(merged) > 2:
            gaps = [merged[i + 1][0] - merged[i][1] for i in range(len(merged) - 1)]
            i = int(np.argmin(gaps))
            merged[i][1] = merged[i + 1][1]
            del merged[i + 1]
    return merged


def main():
    raw = np.asarray(Image.open(RAW).convert('RGB'))
    report = {}
    for lang, (y0, y1), cap in WORDS:
        band = raw[y0:y1]
        bright = band.max(2) > 200
        ys = np.where(bright.any(1))[0]
        top, bottom = ys.min(), ys.max()
        scale = cap / (bottom - top + 1)
        mid_y = (top + bottom) / 2
        runs = letters_of(bright, lang)
        word_mid = (runs[0][0] + runs[-1][1]) / 2
        xs = []
        pad = int(np.ceil(max(CELL_W, CELL_H) / 2 / scale)) + 2
        padded = np.pad(band, ((pad, pad), (pad, pad), (0, 0)))
        for i, (x0, x1) in enumerate(runs):
            # the cell around this letter, in raw pixels, then neighbours blanked so their glow stays out
            cx = (x0 + x1) / 2
            half_w, half_h = CELL_W / 2 / scale, CELL_H / 2 / scale
            l, r = int(round(cx - half_w)) + pad, int(round(cx + half_w)) + pad
            t, b = int(round(mid_y - half_h)) + pad, int(round(mid_y + half_h)) + pad
            cut = padded[t:b, l:r].copy()
            lo = (runs[i - 1][1] + x0) / 2 if i > 0 else -1e9
            hi = (x1 + runs[i + 1][0]) / 2 if i + 1 < len(runs) else 1e9
            colx = np.arange(l, r) - pad
            # fade a neighbour's glow out over a few pixels at the midpoint, so no hard edge shows in the glow
            w = np.clip(np.minimum(colx - lo, hi - colx) / FADE, 0, 1)
            cut = (cut * w[None, :, None]).astype(np.uint8)
            img = Image.fromarray(cut).resize((CELL_W, CELL_H), Image.LANCZOS)
            rgba = to_rgba(np.asarray(img))
            Image.fromarray(rgba, 'RGBA').save(os.path.join(OUT, f'expert_{lang}_{i}.png'))
            hot = rgba.copy()
            hot[..., :3] = np.clip(hot[..., :3].astype(int) * 3, 0, 255)   # white-hot copy, like brightness(3)
            Image.fromarray(hot, 'RGBA').save(os.path.join(OUT, f'expert_{lang}_{i}_hot.png'))
            xs.append(round((cx - word_mid) * scale / TEXEL, 1))
        report[lang] = xs
    print(json.dumps(report))


if __name__ == '__main__':
    main()

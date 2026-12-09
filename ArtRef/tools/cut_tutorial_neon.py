"""Cut the neon tutorial-cue sheets (ArtRef/raw30_tut_*.png, made by gen_tutorial_neon.ps1) into sprites.

Light sheets (fx, beams, icons) are white light on black: alpha = brightness, colour = white, so the game tints them.
The glass sheet keeps its colour (teal rim, smoked glass). The Lumi sheet is on white and is cut with a flood fill.
Usage: python ArtRef/tools/cut_tutorial_neon.py <out dir>
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

RAW = Path(__file__).resolve().parents[1]
NAMES = {
    'fx': ['comet', 'shock_ring', 'glint', 'flare', 'tap_ring', 'glow'],
    'beams': ['beam_cone', 'beam_fan', 'beam_pool', 'beam_spot'],
    'glass': ['glass_disc', 'glass_pill'],
    'icons': ['mark_cone', 'mark_fan', 'mark_pool', 'mark_fan_cone', 'mark_pool_cone', 'mark_fan_pool',
              'badge_expert', 'badge_broken', 'star_on', 'star_off', 'target', 'tap_hand'],
    'lumi': ['lumi_point', 'lumi_offer', 'lumi_cheer'],
}
PAD = 12


def pieces(mask, grow, want, one_row=False):
    """Bounding boxes of the `want` largest blobs (after growing by `grow` px), in reading order."""
    grown = ndimage.binary_dilation(mask, iterations=grow)
    lab, n = ndimage.label(grown)
    sizes = ndimage.sum(mask, lab, range(1, n + 1))
    keep = sorted(np.argsort(sizes)[::-1][:want] + 1)
    boxes = [ndimage.find_objects((lab == k).astype(int))[0] for k in keep]
    if len(boxes) != want:
        raise SystemExit(f'found {len(boxes)} pieces, need {want}')
    rows = []
    for b in sorted(boxes, key=lambda b: (b[0].start + b[0].stop) / 2):
        cy = (b[0].start + b[0].stop) / 2
        if rows and (one_row or abs(rows[-1][0] - cy) < 90):
            rows[-1][1].append(b)
        else:
            rows.append([cy, [b]])
    return [b for _, r in rows for b in sorted(r, key=lambda b: b[1].start)], lab, keep


def crop(rgba, b, lab, k):
    y0, y1 = max(b[0].start - PAD, 0), min(b[0].stop + PAD, rgba.shape[0])
    x0, x1 = max(b[1].start - PAD, 0), min(b[1].stop + PAD, rgba.shape[1])
    out = rgba[y0:y1, x0:x1].copy()
    out[..., 3] *= (lab[y0:y1, x0:x1] == k) | (lab[y0:y1, x0:x1] == 0)   # drop pieces of the neighbours
    return out


def light_sheet(img):
    rgb = img.astype(np.float32) / 255
    a = rgb.max(axis=2)
    a = np.clip((a - 0.03) / 0.97, 0, 1)                      # black background to 0
    out = np.dstack([np.ones_like(a), np.ones_like(a), np.ones_like(a), a])
    return out, a > 0.06


def glass_sheet(img):
    rgb = img.astype(np.float32) / 255
    lum = rgb.max(axis=2)
    rim = lum > 0.25
    body = ndimage.binary_fill_holes(ndimage.binary_closing(rim, iterations=4))
    a = np.maximum(np.clip(lum * 1.6, 0, 1), body * 0.78)      # smoked glass stays see-through
    col = np.clip(rgb / np.maximum(a[..., None], 1e-3), 0, 1)
    return np.dstack([col, a]), body | (lum > 0.1)


def white_sheet(img):
    rgb = img.astype(np.float32) / 255
    near_white = (rgb.min(axis=2) > 0.9)
    lab, _ = ndimage.label(near_white)
    bg = np.isin(lab, np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]])))
    bg &= near_white
    fg = ~ndimage.binary_opening(bg, iterations=1)
    a = ndimage.gaussian_filter(fg.astype(np.float32), 0.7)   # soft 1 px edge
    return np.dstack([rgb, a]), fg


def main(out_dir):
    out_dir = Path(out_dir)
    out_dir.mkdir(parents=True, exist_ok=True)
    for sheet, names in NAMES.items():
        img = np.asarray(Image.open(RAW / f'raw30_tut_{sheet}.png').convert('RGB'))
        if sheet == 'glass':
            rgba, mask = glass_sheet(img)
        elif sheet == 'lumi':
            rgba, mask = white_sheet(img)
        else:
            rgba, mask = light_sheet(img)
        mask = ndimage.binary_opening(mask, iterations=1)       # remove specks
        grow = {'fx': 28, 'beams': 10, 'glass': 6, 'icons': 14, 'lumi': 6}[sheet]
        boxes, lab, keep = pieces(mask, grow, len(names), one_row=sheet in ('beams', 'glass', 'lumi'))
        for name, b, k in zip(names, boxes, keep_sorted(boxes, lab)):
            piece = crop(rgba, b, lab, k)
            Image.fromarray((piece * 255).round().astype(np.uint8), 'RGBA').save(out_dir / f'{name}.png')
            print(f'{name}: {piece.shape[1]}x{piece.shape[0]}')


def keep_sorted(boxes, lab):
    """Label id of each box, in the boxes' order."""
    ids = []
    for b in boxes:
        sub = lab[b]
        vals, counts = np.unique(sub[sub > 0], return_counts=True)
        ids.append(vals[np.argmax(counts)])
    return ids


if __name__ == '__main__':
    main(sys.argv[1] if len(sys.argv) > 1 else 'out')

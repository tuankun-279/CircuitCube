"""Neon preview of the locked tutorial cues: the locked mockup code (D Spotlight for parts b-e, A Spark Trail for
part a) with its mockup SVGs swapped for the neon sprites cut from ArtRef/raw30_tut_*.png (sprites/) and the game's
own board and icon sprites. Run from the repo root: python design/ui/final-01/build_neon_preview.py
"""
import re
import shutil
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
SPR = HERE / 'sprites'
ART = ROOT / 'Assets/CircuitCube/Art'
LOCKED = ROOT / 'design/ui/locked'
PAL = {
    'dark': dict(red='#FF4D6D', blue='#3DA9FF', yellow='#FFE14D', purple='#C77DFF', green='#3DFFA2', orange='#FF9A3D',
                 teal='#46B8C6', white='#FFFFFF'),
    'light': dict(red='#F0435F', blue='#2F8FE8', yellow='#EFA300', purple='#A15BEB', green='#13B07A', orange='#F08A2A',
                  teal='#1E9AAA', white='#FFF4E0'),
}


def rgb(h):
    return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], np.float32) / 255


def load(p):
    return np.asarray(Image.open(p).convert('RGBA'), np.float32) / 255


def neon(img, colour, core=True):
    """Tint a white sprite: coloured glow, white-hot core where the sprite is brightest (like the board wires)."""
    a = img[..., 3]
    c = rgb(colour)
    w = (np.clip((a - 0.55) / 0.45, 0, 1) ** 1.5)[..., None] if core else 0
    col = c * (1 - w) + w * img[..., :3]
    return np.dstack([col * img[..., :3] if not core else col, a])


def layer(*imgs):
    """Alpha-composite same-size RGBA arrays, first at the bottom."""
    out = np.zeros_like(imgs[0])
    for im in imgs:
        a = im[..., 3:4]
        out[..., :3] = im[..., :3] * a + out[..., :3] * (1 - a)
        out[..., 3:4] = a + out[..., 3:4] * (1 - a)
    out[..., :3] /= np.maximum(out[..., 3:4], 1e-4)
    return out


def save(arr, path):
    Image.fromarray((np.clip(arr, 0, 1) * 255).round().astype(np.uint8), 'RGBA').save(path)


def build_d(theme, assets):
    p = PAL[theme]
    S = lambda n: load(SPR / f'{n}.png')
    board = ART / 'Board' / theme.capitalize()
    B = lambda n: load(board / f'{n}.png')
    out = {
        'badge_expert': neon(S('badge_expert'), p['yellow']),
        'badge_broken': neon(S('badge_broken'), p['yellow']),
        'beam_red_cone': neon(S('beam_cone'), p['red']),
        'beam_blue_fan': neon(S('beam_fan'), p['blue']),
        'beam_yellow_pool': neon(S('beam_pool'), p['yellow']),
        'beam_spot': neon(S('beam_spot'), p['white']),
        'flare': neon(S('flare'), p['white']),
        'glass_card': S('glass_disc'),
        'icon_undo': neon(load(ART / 'UI/Icons/icon_undo.png'), p['white'], core=False),
        'icon_hint': neon(load(ART / 'UI/Icons/icon_hint.png'), p['white'], core=False),
        'icon_lamp_on': layer(neon(B('lamp_ring'), p['red']), neon(B('lamp_core_on'), p['red'])),
        'icon_lamp_off': layer(neon(B('lamp_ring'), p['red']), B('lamp_core_off')),
        'icon_source': layer(neon(B('source_outline'), p['red']), neon(B('source_center'), p['red'])),
        'icon_star_on': neon(S('star_on'), p['yellow']),
        'icon_star_off': neon(S('star_off'), p['yellow']),
        'icon_target': neon(S('target'), p['teal']),
        'tap_ring': neon(S('tap_ring'), p['teal']),
        'lumi_point': S('lumi_point'), 'lumi_offer': S('lumi_offer'), 'lumi_cheer': S('lumi_cheer'),
        'mark_red': neon(S('mark_cone'), p['red']),
        'mark_blue': neon(S('mark_fan'), p['blue']),
        'mark_yellow': neon(S('mark_pool'), p['yellow']),
        'mark_purple': neon(S('mark_fan_cone'), p['purple']),
        'mark_orange': neon(S('mark_pool_cone'), p['orange']),
        'mark_green': neon(S('mark_fan_pool'), p['green']),
    }
    for n, arr in out.items():
        save(arr, assets / f'{n}_{theme}.png')


def main():
    # parts b-e: the locked D mockup with neon assets
    d = HERE / 'neon-D'
    if d.exists():
        shutil.rmtree(d)
    shutil.copytree(LOCKED / 'tutorial/D-spotlight', d, ignore=shutil.ignore_patterns('*.svg', 'shots'))
    for f in ('play_dark.png', 'play_light.png', 'mascot_idle.png'):
        src = LOCKED / ('screens/' + f if f.startswith('play') else 'mascot/' + f)
        shutil.copy(src, d / 'assets' / f)
    for theme in PAL:
        build_d(theme, d / 'assets')
    js = (d / 'main.js').read_text(encoding='utf-8')
    js = js.replace("`assets/${n}_${THEME}.svg`", "`assets/${n}_${THEME}.png`")
    (d / 'main.js').write_text(js, encoding='utf-8')
    with open(d / 'style.css', 'a', encoding='utf-8') as f:
        f.write('\n/* neon preview: sprites keep their own proportions */\nimg { object-fit: contain; }\n')

    # part a: the locked A mockup with neon comet, ring and glints
    a = HERE / 'neon-A'
    if a.exists():
        shutil.rmtree(a)
    shutil.copytree(LOCKED / 'tutorial/A-spark-trail-a', a, ignore=shutil.ignore_patterns('*.svg', 'shots'))
    shutil.copy(LOCKED / 'screens/play_dark.png', a / 'assets/play_dark.png')
    shutil.copy(LOCKED / 'screens/play_light.png', a / 'assets/play_light.png')
    save(load(SPR / 'glow.png'), a / 'assets/comet_head.png')
    save(load(SPR / 'shock_ring.png'), a / 'assets/burst_ring.png')
    save(load(SPR / 'glint.png'), a / 'assets/spark_glint.png')
    save(load(SPR / 'mark_cone.png'), a / 'assets/mark_triangle.png')   # red's shape mark, as in parts b-e
    for n in ('icon_undo', 'icon_hint'):
        shutil.copy(ART / f'UI/Icons/{n}.png', a / f'assets/{n}.png')
    js = (a / 'app.js').read_text(encoding='utf-8')
    js = js.replace("'mark_' + m + '.svg'", "'mark_' + m + '.png'")   # part a only uses red's mark
    shutil.copy(LOCKED / 'mascot/mascot_idle.png', a / 'assets/mascot_idle.png')
    js = re.sub(r"'(comet_head|burst_ring|spark_glint|mark_triangle|icon_undo|icon_hint)\.svg'", r"'\1.png'", js)
    (a / 'app.js').write_text(js, encoding='utf-8')
    print('built', d, a)


if __name__ == '__main__':
    main()

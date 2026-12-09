"""FTUE mockup frames for the owner's 2026-12-09 direction, built on real in-game captures (captures/*_raw.png,
taken in play mode with the tutorial's own dim-and-hole overlay placed on the wire path or HUD item).
Adds the two controls every step gets (Skip, and Tap to continue, which only lights up once the step's task is done)
and, on the Expert result, Lumi with one short line. Run from the repo root.
"""
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[3]
CAP = Path(__file__).resolve().parent / 'captures'
OUT = Path(__file__).resolve().parent / 'frames'
FONT = ROOT / 'Assets/CircuitCube/Art/Fonts'
TEAL, TEAL_DIM, CARD, TEXT = (70, 184, 198), (70, 184, 198, 90), (22, 28, 44, 235), (240, 246, 255)

# Player-facing copy is Vietnamese (the game's language on the owner's device), so it lives in a locale file.
COPY = json.loads((Path(__file__).resolve().parent / 'copy.vi.json').read_text(encoding='utf-8'))
# one tutorial level played through: blue (front), spin, purple mix (side), drag up, extra tap, Undo, Hint (top), Expert;
# frame, may continue (the step's task is done)
FRAMES = [('m1', False), ('m2', True), ('m3', True), ('m4', False), ('m5', False), ('m6', True), ('m7', True),
          ('p1', False), ('p2', False), ('p3', False), ('p4', False), ('p5', True), ('m8', True)]
RESULT = 'm8'


def font(name, size):
    return ImageFont.truetype(str(FONT / name), size)


def pill(d, box, fill, outline=None, width=0):
    d.rounded_rectangle(box, radius=(box[3] - box[1]) // 2, fill=fill, outline=outline, width=width)


def controls(img, can_continue):
    """Skip on the left, Tap to continue on the right, in the strip above the lamp bar."""
    layer = Image.new('RGBA', img.size)
    d = ImageDraw.Draw(layer)
    s = img.width / 1080
    y0, h = int(1590 * s), int(84 * s)   # above the lamp bar, clear of the HUD
    f = font('Inter-SemiBold.ttf', int(34 * s))
    skip = (int(40 * s), y0, int(300 * s), y0 + h)
    pill(d, skip, (22, 28, 44, 200), (255, 255, 255, 70), max(2, int(2 * s)))
    d.text(((skip[0] + skip[2]) / 2, y0 + h / 2), COPY['skip'], font=f, fill=(200, 210, 230, 255), anchor='mm')
    go = (int(560 * s), y0, int(1040 * s), y0 + h)
    if can_continue:
        glow = Image.new('RGBA', img.size)
        pill(ImageDraw.Draw(glow), go, TEAL + (160,))
        layer.alpha_composite(glow.filter(ImageFilter.GaussianBlur(18 * s)))
        pill(d, go, TEAL + (255,))
        d.text(((go[0] + go[2]) / 2, y0 + h / 2), COPY['continue'], font=f, fill=(8, 20, 28, 255), anchor='mm')
    else:
        pill(d, go, (22, 28, 44, 160), TEAL_DIM, max(2, int(2 * s)))
        d.text(((go[0] + go[2]) / 2, y0 + h / 2), COPY['continue'], font=f, fill=(120, 140, 160, 150), anchor='mm')
    img.alpha_composite(layer)


def lumi_line(img):
    """Lumi (neon art, cheer pose) with one short line, above the result card's title."""
    s = img.width / 1080
    lumi = Image.open(ROOT / 'design/ui/final-01/sprites/lumi_cheer.png').convert('RGBA')
    lw = int(250 * s)
    lumi = lumi.resize((lw, int(lumi.height * lw / lumi.width)), Image.LANCZOS)
    x, y = int(30 * s), int(190 * s)
    img.alpha_composite(lumi, (x, y))
    layer = Image.new('RGBA', img.size)
    d = ImageDraw.Draw(layer)
    box = (x + lw + int(10 * s), y + int(40 * s), int(1040 * s), y + int(220 * s))
    d.rounded_rectangle(box, radius=int(36 * s), fill=CARD, outline=TEAL + (255,), width=max(2, int(3 * s)))
    d.polygon([(box[0], box[1] + int(70 * s)), (box[0] - int(26 * s), box[1] + int(95 * s)), (box[0], box[1] + int(115 * s))],
              fill=CARD)
    d.multiline_text(((box[0] + box[2]) / 2, (box[1] + box[3]) / 2), COPY['expert_line'], font=font('Inter-ExtraBold.ttf', int(40 * s)),
                     fill=TEXT, anchor='mm', align='center', spacing=int(10 * s))
    img.alpha_composite(layer)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for name, can in FRAMES:
        img = Image.open(CAP / f'{name}_raw.png').convert('RGBA')
        if name == RESULT:
            lumi_line(img)
        if name != RESULT:   # the result card has its own Next button, which is the continue there
            controls(img, can)
        img.convert('RGB').save(OUT / f'{name}.png')
    # one sheet for the owner, in play order
    tw, th, pad, top = 360, 740, 14, 70
    sheet = Image.new('RGB', (len(FRAMES) * (tw + pad) + pad, th + top + pad), (24, 26, 34))
    d = ImageDraw.Draw(sheet)
    f = font('Inter-SemiBold.ttf', 19)
    for i, (name, _) in enumerate(FRAMES):
        label = COPY['labels'][name]
        x = pad + i * (tw + pad)
        sheet.paste(Image.open(OUT / f'{name}.png').resize((tw, th), Image.LANCZOS), (x, top))
        d.multiline_text((x, 12), label.replace(': ', ':\n', 1), font=f, fill=(235, 240, 250))
    sheet.save(OUT / 'ftue-flow.jpg', quality=88)
    print('frames in', OUT)


if __name__ == '__main__':
    main()

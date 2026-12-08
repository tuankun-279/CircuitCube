# Circuit Cube – UI mockup E "Pixel Arcade" (round 01: text-free tutorial cues)

## Overview

8-bit attract-mode look. Cue layout: a **bottom bar of square tiles** that shows the idea as a picture sequence, plus **pixel chevrons on the board**.

- Pixel-art sprites (native tiny PNGs) scaled up with `image-rendering: pixelated`, square pixels.
- Flat HUD boxes with a hard 8 px drop shadow, scanline overlay.
- Dashed teal spotlight rectangle that dims the rest of the board.
- Inside the phone frames only numbers (pixel digit sprites), no words.

### Colour shape marks

| Colour | Glyph |
|---|---|
| red | pixel heart |
| blue | pixel diamond |
| yellow | pixel plus |

A mix shows a **fused glyph**: left half of one glyph + right half of the other, in the mix colour, with a 1 px white seam.

- purple = heart + diamond
- orange = heart + plus
- green = diamond + plus

Every source and lamp carries its glyph badge.

## Files

- `index.html`, `style.css`
- `app.js` – builds all panels; every timeline is a generated CSS `@keyframes` with `step-end` at 12 fps, via the helper `track()`.
- `tools/gen_sprites.py` – Python + Pillow, regenerates all sprites in `assets/` for the dark and light palettes.
- `tools/shots.sh` – headless Edge stills into `shots/`.
- `assets/` – sprites; `play_dark.png` and `play_light.png` are byte copies of the locked screenshots.
- `shots/E-<part>-<theme>.png` – 10 stills.

### URL params

- `?theme=light` – light screenshot and light palette.
- `?part=a..e` – one panel at 1080x1920, no margin.
- `?f=<frame>` – freezes every timeline on that frame. Used for the stills: a 24, b 36, c 38, d dark 20 (rule 1) / d light 78 (rule 2), e dark 30 / e light 52.

## Motion rules

- 12 fps, all motion in whole frames (1 frame = 83 ms). Step-end holds, no easing curves (stepped only).
- Blink = 0.5 s period, `steps(1)`.
- Lit chevron "pop": scale 1.25 for 1 frame, then 1.
- Emote bubble pop: 0.6 -> 1.15 -> 1.0 over 2 frames.

## Parts (frames at 12 fps)

### a. Energy flow – loop 48 f (4 s)
- f0-8: red source pulses twice (scale 1 -> 1.15, 2 f each).
- f8-20: seven red chevrons light one by one every 2 f along an L-shaped wire (right, then down).
- f22: lamp switches to lit + 1-frame white flash; HUD lamp chip 0/1 -> 1/1. Hold to f44, reset.
- Bar: [source] -> [chevrons] -> [lit lamp]; the active tile rises 10 px and gets a teal border (f0-8, f8-22, f22-44).

### b. Colour mix – loop 72 f (6 s)
- f4-12: red and blue chevrons march from two sources toward a junction.
- f12-18: heart and diamond glyphs hop toward the junction in steps (96, 64, 32, 8 px); f19 white flash frame; f20 fused purple glyph appears (scale 1.3 for 1 frame).
- f22-28: purple chevrons leave the junction and branch: right to a purple lamp, up to a red lamp.
- f30: purple lamp lights + green check; red lamp stays dark with a blinking red cross (a lamp needs its own colour).
- HUD: purple chip 0/1 -> 1/1, red chip stays 0/1.
- Bar page 1 (f0-30): [heart] + [diamond] = [fused]. Page 2 (f30-66): [purple lamp lit + check] [red lamp dark + cross].

### c. Lamp counter – loop 60 f (5 s)
- The lamp chip in the HUD is enlarged with a blinking dashed frame.
- f4-8: chevrons up to lamp 1; f10 lamp 1 lights; a small lit-lamp sprite hops to the chip in 3 steps (f10-16); f16 chip reads 1/2 with a 1-frame white border flash.
- f22-28: chevrons right to lamp 2; f30 lights, hop f30-36; f36 chip 2/2 + blinking check.
- Bar page 1: [lit][dark] -> [heart 1/2]. Page 2: [lit][lit] -> [heart 2/2].

### d. Two rules – loop 108 f (9 s)
Page number 1/2 and 2/2 in the bar corner.

- **Rule 1 (f0-54):** a pixel hand steps to Undo (f0-7), presses (scale 0.8 at f10), Undo border flashes. The EXPERT badge (pixel shield with crown, picture only) flickers 4 frames, then drops to 25% opacity under a red cross (f16-27). Reset, then the same with the hint bulb (hand f27-36, badge crossed f40-54). Bar: [undo / hint alternating] -> [badge + cross].
- **Rule 2 (f54-108):** scoreboard over the board: moves icon + count against target 5: 4/5, 5/5 (3 stars). f72: 6/5 (6 in red) and the third star falls out in 4 stepped frames, leaving an empty star outline. f84: 7/5 and the second star falls. Bar: tiles [5 + 3 stars] [6 + 2 stars] [7 + 1 star], raised in sync.

### e. Lumi gesture – loop 72 f (6 s), three beats of 24 f
Lumi is a new 16x16 pixel sprite (dark block, cyan eyes) with faces look / wow / happy / blink. Emote bubbles are pictures: pointing arrow, "!", heart.

1. **Look here (f0-24):** look face, arrow bubble pops; white chevrons march as a marquee (each lit 3 f, 1 f apart, two passes) from the bubble to the target tile; a blinking pixel reticle marks the target.
2. **Your turn (f24-48):** wow face, "!" bubble, pixel hand taps the target (bob 30 px every 3 f).
3. **Well done (f48-72):** happy face bouncing 18 px every 3 f, heart bubble, target lamp lights, three small pixel hearts rise in 3 steps.

Bar: three tiles [Lumi + arrow] [Lumi + !] [Lumi + heart], current one raised.

## Unity mapping

- **Sprites:** import as Sprite (Point filter, no compression), pixels-per-unit chosen so 1 art pixel = 8-10 UI px. One atlas per theme; theme swap by sprite-set reference.
- **Bottom tile bar and HUD chips:** UI prefab (Image + TMP numbers or a pixel digit sprite font), driven by a small **frame sequencer** component: a list of keyframes in frames, applied every 1/12 s with an unscaled-time accumulator, instead of eased tweens. DOTween can be used with `Ease.Linear` and snapping, or a custom `StepTween`.
- **Board chevrons, source and lamp badges:** UI Images in a board-overlay canvas (or world-space SpriteRenderers), placed at tile anchor points from the level data, sequenced by the same frame sequencer.
- **Spotlight dim:** a full-screen UI Image with a rectangular hole (sliced mask), or a board shader parameter that darkens tiles outside a rect.
- **Lamp lit flash:** 1-frame white Image.
- **Scanlines:** a tiled UI RawImage with a 2-row texture at low alpha on the bar.
- **Lumi gesture:** Animator with sprite frames at 12 fps (look / wow / happy / blink) plus an emote bubble Image swap.
- **Blinks:** 0.5 s period toggle of CanvasGroup alpha.
- **Reduced motion:** hold the final frame.

## Known limits of the mockup

- Cue positions are placed by hand over the locked screenshot, not on real tiles.
- Stills are frozen frames (use `?f=`).

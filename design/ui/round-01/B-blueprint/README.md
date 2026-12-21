# Circuit Cube round 01, Direction B: Blueprint

A schematic is drawn over the board step by step. Tutorial cues are text-free; inside the phone frames there are only numbers.

> Note: the board lines in the mockup are drawn over a static screenshot, so routes are schematic, not the real level wiring.

## Files

| Path | Purpose |
|---|---|
| `index.html` | Gallery of 5 portrait panels (1080x1920), scaled to fit |
| `style.css` | Styles |
| `app.js` | Step engine and panels |
| `tools/gen_assets.py` | Generates all SVG art in `assets/` per theme |
| `assets/` | `src-<colour>-<theme>.svg` sources; `lamp-<colour>-on/off-<theme>.svg` lamps; `ic-*.svg` thin line icons (undo, bulb, star-full, star-empty, badge-expert, badge-void, hand-tap, check, reticle, moves); `lumi-holo-<theme>.svg` holo-projector Lumi; `grid-<theme>.svg` blueprint grid tile; `play_dark.png` / `play_light.png` locked screenshots, copied unchanged |
| `shots/` | 10 headless Edge screenshots `B-<part>-<theme>.png` |

### URL parameters (index.html)

- `?theme=light` switches to the light screenshot and light colours.
- `?part=a..e` shows one panel at exactly 1080x1920 (for screenshots).
- `?t=<ms>` freezes the clock.

## Style

- Hard angular 90 degree shapes; thin line icons in UI teal (`#46B8C6` dark / `#1E9AAA` light).
- Blueprint grid and dimension lines as ornament.
- Top band strip (x40 y120, 1000x360) holds a small diagram: Lumi holo icon on the left, step counter box k/n top-right. Thin lines are drawn over the board.
- Colour shape marks: red = diagonal hatch, blue = orthogonal cross-hatch, yellow = square dots. Mixes overlay their two patterns (purple diag+cross, orange diag+dots, green cross+dots). Used on sources, lamps, band diagram and lamp-bar chips.
- Lit lamps get a blurred colour glow on the board only (UI stays flat).

## Motion (all parts)

Mechanical step engine: each step is a 400 ms linear draw-on (lines reveal via a mask's `stroke-dashoffset`; icons fade in linearly), then a 400 ms hold, then the next step. After the last step a 1600 ms hold, then the loop resets instantly. Dashed lines keep marching (dash 18/12, offset -60 per 1.2 s, linear, infinite). No easing curves anywhere; linear only.

## Parts

**a. Energy flow** (3 steps, loop 4.8 s, counter 1/3..3/3)
1. Source appears in the band; a leader line drops to the board; corner brackets frame the source with number 1.
2. Red dashed wire draws from source to lamp, on the board and in the band, with a dimension arrow over the band line.
3. Lamp switches from dashed-off to hatched-on with glow, bracket and number 2.

**b. Colour mix** (4 steps, loop 5.6 s)
1. Red source plus wire to a junction.
2. Blue source plus wire to the same junction; a plus is drawn between them in the band.
3. Junction square turns purple; purple wire draws to the purple lamp, which lights (diag+cross hatch). Lamp-bar purple chip goes 0/1 -> 1/1, bracketed.
4. Purple wire continues to a blue lamp that stays off and gets an X; the blue chip stays 0/1 and is bracketed (a lamp needs its own colour).

**c. Lamp counter** (3 steps, loop 4.8 s)
Lamp bar at the bottom (x140 y1700, 800x150) with chips red 0/2, yellow 0/1, green 0/1.
1. Bracket on the red chip; band shows two off lamps -> chip box 0/2.
2. First board lamp lights; dashed leader runs from it into the chip; chip reads 1/2.
3. Second lamp lights, second leader, chip 2/2, check icon in the band.

**d. Two rules** (8 steps, loop 8.8 s)
Rule 1 in the band: undo icon, bulb icon, EXPERT badge (chevron shield).
1. Hand taps undo.
2. Dashed line from undo to badge; badge becomes a dashed void outline with an X.
3. Badge restored; hand taps bulb.
4. Line from bulb to badge; void badge + X stays.

Rule 2 on a blueprint plate over the lower board:
5. Three stars, a moves icon, a ruler with the target zone hatched and a dimension line labelled 10.
6. Move marker at 10, three stars.
7. Marker at 11; third star becomes a dashed empty star with -1.
8. Marker at 12; second star empty with -1.

**e. Lumi gesture** (6 steps, loop 7.2 s, counter 1/3..3/3)
Lumi is a line-drawn holo-projector in the band.
- Look here (steps 1-2): translucent beam cone with two dashed edge lines from the projector lens to a reticle on the target tile, then a second bracket.
- Your turn (steps 3-4): beam off; a hand-tap icon is projected in the band and placed on the tile; two nested square tap brackets appear in turn.
- Well done (steps 5-6): beam on again; check icon in the band and on the tile; then 8 radial ticks burst around it.

## Unity mapping

- **UI elements**: band, plates, lamp-bar chips, icons, Lumi holo and counters are UI Image prefabs (9-sliced band frame; sprites exported from the SVGs into the atlas). Text numbers use TMP with Inter.
- **Step engine**: one coroutine or a DOTween Sequence with linear ease. Per step: AppendInterval/Join of 0.4 s tweens, then a 0.4 s hold.
- **Line draw-on in UI**: Image type Filled (horizontal/vertical fill per straight segment; a polyline is chained segments, each filled in turn), or a UI line mesh with a dash/reveal material (`_Reveal` 0-1, `_DashOffset` scrolled by time).
- **Lines over the 3D board**: world-space LineRenderer, or a board shader effect. The board tile material gets `_CueMask` / `_CueProgress` to draw the dashed path along wire tiles, plus a hatch overlay keyed by colour on sources/lamps (hatch = tiling texture per colour; mixes overlay two).
- **Lamp glow**: existing board emission.
- **Brackets / reticle**: anchored to tile screen positions via `Camera.WorldToScreenPoint` every frame, because the cube rotates.
- **Hatch patterns in UI**: a small tiling sprite in a masked Image.
- **Theme switch**: swap the sprite set and colour values from the theme asset.

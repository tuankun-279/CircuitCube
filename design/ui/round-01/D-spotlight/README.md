# Direction D "Spotlight" (round 01, text-free tutorial cues)

Mockup of the five tutorial cues from `../brief.md` (a. energy flow, b. colour mix, c. lamp counter, d. two rules,
e. Lumi gesture). Idea: the stage dims, a round glass "flashcard" appears in the middle and shows the lesson as a
picture, then shrinks into the spot it explains while a light beam, ring or glow repeats the lesson on the real
board or HUD. Only numbers appear as text. Everything is plain HTML/CSS/JS plus SVG art; no framework.

Files: `index.html`, `main.js` (panels and timelines), `style.css`, `assets/` (SVGs made by `assets/gen_assets.py`
in dark and light variants, plus the locked `mascot_idle.png` and the play-screen backgrounds `play_dark/light.png`),
`shots/` (review stills, made by `shots/take_shots.ps1`).

## Viewing

Open `index.html`. It shows the five panels (1080 x 1920 logical, scaled to 0.3) in a loop.

| Option | Effect |
|---|---|
| `?theme=light` | Light palette, light HUD and background (default is dark). |
| `?part=a` ... `?part=e` | Show only that part, full size 1080 x 1920, no frame or label. |
| `?t=<seconds>` | Start every loop that many seconds in (negative CSS `animation-delay`), e.g. `?part=b&t=2`. |

Options combine: `?part=c&t=2.1&theme=light`. Headless Edge does not advance CSS animations in a screenshot, so
`take_shots.ps1` freezes each loop mid-cue with `?t` (a 1.9, b 2.0, c 2.1, d 2.0, e 1.8) and captures at 1080 x 1920.

## Shared motion rules (from `main.js`)

- Every segment between two keyframes uses one curve: `cubic-bezier(.45,0,.55,1)` (ease-in-out). No spring or bounce.
- Every part is a single looping timeline; times below are seconds from loop start.
- Common three-beat structure in a, b, c, d: **dim** (stage darkens to 85 % over 0.8 s) -> **flashcard** (grows from
  scale 0.5 to 1 while fading in, 0.8 s, holds until about 2.3 s) -> **shrink-and-fly** (0.8 s, to about 3.1 s, to the
  target spot at scale 0.12) while the dim fades out and a spotlight "hole" lights the target -> **board/HUD echo**.
- Numbers fade in and out with a 0.12 s cross-fade.
- Added light (beams, glows, flares) is drawn with screen blending (`mix-blend-mode: screen`); this is what makes
  overlapping beams brighten and mix.

## Colour shape marks

Colour is never the only signal. Each colour has a beam shape (also used as a small `mark_*` icon in the lamp bar):

| Colour | Shape | Source in `gen_assets.py` |
|---|---|---|
| Red | narrow cone | `beam_red_cone`, `mark_red` |
| Blue | wide fan | `beam_blue_fan`, `mark_blue` |
| Yellow | round pool | `beam_yellow_pool`, `mark_yellow` |
| Mix | overlap of the two parent shapes | `mark_purple` = fan + white cone, `mark_orange` = pool + white cone, `mark_green` = fan + white pool |

Palette is the locked one from the brief (dark `#FF4D6D #3DA9FF #FFE14D #C77DFF #3DFFA2`, light `#F0435F #2F8FE8
#EFA300 #A15BEB #13B07A`, teal `#46B8C6` / `#1E9AAA`). Orange is `#FF9A3D` in the brief; `gen_assets.py` uses
`#FF9A3D` (dark) and `#F08A2A` (light) for `mark_orange`, which the five parts do not show.

## The five parts

Loop lengths: a 7 s, b 8 s, c 7 s, d 10 s, e 13.5 s (3 x 4.5 s).

### a. Energy flow (7 s)

Teaches: power runs from a source along wires to a lamp, and the lamp lights.

- 0 - 0.8: dim to 85 %, flashcard grows in. Card: source icon (left), lamp-off icon (right), red cone above the
  source (fades in 0.5 - 1.0).
- 0.9 - 1.7: a white bar between them fills (scaleX 0 -> 1) while an orb travels from source to lamp (+200 px).
- 1.7 - 2.0: lamp turns on: lamp-on icon, red glow, flare (scale 0.4 -> 1, rotates 20 deg, then drifts to 0.9 / 35 deg).
- 2.3 - 3.1: card shrinks into the board source tile; dim off; a spotlight hole shows (2.7 - 3.3 in, out by 6.4).
- 3.0 - 3.5: red cone beam above the source tile; red ring around it (scale 1.6 -> 1) until about 5.4.
- 3.6 - 4.6: red wire trail grows in two bars, source -> mid wire (3.6 - 4.1), mid wire -> lamp (4.1 - 4.6), with an
  orb riding it.
- 4.5 - 4.8: lamp on the board lights (glow + lamp-on icon), flare 4.6 - 5.7.
- 4.8 - 5.0: the red pill in the lamp bar lifts above the dim, gets a red ring, and its number goes 0/2 -> 1/2 at 4.9.

### b. Colour mix (8 s)

Teaches: two sources on one wire make the mixed colour; the lamp needs its own colour.

- 0 - 3.1: same dim / card / shrink timing as a. Card shows a red cone (0.6 - 1.0) and a blue fan (1.0 - 1.4), each
  tilted 20 deg inward, meeting at a purple glow (1.5 - 1.8) with a lamp-on (1.7 - 2.0) and flare.
- Shape-mark equation under the lamp, fading in with a 20 px rise: red mark (0.9) + blue mark (1.3) = purple mark (1.8).
  The `+` and `=` signs are drawn from bars.
- Board: red cone beam in at 3.0 - 3.5, blue fan at 3.4 - 3.9 (about 20.6 deg tilt), both out at 5.8 - 6.3.
- 3.9 - 4.3: purple glow appears where the beams overlap on the wire; flare 4.0 - 5.0; purple mark badge beside it.
- 4.6 - 5.4: a purple orb flies to the lamp-bar purple pill (via a waypoint, shrinking to 0.6). At 5.4 the pill
  goes 0/1 -> 1/1 and gets a purple ring (5.3 - 6.6).

### c. Lamp counter (7 s)

Teaches: the lamp bar counts lit lamps per colour (1/2, 2/2).

- 0 - 3.1: dim, card in. Card: two lamp-off icons on top; a large pill below with the red mark and a big number.
  Lamps light one by one (1.2 and 1.8, 0.3 s fades); the number goes 0/2 -> 1/2 at 1.3 -> 2/2 at 1.9, where a red ring
  appears around the pill (1.9 - 2.2). The card shrinks (to scale 0.3) into the real red pill.
- 3.0 - 3.4: white spot beam above the pill (opacity 0.8).
- 3.2 - 3.6: the board lamp lights (glow + lamp-on).
- 3.7 - 4.4: a red orb flies from the lamp via a waypoint (700, 760) to the pill (scale 0.6).
- 4.3 - 4.6: red ring on the pill and flare; the real number changes 1/2 -> 2/2 at 4.4.

### d. Two rules (10 s)

Teaches: (1) Undo or a hint means no EXPERT; (2) moves beyond the target cost stars. Two cards in sequence.

- Rule 1 (0 - 4.4): dim in 0 - 0.8. Card: yellow pool behind an EXPERT badge, Undo and Hint buttons below. Undo
  "presses" at 1.2 - 1.5 (scale 1 -> 0.85 -> 1) and a teal beam fires up to the badge (1.35 - 1.9); the badge swaps to
  the broken badge at 1.65 - 1.75. The badge restores at 2.3 - 2.45; Hint presses at 2.5 - 2.75 with the same beam,
  broken again at 2.85 - 2.95. The card shrinks into the HUD badge at 3.6 - 4.4 and the HUD badge becomes the
  broken badge at 4.2 - 4.4.
- Rule 2 (4.4 - 9.2): card grows in 4.4 - 5.2. Target icon with "8", three stars, tap ring with a counter. The counter
  runs 8, then 9 at 6.2 (red), 10 at 7.2 (red); the right star disappears at about 6.4 - 6.8 (falls 60 px, scale
  0.6), the middle star at 7.4 - 7.8. The card shrinks into the HUD moves box at 8.4 - 9.2, where the number goes
  7/8 -> 10/8 in red at 9.2 and the dim fades out.
- Only numbers are text: 8, 9, 10, 7/8, 10/8.

### e. Lumi gesture (13.5 s = 3 beats of 4.5 s)

Teaches: Lumi says "look here / your turn / well done" through three silhouette poses instead of a speech bubble.
The HUD Lumi spot lifts above the dim during the whole loop.

| Beat (start) | Pose | Card content | Board / HUD echo |
|---|---|---|---|
| 0 s look here | `lumi_point` (arm out) | white spot cone behind Lumi, teal ring appears at the pointed spot (1.0 - 1.4) | spot beam at -13.4 deg and a teal ring on the wire spot (3.1 - 4.5) |
| 4.5 s your turn | `lumi_offer` (arms out) | tap ring below Lumi, pulses 1.0 - 2.2 (scale 1, then 1.2 at 60 % opacity, then 1) | tap ring on the wire spot pulsing 3.4 - 4.2 |
| 9 s well done | `lumi_cheer` (arms up) | flare behind Lumi (0.9 - 2.3), three yellow stars popping in at 1.1 / 1.3 / 1.5 | flare around the HUD Lumi spot (3.4 - 4.5) |

Per beat (offset o): dim 0.8 s in, card in at o + 0.8, holds to o + 2.3, shrinks into the HUD Lumi spot by o + 3.1;
the HUD spot swaps the idle mascot for the same pose at o + 3.1 - o + 4.3 with a spot cone above it, then returns to idle.
(Lumi is drawn as a dark silhouette with a teal rim light, not the locked mascot PNG, except for the idle state.)

## Mapping to Unity (proposal, not tested)

This is an assumption-based plan, not an implemented feature.

- Overlays (dim, glass card, rings, icons, pills, badges, counters): UI `Image` objects on a screen-space overlay
  canvas, tweened with the project's existing tween approach (assumption: DOTween or a coroutine; not checked). The
  keyframe lists in `main.js` translate to short sequences: alpha, scale and position per segment with one shared
  ease-in-out curve (`AnimationCurve` or the DOTween `InOutSine`, close to `cubic-bezier(.45,0,.55,1)`).
- Dim with a spotlight hole: a full-screen `Image` with a circular-hole shader or a sprite-mask UI; the CSS version
  uses a huge `box-shadow`. Alpha 0.85 on the dim.
- Flashcard shrink-and-fly: tween `anchoredPosition` and scale to the target's RectTransform (read it at runtime
  rather than hard-coding the 1080 x 1920 landmarks used in `main.js`).
- Beams, glows, flares and the wire trail on the 3D board: additive sprites (soft-particle or `Sprites/Default` with
  additive blend) laid over the board, or a small board shader that adds beam colours (screen/additive blend), so
  overlapping beams brighten into the mix colour. Beam sprites would be the PNG exports of `beam_*`, `flare` and
  `beam_spot`. A shader would also let the mix colour follow the real wire colour rather than be authored.
- Orbs: a sprite or `TrailRenderer`/UI image moving along the wire path (source -> mid -> lamp) with the same easing.
- Number changes: the real lamp-bar and moves text, driven by game state, with a fade or punch tween.
- SVG art: export to PNG at the needed size (or use Unity's Vector Graphics package; assumption: not in the project).
  Keep the dark and light variants as two sprite sets keyed by the theme.
- Shape marks stay as `mark_*` sprites in the lamp bar so colour never relies on hue alone.

## Open questions

- Whether the final cue should be one shared card or inline on-board cues only (the brief leaves this open).
- Whether Unity should draw board beams as sprites or in a board shader (see above).
- The dim here is a full-screen overlay; check it against Unity HUD layering and the tap-through rules of tutorial
  steps (not verified).

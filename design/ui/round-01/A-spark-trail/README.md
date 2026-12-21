# Direction A: Spark Trail (UI mockup round 01)

Text-free tutorial cues for the mobile puzzle game **Circuit Cube**.

**Concept:** a glowing comet runs the wire and bursts on the lamp. The cue sits on the target itself (no panel or band). Neon particles and glow, round soft shapes, filled glyph icons, glints and sparks as ornament. Motion is snappy: 250 ms ease-out beats (cubic ease-out, `1-(1-p)^3`) that loop with a pause.

**Colour shape marks:** red = triangle, blue = square, yellow = circle. Mixes combine marks (purple = triangle + square).
The HUD stays flat; glow appears only on board cues.

## 1. How to view

- Open `index.html`: five panels (a-e), scaled to fit.
- `?theme=light` shows the light theme.
- `?part=a` .. `?part=e` shows one panel at exactly 1080x1920 (for screenshots).
- `?t=<ms>` freezes the animation at that time.
- Screenshots are in `shots/` as `A-<part>-<dark|light>.png` (headless Edge, 1500 ms virtual time).

## 2. Files

- `index.html`, `style.css`
- `app.js`: procedural SVG; uses a `setTimeout` tick so headless virtual time works.
- `assets/`, new for this direction: `comet_head.svg`, `spark_glint.svg`, `burst_ring.svg`, `mark_triangle.svg`, `mark_square.svg`, `mark_circle.svg`, `icon_undo.svg`, `icon_hint.svg`, `icon_star.svg`, `icon_star_empty.svg`, `badge_expert.svg`, `icon_nosign.svg`, `icon_flag.svg`, `lumi_arm_point.svg`, `lumi_hand_palm.svg`, `puff.svg`
- `assets/`, locked copies (byte for byte): `play_dark.png`, `play_light.png`, `mascot_idle.png`, `mascot_win.png`

## 3. Parts and timing (ms)

### a. Energy flow (loop 2400)
- 0-250: source pops (scale 1 to 1.22 and back).
- 250-1000: comet runs the wire from the red (triangle) source to the lamp, lighting the wire behind it (ease-out).
- 1000-1250: burst (ring + 8 glints) on the lamp; lamp lights and pops.
- 1250: lamp bar chip 0/1 to 1/1, pop 1250-1500.
- 1150-2150: glints twinkle on the lamp.
- 2150-2400: fade out, loop restarts.

### b. Colour mix (loop 2700)
- 0-250: red (triangle) and blue (square) sources pop.
- 250-750: two comets run to the junction, each carrying its mark.
- 750-1000: junction blooms purple with the triangle+square mark.
- 1000-1250: purple comets run to two lamps.
- 1250-1500: the purple (triangle+square) lamp bursts and lights. The red (triangle) lamp shakes, a grey puff rises, it stays dark and its HUD chip ring blinks.
- 1500: purple chip 0/1 to 1/1.
- 2400-2700: fade.

### c. Lamp counter (loop 3800)
Yellow (circle) source.
- 250-750: comet to lamp 1; 750-1000 burst.
- 1000-1350: a spark flies on a curve from the lamp to the yellow chip in the HUD lamp bar; the chip ticks 0/2 to 1/2 with pop and burst 1350-1600.
- 1700-2200: comet to lamp 2; 2200-2450 burst.
- 2450-2800: spark flies; chip shows 2/2 with a bigger burst and a completed ring 2800-3050.
- Hold, reset 3550-3800.
- A blue chip 0/1 stays as contrast (counts are per colour).

### d. Two rules (loop 3000)
Board dimmed; both rules run at the same time.
- **Rule 1:** 0-250 tap ring on Undo (alternate loops use the hint bulb). 250-650 a purple spark flies from the button to the EXPERT badge (purple shield with crown). 650-900 burst; the badge turns grey and a red no-sign pops onto it. Restored 2700-2950.
- **Rule 2:** move counter shows 9, then 10 at 500 (equals the target shown next to a flag icon, small glint), then 11 at 1000 in red while the third star bursts away (1000-1250), leaving an empty star. Restored at 2700.

### e. Lumi gesture (loop 5400)
Lumi (locked mascot art) pops in from the left screen edge 0-250 and slides out 5150-5400.
- **Beat 1, "look here" (0-1900):** glowing teal arm shoots out 250-500 to a tile; target ring pulses every 600 ms with a glint and a soft halo.
- **Beat 2, "your turn" (1900-3700):** an open palm on the arm is offered to the tile; small nod 2150-2400; double-tap ripple on the tile every 700 ms.
- **Beat 3, "well done" (3700-5150):** win face, bounce 3700-3950, arm raised, spark burst at the hand 3950-4200, glints twinkle.

## 4. Unity mapping

**Board cues** are world-space effects on the cube:
- Wire lighting: board shader parameter (fill progress 0..1 along the wire path / tile UV), tweened with ease-out.
- Comet head + trail: a small particle system or `TrailRenderer` moved along the wire path points.
- Bursts: one-shot particle burst plus a ring sprite scaled by a tween.
- Source/lamp pop: transform scale tweens.
- Shape marks: sprites on sources and lamps.

**HUD cues** (chip count, flyer to chip, badge grey + no-sign, stars, move counter colour) are UI `Image` + tween (DOTween or a small coroutine tween, `Ease.OutCubic`, 0.25 s).
- The flyer is a UI `Image` on a quadratic Bezier in screen space, from the lamp's projected screen position to the chip.
- Grey badge: greyscale UI material.

**Per part:**
- a: wire fill + comet along the path, burst and pop on the lamp, chip pop in the HUD.
- b: two comets to the junction, junction tint/mark swap, flyers to lamps, shake + puff + chip ring blink on the wrong lamp.
- c: lamp burst, then Bezier flyer to the per-colour chip, count tick, completed ring.
- d: UI-only: tap ring, flyer to badge, greyscale material + no-sign, move counter colour, star burst and swap to empty star.
- e: Lumi gesture = UI Images: mascot sprite plus an arm sprite with its pivot at the shoulder, rotated and scaled with tweens; palm sprite and win sprite swaps.

**Glow:** halos are additive sprites; in the light theme halo opacity is about 55 percent.

## 5. Notes and limits

- Mockup only.
- The board in the panels is the locked screenshot; cue positions are hand-placed over it.
- No words inside the phone frames, only numbers.

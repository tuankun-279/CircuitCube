# Round 01: text-free tutorial cues (Circuit Cube)

Owner approval: 2026-12-08, "ok duyệt hết" on the five visual parts below (thread "tutorial inventory").
Rules: `game-ui` design.md (5 directions, no shared art), ftue.md (teach with hands and pictures, no paragraphs
inside a level, colour never the only signal).

## Game

Circuit Cube: a 3D cube of tiles. Tap a tile to rotate it; connect every lamp to a power source of its colour.
Colours mix on a shared wire: Red + Blue = Purple, Red + Yellow = Orange, Blue + Yellow = Green.
Mascot: Lumi (a small robot), shown in the HUD. Portrait 1080 x 1920, dark and light themes.
The tutorial is 6 levels on a 3x3 cube. Today each step shows Lumi's speech bubble with English text, plus a
pointing hand, a glow ring or a dimmed surround. The goal of this round is to replace the bubble text with pictures.

## What this round designs (the five parts, the same set in all five directions)

| Part | Teaches | Replaces today's text | Where |
|---|---|---|---|
| a. Energy flow | power goes from a source along wires to a lamp; a lamp lights when connected | L1 steps 1-2 ("This is a power source", "This is a lamp") | on the board |
| b. Colour mix | two sources on one wire make the mixed colour; a lamp needs its own colour | L5 step 1, L6 steps 1-3, the Mix notes later | on the board and the lamp bar |
| c. Lamp counter | the lamp bar counts lit lamps per colour (1/2, 2/2) | L2 steps 1 and 5, L5 step 3 | lamp bar in the HUD |
| d. Two rules | (1) using Undo or a hint means no EXPERT; (2) moves beyond the target cost stars | L3 step 3, L4 step 1 | HUD / overlay |
| e. Lumi gesture | Lumi shows "look here / your turn / well done" by gesture instead of a speech bubble | every note | HUD mascot spot |

## Locked (use these exact files or values; do not redraw)

- Palette: wire colours dark #FF4D6D red, #3DA9FF blue, #FFE14D yellow, #C77DFF purple, #3DFFA2 green (orange:
  mix of red and yellow, use #FF9A3D); light #F0435F, #2F8FE8, #EFA300, #A15BEB, #13B07A. UI primary teal
  #46B8C6 dark / #1E9AAA light. UI is flat; neon glow only on the board.
- Font: Inter (system fallback in mockups). Numbers are the only text allowed inside the level.
- Lumi mascot art: `../locked/mascot/*.png` (copy byte for byte if used).
- Play screen as it is today: `../locked/screens/*.png` (background reference for the mockups).

## Open (what the five directions vary)

Layout of the cue (on the target, attached callout, top band, bottom bar, full-screen flash), art medium of the cue,
shape language, icon style, ornament, motion. Every cue that tells colours apart also carries a shape mark.

## Deliverable per direction

`<letter>-<name>/index.html` shows the five parts as five portrait panels (1080 x 1920 each, scaled to fit),
looping animations, `?theme=light` switches to light. All art as files in its own `assets/`. No text in a panel
except numbers and the panel label outside the phone frame.

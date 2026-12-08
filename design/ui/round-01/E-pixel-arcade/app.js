// Direction E - Pixel Arcade. Every cue is a 12 fps frame timeline (CSS keyframes, step-end).
const Q = new URLSearchParams(location.search);
const T = Q.get('theme') === 'light' ? 'light' : 'dark';
const PART = (Q.get('part') || '').toLowerCase();
const FPS = 12;
// ?f=<frame> freezes every timeline on that frame (for stills).
const FREEZE = Q.has('f') ? parseInt(Q.get('f'), 10) : null;
if (T === 'light') document.body.classList.add('light');

const sheet = document.createElement('style');
document.head.appendChild(sheet);
let kc = 0;

const A = (name, themed = true) => `assets/${name}${themed ? '_' + T : ''}.png`;

function el(parent, cls, style = {}) {
  const d = document.createElement('div');
  if (cls) d.className = cls;
  Object.assign(d.style, style);
  parent.appendChild(d);
  return d;
}

function img(src, scale, rot = 0, blink = '') {
  const i = document.createElement('img');
  i.src = src;
  i.onload = () => { i.style.width = i.naturalWidth * scale + 'px'; };
  if (rot) i.style.transform = `rotate(${rot}deg)`;
  if (blink) i.className = blink;
  return i;
}

// Sprite centred on (x, y). Returns the outer node; .m is a second animatable level.
function S(parent, src, x, y, scale, opt = {}) {
  const s = el(parent, 's', { left: x + 'px', top: y + 'px' });
  const m = el(s, 'm');
  m.appendChild(img(src, scale, opt.rot || 0, opt.blink || ''));
  s.m = m;
  return s;
}

// Pixel digits ("0".."9" and "/"), centred on (x, y).
function N(parent, str, x, y, scale, colour = 'fg') {
  const s = el(parent, 's', { left: x + 'px', top: y + 'px' });
  const m = el(s, 'm');
  const r = el(m, 'row', { gap: scale * 1.5 + 'px' });
  for (const ch of str) {
    const key = ch === '/' ? 'slash' : ch;
    const c = Array.isArray(colour) ? colour[[...str].indexOf(ch)] : colour;
    r.appendChild(img(A(`digit_${key}_${c}`), scale));
  }
  s.m = m;
  return s;
}

// Frame timeline: frames = [[frame, {prop: value}], ...]; holds each value until the next frame.
function track(node, loopF, frames) {
  const map = new Map();
  for (const [f, p] of frames) map.set(f, Object.assign(map.get(f) || {}, p));
  const fs = [...map.entries()].sort((a, b) => a[0] - b[0]);
  if (fs[0][0] !== 0) fs.unshift([0, fs[fs.length - 1][1]]);
  const name = 'k' + (kc++);
  const body = (p) => Object.entries(p).map(([k, v]) => `${k}:${v}`).join(';');
  let css = `@keyframes ${name}{`;
  for (const [f, p] of fs) css += `${(f / loopF * 100).toFixed(4)}%{${body(p)}}`;
  css += `100%{${body(fs[fs.length - 1][1])}}}`;
  sheet.appendChild(document.createTextNode(css));
  node.style.animation = `${name} ${loopF / FPS}s step-end infinite`;
  if (FREEZE !== null) {
    node.style.animationDelay = `${-((FREEZE % loopF) + 0.5) / FPS}s`;
    node.style.animationPlayState = 'paused';
  }
  return node;
}
// Visible only between frames on..off (base opacity elsewhere).
const win = (node, L, on, off, base = 0) => track(node, L, [[0, { opacity: base }], [on, { opacity: 1 }], [off, { opacity: base }]]);
// Several windows.
function wins(node, L, pairs, base = 0) {
  const fr = [[0, { opacity: base }]];
  for (const [a, b] of pairs) { fr.push([a, { opacity: 1 }]); fr.push([b, { opacity: base }]); }
  return track(node, L, fr);
}

// Chevrons along points; each is dim until its frame, then lit until `end`.
function chevs(parent, pts, colour, L, start, step, end, scale = 9) {
  pts.forEach(([x, y, rot], i) => {
    const c = S(parent, A(`chev_${colour}`), x, y, scale, { rot });
    track(c, L, [[0, { opacity: .3, scale: 1 }], [start + i * step, { opacity: 1, scale: 1.25 }],
      [start + i * step + 1, { opacity: 1, scale: 1 }], [end, { opacity: .3, scale: 1 }]]);
  });
}

function flash(parent, x, y, w, h, L, on, off) {
  const f = el(parent, 'flash', { left: x + 'px', top: y + 'px', width: w + 'px', height: h + 'px' });
  return win(f, L, on, off);
}

function box(parent, x, y, w, h, hot = false) {
  return el(parent, 'box' + (hot ? ' hot' : ''), { left: x + 'px', top: y + 'px', width: w + 'px', height: h + 'px' });
}

function tile(parent, x, y, w = 200, h = 200) {
  return el(parent, 'tile', { left: x + 'px', top: y + 'px', width: w + 'px', height: h + 'px' });
}
function hiTile(t, L, pairs) {
  const fr = [[0, { 'border-color': 'var(--line-dim)', translate: '0 0' }]];
  for (const [a, b] of pairs) {
    fr.push([a, { 'border-color': 'var(--teal)', translate: '0 -10px' }]);
    fr.push([b, { 'border-color': 'var(--line-dim)', translate: '0 0' }]);
  }
  return track(t, L, fr);
}

// ---------- shared phone chrome ----------
function phone(parent, opt = {}) {
  const ph = el(parent, 'phone');
  el(ph, 'bg', { backgroundImage: `url(${A('play', true)})` });
  ph.board = el(ph, '', { position: 'absolute', inset: 0 });
  ph.hud = el(ph, '', { position: 'absolute', inset: 0 });
  // Lumi spot (top left)
  box(ph.hud, 30, 30, 200, 200);
  if (!opt.customLumi) {
    const L = 48;
    S(ph.hud, A('lumi_idle', false), 130, 130, 9);
    win(S(ph.hud, A('lumi_blink', false), 130, 130, 9), L, 30, 32);
  }
  // Moves box (top right)
  box(ph.hud, 850, 30, 200, 200);
  S(ph.hud, A('icon_moves'), 950, 85, 6);
  if (!opt.customMoves) N(ph.hud, '0', 950, 165, 8);
  // Undo / hint buttons (bottom)
  ph.undo = box(ph.hud, 60, 1400, 170, 170);
  S(ph.hud, A('icon_undo'), 145, 1485, 9);
  ph.hint = box(ph.hud, 850, 1400, 170, 170);
  S(ph.hud, A('icon_hint'), 935, 1485, 9);
  // Cue bar of square tiles (bottom)
  ph.bar = el(ph, 'bar');
  ph.cue = el(ph, '', { position: 'absolute', inset: 0 });
  el(ph, 'scan');
  return ph;
}

// Lamp-bar chip: glyph + lamp icon + count.
function chip(ph, x, y, colour, w = 250) {
  const c = box(ph.hud, x - w / 2, y - 75, w, 150);
  S(ph.hud, A(`glyph_${colour}`), x - w / 2 + 50, y - 25, 5);
  S(ph.hud, A(`lamp_${colour}_on`), x - w / 2 + 50, y + 35, 4);
  return c;
}

// Source / lamp with their colour glyph badge.
function source(p, colour, x, y) {
  const s = S(p, A(`source_${colour}`), x, y, 10);
  S(p, A(`glyph_${colour}`), x + 55, y - 55, 5);
  return s;
}
function lamp(p, colour, x, y, L, on, off, badge = colour) {
  S(p, A(`lamp_${colour}_off`), x, y, 10);
  let lit = null;
  if (on < off) { lit = S(p, A(`lamp_${colour}_on`), x, y, 10); win(lit, L, on, off); }
  S(p, A(`glyph_${badge}`), x + 60, y - 55, 5);
  if (on < off) flash(p, x, y, 160, 160, L, on, on + 1);
  return lit;
}

// ---------- part a: energy flow ----------
function partA(ph) {
  const L = 48, b = ph.board;
  el(b, 'spot', { left: '190px', top: '840px', width: '640px', height: '560px' });
  const src = source(b, 'red', 300, 960);
  track(src.m, L, [[0, { scale: 1 }], [2, { scale: 1.15 }], [4, { scale: 1 }], [6, { scale: 1.15 }], [8, { scale: 1 }]]);
  chevs(b, [[400, 960, 0], [480, 960, 0], [560, 960, 0], [640, 960, 0], [710, 1040, 90], [710, 1120, 90], [710, 1200, 90]],
    'red', L, 8, 2, 44);
  lamp(b, 'red', 710, 1300, L, 22, 44);
  // HUD lamp bar
  chip(ph, 540, 130, 'red', 260);
  wins(N(ph.hud, '0/1', 590, 130, 7), L, [[0, 22], [44, 48]]);
  win(N(ph.hud, '1/1', 590, 130, 7), L, 22, 44);
  // Cue bar: source -> wire -> lit lamp
  const bar = ph.bar;
  const t1 = tile(bar, 220, 145), t2 = tile(bar, 540, 145), t3 = tile(bar, 860, 145);
  S(t1, A('source_red'), 92, 92, 12);
  [52, 92, 132].forEach((x, i) => win(S(t2, A('chev_red'), x, 92, 7), L, 8 + i * 4, 44, .25));
  S(t3, A('lamp_red_off'), 92, 92, 13);
  win(S(t3, A('lamp_red_on'), 92, 92, 13), L, 22, 44);
  S(bar, A('op_arrow'), 380, 145, 7); S(bar, A('op_arrow'), 700, 145, 7);
  hiTile(t1, L, [[0, 8]]); hiTile(t2, L, [[8, 22]]); hiTile(t3, L, [[22, 44]]);
}

// ---------- part b: colour mix ----------
function partB(ph) {
  const L = 72, b = ph.board;
  el(b, 'spot', { left: '130px', top: '700px', width: '850px', height: '640px' });
  source(b, 'red', 220, 880); source(b, 'blue', 220, 1240);
  chevs(b, [[310, 880, 0], [390, 880, 0], [470, 880, 0], [540, 960, 90]], 'red', L, 4, 2, 66);
  chevs(b, [[310, 1240, 0], [390, 1240, 0], [470, 1240, 0], [540, 1160, -90]], 'blue', L, 4, 2, 66);
  // Fusion at the junction: heart and diamond step together, white frame, fused glyph.
  const J = [540, 1060];
  const h = S(b, A('glyph_red'), J[0], J[1], 8);
  track(h, L, [[0, { opacity: 0, translate: '0 -96px' }], [12, { opacity: 1, translate: '0 -96px' }], [14, { opacity: 1, translate: '0 -64px' }],
    [16, { opacity: 1, translate: '0 -32px' }], [18, { opacity: 1, translate: '0 -8px' }], [20, { opacity: 0, translate: '0 -96px' }]]);
  const d = S(b, A('glyph_blue'), J[0], J[1], 8);
  track(d, L, [[0, { opacity: 0, translate: '0 96px' }], [12, { opacity: 1, translate: '0 96px' }], [14, { opacity: 1, translate: '0 64px' }],
    [16, { opacity: 1, translate: '0 32px' }], [18, { opacity: 1, translate: '0 8px' }], [20, { opacity: 0, translate: '0 96px' }]]);
  flash(b, J[0], J[1], 110, 110, L, 19, 20);
  const f = S(b, A('glyph_purple'), J[0], J[1], 9);
  track(f, L, [[0, { opacity: 0, scale: 1 }], [20, { opacity: 1, scale: 1.3 }], [21, { opacity: 1, scale: 1 }], [66, { opacity: 0, scale: 1 }]]);
  chevs(b, [[630, 1060, 0], [710, 1060, 0], [790, 1060, 0]], 'purple', L, 22, 2, 66);
  chevs(b, [[790, 980, -90], [790, 900, -90]], 'purple', L, 26, 2, 66);
  lamp(b, 'purple', 900, 1060, L, 30, 66);
  lamp(b, 'red', 790, 790, L, 0, 0, 'red');
  win(S(b, A('mark_check'), 900, 1170, 7), L, 30, 66);
  win(S(b, A('mark_cross'), 670, 790, 8, { blink: 'blink' }), L, 30, 66);
  // HUD lamp bar: purple and red chips
  chip(ph, 410, 130, 'purple', 240); chip(ph, 670, 130, 'red', 240);
  wins(N(ph.hud, '0/1', 455, 130, 6), L, [[0, 30], [66, 72]]);
  win(N(ph.hud, '1/1', 455, 130, 6), L, 30, 66);
  N(ph.hud, '0/1', 715, 130, 6);
  // Cue bar, page 1: heart + diamond = fused; page 2: purple lamp lit / red lamp stays dark.
  const p1 = el(ph.bar, 'page'), p2 = el(ph.bar, 'page');
  wins(p1, L, [[0, 30], [66, 72]]); win(p2, L, 30, 66);
  const a = tile(p1, 220, 145), bb = tile(p1, 540, 145), c = tile(p1, 860, 145);
  S(a, A('glyph_red'), 92, 92, 12); S(bb, A('glyph_blue'), 92, 92, 12); S(c, A('glyph_purple'), 92, 92, 12, { blink: '' });
  S(p1, A('op_plus'), 380, 145, 9); S(p1, A('op_eq'), 700, 145, 9);
  hiTile(a, L, [[4, 20]]); hiTile(bb, L, [[4, 20]]); hiTile(c, L, [[20, 30]]);
  const g = tile(p2, 330, 145, 260, 200), r = tile(p2, 750, 145, 260, 200);
  S(g, A('lamp_purple_on'), 90, 92, 12); S(g, A('glyph_purple'), 190, 60, 6); S(g, A('mark_check'), 190, 135, 6);
  S(r, A('lamp_red_off'), 90, 92, 12); S(r, A('glyph_red'), 190, 60, 6); S(r, A('mark_cross'), 190, 135, 6, { blink: 'blink' });
  S(p2, A('glyph_purple'), 540, 145, 7);
  hiTile(g, L, [[30, 48]]); hiTile(r, L, [[48, 66]]);
}

// ---------- part c: lamp counter ----------
function partC(ph) {
  const L = 60, b = ph.board;
  el(b, 'spot', { left: '250px', top: '720px', width: '680px', height: '560px' });
  source(b, 'red', 360, 1180);
  chevs(b, [[360, 1090, -90], [360, 1010, -90], [360, 930, -90]], 'red', L, 4, 2, 56);
  lamp(b, 'red', 360, 820, L, 10, 56);
  chevs(b, [[450, 1180, 0], [530, 1180, 0], [610, 1180, 0], [690, 1180, 0]], 'red', L, 22, 2, 56);
  lamp(b, 'red', 810, 1180, L, 30, 56);
  // A lit-lamp sprite jumps from the board to the lamp bar in 3 stepped hops.
  const hop = (x, y, f0) => {
    const g = S(ph.cue, A('lamp_red_on'), 540, 130, 6);
    const dx = x - 540, dy = y - 130;
    track(g, L, [[0, { opacity: 0, translate: `${dx}px ${dy}px` }], [f0, { opacity: 1, translate: `${dx}px ${dy}px` }],
      [f0 + 2, { opacity: 1, translate: `${dx * .6}px ${dy * .6}px` }], [f0 + 4, { opacity: 1, translate: `${dx * .25}px ${dy * .25}px` }],
      [f0 + 6, { opacity: 0, translate: `${dx}px ${dy}px` }]]);
  };
  hop(360, 820, 10); hop(810, 1180, 30);
  const c = chip(ph, 540, 130, 'red', 300);
  track(c, L, [[0, { 'border-color': 'var(--line)' }], [16, { 'border-color': 'var(--flash)' }], [17, { 'border-color': 'var(--line)' }],
    [36, { 'border-color': 'var(--flash)' }], [37, { 'border-color': 'var(--line)' }]]);
  el(ph.hud, 'blink', { position: 'absolute', left: '372px', top: '37px', width: '336px', height: '186px', border: '6px dashed var(--teal)', boxSizing: 'border-box' });
  wins(N(ph.hud, '0/2', 600, 130, 8), L, [[0, 16]]);
  win(N(ph.hud, '1/2', 600, 130, 8), L, 16, 36);
  win(N(ph.hud, '2/2', 600, 130, 8), L, 36, 56);
  win(S(ph.hud, A('mark_check'), 690, 230, 7, { blink: 'blink' }), L, 36, 56);
  // Cue bar: page 1 = one of two lamps -> 1/2, page 2 = both -> 2/2.
  const p1 = el(ph.bar, 'page'), p2 = el(ph.bar, 'page');
  wins(p1, L, [[0, 30]]); win(p2, L, 30, 60);
  const mk = (p, second, num, f0, f1) => {
    const a = tile(p, 170, 145, 180, 180), bb = tile(p, 380, 145, 180, 180), r = tile(p, 790, 145, 300, 180);
    S(a, A('lamp_red_on'), 82, 82, 11); S(bb, A(second ? 'lamp_red_on' : 'lamp_red_off'), 82, 82, 11);
    S(p, A('op_arrow'), 560, 145, 8);
    S(r, A('glyph_red'), 50, 82, 6); N(r, num, 170, 82, 8);
    hiTile(r, L, [[f0, f1]]);
  };
  mk(p1, false, '1/2', 16, 30); mk(p2, true, '2/2', 36, 56);
}

// ---------- part d: two rules ----------
function partD(ph) {
  const L = 108;
  chip(ph, 400, 130, 'yellow', 220);
  N(ph.hud, '0/1', 440, 130, 6);
  // EXPERT badge slot (picture only)
  box(ph.hud, 620, 40, 190, 180, true);
  const badge = S(ph.hud, A('badge_expert'), 715, 130, 8);
  track(badge, L, [[0, { opacity: 1 }], [12, { opacity: 0 }], [13, { opacity: 1 }], [14, { opacity: 0 }], [15, { opacity: 1 }], [16, { opacity: .25 }],
    [27, { opacity: 1 }], [36, { opacity: 0 }], [37, { opacity: 1 }], [38, { opacity: 0 }], [39, { opacity: 1 }], [40, { opacity: .25 }], [54, { opacity: 1 }]]);
  wins(S(ph.hud, A('mark_cross'), 715, 130, 13), L, [[16, 27], [40, 54]]);
  // Rule 1: hand taps Undo, then the hint bulb.
  const hand = S(ph.cue, A('hand_point', false), 0, 0, 10);
  track(hand, L, [[0, { opacity: 1, translate: '540px 1150px', scale: 1 }], [4, { opacity: 1, translate: '360px 1300px', scale: 1 }],
    [7, { opacity: 1, translate: '170px 1530px', scale: 1 }], [10, { opacity: 1, translate: '170px 1530px', scale: .8 }],
    [12, { opacity: 1, translate: '170px 1530px', scale: 1 }], [27, { opacity: 1, translate: '540px 1150px', scale: 1 }],
    [29, { opacity: 1, translate: '720px 1300px', scale: 1 }], [32, { opacity: 1, translate: '960px 1530px', scale: 1 }],
    [34, { opacity: 1, translate: '960px 1530px', scale: .8 }], [36, { opacity: 1, translate: '960px 1530px', scale: 1 }],
    [54, { opacity: 0, translate: '540px 1150px', scale: 1 }]]);
  track(ph.undo, L, [[0, { 'border-color': 'var(--line-dim)' }], [10, { 'border-color': 'var(--flash)' }], [14, { 'border-color': 'var(--line-dim)' }]]);
  track(ph.hint, L, [[0, { 'border-color': 'var(--line-dim)' }], [34, { 'border-color': 'var(--flash)' }], [38, { 'border-color': 'var(--line-dim)' }]]);
  // Rule 2: moves past the target drop stars (scoreboard overlay on the board).
  const sb = el(ph.board, '', { position: 'absolute', inset: 0 });
  win(sb, L, 54, 108);
  el(sb, 'spot', { left: '220px', top: '760px', width: '640px', height: '480px', outlineColor: 'transparent' });
  box(sb, 220, 760, 640, 480, true);
  S(sb, A('icon_moves'), 330, 880, 10);
  const nums = [['4/5', 'fg', 54, 62], ['5/5', 'fg', 62, 72], ['6/5', ['red', 'fg', 'fg'], 72, 84], ['7/5', ['red', 'fg', 'fg'], 84, 108]];
  for (const [s, c, a, z] of nums) win(N(sb, s, 600, 880, 14, c), L, a, z);
  const sx = [400, 540, 680];
  sx.forEach((x) => S(sb, A('star_empty'), x, 1110, 11));
  const fall = (x, f0) => {
    const st = S(sb, A('star_full'), x, 1110, 11);
    track(st, L, [[0, { opacity: 1, translate: '0 0' }], [f0, { opacity: 1, translate: '0 -24px' }], [f0 + 1, { opacity: 1, translate: '0 24px' }],
      [f0 + 2, { opacity: 1, translate: '0 72px' }], [f0 + 3, { opacity: .5, translate: '0 130px' }], [f0 + 4, { opacity: 0, translate: '0 130px' }]]);
  };
  S(sb, A('star_full'), 400, 1110, 11);
  fall(680, 72); fall(540, 84);
  N(ph.hud, '5', 950, 165, 8);
  // Cue bar: page number + tiles.
  const p1 = el(ph.bar, 'page'), p2 = el(ph.bar, 'page');
  win(p1, L, 0, 54); win(p2, L, 54, 108);
  N(p1, '1/2', 80, 60, 5); N(p2, '2/2', 80, 60, 5);
  const a = tile(p1, 330, 150, 200, 200), bt = tile(p1, 750, 150, 200, 200);
  win(S(a, A('icon_undo'), 92, 92, 11), L, 0, 27); win(S(a, A('icon_hint'), 92, 92, 11), L, 27, 54);
  S(p1, A('op_arrow'), 540, 150, 8);
  S(bt, A('badge_expert'), 92, 92, 8); S(bt, A('mark_cross'), 92, 92, 11, { blink: 'blink' });
  hiTile(a, L, [[8, 14], [32, 38]]); hiTile(bt, L, [[16, 27], [40, 54]]);
  const cols = [[220, '5', 'fg', 3, [62, 72]], [540, '6', 'red', 2, [72, 84]], [860, '7', 'red', 1, [84, 108]]];
  for (const [x, n, c, k, w] of cols) {
    const t = tile(p2, x, 150, 240, 220);
    N(t, n, 112, 70, 9, c);
    for (let i = 0; i < 3; i++) S(t, A(i < k ? 'star_full' : 'star_empty'), 52 + i * 60, 160, 5);
    hiTile(t, L, [w]);
  }
}

// ---------- part e: Lumi gesture ----------
function partE(ph) {
  const L = 72, h = ph.hud;
  // Lumi faces per beat: look (0-24), wow (24-48), happy (48-72)
  win(S(h, A('lumi_look', false), 130, 130, 9), L, 0, 24);
  win(S(h, A('lumi_wow', false), 130, 130, 9), L, 24, 48);
  const hp = S(h, A('lumi_happy', false), 130, 130, 9);
  track(hp, L, [[0, { opacity: 0, translate: '0 0' }], [48, { opacity: 1, translate: '0 -18px' }], [51, { opacity: 1, translate: '0 0' }],
    [54, { opacity: 1, translate: '0 -18px' }], [57, { opacity: 1, translate: '0 0' }], [60, { opacity: 1, translate: '0 -18px' }],
    [63, { opacity: 1, translate: '0 0' }], [72, { opacity: 0, translate: '0 0' }]]);
  // Emote bubbles pop in with a 2-frame overshoot
  const pop = (name, a, z) => {
    const e = S(h, A(name, false), 330, 105, 9);
    track(e, L, [[0, { opacity: 0, scale: .5 }], [a, { opacity: 1, scale: .6 }], [a + 1, { opacity: 1, scale: 1.15 }], [a + 2, { opacity: 1, scale: 1 }], [z, { opacity: 0, scale: .5 }]]);
  };
  pop('emote_arrow', 0, 24); pop('emote_bang', 24, 48); pop('emote_heart', 48, 72);
  // Beat 1: white chevrons march from the bubble to the target tile (marquee: lit 4 frames, travelling).
  const b = ph.board, tgt = [600, 1010];
  const pts = [[470, 120, 0], [540, 120, 0], [600, 210, 90], [600, 300, 90], [600, 390, 90], [600, 480, 90], [600, 570, 90],
    [600, 660, 90], [600, 750, 90], [600, 840, 90]];
  pts.forEach(([x, y, r], i) => {
    const c = S(ph.cue, A('chev_white'), x, y, 8, { rot: r });
    const fr = [[0, { opacity: .0 }], [1, { opacity: .3 }]];
    for (let k = 0; k < 2; k++) { const f = 2 + k * 10 + i; fr.push([f, { opacity: 1 }]); fr.push([f + 3, { opacity: .3 }]); }
    fr.push([24, { opacity: 0 }]);
    track(c, L, fr);
  });
  win(S(b, A('reticle'), tgt[0], tgt[1], 12, { blink: 'blink' }), L, 4, 48);
  // Beat 2: the hand taps the target tile.
  const hand = S(ph.cue, A('hand_point', false), tgt[0] + 30, tgt[1] + 70, 10);
  track(hand, L, [[0, { opacity: 0, translate: '0 0' }], [26, { opacity: 1, translate: '0 0' }], [29, { opacity: 1, translate: '0 -30px' }],
    [32, { opacity: 1, translate: '0 0' }], [35, { opacity: 1, translate: '0 -30px' }], [38, { opacity: 1, translate: '0 0' }],
    [41, { opacity: 1, translate: '0 -30px' }], [44, { opacity: 1, translate: '0 0' }], [48, { opacity: 0, translate: '0 0' }]]);
  // Beat 3: lamp lights, hearts rise from Lumi in steps.
  lamp(b, 'yellow', tgt[0], tgt[1], L, 48, 72);
  [[90, 0], [170, 3], [130, 6]].forEach(([x, d]) => {
    const g = S(h, A('glyph_red'), x, 240, 5);
    track(g, L, [[0, { opacity: 0, translate: '0 0' }], [49 + d, { opacity: 1, translate: '0 0' }], [52 + d, { opacity: 1, translate: '0 -40px' }],
      [55 + d, { opacity: 1, translate: '0 -80px' }], [58 + d, { opacity: 0, translate: '0 0' }]]);
  });
  chip(ph, 900, 340, 'yellow', 220);
  wins(N(h, '0/1', 940, 340, 6), L, [[0, 48]]); win(N(h, '1/1', 940, 340, 6), L, 48, 72);
  // Cue bar: the three gestures; the current one is raised.
  const beats = [['lumi_look', 'emote_arrow', 0, 24], ['lumi_wow', 'emote_bang', 24, 48], ['lumi_happy', 'emote_heart', 48, 72]];
  beats.forEach(([face, emo, a, z], i) => {
    const t = tile(ph.bar, 220 + i * 320, 145, 260, 210);
    S(t, A(face, false), 80, 120, 6); S(t, A(emo, false), 175, 65, 5);
    hiTile(t, L, [[a, z]]);
  });
}

// ---------- page assembly ----------
const PARTS = [
  ['a', 'a. Energy flow', partA, {}],
  ['b', 'b. Colour mix', partB, {}],
  ['c', 'c. Lamp counter', partC, {}],
  ['d', 'd. Two rules', partD, { customMoves: true }],
  ['e', 'e. Lumi gesture', partE, { customLumi: true }],
];

function build() {
  const list = PART ? PARTS.filter((p) => p[0] === PART) : PARTS;
  if (PART) {
    document.body.classList.add('single');
    const w = el(document.body, 'wrap', { width: '1080px', height: '1920px' });
    const [, , fn, opt] = list[0];
    fn(phone(w, opt));
    return;
  }
  const g = el(document.body, 'gallery');
  const cols = 5;
  const sc = Math.max(0.16, Math.min((document.documentElement.clientWidth - 80 - (cols - 1) * 28) / (cols * 1080), (innerHeight - 90) / 1920));
  for (const [, label, fn, opt] of list) {
    const c = el(g, 'cell', { width: 1080 * sc + 'px' });
    el(c, 'label').textContent = label;
    const w = el(c, 'wrap', { width: 1080 * sc + 'px', height: 1920 * sc + 'px' });
    const ph = phone(w, opt);
    ph.style.transform = `scale(${sc})`;
    fn(ph);
  }
}
build();

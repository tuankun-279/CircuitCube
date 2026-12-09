// Direction D "Spotlight": builds the five panels and their looping timelines.
// All timings are in seconds; every segment uses the same ease-in-out curve (cubic-bezier(.45,0,.55,1)).
(() => {
  const q = new URLSearchParams(location.search);
  const THEME = q.get('theme') === 'light' ? 'light' : 'dark';
  const PART = (q.get('part') || '').toLowerCase();
  const SHIFT = parseFloat(q.get('t') || '0') || 0; // ?t=3 starts every loop 3 s in (for stills)
  const EASE = 'cubic-bezier(.45,0,.55,1)';
  const PAL = THEME === 'light'
    ? { red: '#F0435F', blue: '#2F8FE8', yellow: '#EFA300', purple: '#A15BEB', green: '#13B07A', teal: '#1E9AAA' }
    : { red: '#FF4D6D', blue: '#3DA9FF', yellow: '#FFE14D', purple: '#C77DFF', green: '#3DFFA2', teal: '#46B8C6' };
  document.body.classList.toggle('light', THEME === 'light');

  const A = n => n.endsWith('.png') ? `assets/${n}` : `assets/${n}_${THEME}.svg`;
  const sheet = document.createElement('style'); document.head.appendChild(sheet);
  let kn = 0;
  function anim(node, D, stops) {
    const s = stops.slice().sort((a, b) => a[0] - b[0]);
    if (s[0][0] > 0) s.unshift([0, s[0][1]]);
    if (s[s.length - 1][0] < D) s.push([D, s[s.length - 1][1]]);
    const name = 'k' + (kn++);
    let css = `@keyframes ${name}{`;
    for (const [t, p] of s) {
      const pct = Math.min(100, Math.max(0, t / D * 100)).toFixed(3);
      css += `${pct}%{${Object.entries(p).map(([k, v]) => `${k}:${v}`).join(';')};animation-timing-function:${EASE}}`;
    }
    sheet.appendChild(document.createTextNode(css + '}'));
    node.style.animation = `${name} ${D}s linear ${-SHIFT}s infinite`;
  }
  const op = (n, D, st) => anim(n, D, st.map(([t, v]) => [t, { opacity: v }]));
  const tf = (n, D, st) => anim(n, D, st.map(([t, v]) => [t, { transform: v }]));
  const ot = (n, D, st) => anim(n, D, st.map(([t, o, v]) => [t, { opacity: o, transform: v }]));
  const T = (x = 0, y = 0, s = 1, r = 0) => `translate(${x}px,${y}px) rotate(${r}deg) scale(${s})`;

  function E(parent, o) {
    const n = document.createElement(o.img ? 'img' : 'div');
    if (o.img) n.src = A(o.img);
    if (o.cls) n.className = o.cls;
    const st = n.style;
    st.left = (o.x || 0) + 'px'; st.top = (o.y || 0) + 'px';
    if (o.w != null) st.width = o.w + 'px';
    if (o.h != null) st.height = o.h + 'px';
    Object.assign(st, o.style || {});
    if (o.html) n.innerHTML = o.html;
    parent.appendChild(n);
    return n;
  }
  const C = (parent, cx, cy, w, h, o = {}) => E(parent, Object.assign({}, o, { x: cx - w / 2, y: cy - h / 2, w, h }));
  const glowDiv = (parent, cx, cy, d, col, cls = 'fx add') => C(parent, cx, cy, d, d, { cls,
    style: { borderRadius: '50%', background: `radial-gradient(circle, ${col} 0%, ${col}99 30%, ${col}00 70%)` } });
  const ring = (parent, cx, cy, d, col, cls = 'fx') => C(parent, cx, cy, d, d, { cls,
    style: { borderRadius: '50%', border: `8px solid ${col}`, boxShadow: `0 0 30px ${col}, inset 0 0 30px ${col}` } });

  // Number sequence: entries [start, end, text, colour?]
  function numSeq(parent, cx, cy, size, D, seq, cls = 'num') {
    for (const [a, b, text, col] of seq) {
      const n = E(parent, { cls, x: cx - 300, y: cy - size / 2, w: 600, style: { fontSize: size + 'px', textAlign: 'center', color: col || '' } });
      n.textContent = text;
      const st = [];
      if (a <= 0) st.push([0, 1]); else st.push([0, 0], [a - 0.12, 0], [a, 1]);
      if (b < D) st.push([b - 0.001, 1], [Math.min(D, b + 0.12), 0]);
      op(n, D, st);
    }
  }

  // Board landmarks (logical 1080x1920, measured on the locked screenshot with cover scaling)
  const S = [357, 895], L = [440, 1236], M = [330, 1040], W = [414, 1091];
  const PILL = [[190, 300], [480, 300], [770, 300]], SPOT = [140, 150], MOVES = [890, 145], BADGE = [685, 145];

  function hud(p, cfg) {
    const r = { pills: [] };
    r.spot = C(p, SPOT[0], SPOT[1], 180, 180, { cls: 'mspot' });
    r.idle = E(r.spot, { img: 'mascot_idle.png', x: -6, y: -6, w: 180, h: 180, style: { objectFit: 'contain' } });
    r.badge = C(p, BADGE[0], BADGE[1], 84, 92, { img: cfg.badge || 'badge_expert' });
    r.moves = C(p, MOVES[0], MOVES[1], 250, 104, { cls: 'hudbox' });
    E(r.moves, { img: 'icon_target', x: 14, y: 17, w: 70, h: 70 });
    if (cfg.moves) { const m = E(r.moves, { cls: 'hudnum', x: 90, y: 30, w: 150, style: { textAlign: 'center' } }); m.textContent = cfg.moves; }
    cfg.pills.forEach((pl, i) => {
      const b = C(p, PILL[i][0], PILL[i][1], 260, 100, { cls: 'hudbox' });
      E(b, { img: pl.m, x: 12, y: 14, w: 72, h: 72 });
      if (pl.t) { const n = E(b, { cls: 'hudnum', x: 96, y: 28, w: 150, style: { textAlign: 'center' } }); n.textContent = pl.t; }
      r.pills.push(b);
    });
    r.undo = C(p, 170, 1790, 150, 150, { cls: 'hudbtn' }); E(r.undo, { img: 'icon_undo', x: 20, y: 20, w: 110, h: 110 });
    r.hint = C(p, 910, 1790, 150, 150, { cls: 'hudbtn' }); E(r.hint, { img: 'icon_hint', x: 20, y: 20, w: 110, h: 110 });
    return r;
  }
  const pillNum = (pill, D, seq) => numSeq(pill, 171, 50, 46, D, seq, 'hudnum');
  const dim = p => E(p, { cls: 'dim' });
  function card(p, glass = true) {
    const c = E(p, { cls: 'card', x: 140, y: 500 });
    if (glass) { C(c, 400, 400, 760, 760, { style: { borderRadius: '50%', background: 'radial-gradient(circle, rgba(6,10,22,.55), rgba(6,10,22,.8))' } }); E(c, { img: 'glass_card', w: 800, h: 800 }); }
    return c;
  }
  const shrinkTo = (x, y) => [x - 540, y - 900];
  const orbPath = (n, D, pts) => tf(n, D, pts.map(([t, x, y, s = 1]) => [t, T(x, y, s)]));

  // ---------------------------------------------------------------- a. Energy flow
  function partA(p) {
    const D = 7;
    const h = hud(p, { pills: [{ m: 'mark_red' }, { m: 'mark_yellow', t: '0/1' }, { m: 'mark_green', t: '0/1' }], moves: '0/6' });
    pillNum(h.pills[0], D, [[0, 4.9, '0/2'], [4.9, D, '1/2']]);
    op(dim(p), D, [[0, 0], [0.8, 0.85], [2.3, 0.85], [3.1, 0]]);
    op(C(p, 400, 1066, 520, 680, { cls: 'hole' }), D, [[2.7, 0], [3.3, 1], [5.6, 1], [6.4, 0]]);
    // flashcard
    const c = card(p); const [sx, sy] = shrinkTo(400, 1066);
    ot(c, D, [[0, 0, T(0, 0, .5)], [0.8, 1, T(0, 0, 1)], [2.3, 1, T(0, 0, 1)], [3.1, 0, T(sx, sy, .12)]]);
    op(E(c, { img: 'beam_red_cone', x: 120, y: -40, w: 200, h: 450, cls: 'add' }), D, [[0.5, 0], [1.0, 1]]);
    C(c, 220, 400, 190, 190, { img: 'icon_source' });
    E(c, { cls: 'bar', x: 300, y: 392, w: 200, h: 16, style: { background: 'rgba(255,255,255,.25)' } });
    const fill = E(c, { cls: 'bar', x: 300, y: 392, w: 200, h: 16, style: { background: PAL.red, boxShadow: `0 0 24px ${PAL.red}`, transformOrigin: '0 50%' } });
    tf(fill, D, [[0.9, 'scaleX(0)'], [1.7, 'scaleX(1)'], [3.2, 'scaleX(1)'], [3.3, 'scaleX(0)']]);
    const o1 = C(c, 300, 400, 80, 80, { cls: 'orb' });
    ot(o1, D, [[0.85, 0, T(0, 0)], [0.9, 1, T(0, 0)], [1.7, 1, T(200, 0)], [1.8, 0, T(220, 0)]]);
    C(c, 580, 400, 190, 190, { img: 'icon_lamp_off' });
    op(glowDiv(c, 580, 390, 360, PAL.red, 'add'), D, [[1.7, 0], [2.0, 1]]);
    op(C(c, 580, 400, 190, 190, { img: 'icon_lamp_on' }), D, [[1.7, 0], [2.0, 1]]);
    ot(C(c, 580, 385, 480, 480, { img: 'flare', cls: 'add' }), D, [[1.7, 0, T(0, 0, .4, 0)], [2.0, 1, T(0, 0, 1, 20)], [2.6, .7, T(0, 0, .9, 35)]]);
    // board
    op(E(p, { img: 'beam_red_cone', cls: 'fx add', x: S[0] - 150, y: S[1] - 640, w: 300, h: 675 }), D, [[3.0, 0], [3.5, 1], [5.4, 1], [5.9, 0]]);
    ot(ring(p, S[0], S[1], 150, PAL.red), D, [[3.2, 0, T(0, 0, 1.6)], [3.6, 1, T(0, 0, 1)], [5.4, 1, T(0, 0, 1)], [5.9, 0, T(0, 0, 1.3)]]);
    // wire trail: two light bars that grow from the source to the lamp
    for (const [a, b, t0, t1] of [[S, M, 3.6, 4.1], [M, L, 4.1, 4.6]]) {
      const len = Math.hypot(b[0] - a[0], b[1] - a[1]), ang = Math.atan2(b[1] - a[1], b[0] - a[0]) * 180 / Math.PI;
      const bar = E(p, { cls: 'bar fx', x: a[0], y: a[1] - 8, w: len, h: 16, style: { transformOrigin: '0 50%', background: PAL.red, boxShadow: `0 0 22px ${PAL.red}` } });
      ot(bar, D, [[t0 - .05, 0, `rotate(${ang}deg) scaleX(0)`], [t0, 1, `rotate(${ang}deg) scaleX(0)`], [t1, 1, `rotate(${ang}deg) scaleX(1)`], [5.6, 1, `rotate(${ang}deg) scaleX(1)`], [6.2, 0, `rotate(${ang}deg) scaleX(1)`]]);
    }
    const o2 = C(p, S[0], S[1], 100, 100, { cls: 'orb fx' });
    orbPath(o2, D, [[3.6, 0, 0], [4.1, M[0] - S[0], M[1] - S[1]], [4.6, L[0] - S[0], L[1] - S[1]]]);
    op(o2, D, [[3.5, 0], [3.6, 1], [4.6, 1], [4.8, 0]]);
    op(glowDiv(p, L[0], L[1], 380, PAL.red), D, [[4.5, 0], [4.8, 1], [5.6, 1], [6.3, 0]]);
    op(C(p, L[0], L[1], 160, 160, { img: 'icon_lamp_on', cls: 'fx' }), D, [[4.5, 0], [4.8, 1], [5.6, 1], [6.3, 0]]);
    ot(C(p, L[0], L[1], 560, 560, { img: 'flare', cls: 'fx add' }), D, [[4.6, 0, T(0, 0, .3, 0)], [4.9, 1, T(0, 0, 1, 25)], [5.7, 0, T(0, 0, .8, 45)]]);
    h.pills[0].classList.add('lift');
    const pr = C(p, PILL[0][0], PILL[0][1], 280, 120, { cls: 'fx', style: { borderRadius: '60px', border: `6px solid ${PAL.red}`, boxShadow: `0 0 34px ${PAL.red}` } });
    op(pr, D, [[4.8, 0], [5.0, 1], [6.0, 1], [6.5, 0]]);
  }

  // ---------------------------------------------------------------- b. Colour mix
  function partB(p) {
    const D = 8;
    const h = hud(p, { pills: [{ m: 'mark_purple' }, { m: 'mark_red', t: '1/1' }, { m: 'mark_yellow', t: '0/1' }], moves: '2/7' });
    pillNum(h.pills[0], D, [[0, 5.4, '0/1'], [5.4, D, '1/1']]);
    op(dim(p), D, [[0, 0], [0.8, 0.85], [2.3, 0.85], [3.1, 0]]);
    op(C(p, W[0], W[1], 460, 460, { cls: 'hole' }), D, [[2.7, 0], [3.3, 1], [6.2, 1], [6.9, 0]]);
    const c = card(p); const [sx, sy] = shrinkTo(W[0], W[1]);
    ot(c, D, [[0, 0, T(0, 0, .5)], [0.8, 1, T(0, 0, 1)], [2.3, 1, T(0, 0, 1)], [3.1, 0, T(sx, sy, .12)]]);
    const cr = E(c, { img: 'beam_red_cone', cls: 'add', x: 240 - 110, y: 40, w: 220, h: 495, style: { transformOrigin: '50% 0', transform: 'rotate(-20deg)' } });
    const cb = E(c, { img: 'beam_blue_fan', cls: 'add', x: 560 - 110, y: 40, w: 220, h: 495, style: { transformOrigin: '50% 0', transform: 'rotate(20deg)' } });
    op(cr, D, [[0.6, 0], [1.0, 1]]); op(cb, D, [[1.0, 0], [1.4, 1]]);
    op(C(c, 400, 490, 300, 160, { cls: 'add', style: { borderRadius: '50%', background: `radial-gradient(closest-side, ${PAL.purple}, ${PAL.purple}aa 50%, ${PAL.purple}00)` } }), D, [[1.5, 0], [1.8, 1]]);
    op(C(c, 400, 500, 130, 130, { img: 'icon_lamp_on' }), D, [[1.7, 0], [2.0, 1]]);
    ot(C(c, 400, 480, 420, 420, { img: 'flare', cls: 'add' }), D, [[1.7, 0, T(0, 0, .4)], [2.0, 1, T(0, 0, 1, 20)], [2.6, .6, T(0, 0, .9, 30)]]);
    // equation of shape marks: cone + fan = mix
    const row = [[230, 'mark_red', 0.9], [400, 'mark_blue', 1.3], [570, 'mark_purple', 1.8]];
    for (const [x, m, t] of row) ot(C(c, x, 690, 100, 100, { img: m }), D, [[t - .2, 0, T(0, 20, .7)], [t + .2, 1, T(0, 0, 1)]]);
    const sym = 'rgba(255,255,255,.85)';
    C(c, 315, 690, 36, 8, { cls: 'bar', style: { background: sym } }); C(c, 315, 690, 8, 36, { cls: 'bar', style: { background: sym } });
    C(c, 485, 682, 36, 8, { cls: 'bar', style: { background: sym } }); C(c, 485, 698, 36, 8, { cls: 'bar', style: { background: sym } });
    // board: two beams meet on one wire, the mix appears where they overlap
    const br = E(p, { img: 'beam_red_cone', cls: 'fx add', x: 214 - 133, y: 560, w: 266, h: 600, style: { transformOrigin: '50% 0', transform: 'rotate(-20.6deg)' } });
    const bb = E(p, { img: 'beam_blue_fan', cls: 'fx add', x: 614 - 133, y: 560, w: 266, h: 600, style: { transformOrigin: '50% 0', transform: 'rotate(20.6deg)' } });
    op(br, D, [[3.0, 0], [3.5, 1], [5.8, 1], [6.3, 0]]); op(bb, D, [[3.4, 0], [3.9, 1], [5.8, 1], [6.3, 0]]);
    op(C(p, W[0], W[1], 320, 180, { cls: 'fx add', style: { borderRadius: '50%', background: `radial-gradient(closest-side, ${PAL.purple}, ${PAL.purple}aa 50%, ${PAL.purple}00)` } }), D, [[3.9, 0], [4.3, 1], [5.8, 1], [6.3, 0]]);
    ot(C(p, W[0], W[1], 500, 500, { img: 'flare', cls: 'fx add' }), D, [[4.0, 0, T(0, 0, .3)], [4.4, 1, T(0, 0, 1, 25)], [5.0, 0, T(0, 0, .8, 40)]]);
    op(C(p, W[0] + 120, W[1] - 120, 90, 90, { img: 'mark_purple', cls: 'fx' }), D, [[4.1, 0], [4.4, 1], [5.8, 1], [6.3, 0]]);
    const o = C(p, W[0], W[1], 100, 100, { cls: 'orb fx', style: { background: `radial-gradient(circle, #fff 0 20%, ${PAL.purple} 40%, ${PAL.purple}00 70%)` } });
    orbPath(o, D, [[4.6, 0, 0], [5.0, 200 - W[0], 700 - W[1]], [5.4, PILL[0][0] - W[0], PILL[0][1] - W[1], .6]]);
    op(o, D, [[4.5, 0], [4.6, 1], [5.4, 1], [5.5, 0]]);
    h.pills[0].classList.add('lift');
    const pr = C(p, PILL[0][0], PILL[0][1], 280, 120, { cls: 'fx', style: { borderRadius: '60px', border: `6px solid ${PAL.purple}`, boxShadow: `0 0 34px ${PAL.purple}` } });
    op(pr, D, [[5.3, 0], [5.5, 1], [6.6, 1], [7.2, 0]]);
  }

  // ---------------------------------------------------------------- c. Lamp counter
  function partC(p) {
    const D = 7;
    const h = hud(p, { pills: [{ m: 'mark_red' }, { m: 'mark_yellow', t: '0/1' }, { m: 'mark_green', t: '0/1' }], moves: '4/9' });
    pillNum(h.pills[0], D, [[0, 4.4, '1/2'], [4.4, D, '2/2']]);
    op(dim(p), D, [[0, 0], [0.8, 0.85], [2.3, 0.85], [3.1, 0]]);
    op(C(p, L[0], L[1], 420, 420, { cls: 'hole' }), D, [[2.7, 0], [3.3, 1], [5.6, 1], [6.3, 0]]);
    const c = card(p); const [sx, sy] = shrinkTo(PILL[0][0], PILL[0][1]);
    ot(c, D, [[0, 0, T(0, 0, .5)], [0.8, 1, T(0, 0, 1)], [2.3, 1, T(0, 0, 1)], [3.1, 0, T(sx, sy, .3)]]);
    for (const [x, t] of [[290, 1.2], [510, 1.8]]) {
      C(c, x, 250, 160, 160, { img: 'icon_lamp_off' });
      op(glowDiv(c, x, 240, 300, PAL.red, 'add'), D, [[t, 0], [t + .3, 1]]);
      op(C(c, x, 250, 160, 160, { img: 'icon_lamp_on' }), D, [[t, 0], [t + .3, 1]]);
    }
    const big = C(c, 400, 520, 600, 200, { cls: 'hudbox', style: { borderRadius: '100px', background: 'rgba(10,18,30,.8)' } });
    E(big, { img: 'mark_red', x: 30, y: 30, w: 140, h: 140 });
    numSeq(big, 380, 100, 130, D, [[0, 1.3, '0/2'], [1.3, 1.9, '1/2'], [1.9, D, '2/2']]);
    const bring = C(c, 400, 520, 620, 220, { style: { borderRadius: '110px', border: `8px solid ${PAL.red}`, boxShadow: `0 0 40px ${PAL.red}` } });
    op(bring, D, [[1.9, 0], [2.2, 1]]);
    // board: lamp lights, light floats up into the lamp bar, number ticks
    h.pills[0].classList.add('lift');
    op(E(p, { img: 'beam_spot', cls: 'fx add', x: PILL[0][0] - 110, y: PILL[0][1] - 470, w: 220, h: 495 }), D, [[3.0, 0], [3.4, 0.8], [5.6, 0.8], [6.2, 0]]);
    op(glowDiv(p, L[0], L[1], 380, PAL.red), D, [[3.2, 0], [3.6, 1], [5.6, 1], [6.2, 0]]);
    op(C(p, L[0], L[1], 160, 160, { img: 'icon_lamp_on', cls: 'fx' }), D, [[3.2, 0], [3.6, 1], [5.6, 1], [6.2, 0]]);
    const o = C(p, L[0], L[1], 100, 100, { cls: 'orb fx', style: { background: `radial-gradient(circle, #fff 0 20%, ${PAL.red} 40%, ${PAL.red}00 70%)` } });
    orbPath(o, D, [[3.7, 0, 0], [4.05, 700 - L[0], 760 - L[1]], [4.4, PILL[0][0] - L[0], PILL[0][1] - L[1], .6]]);
    op(o, D, [[3.6, 0], [3.7, 1], [4.4, 1], [4.5, 0]]);
    const pr = C(p, PILL[0][0], PILL[0][1], 280, 120, { cls: 'fx', style: { borderRadius: '60px', border: `6px solid ${PAL.red}`, boxShadow: `0 0 34px ${PAL.red}` } });
    op(pr, D, [[4.3, 0], [4.5, 1], [5.8, 1], [6.3, 0]]);
    ot(C(p, PILL[0][0] + 90, PILL[0][1], 420, 420, { img: 'flare', cls: 'fx add' }), D, [[4.3, 0, T(0, 0, .3)], [4.6, 1, T(0, 0, 1, 20)], [5.4, 0, T(0, 0, .8, 40)]]);
  }

  // ---------------------------------------------------------------- d. Two rules
  function partD(p) {
    const D = 10;
    const h = hud(p, { pills: [{ m: 'mark_red', t: '0/2' }, { m: 'mark_yellow', t: '0/1' }, { m: 'mark_green', t: '0/1' }] });
    numSeq(h.moves, 165, 52, 46, D, [[0, 9.2, '7/8'], [9.2, D, '10/8', PAL.red]], 'hudnum');
    op(h.badge, D, [[0, 1], [4.2, 1], [4.4, 0]]);
    op(C(p, BADGE[0], BADGE[1], 84, 92, { img: 'badge_broken' }), D, [[0, 0], [4.2, 0], [4.4, 1]]);
    op(dim(p), D, [[0, 0], [0.8, 0.85], [8.4, 0.85], [9.2, 0]]);
    // rule 1: undo / hint -> the EXPERT badge breaks
    const c1 = card(p); const [bx, by] = shrinkTo(BADGE[0], BADGE[1]);
    ot(c1, D, [[0, 0, T(0, 0, .5)], [0.8, 1, T(0, 0, 1)], [3.6, 1, T(0, 0, 1)], [4.4, 0, T(bx, by, .12)]]);
    C(c1, 400, 290, 380, 380, { img: 'beam_yellow_pool', cls: 'add' });
    const be = C(c1, 400, 290, 220, 242, { img: 'badge_expert' });
    const bk = C(c1, 400, 290, 220, 242, { img: 'badge_broken' });
    op(be, D, [[0, 1], [1.65, 1], [1.75, 0], [2.3, 0], [2.45, 1], [2.85, 1], [2.95, 0]]);
    op(bk, D, [[0, 0], [1.65, 0], [1.75, 1], [2.3, 1], [2.45, 0], [2.85, 0], [2.95, 1]]);
    const u = C(c1, 230, 610, 170, 170, { cls: 'hudbtn' }); E(u, { img: 'icon_undo', x: 25, y: 25, w: 120, h: 120 });
    const hb = C(c1, 570, 610, 170, 170, { cls: 'hudbtn' }); E(hb, { img: 'icon_hint', x: 25, y: 25, w: 120, h: 120 });
    tf(u, D, [[1.2, T(0, 0, 1)], [1.35, T(0, 0, .85)], [1.5, T(0, 0, 1)]]);
    tf(hb, D, [[2.5, T(0, 0, 1)], [2.6, T(0, 0, .85)], [2.75, T(0, 0, 1)]]);
    for (const [x, ang, t] of [[230, -62, 1.35], [570, -118, 2.6]]) {
      const bm = E(c1, { cls: 'bar add', x, y: 604, w: 362, h: 12, style: { transformOrigin: '0 50%', background: `linear-gradient(90deg, #fff, ${PAL.teal})`, boxShadow: `0 0 20px ${PAL.teal}` } });
      ot(bm, D, [[t - .05, 0, `rotate(${ang}deg) scaleX(0)`], [t, 1, `rotate(${ang}deg) scaleX(0)`], [t + .3, 1, `rotate(${ang}deg) scaleX(1)`], [t + .55, 0, `rotate(${ang}deg) scaleX(1)`]]);
    }
    // rule 2: moves beyond the target cost stars
    const c2 = card(p); const [mx, my] = shrinkTo(MOVES[0], MOVES[1]);
    ot(c2, D, [[0, 0, T(0, 0, .5)], [4.4, 0, T(0, 0, .5)], [5.2, 1, T(0, 0, 1)], [8.4, 1, T(0, 0, 1)], [9.2, 0, T(mx, my, .12)]]);
    C(c2, 310, 200, 120, 120, { img: 'icon_target' });
    numSeq(c2, 450, 200, 110, D, [[0, D, '8']]);
    const stars = [220, 400, 580];
    stars.forEach(x => C(c2, x, 420, 170, 170, { img: 'icon_star_off' }));
    stars.forEach((x, i) => {
      const s = C(c2, x, 420, 170, 170, { img: 'icon_star_on' });
      if (i === 2) ot(s, D, [[0, 1, T(0, 0, 1)], [6.4, 1, T(0, 0, 1)], [6.8, 0, T(0, 60, .6)]]);
      if (i === 1) ot(s, D, [[0, 1, T(0, 0, 1)], [7.4, 1, T(0, 0, 1)], [7.8, 0, T(0, 60, .6)]]);
    });
    C(c2, 240, 630, 100, 100, { img: 'tap_ring' });
    numSeq(c2, 420, 630, 150, D, [[0, 6.2, '8'], [6.2, 7.2, '9', PAL.red], [7.2, D, '10', PAL.red]]);
  }

  // ---------------------------------------------------------------- e. Lumi gesture
  function partE(p) {
    const B = 4.5, D = B * 3;
    const h = hud(p, { pills: [{ m: 'mark_red', t: '1/2' }, { m: 'mark_yellow', t: '0/1' }, { m: 'mark_green', t: '0/1' }], moves: '3/8' });
    h.spot.classList.add('lift');
    const poses = ['lumi_point', 'lumi_offer', 'lumi_cheer'];
    const dimSt = [], idleSt = [];
    poses.forEach((pose, i) => {
      const o = i * B;
      dimSt.push([o, 0], [o + .8, .85], [o + 2.3, .85], [o + 3.1, 0]);
      idleSt.push([o + 2.9, 1], [o + 3.1, 0], [o + 4.3, 0], [o + 4.5, 1]);
      const c = card(p, false); const [sx, sy] = shrinkTo(SPOT[0], SPOT[1]);
      ot(c, D, [[o, 0, T(0, 0, .6)], [o + .8, 1, T(0, 0, 1)], [o + 2.3, 1, T(0, 0, 1)], [o + 3.1, 0, T(sx, sy, .25)]]);
      E(c, { img: 'beam_spot', cls: 'add', x: 220, y: -200, w: 360, h: 810 });
      C(c, 400, 470, 520, 520, { img: pose });
      if (i === 0) ot(ring(c, 700, 390, 120, PAL.teal, ''), D, [[o + 1.0, 0, T(0, 0, 1.6)], [o + 1.4, 1, T(0, 0, 1)]]);
      if (i === 1) ot(C(c, 400, 720, 150, 150, { img: 'tap_ring' }), D, [[o + 1.0, 0, T(0, 0, .6)], [o + 1.4, 1, T(0, 0, 1)], [o + 1.8, .6, T(0, 0, 1.2)], [o + 2.2, 1, T(0, 0, 1)]]);
      if (i === 2) {
        ot(C(c, 400, 230, 520, 520, { img: 'flare', cls: 'add' }), D, [[o + .9, 0, T(0, 0, .3)], [o + 1.3, 1, T(0, 0, 1, 25)], [o + 2.3, .7, T(0, 0, .9, 45)]]);
        [[230, 180], [400, 110], [570, 180]].forEach(([x, y], k) =>
          ot(C(c, x, y, 110, 110, { img: 'icon_star_on' }), D, [[o + 1.1 + k * .2, 0, T(0, 40, .4)], [o + 1.5 + k * .2, 1, T(0, 0, 1)]]));
      }
      // small pose in the HUD mascot spot + board echo of the gesture
      op(E(h.spot, { img: pose, x: -6, y: -6, w: 180, h: 180 }), D, [[0, 0], [o + 2.9, 0], [o + 3.1, 1], [o + 4.3, 1], [o + 4.5, 0]]);
      if (i === 0) {
        const bm = E(p, { img: 'beam_spot', cls: 'fx add', x: 200 - 150, y: 190, w: 300, h: 1060, style: { transformOrigin: '50% 0', transform: 'rotate(-13.4deg)' } });
        op(bm, D, [[0, 0], [o + 3.1, 0], [o + 3.4, .9], [o + 4.2, .9], [o + 4.5, 0]]);
        ot(ring(p, W[0], W[1], 160, PAL.teal), D, [[0, 0, T(0, 0, 1.6)], [o + 3.2, 0, T(0, 0, 1.6)], [o + 3.5, 1, T(0, 0, 1)], [o + 4.2, 1, T(0, 0, 1)], [o + 4.5, 0, T(0, 0, 1)]]);
      }
      if (i === 1) ot(C(p, W[0], W[1], 220, 220, { img: 'tap_ring', cls: 'fx' }), D,
        [[0, 0, T(0, 0, .6)], [o + 3.1, 0, T(0, 0, .6)], [o + 3.4, 1, T(0, 0, 1)], [o + 3.8, .6, T(0, 0, 1.25)], [o + 4.2, 1, T(0, 0, 1)], [o + 4.5, 0, T(0, 0, 1)]]);
      if (i === 2) ot(C(p, SPOT[0] + 40, SPOT[1], 600, 600, { img: 'flare', cls: 'fx add' }), D,
        [[0, 0, T(0, 0, .3)], [o + 3.1, 0, T(0, 0, .3)], [o + 3.4, 1, T(0, 0, 1, 25)], [o + 4.5, 0, T(0, 0, .8, 50)]]);
    });
    op(dim(p), D, dimSt);
    op(h.idle, D, idleSt);
    const cone = E(p, { img: 'beam_spot', cls: 'fx add', x: SPOT[0] - 110, y: SPOT[1] - 380, w: 220, h: 495 });
    op(cone, D, poses.flatMap((_, i) => [[i * B + 2.9, 0], [i * B + 3.1, .8], [i * B + 4.3, .8], [i * B + 4.5, 0]]));
  }

  const PARTS = { a: ['a. Energy flow', partA], b: ['b. Colour mix', partB], c: ['c. Lamp counter', partC], d: ['d. Two rules', partD], e: ['e. Lumi gesture', partE] };
  const g = document.getElementById('gallery');
  if (PARTS[PART]) document.body.classList.add('single');
  else { const t = document.createElement('h1'); t.className = 'dir-title'; t.textContent = `D  Spotlight  (${THEME})`; g.appendChild(t); }
  for (const [k, [label, fn]] of Object.entries(PARTS)) {
    if (PARTS[PART] && k !== PART) continue;
    const slot = document.createElement('div'); slot.className = 'slot';
    const h2 = document.createElement('h2'); h2.textContent = label; slot.appendChild(h2);
    const frame = document.createElement('div'); frame.className = 'frame'; frame.style.setProperty('--s', PARTS[PART] ? 1 : 0.3);
    const panel = document.createElement('div'); panel.className = 'panel';
    panel.style.backgroundImage = `url(assets/play_${THEME}.png)`;
    frame.appendChild(panel); slot.appendChild(frame); g.appendChild(slot);
    fn(panel);
  }
})();

// Direction C "Paper Pop" - five looping tutorial cues on the locked play screen.
(function () {
  const q = new URLSearchParams(location.search);
  const THEME = q.get('theme') === 'light' ? 'light' : 'dark';
  const PART = (q.get('part') || '').toLowerCase();
  const FREEZE = q.has('t') ? +q.get('t') : null;
  const W = 1080, H = 1920;
  const COLS = {
    dark: { red: '#FF4D6D', blue: '#3DA9FF', yellow: '#FFE14D', purple: '#C77DFF', green: '#3DFFA2', orange: '#FF9A3D' },
    light: { red: '#F0435F', blue: '#2F8FE8', yellow: '#EFA300', purple: '#A15BEB', green: '#13B07A', orange: '#F27E1F' }
  }[THEME];

  if (THEME === 'light') document.body.classList.add('light');
  if (PART) document.body.classList.add('single');
  const tl = document.getElementById('themeLink');
  if (tl) { const n = new URLSearchParams(q); n.set('theme', THEME === 'light' ? 'dark' : 'light'); tl.href = '?' + n.toString(); }

  // ---------- helpers ----------
  const A = (n) => 'assets/' + n;
  const AT = (n) => 'assets/' + n + '-' + THEME + '.svg'; // themed colour asset
  const POP = 'cubic-bezier(.34,1.56,.64,1)';   // 500 ms overshoot
  const BACK = 'cubic-bezier(.36,0,.66,-.56)';  // pop out (anticipate)
  const IO = 'ease-in-out', LIN = 'linear', OUT = 'ease-out', IN = 'ease-in';

  function el(parent, tag, cls, css) {
    const e = document.createElement(tag);
    if (cls) e.className = cls;
    if (css) Object.assign(e.style, css);
    parent.appendChild(e);
    return e;
  }
  function box(parent, x, y, w, h, cls) {
    return el(parent, 'div', 'abs ' + (cls || ''), { left: x + 'px', top: y + 'px', width: w + 'px', height: h + 'px' });
  }
  function img(parent, src, x, y, w, h, cls) {
    const i = el(parent, 'img', 'abs ' + (cls || ''), { left: x + 'px', top: y + 'px', width: w + 'px', height: (h || w) + 'px' });
    i.src = src; i.alt = '';
    return i;
  }
  function num(parent, txt, x, y, size, color) {
    const n = el(parent, 'div', 'num', { left: x + 'px', top: y + 'px', fontSize: size + 'px' });
    if (color) n.style.color = color;
    n.textContent = txt;
    return n;
  }
  // Timeline animation over a fixed loop. frames: [tMs, {x,y,r,s,o,c}, easingToNext]
  function anim(e, loop, frames, origin) {
    if (origin) e.style.transformOrigin = origin;
    const st = { x: 0, y: 0, r: 0, s: 1, o: 1, c: null };
    frames = frames.slice().sort((a, b) => a[0] - b[0]);
    if (frames[0][0] !== 0) frames.unshift([0, frames[0][1]]);
    const kfs = frames.map(([t, p, ez]) => {
      Object.assign(st, p);
      const k = { offset: Math.min(1, t / loop), easing: ez || LIN, opacity: st.o,
        transform: `translate(${st.x}px,${st.y}px) rotate(${st.r}deg) scale(${st.s})` };
      if (st.c !== null) k.clipPath = st.c;
      return k;
    });
    if (kfs[kfs.length - 1].offset < 1) kfs.push(Object.assign({}, kfs[kfs.length - 1], { offset: 1 }));
    e.animate(kfs, { duration: loop, iterations: Infinity });
  }
  // standard sticker pop in / hold wiggle / pop out
  function pop(e, loop, tIn, tOut, opts) {
    opts = opts || {};
    const f = [[0, { s: 0, o: 1, r: 0 }], [tIn, { s: 0 }, POP], [tIn + 500, { s: 1 }]];
    if (opts.wiggle !== false) f.push([tIn + 600, { r: 0 }, IO], [tIn + 750, { r: -6 }, IO], [tIn + 900, { r: 5 }, IO], [tIn + 1050, { r: 0 }]);
    if (tOut != null) f.push([tOut, { s: 1, r: 0 }, BACK], [tOut + 350, { s: 0 }]);
    anim(e, loop, f, opts.origin || '50% 50%');
  }
  function glow(parent, cx, cy, r, color) {
    return box(parent, cx - r, cy - r, r * 2, r * 2, 'board-glow');
  }

  // ---------- HUD (procedural stand-in, flat) ----------
  function hud(ph, cfg) {
    const refs = {};
    refs.spot = box(ph, 40, 50, 160, 160, 'lumi-spot');
    refs.spot.className = 'lumi-spot';
    refs.lumi = el(refs.spot, 'img'); refs.lumi.src = A('mascot_idle.png');
    let x = 240;
    refs.pills = (cfg.pills || [['sticker-flame', ['0/2']], ['sticker-sun', ['1/1']]]).map(([st, nums]) => {
      const p = box(ph, x, 70, 220, 110, 'hud-pill'); p.className = 'hud-pill';
      const i = el(p, 'img', 'flat', { width: '66px', height: '66px' }); i.src = AT(st);
      const s = el(p, 'span', 'stack');
      const spans = nums.map((n) => { const sp = el(s, 'span'); sp.textContent = n; return sp; });
      x += 236;
      return { p, spans };
    });
    refs.badge = img(ph, A('badge-expert.svg'), 718, 66, 96, 106, 'flat');
    refs.moves = box(ph, 836, 70, 210, 110); refs.moves.className = 'hud-pill';
    const mi = el(refs.moves, 'img', '', { width: '64px', height: '64px', filter: THEME === 'dark' ? 'brightness(0) invert(1)' : 'none' });
    mi.src = A('icon-moves.svg');
    const ms = el(refs.moves, 'span', 'stack', { width: '70px' });
    refs.moveSpans = (cfg.moves || ['14']).map((n) => { const sp = el(ms, 'span'); sp.textContent = n; return sp; });
    refs.undo = box(ph, 305, 1725, 150, 150); refs.undo.className = 'hud-btn';
    el(refs.undo, 'img').src = A('icon-undo.svg');
    refs.hint = box(ph, 625, 1725, 150, 150); refs.hint.className = 'hud-btn';
    el(refs.hint, 'img').src = A('icon-hint.svg');
    return refs;
  }
  // number stack: show spans[i] from times[i]
  function swapNums(spans, loop, times) {
    spans.forEach((sp, i) => {
      const t0 = times[i], t1 = times[i + 1];
      const f = [[0, { o: i === 0 ? 1 : 0, s: 1 }]];
      if (i > 0) f.push([t0, { o: 1, s: 0.3 }, POP], [t0 + 500, { s: 1 }]);
      if (t1 != null) f.push([t1, { o: 1 }], [t1 + 1, { o: 0 }]);
      anim(sp, loop, f, '30% 50%');
    });
  }
  function bounce(e, loop, ts, origin) {
    const f = [[0, { s: 1 }]];
    ts.forEach((t) => f.push([t, { s: 1 }, POP], [t + 250, { s: 1.18 }, IO], [t + 500, { s: 1 }]));
    anim(e, loop, f, origin || '50% 50%');
  }
  function callout(ph, bubble, tip, loop, tIn, tOut) {
    const c = box(ph, 0, 0, W, H);
    img(c, A(bubble), 0, 0, W, H, 'sticker');
    const f = [[0, { s: 0 }], [tIn, { s: 0, r: 0 }, POP], [tIn + 500, { s: 1 }],
      [tIn + 1500, { r: 0 }, IO], [tIn + 1700, { r: -1.2 }, IO], [tIn + 1900, { r: 0.8 }, IO], [tIn + 2100, { r: 0 }],
      [tOut, { s: 1 }, BACK], [tOut + 350, { s: 0 }]];
    anim(c, loop, f, tip[0] + 'px ' + tip[1] + 'px');
    return c;
  }
  function boardGlow(ph, cx, cy, r, color, loop, tOn, tOff) {
    const g = box(ph, cx - r, cy - r, r * 2, r * 2, 'board-glow');
    g.style.background = `radial-gradient(circle, ${color}cc 0%, ${color}66 35%, transparent 70%)`;
    anim(g, loop, [[0, { o: 0, s: 0.4 }], [tOn, { o: 0, s: 0.4 }, POP], [tOn + 500, { o: 1, s: 1 }, IO],
      [tOn + 900, { s: 0.85 }, IO], [tOn + 1300, { s: 1 }], [tOff, { o: 1 }, IN], [tOff + 300, { o: 0 }]]);
    return g;
  }

  // ---------- parts ----------
  const PARTS = {
    a: { label: 'a. Energy flow', sub: 'Callout on the source: source sticker sends paper current along the wire, the lamp pops lit. Ring hops from source to lamp on the board.' },
    b: { label: 'b. Colour mix', sub: 'Flame + drop slide together into one merged sticker; the matching lamp lights, the flame lamp shakes "no".' },
    c: { label: 'c. Lamp counter', sub: 'Callout hangs from the lamp bar: each lit lamp bumps the counter 0/2, 1/2, 2/2 in sync with the HUD pill.' },
    d: { label: 'd. Two rules', sub: '1/2 Undo or hint tears the EXPERT rosette off. 2/2 Moves past the flag number peel stars away.' },
    e: { label: 'e. Lumi gesture', sub: 'Lumi as a paper puppet on a stick hops out of its HUD spot: look here, your turn (tap), well done (star burst).' }
  };

  function buildA(ph) {
    const L = 5000;
    hud(ph, {});
    boardGlow(ph, 441, 1236, 150, COLS.red, L, 1800, 4300);
    const r1 = img(ph, A('scribble-ring.svg'), 354 - 95, 894 - 95, 190);
    pop(r1, L, 200, 1700, { wiggle: false });
    const r2 = img(ph, A('scribble-ring.svg'), 441 - 110, 1236 - 110, 220);
    pop(r2, L, 1800, 4300);
    const c = callout(ph, 'bubble-a.svg', [354, 860], L, 0, 4300);
    const src = box(c, 170, 420, 230, 230);
    img(src, AT('sticker-flame'), 0, 0, 230, 230, 'sticker');
    img(src, A('icon-bolt.svg'), 50, 60, 130, 130);
    pop(src, L, 200, null);
    img(c, A('wire-paper.svg'), 395, 505, 330, 62);
    const lit = img(c, AT('wire-red'), 395, 505, 330, 62);
    anim(lit, L, [[0, { c: 'inset(0px 100% 0px 0px)' }], [900, { c: 'inset(0px 100% 0px 0px)' }], [1700, { c: 'inset(0px 0% 0px 0px)' }]]);
    img(c, A('lamp-off.svg'), 720, 425, 210, 210);
    const on = img(c, AT('lamp-on-red'), 720, 425, 210, 210);
    anim(on, L, [[0, { o: 0, s: 0.3 }], [1700, { o: 0, s: 0.3 }], [1701, { o: 1 }, POP], [2200, { s: 1 }], [2400, { s: 1 }, IO], [2650, { s: 1.12 }, IO], [2900, { s: 1 }]]);
  }

  function buildB(ph) {
    const L = 6000;
    const h = hud(ph, { pills: [['sticker-mix-purple', ['0/1', '1/1']], ['sticker-flame', ['0/1']]] });
    swapNums(h.pills[0].spans, L, [0, 2500]);
    bounce(h.pills[0].p, L, [2500]);
    boardGlow(ph, 441, 1236, 150, COLS.purple, L, 2400, 5400);
    const ring = img(ph, A('scribble-ring.svg'), 441 - 105, 1236 - 105, 210);
    pop(ring, L, 100, 5400);
    const c = callout(ph, 'bubble-b.svg', [441, 1280], L, 0, 5400);
    const fl = img(c, AT('sticker-flame'), 170, 1350, 150, 150, 'sticker');
    const dr = img(c, AT('sticker-drop'), 170, 1520, 150, 150, 'sticker');
    // pop in, then slide together and vanish into the merged sticker
    anim(fl, L, [[0, { s: 0 }], [250, { s: 0 }, POP], [750, { s: 1 }], [900, { x: 0, y: 0 }, IO], [1400, { x: 175, y: 75, s: 0.75, r: 20 }], [1450, { o: 0 }]]);
    anim(dr, L, [[0, { s: 0 }], [350, { s: 0 }, POP], [850, { s: 1 }], [900, { x: 0, y: 0 }, IO], [1400, { x: 175, y: -95, s: 0.75, r: -20 }], [1450, { o: 0 }]]);
    const mx = img(c, AT('sticker-mix-purple'), 330, 1405, 200, 200, 'sticker');
    pop(mx, L, 1350, null);
    // fork of two wires
    [[-20, 1452, 'top'], [22, 1572, 'bot']].forEach(([rot, cy]) => {
      const w = box(c, 545, cy - 22, 190, 44);
      w.style.transform = `rotate(${rot}deg)`;
      img(w, A('wire-paper.svg'), 0, 0, 190, 44);
      const l = img(w, AT('wire-purple'), 0, 0, 190, 44);
      anim(l, L, [[0, { c: 'inset(0px 100% 0px 0px)' }], [1800, { c: 'inset(0px 100% 0px 0px)' }], [2400, { c: 'inset(0px 0% 0px 0px)' }]]);
    });
    img(c, A('lamp-off.svg'), 715, 1345, 160, 160);
    const on = img(c, AT('lamp-on-purple'), 715, 1345, 160, 160);
    anim(on, L, [[0, { o: 0, s: 0.3 }], [2400, { o: 0, s: 0.3 }], [2401, { o: 1 }, POP], [2900, { s: 1 }]]);
    img(c, AT('sticker-mix-purple'), 825, 1450, 66, 66, 'flat');
    const redLamp = box(c, 715, 1515, 160, 160);
    img(redLamp, A('lamp-off.svg'), 0, 0, 160, 160);
    anim(redLamp, L, [[0, { r: 0 }], [3400, { r: 0 }, IO], [3500, { r: -10 }, IO], [3600, { r: 9 }, IO], [3700, { r: -7 }, IO], [3800, { r: 5 }, IO], [3900, { r: 0 }]]);
    img(c, AT('sticker-flame'), 825, 1615, 66, 66, 'flat');
    const x = img(c, A('icon-x.svg'), 735, 1535, 120, 120);
    pop(x, L, 2900, null, { wiggle: false });
    const tick = img(c, A('icon-tick.svg'), 835, 1335, 80, 80);
    pop(tick, L, 2700, null);
  }

  function buildC(ph) {
    const L = 6000;
    const h = hud(ph, { pills: [['sticker-flame', ['0/2', '1/2', '2/2']], ['sticker-sun', ['1/1']]] });
    swapNums(h.pills[0].spans, L, [0, 1200, 2600]);
    bounce(h.pills[0].p, L, [1200, 2600]);
    const c = callout(ph, 'bubble-c.svg', [355, 196], L, 0, 5400);
    [[170, 1100], [400, 2500]].forEach(([x, t]) => {
      img(c, A('lamp-off.svg'), x, 410, 200, 200);
      const on = img(c, AT('lamp-on-red'), x, 410, 200, 200);
      anim(on, L, [[0, { o: 0, s: 0.3 }], [t, { o: 0, s: 0.3 }], [t + 1, { o: 1 }, POP], [t + 500, { s: 1 }]]);
      img(c, AT('sticker-flame'), x + 136, 548, 70, 70, 'flat');
    });
    const ns = ['0/2', '1/2', '2/2'].map((t) => num(c, t, 650, 445, 120));
    swapNums(ns, L, [0, 1200, 2600]);
    const tick = img(c, A('icon-tick.svg'), 820, 560, 110, 110);
    pop(tick, L, 3000, null);
  }

  function buildD(ph) {
    const L = 10000;
    const h = hud(ph, { moves: ['14', '15', '16', '17'] });
    swapNums(h.moveSpans, L, [0, 6300, 7100, 8100]);
    bounce(h.moves, L, [6300, 7100, 8100]);
    // HUD badge tears off in rule 1, returns at loop start
    anim(h.badge, L, [[0, { o: 1, x: 0, y: 0, r: 0 }], [2300, { o: 1, x: 0, y: 0, r: 0 }, IN], [3100, { y: 220, x: -30, r: -50, o: 0 }]]);
    bounce(h.undo, L, [800]);
    bounce(h.hint, L, [1450]);

    // rule 1 (1/2)
    const c1 = callout(ph, 'bubble-d1.svg', [380, 1712], L, 0, 4400);
    num(c1, '1/2', 170, 1318, 46, '#8A7F6E');
    const u = img(c1, A('icon-undo.svg'), 175, 1390, 150, 150, 'sticker');
    const hi = img(c1, A('icon-hint.svg'), 345, 1390, 150, 150, 'sticker');
    bounce(u, L, [800]); bounce(hi, L, [1450]);
    const ar = img(c1, A('icon-arrow.svg'), 500, 1400, 130, 130);
    ar.style.transform = 'rotate(45deg)';
    const bd = box(c1, 650, 1325, 240, 264);
    img(bd, A('badge-expert.svg'), 0, 0, 240, 264, 'sticker');
    anim(bd, L, [[0, { o: 1, y: 0, r: 0 }], [2300, { y: 0, r: 0 }, IO], [2450, { y: -30, r: 8 }, IN], [3200, { y: 340, r: 70, o: 0 }]], '50% 10%');
    const x = img(c1, A('icon-x.svg'), 680, 1370, 180, 180);
    anim(x, L, [[0, { s: 0, o: 1 }], [1900, { s: 0 }, POP], [2400, { s: 1 }], [2450, { o: 1 }, IN], [3200, { o: 0, y: 340 }]]);
    const hand = img(c1, A('icon-tap-hand.svg'), 185, 1452, 140, 140);
    anim(hand, L, [[0, { s: 0, x: 0 }], [450, { s: 0 }, POP], [750, { s: 1 }], [800, { s: 1 }, IO], [900, { s: 0.85 }, IO], [1000, { s: 1 }],
      [1100, { x: 0 }, IO], [1350, { x: 170 }], [1400, { s: 1 }, IO], [1500, { s: 0.85 }, IO], [1600, { s: 1 }], [1900, { s: 1 }, BACK], [2200, { s: 0 }]], '50% 5%');

    // rule 2 (2/2)
    const c2 = callout(ph, 'bubble-d2.svg', [930, 212], L, 5000, 9400);
    num(c2, '2/2', 190, 348, 46, '#8A7F6E');
    img(c2, A('icon-flag.svg'), 200, 400, 120, 120, 'flat');
    num(c2, '15', 330, 410, 104);
    img(c2, A('icon-moves.svg'), 200, 560, 120, 120, 'flat');
    const cnt = ['14', '15', '16', '17'].map((t) => num(c2, t, 330, 570, 104));
    swapNums(cnt, L, [0, 6300, 7100, 8100]);
    [[560, null], [690, 8300], [820, 7300]].forEach(([x, tFall]) => {
      img(c2, A('star-empty.svg'), x, 500, 120, 120);
      const s = img(c2, A('star-full.svg'), x, 500, 120, 120, 'sticker');
      if (tFall) anim(s, L, [[0, { o: 1, y: 0, r: 0, x: 0 }], [tFall, { y: 0, r: 0 }, IO], [tFall + 150, { y: -40, r: -15 }, IN], [tFall + 800, { y: 300, x: 40, r: 120, o: 0 }]]);
    });
  }

  function buildE(ph) {
    const L = 9000;
    const h = hud(ph, {});
    anim(h.lumi, L, [[0, { o: 1 }], [200, { o: 1 }], [500, { o: 0.15 }], [8700, { o: 0.15 }], [9000, { o: 1 }]]);
    const tx = 441, ty = 1236;
    // look here
    const ring = img(ph, A('scribble-ring.svg'), tx - 105, ty - 105, 210);
    pop(ring, L, 1300, 2600);
    const ar = box(ph, 300, 1040, 150, 150);
    img(ar, A('icon-arrow.svg'), 0, 0, 150, 150);
    ar.style.transform = 'rotate(80deg)';
    const arInner = ar.firstChild;
    pop(arInner, L, 1100, 2600);
    // your turn
    const hand = img(ph, A('icon-tap-hand.svg'), tx - 75, ty - 9, 150, 150);
    const hf = [[0, { s: 0 }], [3400, { s: 0 }, POP], [3900, { s: 1 }]];
    [4100, 4500, 4900].forEach((t) => hf.push([t, { s: 1 }, IO], [t + 120, { s: 0.82 }, IO], [t + 260, { s: 1 }]));
    hf.push([5500, { s: 1 }, BACK], [5800, { s: 0 }]);
    anim(hand, L, hf, '50% 6%');
    [4100, 4500, 4900].forEach((t) => {
      const rp = box(ph, tx - 70, ty - 70, 140, 140);
      Object.assign(rp.style, { borderRadius: '50%', border: '8px solid #fff' });
      anim(rp, L, [[0, { o: 0, s: 0.5 }], [t + 100, { o: 0, s: 0.5 }], [t + 101, { o: 0.9 }, OUT], [t + 600, { o: 0, s: 1.6 }]]);
    });
    // well done
    boardGlow(ph, tx, ty, 150, COLS.red, L, 6200, 8300);
    const cx = 240, cy = 1110;
    [[-260, -220, 'star-full.svg', 110], [-40, -330, 'confetti-0.svg', 70], [220, -260, 'star-full.svg', 90],
      [300, -30, 'confetti-1.svg', 70], [-300, 40, 'confetti-2.svg', 70], [120, -420, 'star-full.svg', 80]].forEach(([dx, dy, a, sz], i) => {
      const p = img(ph, A(a), cx - sz / 2, cy - sz / 2, sz, sz, 'sticker');
      anim(p, L, [[0, { s: 0, o: 1, x: 0, y: 0, r: 0 }], [6500, { s: 0, x: 0, y: 0 }, POP], [7000, { s: 1, x: dx * 0.8, y: dy * 0.8, r: 40 * (i % 2 ? 1 : -1) }, OUT],
        [7800, { x: dx, y: dy + 60, r: 90 * (i % 2 ? 1 : -1) }, IN], [8200, { o: 0, y: dy + 160 }]]);
    });
    // the puppet
    const pup = box(ph, 130, 1000, 220, 440);
    const tilt = box(pup, 0, 0, 220, 440);
    img(tilt, A('puppet-stick.svg'), 60, 190, 100, 210);
    const idle = img(tilt, A('mascot_idle.png'), 0, 0, 220, 220, 'mascot-cut');
    const win = img(tilt, A('mascot_win.png'), 0, 0, 220, 220, 'mascot-cut');
    anim(win, L, [[0, { o: 0 }], [6000, { o: 0 }], [6150, { o: 1 }], [8300, { o: 1 }], [8450, { o: 0 }]]);
    anim(idle, L, [[0, { o: 1 }], [6000, { o: 1 }], [6150, { o: 0 }], [8300, { o: 0 }], [8450, { o: 1 }]]);
    const home = { x: -120, y: -980, s: 0.45 };
    anim(pup, L, [[0, Object.assign({ o: 0 }, home)], [100, { o: 1 }, OUT], [500, { x: -60, y: -620, s: 0.75 }, IN], [900, { x: 0, y: 0, s: 1 }, IO],
      [1000, { y: 0 }, OUT], [1150, { y: -50 }, IN], [1300, { y: 0 }],
      [3000, { y: 0 }, OUT], [3200, { y: -70 }, IN], [3400, { y: 0 }],
      [6000, { y: 0 }, OUT], [6450, { y: -220 }, IN], [6900, { y: 0 }, OUT], [7050, { y: -40 }, IN], [7200, { y: 0 }],
      [8300, { x: 0, y: 0, s: 1, o: 1 }, OUT], [8650, { x: -60, y: -620, s: 0.75 }, IN], [8950, Object.assign({ o: 0 }, home)]], '50% 100%');
    anim(tilt, L, [[0, { r: 0 }], [1000, { r: 0 }, POP], [1500, { r: 14 }], [2600, { r: 14 }, IO], [2900, { r: 0 }],
      [3200, { r: 0 }, POP], [3700, { r: -8 }], [5600, { r: -8 }, IO], [5900, { r: 0 }],
      [6000, { r: 0 }, IO], [6900, { r: 360 }], [6901, { r: 0 }], [7300, { r: 0 }, IO], [7450, { r: -6 }, IO], [7600, { r: 6 }, IO], [7750, { r: 0 }]], '50% 25%');
  }

  const BUILD = { a: buildA, b: buildB, c: buildC, d: buildD, e: buildE };

  // ---------- layout ----------
  const stage = document.getElementById('stage');
  const list = PART && BUILD[PART] ? [PART] : ['a', 'b', 'c', 'd', 'e'];
  let scale = 1;
  if (!PART) {
    const avail = Math.max(900, window.innerWidth - 56 - 4 * 24);
    scale = Math.min(0.3, avail / 5 / W);
  }
  list.forEach((k) => {
    const slot = el(stage, 'div', 'slot');
    el(slot, 'div', 'label').textContent = PARTS[k].label;
    const frame = el(slot, 'div', 'frame', { width: W * scale + 'px', height: H * scale + 'px' });
    const ph = el(frame, 'div', 'phone');
    ph.style.transform = `scale(${scale})`;
    const bg = el(ph, 'img', 'bg'); bg.src = A('play_' + THEME + '.png'); bg.alt = '';
    BUILD[k](ph);
    el(slot, 'div', 'sub', { width: W * scale + 'px' }).textContent = PARTS[k].sub;
  });

  if (FREEZE != null) document.getAnimations().forEach((a) => { a.pause(); a.currentTime = FREEZE; });
})();

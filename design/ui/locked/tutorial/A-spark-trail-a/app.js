// Direction A "Spark Trail" - procedural mockup. All timings in ms, all beats 250 ms ease-out.
(function () {
  const Q = new URLSearchParams(location.search);
  const LIGHT = Q.get('theme') === 'light';
  const SOLO = Q.get('part');
  const FREEZE = Q.has('t') ? +Q.get('t') : null;
  const NS = 'http://www.w3.org/2000/svg';
  const A = 'assets/';

  const C = LIGHT
    ? { red: '#F0435F', blue: '#2F8FE8', yellow: '#EFA300', purple: '#A15BEB', green: '#13B07A', orange: '#FF9A3D',
        teal: '#1E9AAA', panel: 'rgba(255,255,255,.88)', stroke: '#c8cde0', text: '#1b2238', sub: '#5b6380',
        lampOff: '#e4e7f0', glow: .55, dim: 'rgba(255,255,255,.35)' }
    : { red: '#FF4D6D', blue: '#3DA9FF', yellow: '#FFE14D', purple: '#C77DFF', green: '#3DFFA2', orange: '#FF9A3D',
        teal: '#46B8C6', panel: 'rgba(14,20,34,.88)', stroke: '#2a3550', text: '#ffffff', sub: '#9aa4bf',
        lampOff: '#151b2a', glow: 1, dim: 'rgba(0,0,0,.4)' };

  if (LIGHT) document.body.classList.add('light');
  const tl = document.getElementById('themeLink');
  tl.textContent = LIGHT ? 'dark theme' : 'light theme';
  tl.href = LIGHT ? '?' : '?theme=light';

  // ---------- helpers ----------
  const clamp = (v) => Math.max(0, Math.min(1, v));
  const S = (t, a, b) => clamp((t - a) / (b - a));
  const eo = (p) => 1 - Math.pow(1 - p, 3);              // ease-out cubic
  const E = (t, a, b) => eo(S(t, a, b));
  const bump = (p) => Math.sin(Math.PI * clamp(p));      // 0 -> 1 -> 0

  function el(parent, tag, attrs) {
    const e = document.createElementNS(NS, tag);
    for (const k in attrs) e.setAttribute(k, attrs[k]);
    if (parent) parent.appendChild(e);
    return e;
  }
  function img(parent, file, x, y, w, h, extra) {
    return el(parent, 'image', Object.assign({ href: A + file, x, y, width: w, height: h }, extra || {}));
  }
  function txt(parent, x, y, s, size, fill, weight) {
    const t = el(parent, 'text', { x, y, 'font-size': size, fill, 'font-weight': weight || 800,
      'text-anchor': 'middle', 'font-family': 'Inter, Segoe UI, system-ui, sans-serif' });
    t.textContent = s;
    return t;
  }
  const show = (e, on) => e.setAttribute('opacity', on ? 1 : 0);

  // ---------- panel ----------
  function makePanel(label) {
    const cell = document.createElement('div');
    cell.className = 'cell';
    cell.innerHTML = '<div class="label">' + label + '</div><div class="frame"><div class="phone"><img class="bg" src="' +
      A + (LIGHT ? 'play_light.png' : 'play_dark.png') + '"></div></div>';
    document.getElementById('grid').appendChild(cell);
    const phone = cell.querySelector('.phone');
    const svg = el(phone, 'svg', { width: 1080, height: 1920, viewBox: '0 0 1080 1920' });
    const defs = el(svg, 'defs', {});
    const f = el(defs, 'filter', { id: 'glow', x: '-50%', y: '-50%', width: '200%', height: '200%' });
    el(f, 'feGaussianBlur', { stdDeviation: 10 });
    const f2 = el(defs, 'filter', { id: 'soft', x: '-50%', y: '-50%', width: '200%', height: '200%' });
    el(f2, 'feGaussianBlur', { stdDeviation: 4 });
    const f3 = el(defs, 'filter', { id: 'grey' });
    el(f3, 'feColorMatrix', { type: 'saturate', values: 0 });
    return { cell, phone, svg, frame: cell.querySelector('.frame') };
  }

  // HUD: Lumi spot, lamp bar chips, moves box, bottom buttons. Flat, no glow.
  function hud(svg, o) {
    const g = el(svg, 'g', {});
    if (o.lumi !== false) {
      el(g, 'rect', { x: 36, y: 56, width: 170, height: 170, rx: 40, fill: C.panel, stroke: C.stroke, 'stroke-width': 3 });
      img(g, 'mascot_idle.png', 46, 66, 150, 150);
    }
    // lamp bar
    const chips = {};
    const n = o.chips.length, cw = 200, x0 = 540 - (n * cw) / 2;
    el(g, 'rect', { x: x0 - 16, y: 70, width: n * cw + 32, height: 120, rx: 60, fill: C.panel, stroke: C.stroke, 'stroke-width': 3 });
    o.chips.forEach((c, i) => {
      const cx = x0 + i * cw + 60, cy = 130;
      const cg = el(g, 'g', {});
      const ring = el(cg, 'circle', { cx, cy, r: 40, fill: 'none', stroke: C[c.col], 'stroke-width': 6, opacity: 0 });
      el(cg, 'circle', { cx, cy, r: 34, fill: C[c.col] });
      marks(cg, cx, cy, c.marks, 30);
      const t = txt(cg, cx + 92, cy + 17, c.text, 48, C.text);
      chips[c.col] = { g: cg, t, cx, cy, ring };
    });
    // moves box
    let moves = null;
    if (o.moves) {
      el(g, 'rect', { x: 836, y: 56, width: 208, height: 170, rx: 40, fill: C.panel, stroke: C.stroke, 'stroke-width': 3 });
      const num = txt(g, 940, 150, o.moves[0], 84, C.text);
      const fl = el(g, 'g', {});
      el(fl, 'circle', { cx: 912, cy: 194, r: 20, fill: C.teal });
      img(fl, 'icon_flag.svg', 898, 180, 28, 28);
      const tg = txt(g, 966, 208, o.moves[1], 40, C.sub);
      moves = { num, tg, fl };
    }
    // bottom buttons
    const btn = {};
    [['undo', 400, 'icon_undo.svg'], ['hint', 680, 'icon_hint.svg']].forEach(([k, x, f]) => {
      const bg = el(g, 'g', {});
      el(bg, 'circle', { cx: x, cy: 1780, r: 80, fill: C.teal });
      img(bg, f, x - 44, 1736, 88, 88);
      btn[k] = { g: bg, x, y: 1780 };
    });
    return { chips, moves, btn };
  }

  function marks(parent, cx, cy, list, size) {
    const w = size, gap = 4, tot = list.length * w + (list.length - 1) * gap;
    list.forEach((m, i) => img(parent, 'mark_' + m + '.svg', cx - tot / 2 + i * (w + gap), cy - w / 2, w, w));
  }

  // source / lamp node on the board, glowing round, with shape mark(s)
  function node(svg, x, y, col, mk, kind) {
    const g = el(svg, 'g', {});
    const inner = el(g, 'g', {});
    const halo = el(inner, 'circle', { cx: x, cy: y, r: 64, fill: C[col], filter: 'url(#glow)', opacity: kind === 'source' ? .8 * C.glow : 0 });
    const body = el(inner, 'circle', { cx: x, cy: y, r: 44, fill: kind === 'source' ? C[col] : C.lampOff, stroke: C[col], 'stroke-width': 10 });
    if (kind === 'source') el(inner, 'circle', { cx: x, cy: y, r: 54, fill: 'none', stroke: '#fff', 'stroke-width': 3, opacity: .6 });
    marks(inner, x, y, mk, mk.length > 1 ? 32 : 40);
    return {
      x, y, g,
      set(lit, scale, dx) {
        if (kind === 'lamp') {
          body.setAttribute('fill', lit ? C[col] : C.lampOff);
          halo.setAttribute('opacity', lit * C.glow);
        }
        const s = scale || 1;
        inner.setAttribute('transform', `translate(${x + (dx || 0)} ${y}) scale(${s}) translate(${-x} ${-y})`);
      }
    };
  }

  // comet: lights the wire behind it, head + particle trail
  function comet(svg, d, col) {
    const g = el(svg, 'g', {});
    const wireGlow = el(g, 'path', { d, fill: 'none', stroke: C[col], 'stroke-width': 30, 'stroke-linecap': 'round', 'stroke-linejoin': 'round', filter: 'url(#glow)', opacity: .7 * C.glow });
    const wire = el(g, 'path', { d, fill: 'none', stroke: C[col], 'stroke-width': 14, 'stroke-linecap': 'round', 'stroke-linejoin': 'round' });
    const core = el(g, 'path', { d, fill: 'none', stroke: '#fff', 'stroke-width': 4, 'stroke-linecap': 'round', 'stroke-linejoin': 'round', opacity: .8 });
    const len = wire.getTotalLength();
    [wireGlow, wire, core].forEach((p) => p.setAttribute('stroke-dasharray', len + ' ' + len));
    const trail = [];
    for (let i = 0; i < 9; i++) trail.push(el(g, 'circle', { r: 16 - i * 1.4, fill: i % 2 ? '#fff' : C[col], opacity: 0 }));
    const headHalo = el(g, 'circle', { r: 46, fill: C[col], filter: 'url(#glow)', opacity: 0 });
    const head = img(g, 'comet_head.svg', -50, -50, 100, 100, { opacity: 0 });
    return {
      g, len,
      update(p, fade) {
        const vis = p > 0;
        const off = len * (1 - clamp(p));
        [wireGlow, wire, core].forEach((q) => q.setAttribute('stroke-dashoffset', off));
        g.setAttribute('opacity', vis ? (fade == null ? 1 : fade) : 0);
        const moving = p > 0 && p < 1;
        const pt = wire.getPointAtLength(len * clamp(p));
        head.setAttribute('transform', `translate(${pt.x} ${pt.y})`);
        headHalo.setAttribute('cx', pt.x); headHalo.setAttribute('cy', pt.y);
        head.setAttribute('opacity', moving ? 1 : 0);
        headHalo.setAttribute('opacity', moving ? C.glow : 0);
        trail.forEach((c, i) => {
          const l = len * clamp(p) - (i + 1) * 22;
          const q = wire.getPointAtLength(Math.max(0, l));
          const jitter = Math.sin((p * 40 + i) * 2.1) * 6;
          c.setAttribute('cx', q.x + jitter); c.setAttribute('cy', q.y - jitter);
          c.setAttribute('opacity', moving && l > 0 ? (1 - i / 9) : 0);
        });
      }
    };
  }

  // burst: ring + radiating glints + dots, driven by p 0..1 (eased inside)
  function burst(svg, x, y, col, size) {
    const s = size || 1;
    const g = el(svg, 'g', { opacity: 0 });
    const halo = el(g, 'circle', { cx: x, cy: y, r: 90 * s, fill: C[col], filter: 'url(#glow)' });
    const ring = img(g, 'burst_ring.svg', -100, -100, 200, 200);
    const gl = [];
    for (let i = 0; i < 8; i++) gl.push(img(g, i % 2 ? 'spark_glint.svg' : 'comet_head.svg', -18, -18, 36, 36));
    return {
      update(p) {
        if (p <= 0 || p >= 1) { g.setAttribute('opacity', 0); return; }
        const e = eo(p);
        g.setAttribute('opacity', 1 - p * p);
        halo.setAttribute('opacity', (1 - e) * C.glow);
        ring.setAttribute('transform', `translate(${x} ${y}) scale(${(0.4 + e * 1.1) * s})`);
        gl.forEach((q, i) => {
          const a = (i / 8) * Math.PI * 2 + 0.3;
          const r = (30 + e * 150) * s;
          q.setAttribute('transform', `translate(${x + Math.cos(a) * r} ${y + Math.sin(a) * r}) rotate(${e * 90}) scale(${1.4 - e})`);
        });
      }
    };
  }

  // flyer: a small comet on a curve from (x0,y0) to (x1,y1)
  function flyer(svg, x0, y0, x1, y1, cx, cy, col) {
    const d = `M${x0} ${y0} Q${cx} ${cy} ${x1} ${y1}`;
    const g = el(svg, 'g', {});
    const pth = el(g, 'path', { d, fill: 'none', stroke: 'none' });
    const len = pth.getTotalLength();
    const trail = [];
    for (let i = 0; i < 7; i++) trail.push(el(g, 'circle', { r: 13 - i * 1.5, fill: i % 2 ? '#fff' : C[col] }));
    const halo = el(g, 'circle', { r: 40, fill: C[col], filter: 'url(#glow)' });
    const head = img(g, 'comet_head.svg', -40, -40, 80, 80);
    return {
      update(p) {
        const moving = p > 0 && p < 1;
        g.setAttribute('opacity', moving ? 1 : 0);
        if (!moving) return;
        const pt = pth.getPointAtLength(len * p);
        head.setAttribute('transform', `translate(${pt.x} ${pt.y})`);
        halo.setAttribute('cx', pt.x); halo.setAttribute('cy', pt.y); halo.setAttribute('opacity', C.glow);
        trail.forEach((c, i) => {
          const q = pth.getPointAtLength(Math.max(0, len * p - (i + 1) * 20));
          c.setAttribute('cx', q.x); c.setAttribute('cy', q.y); c.setAttribute('opacity', 1 - i / 7);
        });
      }
    };
  }

  // ambient glints (ornament): twinkle on a fixed spot
  function glint(svg, x, y, size, phase) {
    const g = img(svg, 'spark_glint.svg', -size / 2, -size / 2, size, size);
    return {
      update(t, on) {
        const k = ((t + phase) % 900) / 900;
        const s = on ? bump(k * 1.6) : 0;
        g.setAttribute('transform', `translate(${x} ${y}) rotate(${k * 45}) scale(${s})`);
      }
    };
  }

  // ---------- parts ----------
  const parts = {};

  // a. Energy flow
  parts.a = function () {
    const P = makePanel('a. Energy flow');
    const H = hud(P.svg, { chips: [{ col: 'red', marks: ['triangle'], text: '0/1' }] });
    const cm = comet(P.svg, 'M358 895 L422 895 L483 962 L509 1014 L428 1091 L440 1221', 'red');
    const src = node(P.svg, 358, 895, 'red', ['triangle'], 'source');
    const lamp = node(P.svg, 440, 1233, 'red', ['triangle'], 'lamp');
    const bs = burst(P.svg, 440, 1233, 'red', 1.2);
    const gls = [glint(P.svg, 400, 1180, 40, 0), glint(P.svg, 500, 1270, 30, 300), glint(P.svg, 390, 1290, 26, 600)];
    const T = 2400;
    return { P, T, update(t) {
      src.set(1, 1 + 0.22 * bump(S(t, 0, 250)));
      const fade = 1 - S(t, 2150, 2400);
      cm.update(E(t, 250, 1000), fade);
      const lit = t >= 1000 ? fade : 0;
      lamp.set(lit, 1 + 0.25 * bump(S(t, 1000, 1250)));
      bs.update(S(t, 1000, 1250));
      gls.forEach((g) => g.update(t, t > 1150 && t < 2150));
      const ch = H.chips.red;
      ch.t.textContent = t >= 1250 && t < 2400 ? '1/1' : '0/1';
      ch.g.setAttribute('transform', `translate(${ch.cx} ${ch.cy}) scale(${1 + 0.18 * bump(S(t, 1250, 1500))}) translate(${-ch.cx} ${-ch.cy})`);
    } };
  };

  // b. Colour mix
  parts.b = function () {
    const P = makePanel('b. Colour mix');
    const H = hud(P.svg, { chips: [{ col: 'purple', marks: ['triangle', 'square'], text: '0/1' }, { col: 'red', marks: ['triangle'], text: '0/1' }] });
    const cR = comet(P.svg, 'M300 840 L380 900 L470 1010', 'red');
    const cB = comet(P.svg, 'M640 880 L560 940 L470 1010', 'blue');
    const cP = comet(P.svg, 'M470 1010 L470 1228', 'purple');
    const cX = comet(P.svg, 'M470 1010 L600 1100 L708 1180', 'purple');
    const sR = node(P.svg, 300, 840, 'red', ['triangle'], 'source');
    const sB = node(P.svg, 640, 880, 'blue', ['square'], 'source');
    const lP = node(P.svg, 470, 1240, 'purple', ['triangle', 'square'], 'lamp');
    const lR = node(P.svg, 720, 1190, 'red', ['triangle'], 'lamp');
    // merge marker at the junction
    const J = el(P.svg, 'g', {});
    el(J, 'circle', { cx: 470, cy: 1010, r: 70, fill: C.purple, filter: 'url(#glow)', opacity: C.glow });
    el(J, 'circle', { cx: 470, cy: 1010, r: 40, fill: C.purple, stroke: '#fff', 'stroke-width': 4 });
    marks(J, 470, 1010, ['triangle', 'square'], 30);
    const mT = img(P.svg, 'mark_triangle.svg', -22, -22, 44, 44);
    const mS = img(P.svg, 'mark_square.svg', -22, -22, 44, 44);
    const bJ = burst(P.svg, 470, 1010, 'purple', 0.8);
    const bP = burst(P.svg, 470, 1240, 'purple', 1.2);
    const puff = img(P.svg, 'puff.svg', -60, -50, 120, 100);
    const T = 2700;
    return { P, T, update(t) {
      const fade = 1 - S(t, 2400, 2700);
      sR.set(1, 1 + 0.22 * bump(S(t, 0, 250)));
      sB.set(1, 1 + 0.22 * bump(S(t, 0, 250)));
      cR.update(E(t, 250, 750), fade);
      cB.update(E(t, 250, 750), fade);
      // marks ride the comets into the junction, then join
      const pm = E(t, 250, 750);
      const vis = t > 250 && t < 800;
      mT.setAttribute('transform', `translate(${300 + (450 - 300) * pm} ${780 + (950 - 780) * pm})`);
      mS.setAttribute('transform', `translate(${640 + (490 - 640) * pm} ${820 + (950 - 820) * pm})`);
      show(mT, vis); show(mS, vis);
      const js = t < 750 ? 0 : 0.3 + 0.7 * E(t, 750, 1000);
      J.setAttribute('transform', `translate(470 1010) scale(${js}) translate(-470 -1010)`);
      J.setAttribute('opacity', fade);
      bJ.update(S(t, 750, 1000));
      cP.update(E(t, 1000, 1250), fade);
      cX.update(E(t, 1000, 1250), fade);
      lP.set(t >= 1250 ? fade : 0, 1 + 0.25 * bump(S(t, 1250, 1500)));
      bP.update(S(t, 1250, 1500));
      // wrong colour lamp: shake + grey puff, stays dark
      const sh = t > 1250 && t < 1600 ? Math.sin((t - 1250) / 18) * 14 * (1 - S(t, 1250, 1600)) : 0;
      lR.set(0, 1, sh);
      const pp = S(t, 1250, 1650);
      puff.setAttribute('transform', `translate(${720} ${1190 - 60 - 60 * eo(pp)}) scale(${0.5 + 0.6 * eo(pp)})`);
      puff.setAttribute('opacity', pp > 0 && pp < 1 ? (1 - pp) * 0.9 : 0);
      const ch = H.chips.purple;
      ch.t.textContent = t >= 1500 && t < 2700 ? '1/1' : '0/1';
      ch.g.setAttribute('transform', `translate(${ch.cx} ${ch.cy}) scale(${1 + 0.18 * bump(S(t, 1500, 1750))}) translate(${-ch.cx} ${-ch.cy})`);
      const cr = H.chips.red;
      cr.ring.setAttribute('opacity', t > 1300 && t < 1700 ? (Math.floor((t - 1300) / 100) % 2) : 0);
    } };
  };

  // c. Lamp counter
  parts.c = function () {
    const P = makePanel('c. Lamp counter');
    const H = hud(P.svg, { chips: [{ col: 'yellow', marks: ['circle'], text: '0/2' }, { col: 'blue', marks: ['square'], text: '0/1' }] });
    const c1 = comet(P.svg, 'M620 1010 L520 1070 L412 1150', 'yellow');
    const c2 = comet(P.svg, 'M620 1010 L730 1120 L832 1238', 'yellow');
    const src = node(P.svg, 620, 1010, 'yellow', ['circle'], 'source');
    const l1 = node(P.svg, 400, 1160, 'yellow', ['circle'], 'lamp');
    const l2 = node(P.svg, 840, 1250, 'yellow', ['circle'], 'lamp');
    const b1 = burst(P.svg, 400, 1160, 'yellow', 1.1);
    const b2 = burst(P.svg, 840, 1250, 'yellow', 1.1);
    const ch = H.chips.yellow;
    const f1 = flyer(P.svg, 400, 1160, ch.cx, ch.cy, 180, 600, 'yellow');
    const f2 = flyer(P.svg, 840, 1250, ch.cx, ch.cy, 900, 600, 'yellow');
    const bC = burst(P.svg, ch.cx, ch.cy, 'yellow', 0.7);
    const bC2 = burst(P.svg, ch.cx, ch.cy, 'yellow', 1.0);
    const T = 3800;
    return { P, T, update(t) {
      const fade = 1 - S(t, 3550, 3800);
      src.set(1, 1 + 0.22 * bump(S(t, 0, 250)));
      c1.update(E(t, 250, 750), fade);
      l1.set(t >= 750 ? fade : 0, 1 + 0.25 * bump(S(t, 750, 1000)));
      b1.update(S(t, 750, 1000));
      f1.update(E(t, 1000, 1350));
      bC.update(S(t, 1350, 1600));
      c2.update(E(t, 1700, 2200), fade);
      l2.set(t >= 2200 ? fade : 0, 1 + 0.25 * bump(S(t, 2200, 2450)));
      b2.update(S(t, 2200, 2450));
      f2.update(E(t, 2450, 2800));
      bC2.update(S(t, 2800, 3050));
      const n = t >= 3550 ? 0 : t >= 2800 ? 2 : t >= 1350 ? 1 : 0;
      ch.t.textContent = n + '/2';
      const pop = Math.max(bump(S(t, 1350, 1600)), bump(S(t, 2800, 3050)));
      ch.g.setAttribute('transform', `translate(${ch.cx} ${ch.cy}) scale(${1 + 0.22 * pop}) translate(${-ch.cx} ${-ch.cy})`);
      ch.ring.setAttribute('opacity', n === 2 ? 1 : 0);
    } };
  };

  // d. Two rules
  parts.d = function () {
    const P = makePanel('d. Two rules (Undo/hint = no EXPERT; extra moves cost stars)');
    el(P.svg, 'rect', { x: 0, y: 0, width: 1080, height: 1920, fill: C.dim });
    const H = hud(P.svg, { chips: [{ col: 'red', marks: ['triangle'], text: '1/2' }], moves: ['9', '10'] });
    // badge + stars strip
    el(P.svg, 'rect', { x: 36, y: 250, width: 1008, height: 150, rx: 75, fill: C.panel, stroke: C.stroke, 'stroke-width': 3 });
    const badge = el(P.svg, 'g', {});
    const bImg = img(badge, 'badge_expert.svg', 80, 262, 108, 126);
    const no = img(P.svg, 'icon_nosign.svg', -70, -70, 140, 140);
    const bB = burst(P.svg, 134, 325, 'purple', 0.8);
    const stars = [700, 810, 920].map((x) => {
      img(P.svg, 'icon_star_empty.svg', x - 48, 277, 96, 96);
      return img(P.svg, 'icon_star.svg', -48, -48, 96, 96);
    });
    const bS = burst(P.svg, 920, 325, 'yellow', 0.8);
    const bF = burst(P.svg, 912, 194, 'yellow', 0.5);
    const tap = el(P.svg, 'circle', { r: 80, fill: 'none', stroke: '#fff', 'stroke-width': 8 });
    const fU = flyer(P.svg, 400, 1780, 134, 325, 120, 1100, 'purple');
    const fH = flyer(P.svg, 680, 1780, 134, 325, 260, 1100, 'purple');
    let loop = 0;
    const T = 3000;
    return { P, T, setLoop(n) { loop = n; }, update(t) {
      const useHint = loop % 2 === 1;
      const b = useHint ? H.btn.hint : H.btn.undo;
      const other = useHint ? H.btn.undo : H.btn.hint;
      // rule 1: tap Undo (or hint) -> spark flies to EXPERT badge -> badge greys out with a no-sign
      const tp = S(t, 0, 250);
      tap.setAttribute('cx', b.x); tap.setAttribute('cy', b.y);
      tap.setAttribute('r', 80 + 60 * eo(tp));
      tap.setAttribute('opacity', tp > 0 && tp < 1 ? 1 - tp : 0);
      b.g.setAttribute('transform', `translate(${b.x} ${b.y}) scale(${1 - 0.1 * bump(tp)}) translate(${-b.x} ${-b.y})`);
      other.g.setAttribute('transform', '');
      (useHint ? fH : fU).update(E(t, 250, 650));
      (useHint ? fU : fH).update(0);
      bB.update(S(t, 650, 900));
      const lost = t >= 650 && t < 2700;
      const rest = S(t, 2700, 2950);
      bImg.setAttribute('filter', lost ? 'url(#grey)' : '');
      bImg.setAttribute('opacity', lost ? 0.45 : 0.45 + 0.55 * (t >= 2700 ? rest : 1));
      const ns = lost ? eo(S(t, 650, 900)) : 0;
      no.setAttribute('transform', `translate(134 325) scale(${ns})`);
      // rule 2: moves 9 -> 10 (= target) -> 11: third star bursts away
      const m = H.moves;
      const mv = t >= 2700 ? 9 : t >= 1000 ? 11 : t >= 500 ? 10 : 9;
      m.num.textContent = mv;
      m.num.setAttribute('fill', mv > 10 ? C.red : C.text);
      bF.update(S(t, 500, 750));
      stars.forEach((s, i) => {
        const x = [700, 810, 920][i];
        let sc = 1, op = 1;
        if (i === 2) {
          if (t >= 1000 && t < 2700) { const p = S(t, 1000, 1250); sc = 1 + 0.6 * eo(p); op = 1 - p; }
          if (t >= 2700) { sc = eo(S(t, 2700, 2950)); }
        }
        s.setAttribute('transform', `translate(${x} 325) scale(${sc})`);
        s.setAttribute('opacity', op);
      });
      bS.update(S(t, 1000, 1250));
    } };
  };

  // e. Lumi gesture
  parts.e = function () {
    const P = makePanel('e. Lumi gesture (look here / your turn / well done)');
    hud(P.svg, { chips: [{ col: 'red', marks: ['triangle'], text: '0/1' }], lumi: false });
    el(P.svg, 'rect', { x: 36, y: 56, width: 170, height: 170, rx: 40, fill: C.panel, stroke: C.stroke, 'stroke-width': 3, opacity: .5 });
    const TX = 520, TY = 990;
    const halo = el(P.svg, 'circle', { cx: TX, cy: TY, r: 56, fill: C.teal, filter: 'url(#glow)', opacity: 0 });
    const ring1 = el(P.svg, 'circle', { cx: TX, cy: TY, r: 60, fill: 'none', stroke: C.teal, 'stroke-width': 10 });
    const ring2 = el(P.svg, 'circle', { cx: TX, cy: TY, r: 60, fill: 'none', stroke: '#fff', 'stroke-width': 6 });
    const tgl = glint(P.svg, TX + 50, TY - 50, 50, 0);
    const L = el(P.svg, 'g', {});
    const ax = 230, ay = 880;           // shoulder in Lumi's local frame (Lumi at x=0)
    const arm = el(L, 'g', {});
    el(arm, 'line', { x1: 0, y1: 0, x2: 300, y2: 0, stroke: C.teal, 'stroke-width': 44, 'stroke-linecap': 'round', filter: 'url(#glow)', opacity: .8 * C.glow });
    img(arm, 'lumi_arm_point.svg', 0, -50, 320, 100);
    const palm = el(arm, 'g', { transform: 'translate(262 0) rotate(90)' });
    img(palm, 'lumi_hand_palm.svg', -55, -110, 110, 128);
    const body = el(L, 'g', {});
    el(body, 'rect', { x: 10, y: 770, width: 230, height: 230, rx: 60, fill: C.teal, filter: 'url(#glow)', opacity: .45 * C.glow });
    const idle = img(body, 'mascot_idle.png', 0, 760, 250, 250);
    const win = img(body, 'mascot_win.png', 0, 760, 250, 250);
    const winSparks = [0, 1, 2, 3, 4].map((i) => glint(P.svg, 120 + i * 70, 640 + (i % 2) * 60, 44, i * 180));
    const T = 5400;
    return { P, T, update(t) {
      // pop in from the left edge, out at the end
      const x = -280 + 300 * E(t, 0, 250) - 300 * E(t, 5150, 5400);
      let angle = 0, ext = 0, usePalm = false, isWin = false, bob = 1;
      if (t < 1900) {                          // 1. look here: arm shoots out to the tile
        angle = Math.atan2(TY - ay, TX - (x + ax)) * 180 / Math.PI;
        ext = E(t, 250, 500);
      } else if (t < 3700) {                   // 2. your turn: open palm offered at the tile, tile pulses twice
        angle = Math.atan2(TY - ay, TX - (x + ax)) * 180 / Math.PI + 10 * bump(S(t, 2150, 2400));
        ext = 0.8 + 0.2 * E(t, 1900, 2150);
        usePalm = true;
      } else {                                 // 3. well done: win face, arm up, sparks
        isWin = true;
        angle = -60;
        ext = E(t, 3700, 3950) * (1 - S(t, 5150, 5400));
        bob = 1 + 0.12 * bump(S(t, 3700, 3950));
      }
      L.setAttribute('transform', `translate(${x} 0)`);
      body.setAttribute('transform', `translate(125 885) scale(${bob}) translate(-125 -885)`);
      arm.setAttribute('transform', `translate(${ax} ${ay}) rotate(${angle}) scale(${ext} 1)`);
      arm.setAttribute('opacity', ext > 0.02 ? 1 : 0);
      palm.setAttribute('opacity', usePalm ? 1 : 0);
      show(idle, !isWin); show(win, isWin);
      // target rings: beat 1 single glint ring each 600 ms, beat 2 double tap ripple
      let r1 = 0, r2 = 0;
      if (t > 500 && t < 1900) r1 = S((t - 500) % 600, 0, 250);
      if (t > 2150 && t < 3700) { const k = (t - 2150) % 700; r1 = S(k, 0, 250); r2 = S(k, 150, 400); }
      ring1.setAttribute('r', 50 + 60 * eo(r1)); ring1.setAttribute('opacity', r1 > 0 && r1 < 1 ? 1 - r1 : 0);
      ring2.setAttribute('r', 50 + 60 * eo(r2)); ring2.setAttribute('opacity', r2 > 0 && r2 < 1 ? 1 - r2 : 0);
      tgl.update(t, t > 500 && t < 1900);
      halo.setAttribute('opacity', t > 400 && t < 3700 ? 0.7 * C.glow : 0);
      // win burst at the raised hand
      const hx = x + ax + Math.cos(-60 * Math.PI / 180) * 270, hy = ay + Math.sin(-60 * Math.PI / 180) * 270;
      winBurst(hx, hy, S(t, 3950, 4200));
      winSparks.forEach((g) => g.update(t, t > 3950 && t < 5150));
    } };
    function winBurst(x, y, p) { /* recreated per frame position */ wb.setPos(x, y); wb.update(p); }
  };

  // movable burst for part e (position follows Lumi's hand)
  const wb = { x: 0, y: 0, b: null, setPos(x, y) { this.x = x; this.y = y; }, update(p) { if (this.b) this.b(this.x, this.y, p); } };

  // ---------- build ----------
  const order = SOLO && parts[SOLO] ? [SOLO] : ['a', 'b', 'c', 'd', 'e'];
  if (SOLO) document.body.classList.add('solo');
  const built = order.map((k) => {
    const p = parts[k]();
    if (k === 'e') {
      // a burst whose centre moves: render via transform group
      const g = el(p.P.svg, 'g', {});
      const inner = burst(g, 0, 0, 'yellow', 1);
      wb.b = (x, y, q) => { g.setAttribute('transform', `translate(${x} ${y})`); inner.update(q); };
    }
    return p;
  });

  function layout() {
    let s = 1;
    if (!SOLO) {
      const w = (window.innerWidth - 40 - 4 * 24) / 5 / 1080;
      const h = (window.innerHeight - 110) / 1920;
      s = Math.max(0.18, Math.min(w, h));
      if (w < 0.18) s = Math.max(0.18, (window.innerWidth - 40 - 24) / 2 / 1080);
    }
    built.forEach((b) => {
      b.P.phone.style.transform = `scale(${s})`;
      b.P.frame.style.width = 1080 * s + 'px';
      b.P.cell.style.width = 1080 * s + 'px';
      b.P.frame.style.height = 1920 * s + 'px';
    });
  }
  layout();
  window.addEventListener('resize', layout);

  const t0 = performance.now();
  // setTimeout ticks (not rAF) so headless virtual time also advances the animation
  function frame() {
    const el2 = FREEZE != null ? FREEZE : performance.now() - t0;
    built.forEach((b) => {
      if (b.setLoop) b.setLoop(Math.floor(el2 / b.T));
      b.update(el2 % b.T);
    });
    if (FREEZE == null) setTimeout(frame, 16);
  }
  frame();
})();

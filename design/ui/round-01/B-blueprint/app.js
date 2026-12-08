// Direction B "Blueprint": step engine + five panels. Every cue step = 400 ms linear draw-on, then 400 ms hold.
(function () {
  const Q = new URLSearchParams(location.search);
  const theme = Q.get('theme') === 'light' ? 'light' : 'dark';
  const only = Q.get('part');
  const freeze = Q.has('t') ? +Q.get('t') : null;
  document.body.classList.add(theme);
  if (only) document.body.classList.add('single');
  const tl = document.getElementById('tl');
  tl.textContent = theme === 'light' ? 'dark theme' : 'light theme';
  tl.href = '?theme=' + (theme === 'light' ? 'dark' : 'light');

  const PAL = {
    dark:  { red:'#FF4D6D', blue:'#3DA9FF', yellow:'#FFE14D', purple:'#C77DFF', green:'#3DFFA2', orange:'#FF9A3D',
             ink:'#46B8C6', off:'#5B6B7A', paper:'rgba(8,24,36,0.90)', tint:'rgba(3,12,22,0.30)', txt:'#E6F7FA' },
    light: { red:'#F0435F', blue:'#2F8FE8', yellow:'#EFA300', purple:'#A15BEB', green:'#13B07A', orange:'#FF9A3D',
             ink:'#1E9AAA', off:'#9AA8B4', paper:'rgba(246,251,252,0.92)', tint:'rgba(255,255,255,0.18)', txt:'#14343B' },
  }[theme];
  const STEP = 800, DRAW = 400, HOLD_END = 1600;
  const A = n => `assets/${n}-${theme}.svg`;
  const C = PAL;

  // ---------- drawing helpers (return SVG strings) ----------
  const se = (s, e) => ` data-s="${s}"` + (e != null ? ` data-e="${e}"` : '');
  const img = (n, x, y, sz, s = 0, e) => `<image href="${A(n)}" x="${x - sz / 2}" y="${y - sz / 2}" width="${sz}" height="${sz}"${se(s, e)}/>`;
  const line = (d, s, col = C.ink, w = 4, dash = true, e) =>
    `<path class="draw${dash ? ' dash' : ''}" d="${d}" fill="none" stroke="${col}" stroke-width="${w}" stroke-linecap="square" stroke-linejoin="miter"${se(s, e)}/>`;
  const bracket = (cx, cy, w, h, s, e, col = C.ink, k = 26) => {
    const x0 = cx - w / 2, x1 = cx + w / 2, y0 = cy - h / 2, y1 = cy + h / 2;
    return line(`M${x0} ${y0 + k}V${y0}H${x0 + k}M${x1 - k} ${y0}H${x1}V${y0 + k}M${x1} ${y1 - k}V${y1}H${x1 - k}M${x0 + k} ${y1}H${x0}V${y1 - k}`, s, col, 5, false, e);
  };
  // dimension line: end ticks + arrowheads + optional number
  const dim = (x0, x1, y, s, label, e) => {
    const a = 14;
    let o = line(`M${x0} ${y - 22}V${y + 22}M${x1} ${y - 22}V${y + 22}M${x0} ${y}H${x1}M${x0 + a} ${y - a / 1.4}L${x0} ${y}L${x0 + a} ${y + a / 1.4}M${x1 - a} ${y - a / 1.4}L${x1} ${y}L${x1 - a} ${y + a / 1.4}`, s, C.ink, 3, false, e);
    if (label != null) o += num((x0 + x1) / 2, y - 16, label, 40, s, e, C.ink, true);
    return o;
  };
  const num = (x, y, t, sz, s = 0, e, col = C.txt, bg = false) =>
    (bg ? `<rect x="${x - sz * 0.45 * String(t).length / 1.2 - 10}" y="${y - sz * 0.8}" width="${sz * 0.75 * String(t).length / 1.2 + 20}" height="${sz}" fill="${C.paper.replace(/[\d.]+\)$/, '1)')}"${se(s, e)}/>` : '') +
    `<text class="num" x="${x}" y="${y}" font-size="${sz}" text-anchor="middle" fill="${col}"${se(s, e)}>${t}</text>`;
  const xmark = (cx, cy, r, s, e) => line(`M${cx - r} ${cy - r}L${cx + r} ${cy + r}M${cx + r} ${cy - r}L${cx - r} ${cy + r}`, s, C.ink, 9, false, e);
  const plate = (x, y, w, h, s = 0) =>
    `<g${se(s)}><rect x="${x}" y="${y}" width="${w}" height="${h}" fill="${C.paper}" stroke="${C.ink}" stroke-width="3"/>` +
    `<rect x="${x}" y="${y}" width="${w}" height="${h}" fill="url(#bpgrid)" opacity="0.5"/>` +
    `<path d="M${x - 18} ${y}h12M${x} ${y - 18}v12M${x + w + 6} ${y}h12M${x + w} ${y - 18}v12M${x - 18} ${y + h}h12M${x} ${y + h + 6}v12M${x + w + 6} ${y + h}h12M${x + w} ${y + h + 6}v12" stroke="${C.ink}" stroke-width="3"/></g>`;
  const band = () => plate(40, 120, 1000, 360);
  const counter = (n) => { // "1/n" .. "n/n" in the band's top-right box, one per step 1..n
    let o = `<rect x="900" y="138" width="124" height="62" fill="none" stroke="${C.ink}" stroke-width="2"/>`;
    for (let i = 1; i <= n; i++) o += num(962, 186, `${i}/${n}`, 44, i, i < n ? i + 1 : undefined, C.ink);
    return o;
  };
  const glow = (x, y, sz, col, s, e) => `<rect x="${x - sz / 2}" y="${y - sz / 2}" width="${sz}" height="${sz}" fill="${col}" opacity="0.55" filter="url(#bpglow)"${se(s, e)}/>`;
  const lampBar = () => plate(140, 1700, 800, 150);
  const chip = (i, col, nums, s0 = 0) => { // nums: [[text, s, e], ...]
    const x0 = 170 + i * 260;
    let o = `<rect x="${x0}" y="1720" width="230" height="110" fill="none" stroke="${C.ink}" stroke-width="2" stroke-dasharray="4 4"/>`;
    o += img(`lamp-${col}-on`, x0 + 55, 1775, 80);
    nums.forEach(([t, s, e]) => o += num(x0 + 155, 1795, t, 52, s, e, C.txt));
    return o;
  };
  const chipX = i => 170 + i * 260 + 115;

  // ---------- the five parts ----------
  const parts = {
    a: { label: 'a. Energy flow', steps: 3, svg: () => [
      band(), img('lumi-holo', 140, 300, 140), counter(3),
      img('src-red', 360, 300, 110, 1),
      line('M360 365V820', 1, C.ink, 3),
      bracket(360, 890, 130, 130, 1), num(450, 830, '1', 40, 1, undefined, C.ink, true),
      line('M425 300H690', 2, C.red, 6), dim(360, 760, 215, 2),
      line('M360 960V1100H436V1170', 2, C.red, 6),
      img('lamp-red-off', 760, 300, 120, 1, 3), img('lamp-red-on', 760, 300, 120, 3),
      glow(436, 1234, 120, C.red, 3), img('lamp-red-on', 436, 1234, 110, 3),
      bracket(436, 1234, 150, 150, 3), num(530, 1170, '2', 40, 3, undefined, C.ink, true),
    ] },
    b: { label: 'b. Colour mix', steps: 4, svg: () => [
      band(), img('lumi-holo', 140, 300, 140), counter(4),
      lampBar(), chip(0, 'purple', [['0/1', 0, 3], ['1/1', 3]]), chip(1, 'blue', [['0/1', 0]]), chip(2, 'red', [['0/1', 0]]),
      img('src-red', 320, 225, 90, 1), line('M365 225H500V290', 1, C.red, 6),
      img('src-red', 360, 890, 90, 1), bracket(360, 890, 130, 130, 1), line('M405 890H560V990', 1, C.red, 6),
      img('src-blue', 320, 385, 90, 2), line('M365 385H500V320', 2, C.blue, 6),
      img('src-blue', 300, 1130, 90, 2), bracket(300, 1130, 130, 130, 2), line('M345 1130H560V1030', 2, C.blue, 6),
      line('M296 290v40M276 310h40', 2, C.ink, 5, false),
      `<rect x="488" y="293" width="24" height="24" fill="${C.purple}"${se(3)}/>`, line('M512 305H700', 3, C.purple, 6),
      `<rect x="546" y="996" width="28" height="28" fill="${C.purple}"${se(3)}/>`, line('M574 1010H760V1130', 3, C.purple, 6),
      img('lamp-purple-off', 760, 305, 110, 0, 3), img('lamp-purple-on', 760, 305, 110, 3),
      img('lamp-purple-off', 760, 1190, 100, 0, 3), glow(760, 1190, 110, C.purple, 3), img('lamp-purple-on', 760, 1190, 100, 3),
      bracket(760, 1190, 140, 140, 3), bracket(chipX(0), 1775, 260, 140, 3),
      line('M815 305H850', 4, C.purple, 6), img('lamp-blue-off', 905, 305, 100, 4), xmark(905, 305, 42, 4),
      line('M760 1245V1330', 4, C.purple, 6), img('lamp-blue-off', 760, 1390, 100, 4), xmark(760, 1390, 44, 4),
      bracket(chipX(1), 1775, 260, 140, 4),
    ] },
    c: { label: 'c. Lamp counter', steps: 3, svg: () => [
      band(), img('lumi-holo', 140, 300, 140), counter(3),
      lampBar(), chip(0, 'red', [['0/2', 0, 2], ['1/2', 2, 3], ['2/2', 3]]), chip(1, 'yellow', [['0/1', 0]]), chip(2, 'green', [['0/1', 0]]),
      bracket(chipX(0), 1775, 262, 142, 1),
      img('lamp-red-off', 320, 300, 100, 0, 2), img('lamp-red-on', 320, 300, 100, 2),
      img('lamp-red-off', 450, 300, 100, 0, 3), img('lamp-red-on', 450, 300, 100, 3),
      line('M520 300H600', 1, C.ink, 4), line('M585 285L600 300L585 315', 1, C.ink, 4, false),
      `<rect x="620" y="235" width="240" height="130" fill="none" stroke="${C.ink}" stroke-width="3"${se(1)}/>`,
      img('lamp-red-on', 675, 300, 80, 1),
      num(790, 320, '0/2', 50, 1, 2), num(790, 320, '1/2', 50, 2, 3), num(790, 320, '2/2', 50, 3),
      img('ic-check', 930, 330, 90, 3),
      img('lamp-red-off', 436, 1234, 100, 0, 2), glow(436, 1234, 110, C.red, 2), img('lamp-red-on', 436, 1234, 100, 2),
      bracket(436, 1234, 140, 140, 2), line('M436 1310V1600H275V1690', 2, C.red, 5),
      img('lamp-red-off', 600, 1440, 100, 0, 3), glow(600, 1440, 110, C.red, 3), img('lamp-red-on', 600, 1440, 100, 3),
      bracket(600, 1440, 140, 140, 3), line('M600 1515V1630H305V1690', 3, C.red, 5),
    ] },
    d: { label: 'd. Two rules', steps: 8, svg: () => [
      band(), counter(8),
      // rule 1: Undo / hint bulb removes the EXPERT badge
      img('ic-undo', 300, 300, 110), img('ic-bulb', 460, 300, 110),
      img('ic-badge-expert', 800, 300, 150, 0, 2), img('ic-badge-void', 800, 300, 150, 2, 3),
      img('ic-badge-expert', 800, 300, 150, 3, 4), img('ic-badge-void', 800, 300, 150, 4),
      bracket(300, 300, 150, 150, 1, 3), img('ic-hand-tap', 330, 380, 110, 1, 2),
      line('M300 375V450H800V385', 2, C.ink, 4, true, 3), xmark(800, 300, 70, 2, 3),
      bracket(460, 300, 150, 150, 3, 5), img('ic-hand-tap', 490, 380, 110, 3, 4),
      line('M460 225V160H800V215', 4, C.ink, 4), xmark(800, 300, 70, 4),
      // rule 2: moves beyond the target cost stars
      plate(80, 1260, 920, 520, 5),
      img('ic-star-full', 420, 1370, 100, 5), img('ic-star-full', 540, 1370, 100, 5, 8), img('ic-star-full', 660, 1370, 100, 5, 7),
      img('ic-star-empty', 660, 1370, 100, 7), img('ic-star-empty', 540, 1370, 100, 8),
      num(740, 1330, '-1', 40, 7, undefined, C.ink), num(620, 1330, '-1', 40, 8, undefined, C.ink),
      img('ic-moves', 170, 1370, 90, 5),
      dim(160, 640, 1500, 5, '10'),
      `<rect x="160" y="1590" width="480" height="20" fill="url(#bpgrid)" stroke="${C.ink}" stroke-width="2"${se(5)}/>`,
      line('M160 1600H928', 5, C.ink, 3, false),
      line([...Array(9)].map((_, i) => `M${160 + i * 96} 1585V1615`).join(''), 5, C.ink, 3, false),
      ...[[10, 6, 7], [11, 7, 8], [12, 8, undefined]].map(([m, s, e]) => {
        const x = 160 + (m - 5) * 96;
        return line(`M${x} 1560V1640M${x - 18} 1560H${x + 18}L${x} 1585Z`, s, C.ink, 5, false, e) + num(x, 1705, m, 60, s, e, C.txt);
      }).join(''),
    ] },
    e: { label: 'e. Lumi gesture', steps: 6, svg: () => [
      band(), img('lumi-holo', 170, 300, 190),
      ...[1, 2, 3].map(i => num(962, 186, `${i}/3`, 44, [1, 3, 5][i - 1], i < 3 ? [3, 5][i - 1] : undefined, C.ink)).join(''),
      `<rect x="900" y="138" width="124" height="62" fill="none" stroke="${C.ink}" stroke-width="2"/>`,
      // 1. look here: beam to target
      `<polygon points="170,360 610,980 750,980" fill="${C.ink}" fill-opacity="0.12"${se(1, 3)}/>`,
      line('M170 360L610 980M170 360L750 980', 1, C.ink, 3, true, 3),
      img('ic-reticle', 520, 300, 120, 1, 3), img('ic-reticle', 680, 1050, 150, 1, 3), bracket(680, 1050, 230, 230, 2, 3),
      // 2. your turn: hand projected, tap rings on the tile
      img('ic-hand-tap', 520, 300, 120, 3, 5), img('ic-hand-tap', 715, 1110, 140, 3, 5),
      bracket(680, 1050, 170, 170, 3, 5), bracket(680, 1050, 250, 250, 4, 5),
      line('M250 300H440', 3, C.ink, 3, true, 5),
      // 3. well done: check and radiating ticks
      `<polygon points="170,360 610,980 750,980" fill="${C.ink}" fill-opacity="0.12"${se(5)}/>`,
      line('M250 300H440', 5, C.ink, 3), img('ic-check', 520, 300, 120, 5), img('ic-check', 680, 1050, 160, 5),
      line([0, 45, 90, 135, 180, 225, 270, 315].map(a => {
        const r = Math.PI * a / 180, c = Math.cos(r), s = Math.sin(r);
        return `M${680 + c * 120} ${1050 + s * 120}L${680 + c * 165} ${1050 + s * 165}`;
      }).join(''), 6, C.ink, 5, false),
      line('M620 300h60M700 300h60M780 300h60', 6, C.ink, 5, false),
    ] },
  };

  // ---------- build ----------
  const gallery = document.getElementById('gallery');
  const keys = only && parts[only] ? [only] : Object.keys(parts);
  const sc = only ? 1 : Math.max(0.16, Math.min((innerWidth - 48 - 22 * 4) / 5 / 1080, (innerHeight - 110) / 1920));
  let maskId = 0;
  const panels = keys.map(k => {
    const P = parts[k];
    const cell = document.createElement('div');
    cell.className = 'cell';
    cell.innerHTML = `<div class="lbl">${P.label}</div><div class="frame" style="width:${1080 * sc}px;height:${1920 * sc}px">` +
      `<div class="phone" style="transform:scale(${sc});background-image:url(assets/play_${theme}.png)">` +
      `<div class="tint" style="background:${C.tint}"></div><div class="grid" style="background-image:url(${A('grid')})"></div>` +
      `<svg width="1080" height="1920" viewBox="0 0 1080 1920"><defs>` +
      `<pattern id="bpgrid" width="60" height="60" patternUnits="userSpaceOnUse"><image href="${A('grid')}" width="60" height="60"/></pattern>` +
      `<filter id="bpglow" x="-60%" y="-60%" width="220%" height="220%"><feGaussianBlur stdDeviation="18"/></filter></defs>` +
      P.svg().join('') + `</svg></div></div>`;
    gallery.appendChild(cell);
    const svg = cell.querySelector('svg'), defs = svg.querySelector('defs');
    const els = [...svg.querySelectorAll('[data-s]')].map(el => {
      const o = { el, s: +el.dataset.s, e: el.dataset.e != null ? +el.dataset.e : Infinity, draw: el.classList.contains('draw') };
      if (o.draw) { // reveal via a userSpace mask so dashed lines keep marching while they draw on
        const L = el.getTotalLength() + 2, id = 'bpm' + (maskId++);
        const m = document.createElementNS('http://www.w3.org/2000/svg', 'mask');
        m.setAttribute('id', id); m.setAttribute('maskUnits', 'userSpaceOnUse');
        m.setAttribute('x', 0); m.setAttribute('y', 0); m.setAttribute('width', 1080); m.setAttribute('height', 1920);
        m.innerHTML = `<path d="${el.getAttribute('d')}" fill="none" stroke="#fff" stroke-width="40" stroke-dasharray="${L} ${L}" stroke-dashoffset="${L}"/>`;
        defs.appendChild(m); el.setAttribute('mask', `url(#${id})`);
        o.mp = m.firstChild; o.L = L;
      }
      return o;
    });
    const loop = (P.steps + 1) * STEP + HOLD_END;
    return { els, steps: P.steps, loop };
  });

  // In single-part mode the clock starts so that ~1.5 s in (the screenshot moment) the final step is fully drawn.
  const t0 = performance.now();
  function tick() {
    const now = performance.now() - t0;
    panels.forEach(p => {
      let t = freeze != null ? freeze : (only ? now + (p.steps * STEP + DRAW + 200) - 1500 : now);
      t = ((t % p.loop) + p.loop) % p.loop;
      const step = Math.min(Math.floor(t / STEP), p.steps), within = t - step * STEP;
      p.els.forEach(o => {
        const on = step >= o.s && step < o.e;
        const k = !on ? 0 : step === o.s && o.s > 0 ? Math.min(1, within / DRAW) : 1; // linear 400 ms
        if (o.draw) { o.el.style.opacity = on ? 1 : 0; o.mp.setAttribute('stroke-dashoffset', o.L * (1 - k)); }
        else o.el.style.opacity = k;
      });
    });
  }
  tick();
  if (freeze == null) setInterval(tick, 33);
})();

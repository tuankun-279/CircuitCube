"""Generates every Direction B (Blueprint) art file into ../assets as SVG, one set per theme."""
import os
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'assets')
THEMES = {
  'dark':  dict(red='#FF4D6D', blue='#3DA9FF', yellow='#FFE14D', purple='#C77DFF', green='#3DFFA2', orange='#FF9A3D',
                ink='#46B8C6', off='#5B6B7A', paper='#0A1B28', grid='#46B8C6'),
  'light': dict(red='#F0435F', blue='#2F8FE8', yellow='#EFA300', purple='#A15BEB', green='#13B07A', orange='#FF9A3D',
                ink='#1E9AAA', off='#9AA8B4', paper='#F4FAFB', grid='#1E9AAA'),
}
MIX = {'red': ['diag'], 'blue': ['cross'], 'yellow': ['dots'],
       'purple': ['diag', 'cross'], 'orange': ['diag', 'dots'], 'green': ['cross', 'dots']}

def svg(w, h, body):
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">{body}</svg>\n'

def hatch_defs(c, pats, tag):
    d = ''
    if 'diag' in pats:
        d += f'<pattern id="d{tag}" width="14" height="14" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><rect width="5" height="14" fill="{c}"/></pattern>'
    if 'cross' in pats:
        d += f'<pattern id="x{tag}" width="16" height="16" patternUnits="userSpaceOnUse"><rect width="16" height="3" fill="{c}"/><rect width="3" height="16" fill="{c}"/></pattern>'
    if 'dots' in pats:
        d += f'<pattern id="o{tag}" width="14" height="14" patternUnits="userSpaceOnUse"><rect x="4" y="4" width="6" height="6" fill="{c}"/></pattern>'
    return d

def hatch_fill(pats, tag, x, y, w, h):
    out = ''
    for p, k in (('diag', 'd'), ('cross', 'x'), ('dots', 'o')):
        if p in pats:
            out += f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="url(#{k}{tag})"/>'
    return out

def write(name, text):
    with open(os.path.join(OUT, name), 'w', encoding='utf-8') as f:
        f.write(text)

for t, P in THEMES.items():
    ink, off, paper = P['ink'], P['off'], P['paper']
    for cname, pats in MIX.items():
        c = P[cname]
        # Source: hatched square block with an outgoing terminal stub (power out).
        body = f'<defs>{hatch_defs(c, pats, "s")}</defs>'
        body += f'<rect x="8" y="8" width="104" height="104" fill="{paper}" stroke="{c}" stroke-width="6"/>'
        body += hatch_fill(pats, 's', 18, 18, 84, 84)
        body += f'<rect x="40" y="40" width="40" height="40" fill="{paper}" stroke="{c}" stroke-width="5"/>'
        body += f'<path d="M50 60h20M60 50v20" stroke="{c}" stroke-width="5"/>'
        write(f'src-{cname}-{t}.svg', svg(120, 120, body))
        # Lamp on: hatched square with four ray ticks.
        body = f'<defs>{hatch_defs(c, pats, "l")}</defs>'
        body += f'<path d="M60 2v14M60 104v14M2 60h14M104 60h14" stroke="{c}" stroke-width="6"/>'
        body += f'<rect x="26" y="26" width="68" height="68" fill="{paper}" stroke="{c}" stroke-width="6"/>'
        body += hatch_fill(pats, 'l', 32, 32, 56, 56)
        write(f'lamp-{cname}-on-{t}.svg', svg(120, 120, body))
        # Lamp off: dashed outline in the off grey, the colour's hatch faint so the shape mark stays readable.
        body = f'<defs>{hatch_defs(off, pats, "f")}</defs>'
        body += f'<rect x="26" y="26" width="68" height="68" fill="{paper}" stroke="{c}" stroke-width="4" stroke-dasharray="10 6"/>'
        body += f'<g opacity="0.55">{hatch_fill(pats, "f", 32, 32, 56, 56)}</g>'
        write(f'lamp-{cname}-off-{t}.svg', svg(120, 120, body))

    S = f'fill="none" stroke="{ink}" stroke-width="4" stroke-linecap="square" stroke-linejoin="miter"'
    icons = {
      'undo':  f'<path d="M30 30H14V14" {S}/><path d="M14 30L30 14H70V54H38" {S}/><path d="M14 30h0" {S}/><path d="M22 70h56v12H22z" {S} stroke-dasharray="6 4"/>',
      'bulb':  f'<path d="M30 14h36v34l-8 10v10H38V58l-8-10z" {S}/><path d="M40 76h16M42 84h12" {S}/><path d="M48 24v20M40 34h16" {S}/><path d="M12 30h8M76 30h8M20 10l6 6M76 10l-6 6" {S}/>',
      'star-full': f'<path d="M48 8l11 24 26 3-19 18 5 26-23-13-23 13 5-26-19-18 26-3z" fill="{ink}" stroke="{ink}" stroke-width="4" stroke-linejoin="miter"/>',
      'star-empty': f'<path d="M48 8l11 24 26 3-19 18 5 26-23-13-23 13 5-26-19-18 26-3z" fill="none" stroke="{off}" stroke-width="4" stroke-dasharray="7 5" stroke-linejoin="miter"/>',
      'badge-expert': f'<path d="M14 8h68v58L48 88 14 66z" fill="{ink}" stroke="{ink}" stroke-width="4"/><path d="M28 30l20 12 20-12M28 44l20 12 20-12M28 58l20 12 20-12" fill="none" stroke="{paper}" stroke-width="6" stroke-linecap="square"/><path d="M40 16h16" stroke="{paper}" stroke-width="4"/>',
      'badge-void': f'<path d="M14 8h68v58L48 88 14 66z" fill="none" stroke="{off}" stroke-width="4" stroke-dasharray="8 6"/><path d="M28 30l20 12 20-12M28 44l20 12 20-12M28 58l20 12 20-12" fill="none" stroke="{off}" stroke-width="3" opacity="0.6"/>',
      'hand-tap': f'<path d="M38 50V14h10v30h4V30h10v14h4V36h10v30l-8 22H40L26 70V52h12" {S}/><path d="M18 14h8M43 2v6M58 6l-4 4" {S}/>',
      'check': f'<path d="M12 50l24 24 48-48" fill="none" stroke="{ink}" stroke-width="8" stroke-linecap="square"/><path d="M4 4h12M4 4v12M92 92H80M92 92V80" {S}/>',
      'reticle': f'<path d="M8 28V8h20M68 8h20v20M88 68v20H68M28 88H8V68" {S}/><path d="M48 30v12M48 54v12M30 48h12M54 48h12" {S}/><rect x="44" y="44" width="8" height="8" fill="{ink}"/>',
      'moves': f'<path d="M14 14h68v68H14z" {S} stroke-dasharray="8 5"/><path d="M30 60l18-24 18 24" {S}/><path d="M24 70h48" {S}/>',
    }
    for n, b in icons.items():
        write(f'ic-{n}-{t}.svg', svg(96, 96, b))
    # Lumi as a holo-projector: line-drawn boxy robot head floating over a projector base with a lens.
    lumi = (f'<g fill="none" stroke="{ink}" stroke-width="4" stroke-linecap="square" stroke-linejoin="miter">'
            f'<path d="M40 22h80v62H40z"/><path d="M80 22V8M72 8h16"/>'
            f'<rect x="54" y="40" width="16" height="16" fill="{ink}"/><rect x="90" y="40" width="16" height="16" fill="{ink}"/>'
            f'<path d="M62 70h36"/><path d="M30 44v20M130 44v20"/>'
            f'<path d="M52 96h56M60 104h40" stroke-dasharray="6 5" opacity="0.7"/>'
            f'<path d="M30 140l14-24h72l14 24z"/><path d="M20 140h120v12H20z"/>'
            f'<rect x="72" y="122" width="16" height="10" fill="{ink}"/></g>')
    write(f'lumi-holo-{t}.svg', svg(160, 160, lumi))
    # Blueprint grid tile: fine grid with a heavier major line every 5 cells.
    g = (f'<g stroke="{P["grid"]}" fill="none"><path d="M0 0.5H120M0 24.5H120M0 48.5H120M0 72.5H120M0 96.5H120M0.5 0V120M24.5 0V120M48.5 0V120M72.5 0V120M96.5 0V120" stroke-width="1" opacity="0.35"/>'
         f'<path d="M0 0.5H120M0.5 0V120" stroke-width="2" opacity="0.7"/></g>')
    write(f'grid-{t}.svg', svg(120, 120, g))
print('ok', len(os.listdir(OUT)))

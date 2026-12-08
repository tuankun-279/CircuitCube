"""Generates every SVG art file of direction D "Spotlight" (dark and light variants).
Run: python gen_assets.py  (writes next to this script)."""
import os

OUT = os.path.dirname(os.path.abspath(__file__))

PAL = {
    "dark": dict(red="#FF4D6D", blue="#3DA9FF", yellow="#FFE14D", purple="#C77DFF", green="#3DFFA2",
                 orange="#FF9A3D", teal="#46B8C6", ink="#F2FBFF", shade="#0B1220"),
    "light": dict(red="#F0435F", blue="#2F8FE8", yellow="#EFA300", purple="#A15BEB", green="#13B07A",
                  orange="#F08A2A", teal="#1E9AAA", ink="#FFFFFF", shade="#16213A"),
}


def svg(w, h, body, defs=""):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">'
            f'<defs>{defs}</defs>{body}</svg>')


def glow(id_, std=6):
    return (f'<filter id="{id_}" x="-60%" y="-60%" width="220%" height="220%">'
            f'<feGaussianBlur stdDeviation="{std}" result="b"/><feMerge><feMergeNode in="b"/>'
            f'<feMergeNode in="SourceGraphic"/></feMerge></filter>')


def duo(p, prim, sec):
    """Duotone helper: secondary tone = teal at 55 % opacity, primary = ink."""
    return f'<g fill="{p["teal"]}" fill-opacity=".55" stroke="none">{sec}</g><g fill="{p["ink"]}">{prim}</g>'


def icons(p):
    t, ink = p["teal"], p["ink"]
    out = {}
    # power source: disc with a radiant core and four rays (circle language)
    out["icon_source"] = svg(200, 200, duo(p,
        '<circle cx="100" cy="100" r="30"/>'
        '<path d="M100 18 l8 30 h-16z M100 182 l8 -30 h-16z M18 100 l30 8 v-16z M182 100 l-30 8 v-16z"/>',
        '<circle cx="100" cy="100" r="62"/>'))
    # lamp off: glass dome on a base, hollow
    lamp_sec = '<circle cx="100" cy="88" r="58"/>'
    lamp_base = '<rect x="72" y="146" width="56" height="16" rx="6"/><rect x="80" y="166" width="40" height="12" rx="5"/>'
    out["icon_lamp_off"] = svg(200, 200,
        f'<g fill="{t}" fill-opacity=".35">{lamp_sec}</g>'
        f'<circle cx="100" cy="88" r="58" fill="none" stroke="{ink}" stroke-width="8" stroke-opacity=".7"/>'
        f'<g fill="{ink}" fill-opacity=".7">{lamp_base}</g>')
    out["icon_lamp_on"] = svg(200, 200,
        f'<circle cx="100" cy="88" r="80" fill="{ink}" fill-opacity=".18"/>'
        f'<circle cx="100" cy="88" r="58" fill="{ink}"/><circle cx="100" cy="88" r="30" fill="{t}" fill-opacity=".55"/>'
        f'<g fill="{ink}">{lamp_base}</g>')
    # undo: circular arrow
    out["icon_undo"] = svg(200, 200, duo(p,
        '<path d="M100 40 a60 60 0 1 1 -56 82 l18 -8 a41 41 0 1 0 38 -55 v22 l-40 -32 40 -32z"/>',
        '<circle cx="100" cy="100" r="86"/>'))
    # hint bulb
    out["icon_hint"] = svg(200, 200, duo(p,
        '<path d="M100 34 a46 46 0 0 1 28 82 v18 h-56 v-18 a46 46 0 0 1 28 -82z"/>'
        '<rect x="74" y="142" width="52" height="12" rx="5"/><rect x="82" y="160" width="36" height="12" rx="5"/>',
        '<circle cx="100" cy="88" r="78"/>'))
    star = "M100 22 L121 76 L178 78 L133 114 L149 170 L100 138 L51 170 L67 114 L22 78 L79 76Z"
    out["icon_star_on"] = svg(200, 200,
        f'<circle cx="100" cy="100" r="92" fill="{p["yellow"]}" fill-opacity=".22"/>'
        f'<path d="{star}" fill="{p["yellow"]}"/><path d="M100 22 L121 76 L178 78 L133 114 L100 100Z" fill="{ink}" fill-opacity=".45"/>')
    out["icon_star_off"] = svg(200, 200,
        f'<path d="{star}" fill="{p["shade"]}" fill-opacity=".55" stroke="{ink}" stroke-opacity=".45" stroke-width="7" stroke-linejoin="round"/>')
    # EXPERT badge: round medal with laurel arcs and a crown (no word)
    laurel = "".join(
        f'<ellipse cx="{100 + s * 74}" cy="{60 + i * 22}" rx="9" ry="16" transform="rotate({s * (20 + i * 14)} {100 + s * 74} {60 + i * 22})"/>'
        for s in (-1, 1) for i in range(5))
    crown = '<path d="M62 112 l10 -40 22 24 6 -34 6 34 22 -24 10 40z"/><rect x="62" y="116" width="76" height="12" rx="4"/>'
    out["badge_expert"] = svg(200, 220,
        f'<path d="M64 170 l-14 46 30 -14 20 18 4 -50z M136 170 l14 46 -30 -14 -20 18 -4 -50z" fill="{t}"/>'
        f'<circle cx="100" cy="100" r="78" fill="{p["purple"]}"/><circle cx="100" cy="100" r="62" fill="{p["shade"]}" fill-opacity=".35"/>'
        f'<g fill="{p["green"]}" fill-opacity=".8">{laurel}</g><g fill="{p["yellow"]}">{crown}</g>'
        f'<path d="M40 70 a70 70 0 0 1 60 -48" stroke="{ink}" stroke-opacity=".6" stroke-width="6" fill="none" stroke-linecap="round"/>')
    out["badge_broken"] = svg(200, 220,
        f'<g opacity=".55"><circle cx="100" cy="100" r="78" fill="#5A6170"/><circle cx="100" cy="100" r="62" fill="#2A2F3A"/>'
        f'<g fill="#8A90A0">{crown}</g></g>'
        f'<path d="M100 22 l-14 40 22 18 -20 26 16 24 -10 46" stroke="{ink}" stroke-width="7" fill="none" stroke-linejoin="round"/>'
        f'<circle cx="160" cy="44" r="34" fill="{p["red"]}"/><path d="M144 28 l32 32 M176 28 l-32 32" stroke="{ink}" stroke-width="10" stroke-linecap="round"/>')
    # target moves: bullseye with flag
    out["icon_target"] = svg(200, 200, duo(p,
        '<circle cx="100" cy="100" r="22"/><path d="M100 100 L100 20 l50 18 -50 18z"/>',
        '<circle cx="100" cy="100" r="80"/><circle cx="100" cy="100" r="50" fill-opacity="0"/>'))
    # tap ring (your turn): concentric circles
    out["tap_ring"] = svg(240, 240,
        f'<circle cx="120" cy="120" r="100" fill="none" stroke="{ink}" stroke-width="6" stroke-opacity=".5"/>'
        f'<circle cx="120" cy="120" r="64" fill="{t}" fill-opacity=".45"/><circle cx="120" cy="120" r="28" fill="{ink}"/>')
    return out


def marks(p):
    """Colour shape marks: red = narrow cone, blue = wide fan, yellow = round pool, mixes = overlays."""
    cone = lambda c: f'<path d="M50 6 L62 92 L38 92Z" fill="{c}"/>'
    fan = lambda c: f'<path d="M50 10 L94 80 A60 60 0 0 1 6 80Z" fill="{c}" fill-opacity=".9"/>'
    pool = lambda c: f'<ellipse cx="50" cy="74" rx="34" ry="18" fill="{c}"/>'
    ring = lambda c: f'<circle cx="50" cy="50" r="46" fill="{c}" fill-opacity=".14"/>'
    w = p["ink"]
    out = {
        "mark_red": svg(100, 100, ring(p["red"]) + cone(p["red"])),
        "mark_blue": svg(100, 100, ring(p["blue"]) + fan(p["blue"])),
        "mark_yellow": svg(100, 100, ring(p["yellow"]) + pool(p["yellow"])),
        "mark_purple": svg(100, 100, ring(p["purple"]) + fan(p["purple"]) + f'<path d="M50 6 L62 92 L38 92Z" fill="{w}" fill-opacity=".85"/>'),
        "mark_orange": svg(100, 100, ring(p["orange"]) + pool(p["orange"]) + f'<path d="M50 6 L60 76 L40 76Z" fill="{w}" fill-opacity=".85"/>'),
        "mark_green": svg(100, 100, ring(p["green"]) + fan(p["green"]) + f'<ellipse cx="50" cy="74" rx="22" ry="11" fill="{w}" fill-opacity=".85"/>'),
    }
    return out


def beams(p):
    out = {}

    def beam(name, color, path, pool_rx, pool_ry, w, h, cx):
        g = f'bg_{name}'
        defs = (f'<linearGradient id="{g}" x1="0" y1="0" x2="0" y2="1">'
                f'<stop offset="0" stop-color="{color}" stop-opacity=".95"/><stop offset="1" stop-color="{color}" stop-opacity=".15"/></linearGradient>'
                f'<radialGradient id="p_{name}"><stop offset="0" stop-color="{color}" stop-opacity=".9"/>'
                f'<stop offset="1" stop-color="{color}" stop-opacity="0"/></radialGradient>'
                f'<filter id="s_{name}"><feGaussianBlur stdDeviation="6"/></filter>')
        body = (f'<path d="{path}" fill="url(#{g})" filter="url(#s_{name})"/>'
                f'<ellipse cx="{cx}" cy="{h - pool_ry}" rx="{pool_rx}" ry="{pool_ry}" fill="url(#p_{name})"/>')
        out[name] = svg(w, h, body, defs)

    # red: narrow cone
    beam("beam_red_cone", p["red"], "M190 0 L210 0 L260 860 L140 860Z", 110, 40, 400, 900, 200)
    # blue: wide fan
    beam("beam_blue_fan", p["blue"], "M190 0 L210 0 L520 840 Q200 900 -120 840Z", 300, 60, 400, 900, 200)
    # yellow: round pool (short soft column ending in a big circle)
    out["beam_yellow_pool"] = svg(400, 400,
        f'<circle cx="200" cy="200" r="190" fill="url(#yp)"/><circle cx="200" cy="200" r="120" fill="none" stroke="{p["yellow"]}" stroke-opacity=".7" stroke-width="6"/>',
        f'<radialGradient id="yp"><stop offset="0" stop-color="{p["yellow"]}" stop-opacity=".85"/>'
        f'<stop offset=".7" stop-color="{p["yellow"]}" stop-opacity=".35"/><stop offset="1" stop-color="{p["yellow"]}" stop-opacity="0"/></radialGradient>')
    # white stage spotlight cone (neutral)
    beam("beam_spot", "#FFFFFF" if p is PAL["dark"] else "#FFF4E0", "M180 0 L220 0 L340 860 L60 860Z", 170, 50, 400, 900, 200)
    # lens flare: star streaks + ghost circles
    out["flare"] = svg(600, 600,
        '<circle cx="300" cy="300" r="120" fill="url(#fc)"/>'
        '<rect x="0" y="296" width="600" height="8" rx="4" fill="url(#fh)"/>'
        '<rect x="296" y="120" width="8" height="360" rx="4" fill="url(#fv)"/>'
        f'<circle cx="420" cy="420" r="34" fill="{p["teal"]}" fill-opacity=".25"/>'
        f'<circle cx="470" cy="470" r="16" fill="{p["purple"]}" fill-opacity=".3"/>'
        f'<circle cx="190" cy="190" r="22" fill="{p["teal"]}" fill-opacity=".2"/>',
        '<radialGradient id="fc"><stop offset="0" stop-color="#fff"/><stop offset=".25" stop-color="#fff" stop-opacity=".6"/>'
        '<stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient>'
        '<linearGradient id="fh"><stop offset="0" stop-color="#fff" stop-opacity="0"/><stop offset=".5" stop-color="#fff"/>'
        '<stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>'
        '<linearGradient id="fv" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff" stop-opacity="0"/>'
        '<stop offset=".5" stop-color="#fff"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>')
    # glass flashcard disc
    out["glass_card"] = svg(800, 800,
        '<circle cx="400" cy="400" r="380" fill="url(#gc)"/>'
        '<circle cx="400" cy="400" r="378" fill="none" stroke="#fff" stroke-opacity=".35" stroke-width="4"/>'
        '<path d="M110 300 A300 300 0 0 1 330 80" stroke="#fff" stroke-opacity=".55" stroke-width="14" fill="none" stroke-linecap="round"/>'
        f'<circle cx="400" cy="400" r="330" fill="none" stroke="{p["teal"]}" stroke-opacity=".4" stroke-width="3" stroke-dasharray="4 14"/>',
        f'<radialGradient id="gc" cx=".4" cy=".35"><stop offset="0" stop-color="#ffffff" stop-opacity=".22"/>'
        f'<stop offset=".7" stop-color="{p["teal"]}" stop-opacity=".10"/><stop offset="1" stop-color="#ffffff" stop-opacity=".05"/></radialGradient>')
    return out


def lumi(p):
    """Lumi silhouettes (dark body, teal rim light) in three gestures."""
    sh, rim = "#05080F", p["teal"]
    head = ('<rect x="120" y="70" width="160" height="128" rx="56"/>'
            '<rect x="194" y="30" width="12" height="44" rx="6"/><circle cx="200" cy="28" r="16"/>')
    body = '<rect x="140" y="206" width="120" height="120" rx="40"/><rect x="150" y="330" width="36" height="50" rx="16"/><rect x="214" y="330" width="36" height="50" rx="16"/>'
    eyes = f'<g fill="{rim}"><ellipse cx="172" cy="134" rx="12" ry="16"/><ellipse cx="228" cy="134" rx="12" ry="16"/></g>'
    arms = {
        "point": '<path d="M250 226 L360 170 L372 190 L262 252Z"/><circle cx="372" cy="176" r="18"/>'
                 '<path d="M150 226 L110 300 L130 310 L168 244Z"/>',
        "offer": '<path d="M250 240 L330 300 L318 318 L240 262Z"/><ellipse cx="340" cy="312" rx="30" ry="14" transform="rotate(-20 340 312)"/>'
                 '<path d="M150 240 L70 300 L82 318 L160 262Z"/><ellipse cx="60" cy="312" rx="30" ry="14" transform="rotate(20 60 312)"/>',
        "cheer": '<path d="M250 222 L320 110 L340 122 L266 236Z"/><circle cx="334" cy="104" r="20"/>'
                 '<path d="M150 222 L80 110 L60 122 L134 236Z"/><circle cx="66" cy="104" r="20"/>',
    }
    out = {}
    for k, a in arms.items():
        shape = head + body + a
        defs = glow("rg", 5)
        body_svg = (f'<g fill="none" stroke="{rim}" stroke-width="10" stroke-opacity=".9" filter="url(#rg)">{shape}</g>'
                    f'<g fill="{sh}">{shape}</g>{eyes}')
        if k == "cheer":
            body_svg += f'<g fill="{p["yellow"]}"><circle cx="40" cy="60" r="8"/><circle cx="360" cy="56" r="10"/><circle cx="200" cy="4" r="0"/></g>'
        out[f"lumi_{k}"] = svg(400, 400, body_svg, defs)
    return out


def main():
    n = 0
    for theme, p in PAL.items():
        for group in (icons(p), marks(p), beams(p), lumi(p)):
            for name, data in group.items():
                with open(os.path.join(OUT, f"{name}_{theme}.svg"), "w", encoding="utf-8") as f:
                    f.write(data)
                n += 1
    print(f"wrote {n} files")


if __name__ == "__main__":
    main()

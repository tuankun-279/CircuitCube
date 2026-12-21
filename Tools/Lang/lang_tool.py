#!/usr/bin/env python3
"""Language files for Circuit Cube (1.6.0).

English is the source text and the key (see Assets/CircuitCube/Scripts/Game/Loc.cs). Vietnamese stays in LocVi.cs;
every other language is Assets/CircuitCube/Resources/Lang/<code>.json:
    {"code": "de", "name": "Deutsch", "rev": 1, "items": [{"k": "<English>", "v": "<translation>"}, ...]}

Commands (run from the repo root, Python 3.9+):
    python Tools/Lang/lang_tool.py keys            write Tools/Lang/keys.json (English + Vietnamese, from LocVi.cs)
    python Tools/Lang/lang_tool.py missing de      list the English texts that de.json does not translate yet
    python Tools/Lang/lang_tool.py check           check every language file (placeholders, tags, line breaks,
                                                   missing and stale keys); exit code 1 on an error
    python Tools/Lang/lang_tool.py chars ja ko     print the non-Latin characters a set of languages uses
    python Tools/Lang/lang_tool.py fonts           make the Japanese and Korean fallback fonts (needs fontTools
                                                   and network): Assets/CircuitCube/Art/Fonts/Cjk/*.ttf, subset to the
                                                   characters the ja and ko files use

LocVi.cs holds every text the game translates (a text missing there is missing in Vietnamese too), so it is the list
of keys. When a branch adds texts to LocVi.cs, run "missing" for each language and translate the new ones.
"""
import json
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
LOCVI = os.path.join(ROOT, "Assets", "CircuitCube", "Scripts", "Game", "LocVi.cs")
LANG_DIR = os.path.join(ROOT, "Assets", "CircuitCube", "Resources", "Lang")
KEYS = os.path.join(ROOT, "Tools", "Lang", "keys.json")
FONT_DIR = os.path.join(ROOT, "Assets", "CircuitCube", "Art", "Fonts", "Cjk")

# code -> own name, in the order of Loc.Languages (en and vi are not files)
LANGS = {
    "de": "Deutsch",
    "fr": "Français",
    "es": "Español",
    "it": "Italiano",
    "pt": "Português",
    "ja": "日本語",
    "ko": "한국어",
}
ALL_NAMES = ["English", "Tiếng Việt"] + list(LANGS.values())

CS_STRING = r'"((?:[^"\\]|\\.)*)"'
PAIR = re.compile(r"\{\s*" + CS_STRING + r"\s*,\s*" + CS_STRING + r"\s*\}")
ESCAPES = {"n": "\n", "t": "\t", '"': '"', "\\": "\\", "'": "'", "0": "\0", "r": "\r"}


def cs_unescape(s):
    out, i = [], 0
    while i < len(s):
        c = s[i]
        if c != "\\":
            out.append(c)
            i += 1
            continue
        n = s[i + 1]
        if n == "u":
            out.append(chr(int(s[i + 2:i + 6], 16)))
            i += 6
        else:
            out.append(ESCAPES.get(n, n))
            i += 2
    return "".join(out)


def read_keys():
    with open(LOCVI, encoding="utf-8") as f:
        text = f.read()
    pairs, seen = [], set()
    for en, vi in PAIR.findall(text):
        en, vi = cs_unescape(en), cs_unescape(vi)
        if en in seen:
            continue
        seen.add(en)
        pairs.append({"en": en, "vi": vi})
    return pairs


def lang_path(code):
    return os.path.join(LANG_DIR, code + ".json")


def read_lang(code):
    p = lang_path(code)
    if not os.path.exists(p):
        return {"code": code, "name": LANGS[code], "rev": 0, "items": []}
    with open(p, encoding="utf-8") as f:
        return json.load(f)


def write_lang(data):
    os.makedirs(LANG_DIR, exist_ok=True)
    with open(lang_path(data["code"]), "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, ensure_ascii=False, indent=1)
        f.write("\n")


PLACEHOLDER = re.compile(r"\{\d+\}")
TAG = re.compile(r"<[^<>]+>")


def problems(en, tr):
    out = []
    if sorted(PLACEHOLDER.findall(en)) != sorted(PLACEHOLDER.findall(tr)):
        out.append("placeholders differ")
    if [t for t in TAG.findall(en)] != [t for t in TAG.findall(tr)]:
        if sorted(TAG.findall(en)) != sorted(TAG.findall(tr)):
            out.append("tags differ")
    if en.count("\n") != tr.count("\n"):
        out.append("line breaks differ")
    if not tr.strip():
        out.append("empty")
    return out


def cmd_keys():
    pairs = read_keys()
    with open(KEYS, "w", encoding="utf-8", newline="\n") as f:
        json.dump(pairs, f, ensure_ascii=False, indent=1)
        f.write("\n")
    print("%d keys -> %s" % (len(pairs), os.path.relpath(KEYS, ROOT)))


def cmd_missing(code):
    have = {i["k"] for i in read_lang(code)["items"]}
    miss = [p for p in read_keys() if p["en"] not in have]
    print(json.dumps(miss, ensure_ascii=False, indent=1))
    print("%d missing in %s" % (len(miss), code), file=sys.stderr)


def cmd_check():
    keys = {p["en"] for p in read_keys()}
    errors = 0
    for code in LANGS:
        data = read_lang(code)
        items = data.get("items", [])
        if data.get("code") != code or data.get("name") != LANGS[code]:
            print("%s: code or name wrong" % code)
            errors += 1
        have = {}
        for it in items:
            k, v = it.get("k", ""), it.get("v", "")
            if k in have:
                print("%s: duplicate %r" % (code, k))
                errors += 1
            have[k] = v
            if k not in keys:
                print("%s: stale key (not in LocVi.cs) %r" % (code, k))
            for p in problems(k, v):
                print("%s: %s: %r -> %r" % (code, p, k, v))
                errors += 1
        miss = keys - set(have)
        print("%s: %d translated, %d missing" % (code, len(have), len(miss)))
        if miss:
            errors += 1
    print("errors: %d" % errors)
    sys.exit(1 if errors else 0)


def used_chars(codes):
    chars = set()
    for code in codes:
        for it in read_lang(code)["items"]:
            chars.update(it["v"])
    for name in ALL_NAMES:
        chars.update(name)
    return chars


def cmd_chars(codes):
    chars = sorted(c for c in used_chars(codes) if ord(c) > 0x24F)
    print("".join(chars))
    print("%d characters" % len(chars), file=sys.stderr)


FONT_SOURCES = {
    "NotoSansJP": "https://raw.githubusercontent.com/google/fonts/main/ofl/notosansjp/NotoSansJP%5Bwght%5D.ttf",
    "NotoSansKR": "https://raw.githubusercontent.com/google/fonts/main/ofl/notosanskr/NotoSansKR%5Bwght%5D.ttf",
}
LICENSE_URL = "https://raw.githubusercontent.com/google/fonts/main/ofl/notosansjp/OFL.txt"
WEIGHTS = {"Regular": 400, "Bold": 700}


def cmd_fonts():
    import urllib.request
    from fontTools.ttLib import TTFont
    from fontTools.varLib import instancer
    from fontTools import subset

    os.makedirs(FONT_DIR, exist_ok=True)
    cache = os.path.join(ROOT, "Temp", "cjk-fonts")
    os.makedirs(cache, exist_ok=True)
    # Kana and Hangul are small: keep them whole, so a new text rarely needs a new font. Kanji: only the used ones.
    keep = set(range(0x20, 0x7F)) | set(range(0x3000, 0x3100)) | set(range(0xFF00, 0xFFF0))
    keep |= set(range(0x1100, 0x1200)) | set(range(0x3130, 0x3190))
    jp = keep | {ord(c) for c in used_chars(["ja"])}
    kr = keep | {ord(c) for c in used_chars(["ko"])}
    for family, url in FONT_SOURCES.items():
        src = os.path.join(cache, family + ".ttf")
        if not os.path.exists(src):
            print("download " + url)
            urllib.request.urlretrieve(url, src)
        for style, wght in WEIGHTS.items():
            font = TTFont(src)
            font = instancer.instantiateVariableFont(font, {"wght": wght})
            opts = subset.Options()
            opts.layout_features = ["*"]
            opts.name_IDs = ["*"]
            opts.notdef_outline = True
            sub = subset.Subsetter(opts)
            sub.populate(unicodes=sorted(jp if family.endswith("JP") else kr))
            sub.subset(font)
            out = os.path.join(FONT_DIR, "%s-%s.ttf" % (family, style))
            font.save(out)
            print("%s (%d KB)" % (os.path.relpath(out, ROOT), os.path.getsize(out) // 1024))
    lic = os.path.join(FONT_DIR, "OFL.txt")
    if not os.path.exists(lic):
        urllib.request.urlretrieve(LICENSE_URL, lic)


def main(argv):
    if len(argv) < 2:
        print(__doc__)
        return
    cmd = argv[1]
    if cmd == "keys":
        cmd_keys()
    elif cmd == "missing":
        cmd_missing(argv[2])
    elif cmd == "check":
        cmd_check()
    elif cmd == "chars":
        cmd_chars(argv[2:] or list(LANGS))
    elif cmd == "fonts":
        cmd_fonts()
    else:
        print(__doc__)


if __name__ == "__main__":
    # Windows consoles default to a code page that cannot print Vietnamese or CJK text.
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    main(sys.argv)

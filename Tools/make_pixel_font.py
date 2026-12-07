# -*- coding: utf-8 -*-
"""Dựng file .ttf từ đúng font pixel 5x7 của game (Assets/Scripts/Beach/Pixel/PixelFont.cs).
Đọc bảng glyph + quy tắc ghép dấu y hệt PixelFont.Layout -> mỗi ký tự (cả chữ thường, chữ có dấu tiếng Việt dựng sẵn)
thành một glyph hình vuông pixel. 1 pixel = 100 đơn vị, unitsPerEm = 1300 (= 1 dòng 13 px).
Chạy:  python Tools/make_pixel_font.py   (cần: pip install fonttools)
"""
import re, sys, io, os, unicodedata
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "Scripts", "Beach", "Pixel", "PixelFont.cs")
FONT_DIR = os.path.join(ROOT, "Assets", "Fonts")
PX = 100
ABOVE, GLYPH_H, LINE_H = 4, 7, 13

src = io.open(SRC, encoding="utf-8").read()
glyphs = {}
for m in re.finditer(r"\['(\'|[^'])'\]\s*=\s*new\[\]\s*\{([^}]*)\}", src):
    k = m.group(1).replace("\'", "'")
    rows = re.findall(r'"([^"]*)"', m.group(2))
    glyphs[k] = rows
# dấu nháy đơn viết trong C# là ['\''] – đọc riêng
_i = src.find("['" + "\\" + "'']")
if _i >= 0:
    _m = re.search(r"\{([^}]*)\}", src[_i:])
    glyphs["'"] = re.findall(r'"([^"]*)"', _m.group(1))
assert 'A' in glyphs and len(glyphs['A']) == 7, "không đọc được bảng glyph"

ACUTE = [(3, -2), (2, -1)]; GRAVE = [(1, -2), (2, -1)]; HOOK = [(1, -3), (2, -3), (3, -2), (2, -1)]
TILDE = [(0, -1), (1, -2), (2, -1), (3, -2)]; DOTB = [(2, 8)]; CIRC = [(2, -2), (1, -1), (3, -1)]
BREVE = [(1, -2), (3, -2), (2, -1)]; DIAER = [(1, -2), (3, -2)]; HORN = [(5, -1), (5, 0), (4, 0)]
MARKS = {'́': ACUTE, '̀': GRAVE, '̉': HOOK, '̃': TILDE, '̣': DOTB,
         '̂': CIRC, '̆': BREVE, '̛': HORN, '̈': DIAER}
TONES = set('́̀̉̃')

def layout(ch):
    """Giống PixelFont.Layout cho 1 ký tự: trả (rows, marks, width) hoặc None nếu không hỗ trợ."""
    d = unicodedata.normalize('NFD', ch.upper())
    g = None
    for c in d:
        if 0x300 <= ord(c) <= 0x36F and g is not None:
            pts = MARKS.get(c, [])
            off = (2, -1) if g['hat'] and c in TONES else (0, 0)
            if c in ('̂', '̆'): g['hat'] = True
            if c == '̛' and len(g['rows'][0]) >= 5: g['w'] = max(g['w'], 6)
            for (x, y) in pts:
                qx, qy = x + off[0], y + off[1]
                if qy < -ABOVE: qy = -ABOVE
                g['marks'].append((qx, qy)); g['w'] = max(g['w'], qx + 1)
            continue
        if g is not None: return None          # nhiều ký tự gốc: bỏ
        if c not in glyphs: return None
        g = {'rows': glyphs[c], 'marks': [], 'w': len(glyphs[c][0]), 'hat': False}
    return g

def pixels(g):
    s = set()
    for r, row in enumerate(g['rows']):
        for k, c in enumerate(row):
            if c == '#': s.add((k, r))
    for p in g['marks']: s.add(p)
    return s

def draw(pen, px):
    # gộp từng hàng thành dải ngang -> ít đường viền; toạ độ: hàng r (0 = đỉnh chữ) -> y = (7 - r - 1) * PX
    rows = {}
    for (x, y) in px: rows.setdefault(y, []).append(x)
    for y, xs in rows.items():
        xs.sort(); start = prev = xs[0]
        runs = []
        for x in xs[1:]:
            if x == prev + 1: prev = x; continue
            runs.append((start, prev)); start = prev = x
        runs.append((start, prev))
        y0, y1 = (GLYPH_H - y - 1) * PX, (GLYPH_H - y) * PX
        for a, b in runs:
            x0, x1 = a * PX, (b + 1) * PX
            pen.moveTo((x0, y0)); pen.lineTo((x0, y1)); pen.lineTo((x1, y1)); pen.lineTo((x1, y0)); pen.closePath()   # chiều kim đồng hồ

# ký tự cần có: mọi glyph gốc + chữ thường + toàn bộ chữ Việt có dấu (hoa / thường)
chars = set(glyphs.keys())
chars |= set(c.lower() for c in glyphs.keys())
for cp in list(range(0xC0, 0x250)) + list(range(0x1EA0, 0x1F00)):
    chars.add(chr(cp))
chars.add(' ')

def dilate(px, grow):
    """grow 0: chữ thường · 4: viền 4 hướng (PixelCanvas.Outline) · 8: viền cả đường chéo (Outline(..., true))."""
    if grow == 0: return px
    nb = [(-1, 0), (1, 0), (0, -1), (0, 1)] + ([(-1, -1), (1, -1), (-1, 1), (1, 1)] if grow == 8 else [])
    out = set(px)
    for (x, y) in px:
        for dx, dy in nb: out.add((x + dx, y + dy))
    return out

def build(out, family, grow):
    order = ['.notdef', 'space']
    cmap, advance, drawn = {}, {'.notdef': (500, 0), 'space': (4 * PX, 0)}, {}
    cmap[ord(' ')] = 'space'
    for ch in sorted(chars):
        if ch == ' ': continue
        g = layout(ch)
        if g is None: continue
        name = 'uni%04X' % ord(ch)
        order.append(name); cmap[ord(ch)] = name
        advance[name] = ((g['w'] + 1) * PX, 0)
        drawn[name] = dilate(pixels(g), grow)
    # khoảng trắng không ngắt
    cmap[0xA0] = 'space'

    fb = FontBuilder(LINE_H * PX, isTTF=True)
    fb.setupGlyphOrder(order)
    fb.setupCharacterMap(cmap)
    glyf = {}
    for name in order:
        pen = TTGlyphPen(None)
        if name == '.notdef':
            pen.moveTo((0, 0)); pen.lineTo((0, 700)); pen.lineTo((400, 700)); pen.lineTo((400, 0)); pen.closePath()
        elif name in drawn: draw(pen, drawn[name])
        glyf[name] = pen.glyph()
    fb.setupGlyf(glyf)
    fb.setupHorizontalMetrics(advance)
    asc, desc = (ABOVE + GLYPH_H) * PX, -2 * PX
    fb.setupHorizontalHeader(ascent=asc, descent=desc)
    fb.setupNameTable({'familyName': family, 'styleName': 'Regular'})
    fb.setupOS2(sTypoAscender=asc, sTypoDescender=desc, sTypoLineGap=0, usWinAscent=asc, usWinDescent=-desc)
    fb.setupPost()
    os.makedirs(os.path.dirname(out), exist_ok=True)
    fb.save(out)
    print("OK", out, len(order) - 2, "ký tự")

build(os.path.join(FONT_DIR, "BienDaoPixel.ttf"), "BienDao Pixel", 0)
build(os.path.join(FONT_DIR, "BienDaoPixel-Outline.ttf"), "BienDao Pixel Outline", 4)
build(os.path.join(FONT_DIR, "BienDaoPixel-Outline8.ttf"), "BienDao Pixel Outline8", 8)

import json, re, math, sys
from PIL import Image, ImageDraw, ImageFont
out, font_path, sprites_json = sys.argv[1], sys.argv[2], sys.argv[3]
W, H = 2048, 1024
S = 4  # supersampling
atlas = Image.new('RGBA', (W, H), (0, 0, 0, 0))
sprites = json.load(open(sprites_json))
CH = {'Comma point': ';', 'Double point': ':', 'Underline': '_', 'Akzent': "'", 'asterisk': '*',
      'double quote': '"', 'comma': ',', 'Point': '.', 'minus': '-', 'hash': '#', 'plus': '+',
      'Gravis': '\u00b4', 'call': '!', 'Section mark': '\u00a7', 'Dollar sign': '$', 'percent': '%',
      'and': '&', 'slash_R': '/', 'Clip_L': '(', 'Clip_R': ')', 'equals': '=', 'Question mark': '?',
      '"\\xDF"': '\u00df', 'slash_L': '\\', 'arrow_L': '<', 'arrow_R': '>'}

def glyph(text, w, h, color):
    # Same font size and baseline for every cell, so the letters line up in a word.
    # A glyph wider than its cell is narrowed, not shrunk, so it keeps its height.
    cap = 44 * S
    size = 10
    while ImageFont.truetype(font_path, size).getbbox('H', anchor='ls')[1] * -1 < cap:
        size += 2
    f = ImageFont.truetype(font_path, size)
    l, t, r, b = f.getbbox(text, anchor='ls')
    gw = r - l
    room = (w - 6) * S
    cw = max(w * S, gw + 8 * S)
    big = Image.new('L', (cw, h * S), 0)
    d = ImageDraw.Draw(big)
    d.text(((cw - gw) / 2 - l, 52 * S), text, font=f, fill=255, anchor='ls')
    if gw > room:
        bb = big.getbbox()
        g = big.crop((bb[0], 0, bb[2], h * S)).resize((room, h * S), Image.LANCZOS)
        big = Image.new('L', (w * S, h * S), 0)
        big.paste(g, (3 * S, 0))
    m = big.resize((w, h), Image.LANCZOS)
    cell = Image.new('RGBA', (w, h), color + (0,))
    cell.putalpha(m)
    return cell

def bubble(kind, w, h):
    im = Image.new('L', (w * S, h * S), 0)
    d = ImageDraw.Draw(im)
    s = lambda *v: [x * S for x in v]
    if kind in ('1', '2', '3'):
        top = {'1': 26, '2': 30, '3': 34}[kind]
        d.rounded_rectangle(s(14, top, 242, 196), radius=44 * S, fill=255)
        d.polygon(s(150, 190, 182, 190, 160, 234), fill=255)
    elif kind == '4':
        d.ellipse(s(26, 18, 246, 170), fill=255)
        d.ellipse(s(52, 168, 92, 200), fill=255)
        d.ellipse(s(30, 208, 52, 226), fill=255)
    elif kind == '5':
        d.ellipse(s(16, 40, 240, 200), fill=255)
        d.polygon(s(108, 190, 150, 190, 118, 228), fill=255)
    elif kind == '6':
        cx, cy, n = 128, 132, 18
        pts = []
        for i in range(n * 2):
            a = math.pi * i / n
            r = 112 if i % 2 == 0 else 84
            pts += [cx + r * math.cos(a), cy + r * 0.82 * math.sin(a)]
        d.polygon(s(*pts), fill=255)
    elif kind == '7':
        d.ellipse(s(46, 10, 200, 228), fill=255)
        d.polygon(s(96, 214, 130, 214, 104, 250), fill=255)
    elif kind == 'Infobox':
        d.rounded_rectangle(s(10, 10, 246, 246), radius=48 * S, fill=255)
    m = im.resize((w, h), Image.LANCZOS)
    cell = Image.new('RGBA', (w, h), (255, 255, 255, 0))
    cell.putalpha(m)
    return cell

for sp in sprites:
    n = sp['name']; x, y, w, h = int(sp['x']), int(sp['y']), int(sp['w']), int(sp['h'])
    top = H - y - h
    if n.startswith('+Speechbubble_'):
        cell = bubble(n.split('_', 1)[1], w, h)
    elif n == '+Speechbox_Black':
        cell = Image.new('RGBA', (w, h), (0, 0, 0, 255))
    elif n == '+Speechbox_Universalcolor':
        cell = Image.new('RGBA', (w, h), (255, 255, 255, 255))
    elif re.fullmatch(r'[+-]\d+', n):
        cell = glyph(n.replace('-', '\u2212') if n.startswith('-') else n, w, h, (255, 255, 255))
    else:
        if n == '"\\xDF-"':
            black, base = True, '"\\xDF"'
        else:
            black = n.endswith('-') and len(n) > 1
            base = n[:-1] if black else n
        text = CH.get(base, base)
        if len(text) != 1:
            raise SystemExit('unmapped: ' + n)
        cell = glyph(text, w, h, (0, 0, 0) if black else (255, 255, 255))
    atlas.paste(cell, (x, top))
atlas.save(out)
print('ok', out)

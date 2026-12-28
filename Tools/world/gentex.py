#!/usr/bin/env python3
"""Draws the town's printed things: shop signs, posters, tape, boards, street plates, broken glass, shutters.
Writes Assets/ZB/Art/World/Gen/*_d.png (and _m, _n) and Resources/World/signs.txt (names in the order of the sign sheet).
Run with Tools/.venv/bin/python."""
import math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops
from scipy.ndimage import gaussian_filter
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '../../Assets/ZB/Art/World/Gen/'); RES = os.path.join(HERE, '../../Assets/ZB/Resources/World/'); os.makedirs(OUT, exist_ok=True)
random.seed(7); R = np.random.RandomState(7); F = '/System/Library/Fonts/'; S = F + 'Supplemental/'
FONTS = [f for f in [S + 'Didot.ttc', S + 'Futura.ttc', S + 'Copperplate.ttc', S + 'Bodoni 72.ttc', S + 'Rockwell.ttc', S + 'GillSans.ttc', S + 'Baskerville.ttc', S + 'Impact.ttf', S + 'Georgia Bold.ttf', F + 'Avenir Next.ttc', S + 'Arial Narrow Bold.ttf', S + 'Phosphate.ttc'] if os.path.exists(f)]
def font(name, size): p = next((f for f in FONTS if name in f), FONTS[0]); return ImageFont.truetype(p, size)
def fit(d, text, name, w, h):
    s = int(h * 1.2)
    while s > 8:
        f = font(name, s); b = d.textbbox((0, 0), text, font=f)
        if b[2] - b[0] <= w and b[3] - b[1] <= h: return f, b
        s = int(s * .94)
    return f, b
def text(d, box, t, name, fill, **k):
    x0, y0, x1, y1 = box; f, b = fit(d, t, name, x1 - x0, y1 - y0); d.text(((x0 + x1 - b[0] - b[2]) / 2, (y0 + y1 - b[1] - b[3]) / 2), t, font=f, fill=fill, **k)
def noise(h, w, cell, seed=0, o=4):
    r = np.random.RandomState(seed); a = np.zeros((h, w), np.float32); k = 1.; t = 0
    for i in range(o): c = max(2, cell >> i); a += k * np.asarray(Image.fromarray(r.rand(h // c + 3, w // c + 3).astype(np.float32)).resize((w, h), Image.BICUBIC)); t += k; k *= .55
    a /= t; return np.clip((a - a.min()) / (a.max() - a.min()), 0, 1)
def age(im, amount=.5, seed=1, rust=False):
    """Fades, scratches and dirties a printed picture."""
    a = np.asarray(im.convert('RGB')).astype(np.float32) / 255; h, w = a.shape[:2]; n = noise(h, w, 160, seed); f = noise(h, w, 18, seed + 1); run = noise(h, w // 6 + 1, 40, seed + 2); run = np.asarray(Image.fromarray(gaussian_filter(run, (40, .6))).resize((w, h)))
    a = a * (1 - amount * .45 * n[..., None]) * (1 - amount * .55 * np.clip(run - .5, 0, 1)[..., None] * 2); g = a.mean(2, keepdims=True); a = a + (g - a) * amount * .35
    chip = np.clip((f * .6 + n * .4 - (.80 - .12 * amount)) * 14, 0, 1)[..., None]; a = a * (1 - chip) + np.array([.24, .15, .10] if rust else [.52, .50, .46]) * chip; return Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))
def mask(name, size, smooth, metal=0, extra=None):
    n = noise(size[1] // 4, size[0] // 4, 40, 5); s = np.clip(smooth * (.55 + .7 * n), 0, 1); Image.fromarray(np.dstack([np.full_like(s, metal), np.ones_like(s), np.full_like(s, .5), s]).__mul__(255).astype(np.uint8), 'RGBA').save(OUT + name + '_m.png')

# ---------------------------------------------------------------- shop signs: 2 columns, 16 rows
NAMES = ['PHARMACIE', 'CAFÉ DE LA HALLE', 'TABAC', 'BOULANGERIE', 'BOUCHERIE', 'LIBRAIRIE', 'COIFFEUR', 'HÔTEL DU LION', 'QUINCAILLERIE', 'ÉPICERIE', 'PRESSING', 'FLEURISTE', 'OPTIQUE', 'GARAGE', 'MERCERIE', 'BANQUE', 'CAVISTE', 'RESTAURANT', 'ANTIQUITÉS', 'LAVERIE', 'BAR LE BEFFROI', 'AUTO-ÉCOLE', 'CRÊPERIE', 'PRIMEUR',
         'STATION-SERVICE', 'CORDONNERIE', 'JOURNAUX', 'TISSUS', 'JOUETS', 'À LOUER', 'HORLOGERIE', 'MAIRIE']
STYLE = [((12, 74, 44), (235, 245, 235), 'Futura'), ((92, 22, 20), (238, 208, 140), 'Didot'), ((150, 22, 18), (250, 240, 228), 'Impact'), ((58, 34, 20), (232, 196, 128), 'Bodoni'), ((128, 20, 22), (245, 236, 220), 'Rockwell'), ((20, 38, 66), (226, 206, 160), 'Baskerville'), ((210, 206, 196), (40, 40, 44), 'GillSans'), ((24, 24, 26), (220, 180, 96), 'Copperplate')]
W, H = 4096, 4096; cw, ch = W // 2, H // 16; im = Image.new('RGB', (W, H))
for i, n in enumerate(NAMES):
    bg, fg, fo = STYLE[(i * 5 + i // 8) % 8] if i > 2 else STYLE[i]; c = Image.new('RGB', (cw, ch), bg); d = ImageDraw.Draw(c); m = 16
    if i % 3 != 1: d.rectangle([m, m, cw - m, ch - m], outline=fg, width=5 if i % 2 else 3)
    text(d, (110, 44, cw - 110, ch - 44), n, fo, (0, 0, 0)); c = c.filter(ImageFilter.GaussianBlur(5)); d = ImageDraw.Draw(c); d.rectangle([m, m, cw - m, ch - m], outline=fg, width=4) if i % 3 != 1 else None; text(d, (110, 40, cw - 110, ch - 48), n, fo, fg)
    im.paste(age(c, .55 if i < 24 else .95, i), ((i % 2) * cw, (i // 2) * ch))
im.save(OUT + 'enseignes_d.png'); mask('enseignes', (W, H), .5); open(RES + 'signs.txt', 'w').write('\n'.join(NAMES))

# ---------------------------------------------------------------- posters: 4 columns, 2 rows, torn at the edges
def poster(k):
    w, h = 1024, 1448; c = Image.new('RGB', (w, h), (226, 218, 198)); d = ImageDraw.Draw(c); T = lambda y0, y1, t, f, fill, m=70: text(d, (m, y0, w - m, y1), t, f, fill)
    if k == 0: d.rectangle([0, 0, w, h], fill=(222, 178, 20)); d.rectangle([40, 40, w - 40, h - 40], outline=(20, 18, 14), width=22); T(110, 330, 'ZONE DE', 'Impact', (20, 18, 14)); T(330, 560, 'QUARANTAINE', 'Impact', (20, 18, 14)); d.polygon([(512, 620), (760, 1050), (264, 1050)], fill=(20, 18, 14)); T(760, 1010, '!', 'Impact', (222, 178, 20), 440); T(1110, 1240, 'ACCÈS INTERDIT', 'Impact', (150, 20, 16)); T(1260, 1360, 'PRÉFECTURE', 'Arial', (20, 18, 14), 240)
    if k == 1: T(90, 180, 'RÉPUBLIQUE FRANÇAISE', 'Didot', (20, 20, 26)); d.line([120, 210, w - 120, 210], fill=(20, 20, 26), width=5); T(260, 440, 'COUVRE-FEU', 'Impact', (150, 20, 18)); T(470, 620, 'DE 20 H À 6 H', 'Impact', (20, 20, 26)); [d.line([120, y, w - 120 - R.randint(0, 300), y], fill=(60, 58, 60), width=9) for y in range(720, 1180, 36)]; T(1230, 1330, 'LE PRÉFET', 'Didot', (20, 20, 26), 480)
    if k == 2: d.rectangle([0, 0, w, 420], fill=(30, 60, 110)); T(80, 220, 'AVIS À LA', 'Futura', (240, 236, 224)); T(220, 370, 'POPULATION', 'Futura', (240, 236, 224)); T(480, 600, "NE BUVEZ PAS L'EAU", 'Impact', (30, 30, 34)); T(620, 740, 'DU ROBINET', 'Impact', (30, 30, 34)); d.ellipse([360, 800, 664, 1104], outline=(160, 24, 20), width=34); d.line([405, 1060, 620, 845], fill=(160, 24, 20), width=34); d.polygon([(512, 850), (570, 980), (512, 1050), (454, 980)], fill=(40, 80, 140)); T(1180, 1300, 'DISTRIBUTION : MAIRIE', 'Arial', (30, 30, 34))
    if k == 3: T(90, 280, 'DISPARUE', 'Impact', (160, 24, 20)); d.rectangle([262, 330, 762, 930], fill=(120, 116, 108)); d.ellipse([400, 420, 624, 700], fill=(176, 160, 146)); d.pieslice([330, 660, 694, 1100], 180, 360, fill=(70, 70, 84)); d.pieslice([380, 380, 644, 640], 180, 360, fill=(54, 40, 32)); d.rectangle([262, 930, 762, 1100], fill=(226, 218, 198)); T(980, 1080, 'JEANNE, 9 ANS', 'Futura', (30, 30, 34)); [d.line([150, y, w - 150, y], fill=(80, 78, 76), width=8) for y in range(1130, 1330, 40)]
    if k == 4: c.paste((120, 28, 40), [0, 0, w, h]); [d.pieslice([-300, 200, w + 300, h + 800], a, a + 9, fill=(212, 160, 60)) for a in range(180, 360, 18)]; d.ellipse([312, 480, 712, 880], fill=(236, 220, 180)); T(80, 300, 'BAL DU 14 JUILLET', 'Rockwell', (244, 230, 200)); T(1130, 1330, 'PLACE DU MARCHÉ', 'Rockwell', (244, 230, 200))
    if k == 5: c.paste((22, 34, 60), [0, 0, w, h]); d.polygon([(512, 260), (930, 900), (94, 900)], fill=(188, 40, 34)); [d.polygon([(512, 260), (94 + i * 209, 900), (198 + i * 209, 900)], fill=(236, 224, 196)) for i in range(4)]; T(60, 240, 'CIRQUE ZAMBELLI', 'Phosphate', (236, 200, 90)); T(980, 1120, 'LIONS  CLOWNS', 'Futura', (236, 224, 196)); T(1180, 1340, 'DU 3 AU 9 OCTOBRE', 'Futura', (236, 200, 90))
    if k == 6: c.paste((206, 196, 168), [0, 0, w, h]); T(90, 260, 'FÊTE DE LA', 'Bodoni', (40, 70, 50)); T(270, 470, 'SAINT-ROCH', 'Bodoni', (40, 70, 50)); [d.ellipse([512 + r_ * math.cos(a) - 26, 800 + r_ * math.sin(a) - 26, 512 + r_ * math.cos(a) + 26, 800 + r_ * math.sin(a) + 26], fill=[(170, 50, 36), (200, 150, 50), (50, 90, 110)][j % 3]) for j, (r_, a) in enumerate((r_, a) for r_ in (90, 170, 250) for a in np.linspace(0, 6.283, int(r_ / 9)))]; T(1150, 1330, 'MANÈGES ET VIN CHAUD', 'Bodoni', (40, 70, 50))
    if k == 7: T(100, 260, "POINT D'ÉVACUATION", 'Impact', (240, 240, 236)); d.rectangle([0, 0, w, h], fill=(24, 92, 58)); T(110, 270, "ÉVACUATION", 'Impact', (240, 240, 236)); d.polygon([(200, 660), (600, 660), (600, 500), (880, 780), (600, 1060), (600, 900), (200, 900)], fill=(240, 240, 236)); T(1150, 1330, 'GRANDE RUE', 'Impact', (240, 240, 236))
    return c
sheet = Image.new('RGBA', (4096, 2896))
for k in range(8):
    c = age(poster(k), .8, 50 + k); w, h = c.size; n = noise(h, w, 90, 70 + k); e = np.minimum(np.minimum(*np.meshgrid(np.minimum(np.arange(w), w - 1 - np.arange(w)), np.minimum(np.arange(h), h - 1 - np.arange(h)))), 999); al = (e > 6 + 46 * np.clip(n - .45, 0, 1) * 2) & ~((n > .80) & (e < 260)); a = np.asarray(c).astype(np.float32); cr = noise(h, w, 260, 90 + k, 2); fold = np.abs(((np.arange(w)[None] / w + cr * .1) * 3) % 1 - .5) < .004; a = a * (1 - .3 * fold[..., None]); sheet.paste(Image.fromarray(np.dstack([a, al * 255]).astype(np.uint8), 'RGBA'), ((k % 4) * 1024, (k // 4) * 1448))
sheet.resize((2048, 1448), Image.LANCZOS).save(OUT + 'affiches_d.png'); mask('affiches', (2048, 1448), .3)

# ---------------------------------------------------------------- tape, boards, plates
im = Image.new('RGB', (2048, 256)); d = ImageDraw.Draw(im); d.rectangle([0, 0, 2048, 128], fill=(214, 170, 20)); d.rectangle([0, 128, 2048, 256], fill=(210, 206, 198))
for i in range(2): text(d, (i * 1024 + 40, 26, i * 1024 + 984, 102), 'QUARANTAINE  NE PAS FRANCHIR', 'Impact', (16, 14, 12))
for i in range(-2, 18): d.polygon([(i * 128, 256), (i * 128 + 64, 256), (i * 128 + 192, 128), (i * 128 + 128, 128)], fill=(170, 22, 18))
age(im, .4, 3).save(OUT + 'rubans_d.png'); mask('rubans', (2048, 256), .6)
im = Image.new('RGBA', (2048, 2048), (0, 0, 0, 0)); d = ImageDraw.Draw(im); C = 512
def cell(i): return (i % 4) * C, (i // 4) * C
x, y = cell(0); d.ellipse([x + 8, y + 8, x + 504, y + 504], fill=(176, 20, 18, 255)); d.rectangle([x + 80, y + 210, x + 432, y + 302], fill=(236, 234, 228, 255))
x, y = cell(1); d.polygon([(x + 256 + 250 * math.cos(a), y + 256 + 250 * math.sin(a)) for a in [math.radians(22.5 + 45 * i) for i in range(8)]], fill=(236, 234, 228, 255)); d.polygon([(x + 256 + 234 * math.cos(a), y + 256 + 234 * math.sin(a)) for a in [math.radians(22.5 + 45 * i) for i in range(8)]], fill=(176, 20, 18, 255)); text(d, (x + 70, y + 170, x + 442, y + 342), 'STOP', 'Arial', (240, 238, 232, 255))
def board(i, bg, fg, *rows, w=512, h=512, f='Impact'):
    x, y = cell(i); d.rectangle([x + 2, y + 2, x + w - 2, y + h - 2], fill=(*bg, 255)); d.rectangle([x + 14, y + 14, x + w - 14, y + h - 14], outline=(*fg, 255), width=8); n = len(rows)
    for j, r in enumerate(rows): text(d, (x + 40, y + 34 + j * (h - 68) / n, x + w - 40, y + 26 + (j + 1) * (h - 68) / n), r, f, (*fg, 255))
board(2, (222, 178, 20), (20, 18, 14), 'ZONE', 'INTERDITE', 'DANGER'); board(3, (222, 178, 20), (20, 18, 14), 'POINT DE', 'CONTRÔLE'); board(4, (166, 24, 20), (240, 236, 226), 'HALTE', 'ARMÉE', 'FRANÇAISE'); board(5, (30, 72, 130), (240, 240, 236), 'P', f='Futura'); board(6, (24, 92, 58), (240, 240, 236), 'CENTRE-VILLE', 'GARE', 'ÉGLISE', f='Arial'); board(7, (236, 234, 228), (30, 30, 34), 'SP95 1,489', 'SP98 1,562', 'GAZOLE 1,398', f='Arial')
x, y = cell(8); d.polygon([(x + 256, y + 10), (x + 504, y + 456), (x + 8, y + 456)], fill=(176, 20, 18, 255)); d.polygon([(x + 256, y + 86), (x + 436, y + 416), (x + 76, y + 416)], fill=(236, 234, 228, 255)); text(d, (x + 200, y + 180, x + 312, y + 400), '!', 'Impact', (20, 20, 20, 255)); board(9, (236, 234, 228), (166, 24, 20), 'ENTRÉE', 'DÉCONTAMINATION'); board(10, (60, 66, 44), (226, 220, 200), 'EAU', 'POTABLE'); board(11, (222, 178, 20), (20, 18, 14), 'ROUTE', 'BARRÉE', f='Arial')
rg = age(im.convert('RGB'), .75, 9, True); rg = rg.convert('RGBA'); rg.putalpha(im.split()[3]); rg.save(OUT + 'panneaux_d.png'); mask('panneaux', (2048, 2048), .55)
STREETS = ['GRANDE RUE', 'RUE DU COUCHANT', 'RUE DU LEVANT', 'RUE DU NORD', 'RUE DES LILAS', 'RUE DU MAIL', 'RUE DE LA HALLE', 'RUE DU MOULIN', 'RUE DE LA GARE', 'RUE DU PARC', 'RUE DE LA POMPE', 'RUE DES TANNEURS', "RUE DE L'ORME", 'RUE DU CLOÎTRE', 'RUE DE LA SACRISTIE', 'RUE DU CHAT-QUI-DORT', 'RUE DE LA FORGE', 'PLACE DU MARCHÉ']
im = Image.new('RGB', (2048, 2048), (12, 26, 74)); d = ImageDraw.Draw(im)
for i, n in enumerate(STREETS):
    x, y = (i % 3) * 682, (i // 3) * 341; d.rectangle([x + 4, y + 4, x + 678, y + 337], fill=(14, 40, 104)); d.rectangle([x + 16, y + 16, x + 666, y + 325], outline=(34, 104, 72), width=14); d.rectangle([x + 30, y + 30, x + 652, y + 311], outline=(230, 230, 222), width=5); w = n.split(' '); k = 2 if len(w) > 2 else 1; rows = [' '.join(w[:k]), ' '.join(w[k:])]
    for j, r in enumerate(rows): text(d, (x + 60, y + 52 + j * 120, x + 622, y + 162 + j * 120), r, 'Futura', (234, 234, 226))
age(im, .4, 12, True).save(OUT + 'plaques_d.png'); mask('plaques', (2048, 2048), .8)

# ---------------------------------------------------------------- broken glass: teeth round the edge, spider cracks
n = 1024; g = Image.new('L', (n, n), 0); cr = Image.new('L', (n, n), 0); d = ImageDraw.Draw(g); q = ImageDraw.Draw(cr); c = (n * .5, n * .52); pts = []
for i in range(38): a = i / 38 * 6.283 + R.uniform(-.06, .06); r = n * R.uniform(.20, .47) if i % 2 else n * R.uniform(.40, .62); pts.append((c[0] + r * math.cos(a), c[1] + r * math.sin(a)))
d.rectangle([0, 0, n, n], fill=255); d.polygon(pts, fill=0)
for i in range(46):
    a = R.uniform(0, 6.283); p = np.array(c); 
    for j in range(14): e = p + 60 * np.array([math.cos(a), math.sin(a)]); q.line([*p, *e], fill=210, width=2); p = e; a += R.uniform(-.16, .16)
for r in range(90, 700, 70): q.polygon([(c[0] + r * R.uniform(.9, 1.1) * math.cos(a), c[1] + r * R.uniform(.9, 1.1) * math.sin(a)) for a in np.linspace(0, 6.283, 26)], outline=170)
v = np.asarray(cr).astype(np.float32) / 255; Image.fromarray(np.dstack([(v * 190 + 34)] * 3 + [np.asarray(g)]).astype(np.uint8), 'RGBA').save(OUT + 'vitre_brisee_d.png'); mask('vitre_brisee', (n, n), 1.)

# ---------------------------------------------------------------- roller shutter, dented and sprayed
w, h = 1024, 1280; yy = np.arange(h)[:, None]; sl = (np.sin(yy / h * 2 * np.pi * 26) * .5 + .5); a = np.repeat(.30 + .20 * sl, w, 1) * (.8 + .35 * noise(h, w, 200, 31)); im = Image.fromarray((np.clip(np.dstack([a, a * 1.01, a * 1.02]), 0, 1) * 255).astype(np.uint8)); d = ImageDraw.Draw(im, 'RGBA'); f = font('Impact', 200)
t = Image.new('L', (w, h), 0); q = ImageDraw.Draw(t); q.text((130, 420), 'ILS SONT', font=font('Impact', 190), fill=235); q.text((190, 640), 'DEDANS', font=font('Impact', 210), fill=235); [q.line([x, 860, x + R.randint(-4, 4), 860 + R.randint(40, 260)], fill=200, width=7) for x in (230, 380, 460, 610, 700)]; t = t.rotate(4).filter(ImageFilter.GaussianBlur(3)); im.paste((140, 16, 12), (0, 0), t); im = age(im, .6, 33, True); im.save(OUT + 'rideaufer_d.png')
dn = np.cos(yy / h * 2 * np.pi * 26) * .55; Image.fromarray((np.dstack([np.full((h, w), .5), np.repeat(.5 + dn * .5, w, 1), np.full((h, w), .85)]) * 255).astype(np.uint8)).save(OUT + 'rideaufer_n.png'); mask('rideaufer', (w, h), .6, .6)
# ---------------------------------------------------------------- fallen leaves, one by one. Alpha is each leaf's rank: the shader lets the highest through first, so a drift thins out leaf by leaf
n = 2048; col = Image.new('RGB', (n, n), (40, 32, 22)); rank = Image.new('L', (n, n), 0); hx = np.zeros((n, n, 2), np.float32); dc, dr = ImageDraw.Draw(col), ImageDraw.Draw(rank); slope = Image.new('RGB', (n, n), (128, 128, 255)); ds = ImageDraw.Draw(slope)
PAL = [(104, 70, 30), (84, 52, 26), (122, 92, 40), (66, 44, 26), (92, 40, 22), (110, 84, 52), (74, 66, 34), (52, 38, 26)]
def leaf_shape(kind):
    if kind == 0: return [(math.sin(t) * (.34 + .10 * math.cos(3 * t)), -math.cos(t) * .5) for t in np.linspace(0, 6.283, 22)]                                   # linden
    r = [.5, .22, .46, .20, .40, .17, .30, .08]; L = [(math.sin(i * .42) * r[i], -math.cos(i * .42) * r[i]) for i in range(8)]; return L + [(-x, y) for x, y in L[::-1]]  # plane tree
order = np.sort(R.rand(1500))
for k in range(1500):
    x, y, a, s_ = R.rand() * n, R.rand() * n, R.rand() * 6.283, R.uniform(52, 104); q = leaf_shape(R.randint(2)); c = PAL[R.randint(len(PAL))]; f = R.uniform(.6, 1.15); c = tuple(int(v * f) for v in c); ca, sa = math.cos(a), math.sin(a); tilt = (128 + int(R.uniform(-34, 34)), 128 + int(R.uniform(-34, 34)), 240)
    for ox in (-n, 0, n):
        for oy in (-n, 0, n):
            if not (-80 < x + ox < n + 80 and -80 < y + oy < n + 80): continue
            P = [(x + ox + (u * ca - v * sa) * s_, y + oy + (u * sa + v * ca) * s_) for u, v in q]; dc.polygon(P, fill=c); dr.polygon(P, fill=int(12 + 243 * order[k])); ds.polygon(P, fill=tilt); e = [(x + ox + v * -sa * s_, y + oy + v * ca * s_) for v in (-.45, .75)]; dc.line(e, fill=tuple(int(v * .6) for v in c), width=3); ds.line(e, fill=(128, 128, 200), width=3)
a = np.asarray(col).astype(np.float32) * (.78 + .44 * noise(n, n, 60, 61)[..., None]); Image.fromarray(np.dstack([np.clip(a, 0, 255), np.asarray(rank)]).astype(np.uint8), 'RGBA').save(OUT + 'feuilles_mortes_d.png'); slope.save(OUT + 'feuilles_mortes_n.jpg', quality=92)
# stained glass, barely lit from inside
n = 512; im = Image.new('RGB', (n, n * 3), (8, 8, 10)); d = ImageDraw.Draw(im)
for i in range(8):
    for j in range(24): c = [(150, 30, 24), (30, 50, 130), (190, 140, 40), (40, 100, 60), (90, 40, 110), (200, 180, 130)][R.randint(6)]; x, y = i * 64, j * 64; o = R.randint(-10, 10, 8); d.polygon([(x + 4 + o[0] // 3, y + 4), (x + 60, y + 4 + o[1] // 3), (x + 60 + o[2] // 3, y + 60), (x + 4, y + 60 + o[3] // 3)], fill=c)
im.save(OUT + 'vitrail_d.png'); mask('vitrail', (n, n * 3), .85)
print('drawn', sorted(os.listdir(OUT)))

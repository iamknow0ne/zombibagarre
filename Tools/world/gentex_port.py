#!/usr/bin/env python3
"""Draws Port des Cendres' own printed things: signs, container marks, nets. All names are invented.
Writes Assets/ZB/Art/World/Gen/{enseignes_port,marques,filet,filets}_*.png and Resources/World/signs_port.txt. Run with Tools/.venv/bin/python."""
import os
SRC = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'gentex.py')).read(); exec(SRC.split('# ----------------------------------------------------------------')[0])
R = np.random.RandomState(21)
SIGNS = ['LA CRIÉE', 'CAPITAINERIE', 'BAR DE LA MARÉE', 'LE GRAND LARGE', 'CHEZ MARTHE', 'AU BON MOUILLAGE', 'HÔTEL DES MARINS', 'AVITAILLEMENT', 'COOPÉRATIVE MARITIME', 'GLACIÈRE', 'ENTREPÔT 1', 'ENTREPÔT 2', 'DOUANES', 'PORT DES CENDRES', 'DÉPÔT DE CARBURANT', 'LOT']
STYLE = [((16, 52, 84), (232, 236, 232), 'Futura'), ((228, 226, 216), (20, 44, 74), 'Copperplate'), ((20, 60, 70), (240, 214, 150), 'Rockwell'), ((18, 34, 66), (236, 232, 220), 'Didot'), ((120, 28, 26), (244, 232, 208), 'Bodoni'), ((30, 66, 52), (236, 224, 190), 'Baskerville'), ((26, 26, 30), (222, 190, 112), 'Copperplate'), ((196, 150, 30), (24, 22, 20), 'Impact')]
W, H = 2048, 2048; cw, ch = W // 2, H // 8; im = Image.new('RGB', (W, H))
for i, n in enumerate(SIGNS):
    bg, fg, fo = STYLE[[0, 1, 2, 3, 4, 5, 6, 7, 0, 1, 7, 7, 1, 0, 7, 0][i]]; c = Image.new('RGB', (cw, ch), bg); d = ImageDraw.Draw(c)
    if n == 'LOT':
        d.rectangle([0, 0, cw, ch], fill=(8, 9, 10)); text(d, (40, 24, 330, 100), 'LOT', 'Futura', (150, 160, 160)); text(d, (400, 24, 984, 100), 'PRIX AU KILO', 'Futura', (150, 160, 160)); text(d, (50, 110, 320, 236), '117', 'Impact', (255, 60, 20)); text(d, (430, 110, 960, 236), '04,20', 'Impact', (255, 60, 20)); im.paste(c, ((i % 2) * cw, (i // 2) * ch)); continue
    if i % 3 != 2: d.rectangle([12, 12, cw - 12, ch - 12], outline=fg, width=5)
    text(d, (60, 50, cw - 60, ch - 50), n, fo, fg); im.paste(age(c, .85, i + 200, True), ((i % 2) * cw, (i // 2) * ch))
im.save(OUT + 'enseignes_port_d.png'); mask('enseignes_port', (1024, 1024), .55); open(RES + 'signs_port.txt', 'w').write('\n'.join(SIGNS))

MARKS = ['KERBOREC', 'TRANSVAGUE', 'CENDROLINE', 'OUESTRAL', 'NORDEC', 'PENHALIGUE', 'ARMOR 9', 'LIGNE GRISE', 'KBCU 447102 6', 'TVGU 190358 2', 'CDLU 730416 9', 'OSTU 552870 1', 'CUVE 3', 'GAZOLE', 'DANGER', 'VIDE']
W, H = 1024, 1024; cw, ch = W // 2, H // 8; a = Image.new('L', (W * 2, H * 2), 0); d = ImageDraw.Draw(a)
for i, n in enumerate(MARKS): x, y = (i % 2) * cw * 2, (i // 2) * ch * 2; text(d, (x + 24, y + 30, x + cw * 2 - 24, y + ch * 2 - 30), n, 'Futura' if i < 8 else 'Arial', 255)
a = np.asarray(a.resize((W, H), Image.LANCZOS)).astype(np.float32) / 255; wear = noise(H, W, 40, 77); a = a * np.clip((wear * .7 + noise(H, W, 7, 78) * .3 - .30) * 9, 0, 1); g = .70 + .2 * wear; Image.fromarray((np.dstack([g, g, g * .96, a]) * 255).astype(np.uint8), 'RGBA').save(OUT + 'marques_d.png')

# a fishing net: knotted diamonds, one tile a metre across the mesh of a trawl
n = 1024; a = Image.new('L', (n * 2, n * 2), 0); d = ImageDraw.Draw(a); s = n * 2 // 14; w = lambda v: 5 * math.sin(v * 5.1) + 4 * math.sin(v * 2.3 + 1)
for i in range(-15, 30):
    for sg in (1, -1): d.line([(i * s + sg * t * s / 6 + w((i + t * .5) % 14), t * s / 6 + w((t * .7 + i) % 14)) for t in range(0, 85)], fill=255, width=8)
for i in range(29):
    for j in range(29): x, y = i * s / 2, j * s / 2; (i + j) % 2 == 0 and d.ellipse([x - 9, y - 9, x + 9, y + 9], fill=255)
a = a.resize((n, n), Image.LANCZOS); g = .62 + .3 * noise(n, n, 60, 81); Image.fromarray(np.dstack([g * 255 * .82, g * 255, g * 255 * .88, np.asarray(a)]).astype(np.uint8), 'RGBA').save(OUT + 'filet_d.png')
# nets thrown in a heap: hundreds of strands over each other, paler where they lie on top
n = 1024; im = Image.new('L', (n, n), 18); sl = Image.new('RGB', (n, n), (128, 128, 255)); d, e = ImageDraw.Draw(im), ImageDraw.Draw(sl)
for k in range(2600):
    x, y, t = R.rand() * n, R.rand() * n, R.rand() * 6.283; L = [(x, y)]; b = R.uniform(-.25, .25)
    for _ in range(R.randint(6, 16)): t += b + R.uniform(-.2, .2); x += 14 * math.cos(t); y += 14 * math.sin(t); L.append((x, y))
    v = int(40 + 190 * (k / 2600) ** 1.5 * R.uniform(.6, 1)); w = R.randint(3, 6); nx, ny = -math.sin(t), math.cos(t)
    for ox in (-n, 0, n):
        for oy in (-n, 0, n): P = [(px + ox, py + oy) for px, py in L]; d.line(P, fill=v, width=w); e.line(P, fill=(128, 128, 255), width=w); e.line([(px + nx, py + ny) for px, py in P], fill=(int(128 + 80 * nx), int(128 - 80 * ny), 200), width=2); e.line([(px - nx, py - ny) for px, py in P], fill=(int(128 - 80 * nx), int(128 + 80 * ny), 200), width=2)
g = np.asarray(im); Image.fromarray(np.dstack([g] * 3)).save(OUT + 'filets_d.png'); sl.save(OUT + 'filets_n.png'); Image.fromarray(np.dstack([0 * g, 90 + (g * .64).astype(np.uint8), g, 0 * g + 90]).astype(np.uint8), 'RGBA').save(OUT + 'filets_m.png')
print('drawn')

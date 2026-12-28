#!/usr/bin/env python3
"""Port des Cendres: the quays, the water, the sheds and where everything stands.
Writes Assets/StreamingAssets/Town/port-des-cendres/{ground.bin, solid.bin, plan.json, height.raw, surface.raw, ctl.png}.
Run with Tools/.venv/bin/python. 2D points are (x, z); north is up and is where the sea lies. A material name ending in ~ in solid.bin has no collision shape."""
import json, math, os, sys, time
import numpy as np, shapely
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import distance_transform_edt, map_coordinates
from shapely.geometry import LineString, Point, Polygon, box
from shapely.geometry.polygon import orient
from shapely.ops import unary_union, linemerge
from meshlib import Bag, Part, polys, lines
import kit_port as KP
T0 = time.time(); HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '../../Assets/StreamingAssets/Town/port-des-cendres/'); os.makedirs(OUT, exist_ok=True)
E = 135.; W = -1.9; RNG = np.random.RandomState(1944); A_ = np.array
def rnd(a, b): return float(RNG.uniform(a, b))
def unit(v): v = np.asarray(v, float); return v / (np.hypot(*v) or 1)
def smooth(t): t = np.clip(t, 0, 1); return t * t * (3 - 2 * t)
def noise(shape, cell, seed, octaves=4):
    r = np.random.RandomState(seed); out = np.zeros(shape, np.float32); amp = 1; tot = 0
    for o in range(octaves):
        c = max(2, cell / 2 ** o); g = r.rand(int(shape[0] / c) + 4, int(shape[1] / c) + 4).astype(np.float32); im = Image.fromarray(g).resize((int(g.shape[1] * c), int(g.shape[0] * c)), Image.BICUBIC); out += amp * np.asarray(im)[:shape[0], :shape[1]]; tot += amp; amp *= .5
    out /= tot; return (out - out.min()) / (out.max() - out.min())
def ras(g, s, n):
    im = Image.new('L', (n, n), 0); d = ImageDraw.Draw(im)
    for p in polys(g):
        d.polygon([((x + E) / s, (y + E) / s) for x, y in p.exterior.coords], fill=1)
        for h in p.interiors: d.polygon([((x + E) / s, (y + E) / s) for x, y in h.coords], fill=0)
    return np.asarray(im) > 0

# ---------------------------------------------------------------- land and water
area = box(-E, -E, E, E); BASIN = box(-28, 6, 4, 80); RAMP = box(70, 44, 84, 70); MOLE = unary_union([box(-100, 60, -62, 84), Point(-81, 84).buffer(19, 24)])
land = unary_union([box(-E, -E, E, 62), MOLE]).difference(BASIN); quay = land.difference(box(70, 44, 84, 90)); sea = area.difference(land).difference(RAMP); BRIDGE = box(-28.3, 54, 4.3, 57.2)
HALL = box(-66, -46, -10, -20); DEPOT = box(57, -63, 98, -27); YARD = box(41, -20, 99, 23)
edge = land.boundary.intersection(sea.buffer(.05)); edge = linemerge(edge) if edge.geom_type == 'MultiLineString' else edge
G = .1; N = int(2 * E / G); dsea = distance_transform_edt(~ras(sea, G, N)) * G; sag = noise((N, N), 90, 5, 3); sag2 = noise((N, N), 26, 6, 2)
def smp(a, x, y): return map_coordinates(a, [(np.asarray(y) + E) / G - .5, (np.asarray(x) + E) / G - .5], order=1, mode='nearest')
def base(x, y): x, y = np.asarray(x, float), np.asarray(y, float); return .06 * np.sin(x / 31 + 1) * np.cos(y / 27)
def h_land(x, y): return base(x, y) - (.045 * smooth((smp(sag, x, y) - .52) * 3.) + .012 * smp(sag2, x, y)) * smooth(smp(dsea, x, y) / 1.5)
def h_kerb(x, y): return base(x, y) + .13
def h_hall(x, y): return np.full(np.shape(x), .11)
def h_ramp(x, y): return -2.6 * np.clip((np.asarray(y, float) - 44) / 26, 0, 1) - .004 * (np.sin(np.asarray(y) * 9) > .4)
def h_sea(x, y): return np.full(np.shape(x), W)

# ---------------------------------------------------------------- the ground, one surface taken out of the land after another
B = Bag(); left = land.difference(box(70, 44, 84, 90)); parts = {}
def lay(mat, g, h=h_land, cell=2.5, seg=1.2, key=None):
    global left; g = g.intersection(left); left = left.difference(g); parts.setdefault(key or mat, []).append(g); B.flat(mat, g, h, cell, seg); return g
def strip(pts, w): return LineString(pts).buffer(w, cap_style='flat', join_style='mitre')
kerb = lay('granit', edge.buffer(.62, join_style='mitre').difference(box(-28.8, 54, 4.8, 57.2)), h_kerb, 2.5, .8, 'kerb')
TRACKS = [[(30, -100), (30, 38)], [(35, -100), (35, 30)]]; CRANE = [[(7.5, 49), (65, 49)], [(7.5, 59), (65, 59)]]
steel = unary_union([strip([(x0 + (o if x0 == x1 else 0), z0 + (o if z0 == z1 else 0)), (x1 + (o if x0 == x1 else 0), z1 + (o if z0 == z1 else 0))], .036) for (x0, z0), (x1, z1) in TRACKS for o in (-.75, .75)] + [strip(c, .06) for c in CRANE])
B.flat('rail', steel, lambda x, y: h_land(x, y) + .012, 6, 3.)
lay('criee_sol', HALL, h_hall, 6, 3, 'hall'); lay('gravier', DEPOT.buffer(-.4), h_land, 2.5, 1.2)
lay('asphalt', unary_union([box(-100, -60, 57, -49), box(13, -92, 28, 24), box(28, -60, 57, -49)]).buffer(2).buffer(-2), h_land)
lay('paves_port', MOLE.intersection(box(-120, 62, 0, 120)), h_land); bed = unary_union([strip(t, 1.35) for t in TRACKS]); lay('paves_port', bed, h_land)
quays = unary_union([edge.buffer(12), box(-99, -4, -28, 11), box(-28, -8, 6, 6.2), box(-99, 18, -28, 62)]); lay('paves_port', quays, h_land)
lay('beton_port', unary_union([YARD, box(5, 23, 99, 62), box(41, -27, 99, 23), box(-66, -76, 57, -60)]), h_land); lay('beton_port', box(-100, -100, 100, 62), h_land); lay('terre', area, lambda x, y: base(x, y) - .05, 12, 0)
B.flat('beton_port', RAMP, h_ramp, 2., 1.); PAINT = [edge.buffer(1.62, join_style='mitre').boundary.buffer(.07).intersection(quay).difference(box(-30, 52, 6, 59))]   # paint: the edge line, bays, hatching where nothing may stand
PAINT += [strip([(x, -20), (x, 23)], .06) for x in (43.2, 49.2, 52.4, 58.4, 61.6, 67.6, 70.8, 76.8, 80, 86, 89.2, 95.2)] + [strip([(42, z), (97, z)], .06) for z in (-6, -2.6, 10.6, 14.4)] + [strip([(14, -100), (14, 22)], .07), strip([(-98, -54.5), (54, -54.5)], .07)]
PAINT += [strip([(x + k * 1.1, 24.6), (x + k * 1.1 + 2.2, 28.4)], .13) for x in (41, 87) for k in range(8)] + [strip([(8, 46.6), (64, 46.6)], .10), strip([(8, 61 - .2), (64, 61 - .2)], .10)] + [strip([(x + k * .9, -19.4), (x + k * .9 + 1.6, -16.6)], .11) for x in (-64.6, -50.6, -29.6, -15.6) for k in range(5)] + [strip([(x, -75.6), (x, -62.4)], .07) for x in (-86, -80, -67.6, -61.6, -42.4, -36.4, -18, -12, 53, 59)] + [strip([(27.4, z), (38, z)], .2) for z in (-60.8, -48.2)]
paint = unary_union(PAINT).intersection(quay).difference(HALL).difference(DEPOT).difference(edge.buffer(.7)); [B.flat('peinture_port', g, lambda x, y: h_land(x, y) + .008, 4, 2.) for g in [paint]]
far = box(-440, -260, 440, 460); B.flat('terre', far.difference(area).intersection(box(-440, -260, 440, 62)), lambda x, y: np.full(np.shape(x), -.1), 60, 0)
B.flat('eau_port', sea, h_sea, 9, 0); B.flat('eau_port', far.difference(area).intersection(box(-440, 62, 440, 460)), h_sea, 60, 0); print('ground', B.save(OUT + 'ground.bin'), round(time.time() - T0, 1))

# ---------------------------------------------------------------- what is built for good
S = Bag()
for l in lines(edge): # quay walls: big blocks down into the water, whichever side the water is on
    c = A_(l.coords); m = (c[0] + c[1]) / 2; d = unit(c[1] - c[0]); s = 1 if sea.contains(Point(m + A_([d[1], -d[0]]) * .4)) else -1; S.wall('quai', shapely.segmentize(l, 3.).coords, W - .8, lambda x, y: h_kerb(x, y), s)
def stamp(p, x, y, z, yaw=0, key=None, no=False):
    a = math.radians(yaw); Q = A_([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]]); k_ = key or (x, 0, z)
    for k in p.d: V, Nn, U, T = p.arrays(k); S.add(k[2] + ('~' if no and not k[2].endswith('~') else ''), V @ Q.T + (x, y, z), Nn @ Q.T, U, T, k_)
def bx(mat, x, y, z, sx, sy, sz, yaw=0, skip=''): a = math.radians(yaw); S.box(mat, (x, y, z), (math.cos(a), -math.sin(a)), sx, sy, sz, None, skip)
def face(mat, a, b, y0, y1, n, uv=None, off=0): # upright rectangle from a to b (seen from outside), facing n
    a, b = A_(a, float) + A_(n) * off, A_(b, float) + A_(n) * off; L = np.hypot(*(b - a)); S.quad(mat, (a[0], y0, a[1]), (b[0], y0, b[1]), (b[0], y1, b[1]), (a[0], y1, a[1]), (n[0], 0, n[1]), uv or [(0, y0), (L, y0), (L, y1), (0, y1)])
FULL = [(0, 0), (1, 0), (1, 1), (0, 1)]
def sign(i, a, b, y, n, lum=False, off=.07):
    L = math.dist(a, b); u, v = (i % 2) * .5, 1 - (i // 2 + 1) * .125; face('enseigne_port_lum~' if lum else 'enseigne_port~', a, b, y, y + L / 4, n, [(u + .002, v + .002), (u + .498, v + .002), (u + .498, v + .123), (u + .002, v + .123)], off)
def pierced(mat, a, b, y0, y1, holes, thick=.24, inner=None):
    """A wall from a to b with rectangular holes (from, to, foot, head), given its thickness. Faces right of travel."""
    a, b = A_(a, float), A_(b, float); d = unit(b - a); n = A_([d[1], -d[0]]); L = np.hypot(*(b - a)); xs = sorted({0., L, *[h[0] for h in holes], *[h[1] for h in holes]}); P = lambda s, o=0: a + d * s - n * o
    for s0, s1 in zip(xs[:-1], xs[1:]):
        hs = sorted([h for h in holes if h[0] < (s0 + s1) / 2 < h[1]], key=lambda h: h[2]); y = y0
        for h in [*hs, (0, 0, y1, y1)]:
            if h[2] - y > .01:
                for o, sg, m in ((0, 1, mat), (thick, -1, inner or mat)): p, q = P(s0, o), P(s1, o); S.quad(m, (p[0], y, p[1]), (q[0], y, q[1]), (q[0], h[2], q[1]), (p[0], h[2], p[1]), (n[0] * sg, 0, n[1] * sg), [(s0, y), (s1, y), (s1, h[2]), (s0, h[2])])
            y = max(y, h[3])
    for s0, s1, h0, h1 in holes:
        for s, sg in ((s0, 1), (s1, -1)): p, q = P(s), P(s, thick); S.quad(mat, (p[0], h0, p[1]), (q[0], h0, q[1]), (q[0], h1, q[1]), (p[0], h1, p[1]), (d[0] * sg, 0, d[1] * sg))
        for y, sg in ((h0, 1), (h1, -1)):
            if y > y0 + .01: p, q, r, t = P(s0), P(s1), P(s1, thick), P(s0, thick); S.quad(mat, (p[0], y, p[1]), (q[0], y, q[1]), (r[0], y, r[1]), (t[0], y, t[1]), (0, sg, 0))

# ---- the fish market: brick to head height, sheet metal above, steel frames every seven metres
hx0, hz0, hx1, hz1 = HALL.bounds; F0 = .11; EAVE, RIDGE = 6.4, 9.3; OPEN = {'S': [(7 * i + 1.3, 7 * i + 5.7, 0, 3.6) for i in (1, 3, 6)], 'N': [(7 * i + 1.3, 7 * i + 5.7, 0, 3.6) for i in (0, 2, 5, 7)], 'E': [(4, 8, 0, 3.6), (17, 22, 0, 3.6)], 'W': [(9, 14, 0, 3.6)]}
WIN = {'S': [(7 * i + .8, 7 * i + 6.2, 1.5, 3.0) for i in (0, 2, 4, 5, 7)], 'N': [(7 * i + .8, 7 * i + 6.2, 1.5, 3.0) for i in (1, 3, 4, 6)], 'E': [(10.5, 14.5, 1.5, 3.)], 'W': [(2, 7, 1.5, 3), (17, 24, 1.5, 3)]}
SIDE = {'S': ((hx0, hz0), (hx1, hz0)), 'E': ((hx1, hz0), (hx1, hz1)), 'N': ((hx1, hz1), (hx0, hz1)), 'W': ((hx0, hz1), (hx0, hz0))}
for k, (a, b) in SIDE.items():
    pierced('brique_blanche', a, b, -.3, 4.0, [(s0, s1, y0 + (F0 if y0 == 0 else 0), y1) for s0, s1, y0, y1 in OPEN[k] + WIN[k]], .3, 'carrelage'); d = unit(A_(b) - a); n = A_([d[1], -d[0]]); L = math.dist(a, b)
    face('bac_acier', a, b, 4.0, EAVE, n, None, .06); face('bac_acier', b, a, 4.0, EAVE, -n, None, -.2); S.box('pierre_b~', (*(A_(a) + d * L / 2 + n * .05)[:1], 3.92, (A_(a) + d * L / 2 + n * .05)[1]), d, L, .12, .4)
    for s0, s1, y0, y1 in WIN[k]: # what is left of the glazing
        for j in range(4): q0, q1 = A_(a) + d * (s0 + (s1 - s0) * j / 4) - n * .15, A_(a) + d * (s0 + (s1 - s0) * (j + 1) / 4) - n * .15; (j * 7 + int(s0)) % 5 != 1 and S.quad('verre_sale~', (q0[0], y0, q0[1]), (q1[0], y0, q1[1]), (q1[0], y1, q1[1]), (q0[0], y1, q0[1]), (n[0], 0, n[1]), FULL); S.box('fer~', (q0[0], y0, q0[1]), d, .05, y1 - y0, .05)
    for s0, s1, y0, y1 in OPEN[k]: # sliding doors, pushed aside on their rail
        S.box('fer~', (*(A_(a) + d * (s0 + s1) / 2 + n * .22)[:1], y1 + .05, (A_(a) + d * (s0 + s1) / 2 + n * .22)[1]), d, (s1 - s0) * 2.1, .1, .08); sd = 1 if int(s0) % 2 else -1; c = A_(a) + d * ((s0 + s1) / 2 + sd * (s1 - s0) * rnd(.72, .97)) + n * .16; S.box('porte_bleue', (c[0], .12, c[1]), d, s1 - s0 + .1, y1 - .1, .07); [S.box('porte_bleue~', (*(c + n * .05)[:1], y, (c + n * .05)[1]), d, s1 - s0 + .1, .12, .05) for y in (.3, 1.7, 3.2)]
for zs in (-1, 1): # roof: two slopes, every fourth sheet lets light through
    z_ = hz0 if zs < 0 else hz1; zc = (hz0 + hz1) / 2; sl = math.hypot(13.5, RIDGE - EAVE)
    for i in range(28):
        x0, x1 = hx0 - .5 + (57 / 28) * i, hx0 - .5 + (57 / 28) * (i + 1); m = 'verre_sale' if i % 7 == 3 else 'tole'
        if (i, zs) in ((9, 1), (10, 1), (20, -1)): continue
        ze = z_ + zs * .5; n = (0, 13.5, zs * (RIDGE - EAVE)); S.quad(m, (x0, EAVE - .1, ze), (x1, EAVE - .1, ze), (x1, RIDGE, zc), (x0, RIDGE, zc), n, [(x0, 0), (x1, 0), (x1, sl), (x0, sl)]); S.quad(m + '~', (x0, EAVE - .15, ze), (x1, EAVE - .15, ze), (x1, RIDGE - .05, zc), (x0, RIDGE - .05, zc), (0, -n[1], -n[2]), [(x0, 0), (x1, 0), (x1, sl), (x0, sl)])
bx('zinc~', (hx0 + hx1) / 2, RIDGE - .03, (hz0 + hz1) / 2, 57, .12, .7)
for x in (hx0, hx1): s = -1 if x == hx0 else 1; [S.add('bac_acier' + ('' if q > 0 else '~'), [(x + s * .06 * (q > 0), EAVE, hz0), (x + s * .06 * (q > 0), EAVE, hz1), (x + s * .06 * (q > 0), RIDGE, (hz0 + hz1) / 2)], [(s * q, 0, 0)] * 3, [(0, EAVE), (26, EAVE), (13, RIDGE)], [[0, 1, 2]] if s * q < 0 else [[0, 2, 1]]) for q in (1, -1)]
for i in range(9):
    x = hx0 + 7 * i; x = min(max(x, hx0 + .35), hx1 - .35); f = Part()
    for z in (hz0 + .42, hz1 - .42): KP.bar(f, 'poutre', (0, F0, z), (0, EAVE - .1, z), .26, .3)
    for zs in (-1, 1): KP.bar(f, 'poutre', (0, EAVE - .25, zs * 12.6 - 33), (0, RIDGE - .3, -33), .2, .26); [KP.bar(f, 'poutre', (0, EAVE - .15, zs * k0 - 33), (0, EAVE - .2 + (RIDGE - EAVE) * (1 - k1 / 13), zs * k1 - 33), .09) for k0, k1 in ((10, 8.5), (7, 8.5), (7, 5), (3.5, 5), (3.5, 1.5), (0, 1.5))]
    KP.bar(f, 'poutre', (0, EAVE - .2, hz0 + .5), (0, EAVE - .2, hz1 - .5), .14, .18); stamp(f, x, 0, 0, 0, (x, 0, -33), True)
    for z in (hz0 + .42, hz1 - .42): bx('poutre', x, F0, z, .3, 3.5, .3)
    if i % 2 == 0 and 0 < i < 8: bx('poutre', x, F0, -33, .34, RIDGE - .5, .34); bx('beton', x, F0, -33, .7, .9, .7)
sign(0, (-50.5, hz0), (-43.5, hz0), 4.25, (0, -1)); sign(0, (-34, hz1), (-42, hz1), 4.2, (0, 1))
bx('carrelage', -61, F0, -24.6, 8.6, 2.9, .2); bx('carrelage', -56.8, F0, -22.4, .2, 2.9, 4.4); bx('beton', -61.3, F0 + 2.9, -22.4, 9.4, .14, 5) # the auctioneer's office
for z0_, z1_ in ((-44.4, -40.6), (-36.6, -29.4), (-25.4, -21.6)): bx('acier~', -12.6, F0 + .004, (z0_ + z1_) / 2, .3, .012, z1_ - z0_)

# ---- sheds along the south, silos and a wall along the east
def shed(x0, z0, x1, z1, h, mat, roof, rise, saw, doors, sg=None, plinth='beton', nside=True):
    wd = x1 - x0; pierced(mat, (x1, z1), (x0, z1), -.2, h, [(x1 - b, x1 - a, .02, t) for a, b, t in doors], .3); face(mat, (x0, z1), (x0, z0), -.2, h, (-1, 0)); face(mat, (x1, z0), (x1, z1), -.2, h, (1, 0)); face(mat, (x0, z0), (x1, z0), -.2, h, (0, -1))
    for a, b, t in doors: face('rideau_port', (b, z1 - .26), (a, z1 - .26), 0, t, (0, 1), [(0, 0), ((b - a) / 3.2, 0), ((b - a) / 3.2, 1), (0, 1)]); bx('fer~', (a + b) / 2, t, z1 + .05, b - a + .5, .22, .3)
    bx(plinth + '~', (x0 + x1) / 2, -.2, z1 + .02, wd, .75, .1) if not doors else [bx(plinth + '~', (p + q) / 2, -.2, z1 + .02, q - p, .75, .1) for p, q in zip([x0, *[b for a, b, t in doors]], [*[a for a, b, t in doors], x1]) if q - p > .1]
    if saw: # north light roof
        k = max(1, round(wd / 6)); w = wd / k
        for i in range(k): a, b = x0 + w * i, x0 + w * (i + 1); S.quad(roof, (a, h, z0), (b, h + rise, z0), (b, h + rise, z1), (a, h, z1), (-rise, w, 0), [(0, 0), (0, w), (z1 - z0, w), (z1 - z0, 0)]); S.quad('verre_sale', (b, h, z1), (b, h, z0), (b, h + rise, z0), (b, h + rise, z1), (1, 0, 0), None); [S.add(mat, [(a, h, z), (b, h, z), (b, h + rise, z)], [(0, 0, s)] * 3, [(a, h), (b, h), (b, h + rise)], [[0, 1, 2]] if s < 0 else [[0, 2, 1]]) for z, s in ((z0, -1), (z1, 1))]
    else:
        zc = (z0 + z1) / 2
        for ze, s in ((z0 - .3, -1), (z1 + .4, 1)): S.quad(roof, (x0 - .2, h - .05, ze), (x1 + .2, h - .05, ze), (x1 + .2, h + rise, zc), (x0 - .2, h + rise, zc), (0, abs(ze - zc), s * rise), [(x0, 0), (x1, 0), (x1, 9), (x0, 9)])
        for x, s in ((x0, -1), (x1, 1)): S.add(mat, [(x, h, z0), (x, h, z1), (x, h + rise, zc)], [(s, 0, 0)] * 3, [(z0, h), (z1, h), (zc, h + rise)], [[0, 1, 2]] if s < 0 else [[0, 2, 1]])
    for i in range(int(wd / 4.2)): # high windows between the doors
        x = x0 + 4.2 * (i + .5)
        if all(x < a - 1 or x > b + 1 for a, b, t in doors) or h > 6.6: bx('fer~', x, h - 1.9, z1 + .03, 2.3, 1.2, .1); face('verre_sale~' if (i * 5 + int(wd)) % 3 else 'noir_mat~', (x + 1.08, z1), (x - 1.08, z1), h - 1.82, h - .78, (0, 1), FULL, .09)
    if sg is not None: c = (doors[0][0] + doors[0][1]) / 2 if doors else (x0 + x1) / 2; sign(sg, (c + 2.6, z1), (c - 2.6, z1), min(h - 1.45, 5.0) if h > 6 else h - 1.4, (0, 1), False, .12)
SH = -76.
shed(-101, -98, -78, SH, 7.4, 'brique', 'tole', 2.6, False, [(-93, -88.4, 4.4)], 8); shed(-78, -96, -52, SH - 1.2, 6.2, 'bac_acier', 'tole', 2.2, True, [(-73, -68, 4.2), (-62, -57, 4.2)], 10); shed(-52, -100, -28, SH, 8.2, 'brique', 'ardoise', 3.2, False, [(-46.5, -42, 4.6), (-37, -32.5, 4.6)], 9); shed(-28, -96, -2, SH - .8, 6.6, 'tole_rouge', 'tole', 2.2, False, [(-24, -19.2, 4.3), (-11, -6.2, 4.3)], 11); shed(-2, -98, 14, SH, 7.4, 'beton', 'tole', 1.6, True, [(3, 7.6, 4.4)], 12)
shed(43, -98, 68, SH, 7.8, 'brique', 'tole', 2.6, True, [(47, 51.6, 4.6), (58.5, 63, 4.6)], None); shed(68, -96, 101, SH - 1, 6.4, 'bac_acier', 'tole', 2.4, False, [(73, 78, 4.2), (88, 93, 4.2)], None)
for i, (x, z, r, h) in enumerate(((109, -52, 6.2, 19), (109, -39, 6.2, 19), (109, -26, 6.2, 19), (108, 4, 5, 15), (108, 15, 5, 15))): p = Part(); p.lathe('beton_silo', [(r, -.3), (r, h)], 28); p.lathe('beton_silo', [(r + .05, h), (r * .4, h + 1.7), (0, h + 1.8)], 28); stamp(p, x, 0, z)
bx('bac_acier', 108.6, 19, -39, 4.2, 3.4, 34); bx('tole~', 108.6, 22.4, -39, 4.8, .2, 34.6)
# ---- the depot's wall, steps through it, and its pipes
dx0, dz0, dx1, dz1 = DEPOT.bounds; GAPS = {'S': [(66, 69.4), (84, 87.4)], 'N': [(61, 64.4), (75, 78.4), (89, 92.4)], 'W': [(-47, -43.6), (-34, -30.6)], 'E': []}
def low(mat, a, b, gaps, h=.85, t=.26): # along x or z, with gaps
    ax = 0 if a[1] == b[1] else 1; s = a[ax]
    for g0, g1 in [*sorted(gaps), (b[ax], b[ax])]:
        if g0 - s > .1: m = (s + g0) / 2; bx(mat, m if ax == 0 else a[0], -.2, a[1] if ax == 0 else m, g0 - s if ax == 0 else t, h + .2, t if ax == 0 else g0 - s)
        s = g1
low('beton', (dx0, dz0), (dx1, dz0), GAPS['S']); low('beton', (dx0, dz1), (dx1, dz1), GAPS['N']); low('beton', (dx0, dz0), (dx0, dz1), GAPS['W']); low('beton', (dx1, dz0), (dx1, dz1), GAPS['E'])
P_ = Part(); KP.pipe(P_, 'rouge', [(58.2, 3.6, -45), (97, 3.6, -45)], .14); KP.pipe(P_, 'gris_mat', [(58.2, 3.6, -45.5), (97, 3.6, -45.5)], .11); KP.pipe(P_, 'jaune_use', [(58.2, 3.95, -45.2), (97, 3.95, -45.2)], .08); [KP.bar(P_, 'poutre', (x, 0, -45.2), (x, 4.2, -45.2), .16) for x in (59, 70, 81, 92)]; [KP.bar(P_, 'poutre', (x, 3.4, -46), (x, 3.4, -44.4), .12) for x in (59, 70, 81, 92)]
[KP.pipe(P_, 'rouge', [(x, 3.6, -45), (x, 3.6, z0), (x, .6, z0), (x, .5, z1)], .11) for x, z0, z1 in ((66, -42.2, -41), (80, -42.2, -41), (73, -47.6, -48.4), (89, -47.6, -48.4))]; KP.pipe(P_, 'rouge', [(58.2, 3.6, -45), (52.4, 3.6, -45), (52.4, 2.6, -45)], .12); KP.bar(P_, 'poutre', (52.4, 0, -46.2), (52.4, 4.4, -46.2), .2); KP.bar(P_, 'poutre', (52.4, 4.3, -46.4), (52.4, 4.3, -43.4), .16); stamp(P_, 0, 0, 0, 0, (78, 0, -45), True); [bx('poutre', x, 0, -45.2, .2, 2.4, .2) for x in (59, 70, 81, 92, )]; bx('poutre', 52.4, 0, -46.2, .24, 2.6, .24); sign(14, (57 - .13, -40), (57 - .13, -45.2 + 10.4), 0, (-1, 0)) if False else None
# ---- the swing bridge over the mouth of the basin
bz0, bz1 = 54, 57.2; bx('pont', -12, -.02, 55.6, 33.2, .14, 2.9); [bx('coque_bleue', -12, -.5, z, 33.4, .72, .18) for z in (bz0 + .08, bz1 - .08)]; bx('quai', -12, W - 1, 55.6, 4.6, -W + .5, 4.4); bx('jaune~', -12, .13, 55.6, .16, .012, 2.6)
f = Part(); [KP.rail(f, 'jaune_use', [(-28, .2, z), (4, .2, z)], 1.0, 1.6) for z in (bz0 + .08, bz1 - .08)]; stamp(f, 0, 0, 0, 0, (-12, 0, 55), True); [bx('jaune_use', x, 0, z, .3, 1.2, .3) for x in (-28.6, 4.6) for z in (bz0 - .2, bz1 + .2)]
# ---- the slipway's side walls, warning stripes
for x in (69.8, 84.2): bx('beton', x, -2.8, 53.3, .4, 3.7, 18.2)
S.quad('quai', (84.4, W - 1, 62), (69.6, W - 1, 62), (69.6, W - .9, 62), (84.4, W - .9, 62), (0, 0, 1))
# ---- the port's gate to the south: closed, with the army's lorries across it
for x in (15.2, 41.6): bx('pierre', x, -.2, -78, 1.5, 5.6, 1.5); bx('pierre_b', x, 5.4, -78, 1.9, .3, 1.9)
f = Part(); KP.truss(f, 'poutre', (15.4, 5.7, -78), (41.4, 5.7, -78), .5, .8, 18, .12, .06); stamp(f, 0, 0, 0, 0, (28, 0, -78), True); sign(13, (34, -77.7), (22.8, -77.7), 5.1, (0, 1)); bx('tole', 28.4, -.1, -79, 25, 3.2, .1)

# ---------------------------------------------------------------- houses: the row of bars, the harbour master's, the old street along the west
H_, gates, walls, ends = [], [], [], []
def house(p, street, floors, gf, fh, style, roof, tone, shops=None, weak=False, ruin=False): q = orient(Polygon(p), 1.); H_.append(dict(p=[[round(float(x), 3), round(float(y), 3)] for x, y in p], street=street, floors=floors, gf=gf, fh=fh, style=style, roof=roof, pitch=1. if roof == 'ardoise' else .52, tone=tone, seed=int(RNG.randint(0, 99999)), shops=shops or {}, ruin=ruin, weak=weak, area=round(q.area)))
def row(a, b, depth, wmin, wmax, names=(), gaps=(), ruin=(), tall=(1, 2)):
    """Houses side by side from a to b, looking to the right of travel."""
    a, b = A_(a, float), A_(b, float); d = unit(b - a); n = A_([d[1], -d[0]]); L = np.hypot(*(b - a)); s = 0; i = 0; cut = [(g, 3.6) for g in gaps]; out = []
    while s < L - 1:
        g = next((g for g in gaps if abs(g - s) < 2.5), None)
        if g is not None and i and out[-1] != 'gap': out.append('gap'); gates.append([*(a + d * (s + 1.9) - n * 4.4)]); q0, q1 = a + d * s, a + d * (s + 3.8); walls.append(dict(p=[list(q0 - n * depth), list(q1 - n * depth)], h=3.1)); s += 3.8; continue
        lim = min([x for x in (*gaps, L) if x > s + 3.] or [L]); w = rnd(wmin, wmax); w = lim - s if lim - s - w < wmin * .8 else w; out.append(i); q = [a + d * s, a + d * (s + w), a + d * (s + w) - n * depth, a + d * s - n * depth]; k = i; nb = (s < .5 or (len(out) > 1 and out[-2] == 'gap'), abs(s + w - lim) < .1)
        house(q, [1, 2 if nb[1] else 0, 2, 2 if nb[0] else 0], tall[RNG.randint(len(tall))], round(rnd(3.1, 3.5), 2), round(rnd(2.7, 2.9), 2), ('enduit', 'enduit', 'moellon', 'enduit')[k % 4], ('ardoise', 'ardoise', 'tuile')[k % 3 if k % 5 else 0], int(RNG.randint(0, 6)), {'0': names[k]} if k < len(names) and names[k] else None, tall[0] == 1 and w * depth < 75, k in ruin); s += w; i += 1
row((-96, 11), (-71.6, 11), 8.6, 5.6, 7.2, ('AU BON MOUILLAGE', 'CHEZ MARTHE', None, 'HÔTEL DES MARINS')); row((-67.8, 11), (-39, 11), 8.6, 5.8, 7.4, ('BAR DE LA MARÉE', 'LE GRAND LARGE', 'AVITAILLEMENT', None, 'COOPÉRATIVE MARITIME'), ruin=(3,))
row((-100, -72), (-100, 58), 9, 6, 8.4, gaps=(22, 60, 96), tall=(1, 2, 2)); house([(9, 8), (22, 8), (22, 17.5), (9, 17.5)], [1, 1, 1, 1], 1, 3.5, 3.0, 'pierre', 'ardoise', 1)
sign(1, (12.2, 8), (18.8, 8), 3.62, (0, -1)); built = unary_union([Polygon(h['p']) for h in H_] + [HALL])

# ---------------------------------------------------------------- things
props, lamps, cars, caches, taken = [], [], [], [], []
M = int(2 * E / .25); gx, gy = np.meshgrid((np.arange(M) + .5) * .25 - E, (np.arange(M) + .5) * .25 - E); f_ = lambda fn: np.asarray(fn(gx.ravel(), gy.ravel())).reshape(M, M); R_ = lambda g: ras(g, .25, M)
H = f_(h_land); SF = np.full((M, M), 1, np.uint8); U_ = lambda k: unary_union(parts.get(k, [Polygon()]))
for g, fn, s in ((U_('asphalt'), h_land, 0), (U_('gravier'), h_land, 8), (U_('terre'), h_land, 8), (HALL, h_hall, 1), (U_('kerb'), h_kerb, 1), (BRIDGE, lambda x, y: np.full(np.shape(x), .12), 3), (RAMP, h_ramp, 1), (sea.difference(BRIDGE), h_sea, 7)):
    m = R_(g); H[m] = f_(fn)[m]; SF[m] = s
hh = lambda x, z: float(map_coordinates(H, [[(z + E) / .25 - .5], [(x + E) / .25 - .5]], order=1)[0])
def yaw_front(f): return math.degrees(math.atan2(-f[0], -f[1]))
def put(name, x, z, yaw=0, s=1., y=0., at=None, pitch=0, roll=0): props.append([name, round(x, 3), round(hh(x, z) + y if at is None else at, 3), round(z, 3), round(yaw, 1), round(s, 3), *([round(pitch, 1), round(roll, 1)] if pitch or roll else [])])
def free_at(x, z, r=.5): p = Point(x, z).buffer(r); return not p.intersects(built) and not p.intersects(sea) and not any(p.intersects(t) for t in taken)
def item(name, x, z, yaw=None, s=1., y=0., r=.5, force=False):
    if not force and not free_at(x, z, r): return False
    taken.append(Point(x, z).buffer(r)); put(name, x, z, rnd(0, 360) if yaw is None else yaw, s, y); return True
def foot(x, z, yaw, L, w): a = math.radians(yaw); u, v = A_([math.cos(a), -math.sin(a)]), A_([math.sin(a), math.cos(a)]); c = A_([x, z]); return Polygon([c + u * L / 2 * i + v * w / 2 * j for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
def big(name, x, z, yaw, L, w, y=0., grow=.3): taken.append(foot(x, z, yaw, L, w).buffer(grow)); put(name, x, z, yaw, 1, y)
k_ = 0
def stack(x, z, yaw, n, long=True, y=0.): # containers one on another, never quite straight
    global k_; L = 12.19 if long else 6.06; taken.append(foot(x, z, yaw, L, 2.44).buffer(.25))
    for j in range(n): k_ += 1; a = math.radians(yaw); o = rnd(-.09, .09); put(('long%d' if long else 'conteneur%d') % ((k_ * 7 + k_ // 5) % 6), x + math.cos(a) * o + (rnd(-.05, .05)), z - math.sin(a) * o, yaw + (180 if (k_ * 3) % 4 == 1 else 0) + rnd(-.8, .8) * (j > 0), 1, y + j * 2.59)

put('phare', -81, 86, 180); taken.append(Point(-81, 86).buffer(4)); put('portique', 38, 54, 0); taken += [box(38 + s * 7 - 2, 54 + t * 5 - .7, 38 + s * 7 + 2, 54 + t * 5 + .7) for s in (-1, 1) for t in (-1, 1)]
put('chalutier', -23.7, 33, -90, at=W); put('barge', -3.4, 21, -78, at=W - 1.05, pitch=5.5, roll=-13); put('canot1', -14.5, 8.2, 4, at=W); put('canot0', -17.5, 10.8, 12, at=W); put('canot0', 1.9, 46, -88, at=W); put('vedette', 57.5, 64.6, 178, at=W); put('chaland', 91.5, 65.2, 180, at=W); put('canot1', -60.0, 66.5, -84, at=W); put('horizon', 10, 262, 0, at=W)
put('ocean_buoy', -44, 78, 20, at=W - .9, roll=5); put('ocean_buoy', 24, 84, 120, at=W - .9, roll=-6); put('lateral_sea_marker', -32.5, 66, 0, at=W - .6, roll=4); put('lateral_sea_marker', 9.5, 66.5, 0, at=W - .6, roll=-5)
for a in np.arange(-32, 214, 9.5): r = 19 + rnd(1.5, 3.4); x, z = -81 + r * math.cos(math.radians(a)), 84 + r * math.sin(math.radians(a)); z > 62 and put('boulder_01', x, z, rnd(0, 360), rnd(1.0, 1.7), at=W - rnd(.2, .8))
for z in np.arange(65, 84, 4.2): [put('boulder_01', x + rnd(-.8, .8), z + rnd(-1, 1), rnd(0, 360), rnd(.9, 1.5), at=W - rnd(.2, .8)) for x in (-102, -59.8)]

# ---- containers. Lanes run north and south between pairs, two streets cross them; high stacks stand north of the streets, low ones south
cols = (46.2, 55.4, 64.6, 73.8, 83., 92.2)
A_h = ((2, 1), (1, 2), (2, 2), (1, 1), (2, 1), (2, 2)); B_h = ((3, 2), (2, 1), (0, 0), (2, 3), (1, 2), (3, 3)); C_h = ((2, 3), (3, 2), (2, 2), (3, 3), (0, 2), (3, 2))
for i, x in enumerate(cols):
    for j, sx in enumerate((-1.27, 1.27)):
        if A_h[i][j]: stack(x + sx, -12.6 + rnd(-.3, .3), 90, A_h[i][j])
        if B_h[i][j]: stack(x + sx, 4.0 + rnd(-.3, .3), 90, B_h[i][j])
        if C_h[i][j]: stack(x + sx, 18.0 + rnd(-.2, .2), 90, C_h[i][j], False)
big('tunnel1', 63.4, 4.2, 90, 12.19, 2.44); stack(66.1, 1.2, 90, 1, False); stack(66.1, 7.6, 90, 2, False); big('tunnel0', 83.0, 18, 8, 6.06, 2.44) if False else None
stack(99.6, -8, 90, 3); stack(99.6, 6, 90, 3); stack(99.8, 19.5, 90, 2)
stack(8.6, 41, 90, 1, False); stack(62, 30.4, 12, 1, False); stack(52.6, 27.4, 0, 2, False); big('tunnel0', 25.5, 30.5, -24, 6.06, 2.44); stack(45.2, 33.4, 63, 1, False)
stack(5.6, -30.4, 90, 2); stack(8.3, -29.8, 90, 1); stack(5.7, -16.5, 90, 1, False); stack(40.4, -37.6, 90, 2); stack(43.1, -38.2, 90, 1); stack(47.0, -68, 90, 1, False)
big('wagon_plat', 35, -38, 90, 13, 2.8); put('long2', 35, -38, 90, 1, 1.16); big('wagon_citerne', 35, -23, 90, 12, 2.8); big('wagon_plat', 30, -8, 90, 13, 2.8); stack(30, -10.4, 90, 1, False, 1.16); big('wagon_citerne', 30, 8.5, 90, 12, 2.8); put('heurtoir', 30, 38.6, 0); put('heurtoir', 35, 30.6, 0); taken += [box(28.8, 38, 31.2, 40.4), box(33.8, 30, 36.2, 32.4)]
for x, yaw, c in ((-83, 90, 1), (-64.6, 90, 3), (-39.4, 88, 0), (-15, 92, 5), (56, 90, 2)): big('chassis', x, -68.6, yaw, 12.5, 2.6); put('long%d' % c, x, -68.6, yaw, 1, 1.24)

# ---- the depot
for i, (x, z, yaw) in enumerate(((66, -36, 20), (80, -36, 200), (93, -36.4, 90), (73, -54, 140), (89, -54, 300))): taken.append(Point(x, z).buffer(5.1)); put('cuve_morte' if i == 2 else 'cuve', x, z, yaw)
big('camion_citerne', 50.6, -44.8, 92, 9, 2.6); big('pompe', 54.8, -36, 90, 1.2, .8); big('pompe', 54.8, -39.4, 90, 1.2, .8); item('power_box_01', 58.4, -57.6, 90)
for x, z in ((60.4, -30.4), (61.0, -31.2), (60.2, -32.0), (72.8, -30.6), (73.4, -31.2), (86.4, -46.8), (87.2, -47.4), (62.4, -50.6), (63.2, -50.2), (62.8, -51.4), (81, -59.8), (81.8, -60.4), (95.8, -48.6), (53.0, -50.4), (47.6, -40.2), (47.2, -41)): item(['Barrel_01', 'Barrel_01', 'Barrel_02'][RNG.randint(3)], x, z, None, 1, 0, .33)
for x, z in ((59.4, -61), (96.2, -30.6), (70.6, -47.2)): item('propane_tank', x, z, None, 1, 0, .3); item('small_lpg_tank', x + .7, z + .2, None, 1, 0, .3)

# ---- inside the market
for i, x in enumerate((-55.6, -48.4, -41.2, -27.4, -20.2)):
    for j, z in enumerate((-40.4, -36.2, -29.4, -25.8)):
        if (i * 3 + j * 5) % 7 in (1, 4): continue
        yw = rnd(-4, 4) + (90 if (i + j) % 6 == 5 else 0); big('table_criee', x + rnd(-.5, .5), z + rnd(-.3, .3), yw, 2.4, 1.1, 0, .1); (i + j) % 2 == 0 and put('poissons', props[-1][1], props[-1][3], yw, 1, .86)
big('tapis', -34, -41.4, 0, 6, .9); big('tapis', -33.6, -24.6, 3, 6, .9); put('horloge_criee', -38, -33, 0, 1, 4.1); put('horloge_criee', -38, -32.7, 180, 1, 4.1)
def under_roof(name, x, z, yaw, r=.6):   # built already holds the hall: inside it only the things count
    p = Point(x, z).buffer(r)
    if any(p.intersects(t) for t in taken): return False
    taken.append(p); put(name, x, z, yaw, 1); return True
for i in range(150):
    x, z = rnd(-64, -12), rnd(-44.5, -21.5); n = ['caisses0', 'caisses1', 'caisses2', 'caisses3', 'caisse_seule', 'caisse_seule', 'bac', 'bac', 'palettes', 'industrial_storage_cart', 'plastic_container'][RNG.randint(11)]
    if x < -56 and z > -25: continue
    if all(abs(x - (hx0 + 7 * k + 3.5)) > 2.4 or min(abs(z - hz0), abs(z - hz1)) > 3.6 for k in range(8)) and not (abs(z + 33) < 1.7) and min(abs(x - hx0), abs(x - hx1)) > 1.8 and all(abs(x - (hx0 + 14 * k + 7)) > 1.3 for k in range(4)): under_roof(n, x, z, RNG.randint(4) * 90 + rnd(-8, 8), .95 if n.startswith('caisses') else .75)
[under_roof(*q) for q in (('hand_truck', -45, -35, 40), ('chariot', -17.6, -35.4, 200, 1.3), ('worn_metal_rack', -62.8, -26, 180), ('worn_metal_rack', -60.6, -26, 180), ('television_02', -58, -40, 70), ('trashbag', -64.6, -44.8, 0), ('trashbag', -64, -45, 80), ('caisses0', -11.4, -30, 90), ('caisses3', -11.4, -35.4, 90), ('bac', -30.6, -21.4, 0), ('bac', -29.1, -21.4, 4), ('caisses1', -44.4, -21.5, 0), ('caisses1', -58.6, -44.6, 0))]
lights = [['point', -23.7, W + 5.1, 29.2, 1, .74, .46, 620, 15], ['point', -23.7, W + 5.6, 40.4, 1, .82, .62, 260, 10], ['point', 91.5, W + 4.4, 66.6, .8, .92, 1, 240, 12], ['feu', 93, .3, -36.4, 1.25], ['feu', 91.2, .2, -38, .7], ['feu', 98.6, .1, -33.4, .55]]
for i in range(7):
    for z in (-39.5, -26.5): x = hx0 + 7 * i + 7; put('suspension', x, z, 0 if i % 2 else 90, 1, 4.5); (i * 2 + (z > -30)) % 5 != 3 and lights.append(['neon', x, 4.5, z, 'tired' if (i * 3 + (z > -30)) % 5 == 1 else 'steady'])

# ---- quays: what the fishermen left
def along(line_, off, step, names, r=.5, jit=.4, t0=1.):
    L = line_.length; t = t0
    while t < L - .5:
        p, q = A_(line_.interpolate(t).coords[0]), A_(line_.interpolate(min(t + .1, L)).coords[0]); d = unit(q - p); n = A_([-d[1], d[0]]); n = n if quay.buffer(-.7).contains(Point(p + n * 1.2)) else -n; c = p + n * off + d * rnd(-jit, jit); nm = names if isinstance(names, str) else str(names[RNG.randint(len(names))]); nm and item(nm, *c, math.degrees(math.atan2(-d[1], d[0])) + (0 if nm in ('chaine', 'bitte') else rnd(-12, 12)), 1, 0, r); t += step
shore = max(lines(edge), key=lambda l: l.length)
for l in lines(edge):
    if l.length < 4: continue
    along(l, .95, 8.4, 'bitte', .35, .1, 3.); along(l, .32, 25, 'echelle_quai', .1, 2, 7)
for a, b in (((-28, 12), (-28, 20)), ((-28, 47), (-28, 53)), ((4, 38), (4, 50)), ((-22, 6), (-4, 6)), ((6, 62), (22, 62)), ((86, 62), (98, 62)), ((-62, 64), (-62, 80))): along(LineString([a, b]), .5, 3.05, 'chaine', .2, 0, 1.6)
WEST = ['casiers0', 'casiers1', 'casiers1', 'filet_tas0', 'filet_tas1', 'filet_tas2', 'caisses0', 'caisses1', 'caisses2', 'cordage', 'cordage', 'palettes', 'wicker_basket_01', 'wooden_crate_01', 'plastic_container', 'wooden_barrels_01', 'bobine', 'bac', 'ancre', 'trashbag', '']
along(LineString([(-28, 11), (-28, 52)]), 2.9, 3.1, WEST, 1.0, .5, 2); along(LineString([(-60, 62), (-31, 62)]), 2.7, 3.4, WEST, 1.0); along(LineString([(-27, 6), (3, 6)]), 2.6, 4.2, WEST, 1.0, .5, 3)
for i, x in enumerate((-93, -88, -83, -78, -73)): big('cabane%d' % (i % 3), x, 33 + (i % 2) * .8, 0, 3.3, 4.3)
for x, z, y in ((-58, 28, 0), (-51, 30.5, 8), (-58, 36, -4), (-44, 26.4, 90), (-84, 48, 0), (-76, 49.5, 6)): big('sechoir', x, z, y, 5.2, .5, 0, .2)
for x, z, y in ((-45, 45, 20), (-70, 42, 100), (-86, -30, 74), (-76, -38, 96)): big('canot_ber', x, z, y, 6.6, 2.3)
for _ in range(60):
    x, z = rnd(-97, -33), rnd(24, 60); n = str(RNG.choice([w for w in WEST if w])); item(n, x, z, None, 1, 0, 1.6 if n.startswith(('cas', 'fil', 'cai')) else 1.1)
for x, z in ((-90, 40), (-52, 52), (-38, 38), (-66, 55)): item('brasero', x, z)
for _ in range(34):
    x, z = rnd(-97, -68), rnd(-47, -6); n = ['bobine', 'palettes', 'cordage', 'old_tyre', 'wooden_crate_02', 'Barrel_02', 'filet_tas1', 'cement_bag', 'ancre', 'caisses3', 'metal_trash_can', 'small_lpg_tank'][RNG.randint(12)]; item(n, x, z, None, 1, 0, 1.4)
big('vedette', -84, -18, 10, 11, 3.5, .75, .4); [put('concrete_road_barrier', x, -18 + (x + 84) * -.17, 100, .9) for x in (-87, -81)]; item('chariot', -72.5, -22, 40, 1, 0, 1.3); item('wooden_ladder', -80.4, -20.4, 20)
for x, z in ((-92.6, 9.4), (-84.4, 9.2), (-60.6, 9.3), (-53.4, 9.3), (-46.6, 9.0)): item('outdoor_table_chair_set_01', x, z, None, 1, 0, .9)
for n, x, z, y in (('standing_chalkboard_01', -64.4, 8.6, 30), ('trashbag', -72.4, 9.6, 0), ('trashbag', -71.9, 9.0, 60), ('trashbag', -66.6, 10.1, 60), ('metal_trash_can', -41.4, 9.8, 0), ('vintage_suitcase', -57, 4.4, 40), ('lifebuoy', -40.2, 5.6, 0), ('life_jacket', -35, 4.6, 80), ('life_jacket', -30.6, 2.4, 200), ('wheelchair_01', -50, .6, 70)): item(n, x, z, y, 1, 0, .35)
for x, z, y in ((-62, -9, 84), (-50.4, -13, 100), (-24, -12, 88)): item('caisses1', x, z, y, 1, 0, 1); item('caisses0', x + 1.9, z + .3, y + 4, 1, 0, 1); item('palettes', x + 3.8, z, y, 1, 0, .8)
put('mat_signaux', 25.2, 12, 0); taken.append(Point(25.2, 12).buffer(.5)); item('painted_wooden_bench', 12.4, 6.6, 0); item('potted_plant_01', 9.6, 7.2); item('utility_box_01', 22.8, 10, 90)
for _ in range(38):
    x, z = rnd(6, 64), rnd(-26, 60); n = ['palettes', 'bobine', 'cordage', 'old_tyre', 'cement_bag', 'wooden_crate_01', 'trashbag', 'Barrel_02', 'Barrel_01', 'caisse_seule', 'plastic_container'][RNG.randint(11)]
    if 10 < x < 62 and 36 < z < 58: continue
    if not (12 < x < 28 and z < 24): item(n, x, z, None, 1, 0, 1.6)
for _ in range(40): x, z = rnd(-96, 98), rnd(-74, -61); item(['palettes', 'palettes', 'trashbag', 'cardboard_box_01', 'wooden_crate_02', 'old_tyre', 'Barrel_02', 'bobine', 'hand_truck', 'industrial_pastic_container', 'bac'][RNG.randint(11)], x, z, None, 1, 0, 1.1)
item('chariot', 36.6, 42.6, 140, 1, 0, 1.4); item('chariot', -48, -64.4, 10, 1, 0, 1.4)

# the great quay stays open for the big one: cover only at its rim, and flat things a body can cross
for n, x, z, y in (('concrete_road_barrier', 17.6, 51.4, 14), ('concrete_road_barrier', 19.6, 52.6, 48), ('palettes', 49.6, 41.2, 20), ('palettes', 51.2, 41.6, 74), ('bobine', 22.2, 39.4, 60), ('concrete_road_barrier', 54.4, 51.8, 96), ('concrete_road_barrier', 54.2, 48.9, 84), ('caisses3', 14.4, 58.2, 5), ('bac', 16.2, 58.4, 0), ('filet_tas1', 26.6, 57.0, 15), ('cordage', 45.2, 60.2, 0), ('cordage', 12.6, 60.4, 0), ('wooden_crate_01', 48.8, 57, 10), ('Barrel_01', 53.4, 56.4, 0), ('Barrel_01', 54.1, 56.9, 0), ('Barrel_01', 18.6, 45.0, 0)): item(n, x, z, y, 1, 0, .8)
# ---- the army's landing in the north-east
for x, z, y in ((73, 35.4, 0), (81.4, 35.6, 180), (90.6, 33, 90)): item('tente', x, z, y, 1, 0, 3, True)
for x, z, y in ((67.6, 45, 90), (86.6, 46, -90), (69, 27.4, 0), (94, 48, 200)): item('projecteur_mat', x, z, y, 1, 0, .8, True)
for x, z, y in ((66.4, 38.4, 90), (66.6, 50.4, 90), (88.4, 42.2, 0), (92.6, 42.0, 5)): item('sacs_sable_coin' if z > 45 else 'sacs_sable', x, z, y, 1, 0, 1.7)
for x, z, y in ((66.8, 30.4, 100), (74, 27, 10), (87.6, 27.6, -8)): item('chevaux', x, z, y, 1, 0, 1.2)
item('camion', 94.4, 55.6, 92, 1, 0, 3.4, True); item('portable_generator', 86.2, 39.4, 30, 1, 0, .6); item('brasero', 77.4, 41.2); item('panneau_zone', 65.6, 33.8, 90); item('panneau_halte', 65.8, 42, 90); item('gyro', 94.4, 58.6, 0, 1, 3.4, 0, True)
for n, x, z in (('wooden_military_crate', 86.2, 34.0), ('old_military_crate', 86.8, 36.2), ('old_military_crate', 77.6, 37.4), ('wooden_military_crate', 69.4, 40.6), ('metal_jerrycan', 85.6, 38), ('metal_jerrycan', 85.2, 38.6), ('medical_box', 77.2, 33.6), ('lit_camp', 73, 36.4), ('lit_camp', 81.2, 34.2), ('Barrel_01', 88.4, 38.6), ('Barrel_01', 89, 39.2), ('life_jacket', 74.6, 46.2)): item(n, x, z, None, 1, 0, .4)
# the gate in the south, and the way in from the west
item('camion', 22.6, -73.2, 8, 1, 0, 3.4, True); item('bus', 33.6, -74.4, -6, 1, 0, 5.4, True) if False else None
for x, z, y in ((29, -73.6, 0), (33.4, -73.2, 4), (37.6, -73.8, -3)): item('concrete_road_barrier', x, z, y, 1, 0, 1)
for x, z, y in ((31.2, -70.6, 6), (36, -70.4, -10)): item('chevaux', x, z, y, 1, 0, 1.2)
item('panneau_barree', 38.6, -70.8, 180); item('projecteur_mat', 17.4, -70, 180, 1, 0, .8)
CARS = (('berline', -20, -51.6, (1, .06), 'open'), ('citadine', 9.6, -57, (-1, .3), 'wreck'), ('fourgon', -46, -57.6, (1, -.05), 'parked'), ('fourgon', 18, -30, (.12, 1), 'open'), ('citadine', 23.4, 1.4, (.2, 1), 'parked'), ('berline', -80, 2, (1, -.3), 'wreck'), ('citadine', -43, 1.6, (-1, .1), 'parked'), ('fourgon', -14.6, -14.6, (1, .4), 'parked'), ('berline', -72, -55, (1, .2), 'fire'), ('citadine', 46, -54, (.4, 1), 'parked'))
for m, x, z, h, st in CARS: h = unit(h); y = math.degrees(math.atan2(-h[1], h[0])); taken.append(foot(x, z, y, 4.8, 2).buffer(.3)); cars.append([m, x, z, round(y, 1), st])

# ---- light: cold lamps on tall masts, one warm sign, the crane's single projector
for x, z, y in ((-31.6, 24, 90), (-31.6, 50, 90), (-60, 58, 0), (-88, 58, 30), (-70.6, 74, 90), (-94, 74, -90), (-74, 25, 0), (-20, 2.4, 0), (1, 2.2, 0), (-46, -4.4, 0), (-72.6, -4.6, 0), (7.8, 27.4, 90), (-30.4, 59.6, 20), (5.8, 52.6, 160), (-12, 56.86, 0), (7.6, 46.6, 90), (26.4, 44.6, 0), (52.6, 43.4, 0), (63.8, 56.4, 90), (28.4, -14.8, 90), (12.2, -12, 90), (11.6, -44, 90), (28.6, -46.6, 0), (-7.8, -47.6, 0), (-34, -61.6, 0), (-70, -47.8, 0), (-94, -62, 0), (45.4, -21.6, 0), (69.2, -22.6, 0), (90, -22.4, 0), (50.9, -1.6 + 13.4, 0), (78.4, -4.2, 0), (96.6, 24.6, 0), (55.2, -61.6, 0), (78.2, -66, 0), (6.8, -66, 0)):
    lamps.append(['quai', x, z, y]); taken.append(Point(x, z).buffer(.4))
for i, h in enumerate(H_[:9]): a, b = h['p'][0], h['p'][1]; i in (0, 2, 4, 5, 8) and lamps.append(['console', round((a[0] + b[0]) / 2 + 1.2, 2), 11, 0])
for x, z, y in ((-99.98, -45, 0), (-99.98, 8, 0), (-99.98, 44, 0)): lamps.append(['console', x, z, yaw_front((1, 0))])

SHEDS = [(-90.7, SH), (-70.5, SH - 1.2), (-59.5, SH - 1.2), (-44.2, SH), (-34.7, SH), (-21.6, SH - .8), (-8.6, SH - .8), (5.3, SH), (49.3, SH), (60.7, SH), (75.5, SH - 1), (90.5, SH - 1)]
for i, (x, z) in enumerate(SHEDS): lamps.append(['mur', x, z + .12, yaw_front((0, 1))])
for x, z, f in ((-55.5, hz0 - .1, (0, -1)), (-20.5, hz0 - .1, (0, -1)), (-62.5, hz1 + .1, (0, 1)), (-27.5, hz1 + .1, (0, 1)), (hx1 + .1, -39, (1, 0)), (hx1 + .1, -27.5, (1, 0)), (hx0 - .1, -31.5, (-1, 0)), (15.5, 17.6, (0, 1))): lamps.append(['mur', x, z, yaw_front(f)])
# cables slung from mast to mast
MASTS = [(l[1], l[2]) for l in lamps if l[0] == 'quai']; c_ = Part()
for i, a in enumerate(MASTS):
    for b in MASTS[i + 1:]:
        L = math.dist(a, b)
        if 14 < L < 31 and not LineString([a, b]).intersects(sea) and (i * 7 + int(L)) % 3: c_.tube('noir_mat', [(a[0] + (b[0] - a[0]) * t, 9.1 - L * .055 * (1 - (2 * t - 1) ** 2), a[1] + (b[1] - a[1]) * t) for t in np.linspace(0, 1, 9)], .016, 3)
stamp(c_, 0, 0, 0, 0, (0, 0, 0), True)
# weeds where nobody treads: foot of walls, between the rails
for _ in range(210):
    q = [(rnd(-100, 100), SH + rnd(.3, 1.)), (hx0 - rnd(.3, .9), rnd(hz0, hz1)), (rnd(hx0, hx1), hz0 - rnd(.3, .8)), (30 + rnd(-.5, .5), rnd(-72, 38)), (35 + rnd(-.5, .5), rnd(-72, 30)), (dx0 - rnd(.2, .7), rnd(dz0, dz1)), (rnd(dx0, dx1), dz1 + rnd(.2, .7)), (rnd(dx0, dx1), dz0 - rnd(.2, .7)), (rnd(98, 100.4), rnd(-70, 60)), (-99.4, rnd(-70, 56))][RNG.randint(10)]
    free_at(*q, .3) and put(['weed_plant_02', 'weed_plant_02', 'weed_plant_02', 'grass_bermuda_01', 'grass_bermuda_01', 'grass_bermuda_01', 'weed_plant_02', 'nettle_plant'][RNG.randint(8)], *q, rnd(0, 360), rnd(.5, 1.1))
# the mole: pots, ropes, a bench for those who used to wait there
for n, x, z, y in (('casiers1', -90, 72, 80), ('casiers0', -94.6, 80, 95), ('filet_tas1', -71, 78, 0), ('cordage', -68, 90, 0), ('cordage', -92, 92, 0), ('painted_wooden_bench', -74, 95, 150), ('painted_wooden_bench', -89, 95.6, 205), ('lifebuoy', -76.6, 79.4, 30), ('caisses2', -86.4, 77, 20), ('wooden_barrels_01', -64.8, 73.4, 0), ('Barrel_02', -65.6, 76, 0), ('canot_ber', -91, 66, 82), ('bobine', -72.6, 65.6, 30), ('palettes', -78, 66.4, 12), ('ancre', -84.4, 71.4, 200), ('sechoir', -68.6, 84, 78)): item(n, x, z, y, 1, 0, 1.1)

# ---------------------------------------------------------------- the way in for the infected, supplies, blood, barriers along the water
gates += [[-69.7, 15.4], [-90.7, -77.4 + 2.4], [-59.6, -74.9], [-21.6, -74.6], [5.2, -74], [49.3, -74], [90.4, -74.8], [30.6, -76.2], [77, 57.6], [77, 51], [-81, 97], [96.6, 13.2], [96.4, -3.6], [96.4, -24.4], [95.6, 58.4], [-59, -22.6]]
caches = [[-61, -30], [-24, -31], [-38, -44.2], [-70, 14.4], [-91, 28], [-55, 40], [-81, 79.6], [-66, 66], [16, 21.6], [24, 56], [58, 52], [80.6, 31], [63.4, 4.2], [87.4, 8], [51, -2.6], [73, -45], [95, -40.6], [6.4, -53], [-84, -68], [-88, -40], [-20, -70], [70, -70]]
line_in = unary_union([l for l in lines(land.buffer(-.18, join_style='mitre').boundary)]).intersection(sea.buffer(1.2)).difference(box(-29.5, 54.05, 5.5, 57.15)).difference(box(70, 40, 84, 90)); line_in = linemerge(line_in) if line_in.geom_type == 'MultiLineString' else line_in
barrier = [[[round(x, 2), round(z, 2)] for x, z in l.simplify(.05).coords] for l in lines(line_in) if l.length > .3] + [[[-28.6, z], [4.6, z]] for z in (54.12, 57.08)] + [[[69.6, 59.8], [84.4, 59.8]]]
walls += [dict(p=[[101, 23.6], [101, 62]], h=3.0), dict(p=[[101, -76], [101, -20]], h=3.0), dict(p=[[14, -78], [14.6, -78]], h=3), dict(p=[[42, -78], [43, -78]], h=3), dict(p=[[-71.6, 19.2], [-67.8, 19.2]], h=.01)]; walls = [w for w in walls if w['h'] > .1]
papers = [[round(rnd(-98, 98), 2), round(rnd(-74, 60), 2)] for _ in range(620)]; papers = [p for p in papers if quay.buffer(-1).contains(Point(p)) and not built.contains(Point(p))]
blood = []
for x, z in ((-36, -30), (-52, -37), (-22, -23), (-18, -38), (-33, 14), (-30.6, 40), (12, 40), (40, 40), (55, 34), (50.8, 4), (60, -4), (78.6, 6), (74, -45), (62, -40), (20, -40), (-10, -54), (-56, -54), (-70, 4), (-48, 5), (-14, 0), (80, 42), (72, 50), (-80, 72), (-62, 48), (25.4, 30.4)):
    r = rnd(.8, 1.6); blood.append([x, z, round(r, 2)]); a = rnd(0, 6.28)
    for k in range(RNG.randint(2, 7)): blood.append([round(x + math.cos(a) * (r + k * .8), 2), round(z + math.sin(a) * (r + k * .8), 2), round(.55 - k * .05, 2)])
probes = [[-64, 40, 72, 44], [-12, 32, 34, 54], [36, 42, 62, 42], [84, 42, 34, 40], [70, 2, 60, 42], [-38, -33, 58, 27], [-64, 3, 72, 26], [18, -10, 46, 68], [78, -45, 44, 38], [-20, -62, 160, 30], [-81, 82, 40, 40], [10, 88, 140, 52]]

# ---------------------------------------------------------------- control map: puddles, dirt, litter, tone. On the water: scum, oil, floating rubbish, wind
C = 2048; cs = 2 * E / C; up = lambda a: np.asarray(Image.fromarray(a.astype(np.float32)).resize((C, C), Image.BILINEAR)); n1, n2, n3, n4 = noise((C, C), 100, 31), noise((C, C), 34, 32), noise((C, C), 9, 33, 3), noise((C, C), 240, 34, 3); wet_ = up(ras(sea, G, N).astype(np.float32)) > .5; wall = up(distance_transform_edt(~ras(built, G, N)) * G); dw = up(dsea); din = up(distance_transform_edt(ras(sea, G, N)) * G); inh = up(ras(HALL, G, N).astype(np.float32)) > .5
trk = up(distance_transform_edt(~ras(steel, G, N)) * G); pud = .50 * np.clip((up(sag) - .54) * 3.6, 0, 1) + .40 * (n1 - .52) + .42 * (n2 - .5) + .28 * np.exp(-trk / .22) + .30 * (n3 - .5) - .25 * np.exp(-wall / .5); rmp = up(ras(RAMP, G, N).astype(np.float32)) > .3; pud = np.where(rmp, .1 * n2, pud); pud = np.where(inh, .75 * (n2 - .46) + .3 * (n1 - .5) + .2 * (n3 - .5), pud)
dirt = .5 * np.exp(-wall / .7) + .4 * np.exp(-trk / .5) + .5 * (n2 - .42) + .3 * (n1 - .45) + .25 * (n3 - .5) + .15 * np.exp(-dw / 1.2); litter = np.where(inh, 0, 1) * (.30 * np.exp(-wall / .8) + .5 * (n3 - .5) + .4 * (n2 - .55) - .1)
tone = Image.new('L', (C, C), 128); d = ImageDraw.Draw(tone); px = lambda p: ((p[0] + E) / cs, (p[1] + E) / cs)
for x in np.arange(-100, 100, 5.): d.line([px((x, -76)), px((x, 62))], fill=84, width=1)
for z in np.arange(-76, 62, 5.): d.line([px((-100, z)), px((100, z))], fill=84, width=1)
for _ in range(260): c = A_([rnd(-98, 98), rnd(-75, 60)]); a = rnd(0, 3); u = A_([math.cos(a), math.sin(a)]); v = A_([-u[1], u[0]]); w, h = rnd(.5, 2.4), rnd(.5, 3); d.polygon([px(c + u * w * i + v * h * j) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))], fill=int(rnd(94, 152)))
for _ in range(420): x, z = rnd(-98, 98), rnd(-75, 60); r = rnd(.12, .7); d.ellipse([*px((x - r, z - r)), *px((x + r * rnd(.6, 1), z + r))], fill=int(rnd(48, 100)))
for _ in range(110): # wheels of lorries and forklifts
    p = A_([rnd(-90, 90), rnd(-72, 56)]); a = rnd(0, 6.28); b = rnd(-.05, .05); L = []
    for i in range(50): L.append((p.copy(), a)); a += b; p = p + A_([math.cos(a), math.sin(a)]) * .5
    [d.line([px(q + A_([-math.sin(t), math.cos(t)]) * o) for q, t in L], fill=88, width=2) for o in (-.8, .8)]
ton = np.asarray(tone.filter(ImageFilter.GaussianBlur(.7))).astype(np.float32) / 255 + .16 * (n1 - .5) + .1 * (n4 - .5)
calm = np.exp(-din / 6.); scum = np.clip(1.25 * np.exp(-din / .55) + 1.5 * np.exp(-din / 2.4) * (n2 - .42) + .8 * calm * (n1 - .62), 0, 1); oil = np.clip((n4 * .6 + n1 * .5 - .62) * 3, 0, 1) * np.exp(-din / 16); junk = np.clip(np.exp(-din / 1.1) * (n2 - .25) * 1.6 + calm * (n3 * .5 + n2 * .5 - .66) * 2, 0, 1); wind = np.clip(.35 + .5 * smooth(din / 22) + .7 * (n4 - .5), 0, 1); rim = np.minimum(1, np.minimum.reduce([np.arange(C)[None] + 0 * n1, C - 1 - np.arange(C)[None] + 0 * n1, C - 1 - np.arange(C)[:, None] + 0 * n1]) / 60)
img = np.dstack([np.where(wet_, scum, pud), np.where(wet_, oil * rim, dirt), np.where(wet_, junk * rim, litter), np.where(wet_, .6 + (wind - .6) * rim, ton)]); img = (np.clip(img, 0, 1) * 255).astype(np.uint8); Image.fromarray(img[::-1], 'RGBA').save(OUT + 'ctl.png', compress_level=9)
deep = np.asarray(Image.fromarray(np.clip(pud, 0, 1).astype(np.float32)).resize((M, M), Image.BILINEAR)); SF[(deep > .62) & (SF < 2)] = 7; SF.tofile(OUT + 'surface.raw'); H.astype('<f4').tofile(OUT + 'height.raw'); print('solid', S.save(OUT + 'solid.bin'))
json.dump(dict(size=E, buildings=H_, props=props, lamps=lamps, cars=cars, walls=walls, ends=ends, gates=[[round(float(v), 2) for v in g] for g in gates], caches=caches, start=[[-12, -1.5]], probes=probes, papers=papers, blood=blood, streets={},
               port=dict(water=W, barrier=barrier, hall=[*HALL.bounds, 2.7], lights=lights, sea=[[*q.bounds] for q in ()], lighthouse=[-81, 15.1, 86], crane=[38, 12.0, 49.6], boss=[77, 56])), open(OUT + 'plan.json', 'w'), separators=(',', ':'), default=float)

# ---------------------------------------------------------------- a picture of the plan
im = Image.new('RGB', (1200, 1200), (40, 42, 40)); d = ImageDraw.Draw(im); q = lambda c: [((x + 120) * 5, (120 - y) * 5) for x, y in c]
for g, c in ((quay, (92, 92, 96)), (sea, (26, 52, 70)), (U_('asphalt'), (62, 64, 70)), (DEPOT, (110, 100, 80)), (HALL, (120, 130, 140)), (RAMP, (80, 90, 100)), (BRIDGE, (150, 130, 70)), (steel, (200, 200, 210))):
    for p in polys(g): d.polygon(q(p.exterior.coords), fill=c)
for b in H_: d.polygon(q(b['p']), fill=(190, 150, 120), outline=(20, 20, 20))
for t in taken: [d.polygon(q(p.exterior.coords), outline=(90, 255, 120)) for p in polys(t)]
for c in cars: d.ellipse([*[v - 8 for v in q([(c[1], c[2])])[0]], *[v + 8 for v in q([(c[1], c[2])])[0]]], outline=(255, 90, 60))
for l in lamps: x, y = q([(l[1], l[2])])[0]; d.ellipse([x - 4, y - 4, x + 4, y + 4], fill=(190, 230, 255))
for w in walls: d.line(q(w['p']), fill=(255, 60, 60), width=3)
for w in barrier: d.line(q(w), fill=(255, 200, 0), width=1)
for g in gates: x, y = q([g])[0]; d.rectangle([x - 5, y - 5, x + 5, y + 5], fill=(255, 0, 255))
for g in caches: x, y = q([g])[0]; d.rectangle([x - 4, y - 4, x + 4, y + 4], fill=(80, 160, 255))
im.save('/tmp/zbp_plan.jpg', quality=88); print('plan', len(props), 'props', len(H_), 'houses', len(lamps), 'lamps', len(gates), 'gates', round(time.time() - T0, 1))

#!/usr/bin/env python3
"""Saint-Roch: the street plan, the ground and where everything stands.
Writes Assets/StreamingAssets/Town/saint-roch/{ground.bin, plan.json, height.raw, surface.raw}
and Assets/ZB/Resources/World/ground_ctl.png (R puddles, G dirt, B leaves and litter, A tone: patches, tyres, oil).
Run with Tools/.venv/bin/python. 2D points are (x, z); north is up."""
import json, math, os, time
import numpy as np, shapely
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import distance_transform_edt, gaussian_filter, map_coordinates
from shapely.geometry import LineString, Point, Polygon, box
from shapely.geometry.polygon import orient
from shapely.ops import unary_union, linemerge
from meshlib import Bag, polys, lines
T0 = time.time(); HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '../../Assets/StreamingAssets/Town/saint-roch/'); RES = os.path.join(HERE, '../../Assets/ZB/Resources/World/')
os.makedirs(OUT, exist_ok=True); os.makedirs(RES, exist_ok=True)
E = 135.                                   # half width of the modelled world; one can walk to about 110
RNG = np.random.RandomState(1789); A_ = np.array
def rnd(a, b): return float(RNG.uniform(a, b))
def unit(v): v = np.asarray(v, float); return v / (np.hypot(*v) or 1)
def noise(shape, cell, seed, octaves=4):
    """Soft noise, 0..1, features about `cell` pixels wide."""
    r = np.random.RandomState(seed); out = np.zeros(shape, np.float32); amp = 1; tot = 0
    for o in range(octaves):
        c = max(2, cell / 2 ** o); g = r.rand(int(shape[0] / c) + 4, int(shape[1] / c) + 4).astype(np.float32)
        im = Image.fromarray(g).resize((int(g.shape[1] * c), int(g.shape[0] * c)), Image.BICUBIC); out += amp * np.asarray(im)[:shape[0], :shape[1]]; tot += amp; amp *= .5
    out /= tot; return (out - out.min()) / (out.max() - out.min())

# ---------------------------------------------------------------- streets: centre line, half carriageway, pavement
STREETS = {
    'grande': ([(-E, -21), (-98, -18), (-38, -14), (0, -17), (40, -16), (70, -12), (96, -13), (E, -18)], 4.2, 3.2),
    'ouest': ([(-98, 96), (-101, 40), (-98, -18), (-95, -54), (-97, -94)], 3.4, 2.4),
    'est': ([(96, 92), (93, 38), (96, -13), (98, -54), (94, -95)], 3.4, 2.4),
    'nord': ([(-98, 96), (-40, 92), (0, 97), (42, 93), (96, 92)], 3.4, 2.4),
    'sud': ([(-97, -94), (-38, -98), (0, -95), (42, -99), (94, -95)], 3.7, 2.5),
    'mail': ([(-38, -14), (-40, 38), (-40, 92), (-42, E)], 3.0, 2.3),
    'halle': ([(40, -16), (42, 38), (42, 93)], 3.0, 2.3),
    'moulin': ([(-38, -14), (-36, -56), (-38, -98)], 3.0, 2.2),
    'gare': ([(40, -16), (38, -54), (42, -99), (43, -E)], 3.2, 2.3),
    'parc': ([(-95, -54), (-36, -56)], 2.8, 2.0),
    'pompe': ([(38, -54), (98, -54)], 3.0, 2.2)}
# lanes: no kerbs, setts from wall to wall
LANES = {'tanneurs': ([(-101, 40), (-70, 43), (-40, 38)], 2.7), 'orme': ([(42, 38), (68, 35), (93, 38)], 2.7),
         'cloitre': ([(-19, 30), (-18, 62), (-21, 95)], 2.6), 'sacristie': ([(19, 30), (20, 62), (18, 95)], 2.6),
         'chat': ([(0, -17), (-4, -40), (-2, -56), (1, -95)], 2.8), 'forge': ([(-36, -56), (-2, -56), (38, -54)], 2.5)}
SQUARE = Polygon([(-37.4, -12), (39.4, -13), (41, 33.5), (-38.6, 33.5)])
line = {k: LineString(v[0]) for k, v in {**STREETS, **LANES}.items()}
road = unary_union([line[k].buffer(v[1], cap_style='square', join_style='mitre') for k, v in STREETS.items()])
road = road.buffer(3.4).buffer(-3.4, quad_segs=6); corridor = unary_union([line[k].buffer(v[1] + v[2], cap_style='square', join_style='mitre') for k, v in STREETS.items()])
area = box(-E, -E, E, E); road = road.intersection(area); corridor = corridor.intersection(area)
plaza = SQUARE.union(corridor.intersection(SQUARE.buffer(.01))).difference(corridor)
lanes = unary_union([line[k].buffer(v[1], cap_style='square', join_style='mitre') for k, v in LANES.items()]).difference(corridor).difference(plaza)
walk = corridor.difference(road)
open_ = unary_union([corridor, plaza.buffer(.02), lanes.buffer(.02)])
blocks = [p.simplify(.35) for p in polys(area.difference(open_)) if p.area > 60]
def block_at(x, z): return min(blocks, key=lambda p: p.distance(Point(x, z)))
CHURCH, PARK, PUMP = block_at(0, 60), block_at(-68, -76), block_at(68, -76)
print('blocks', len(blocks), [round(b.area) for b in blocks])

# ---------------------------------------------------------------- lots and buildings
def clip(P, n, c):
    """Part of a convex polygon where p.n <= c. Keeps the tag of each edge; the cut gets tag -1."""
    pts, tags = P; o, t = [], []
    for i in range(len(pts)):
        a, b = pts[i], pts[(i + 1) % len(pts)]; da, db = a @ n - c, b @ n - c
        if da <= 1e-7: o.append(a); t.append(tags[i])
        if (da < -1e-7 and db > 1e-7) or (da > 1e-7 and db < -1e-7):
            x = a + (b - a) * (da / (da - db)); o.append(x); t.append(-1 if da < 0 else tags[i])
    k = [i for i in range(len(o)) if np.hypot(*(o[i] - o[i - 1])) > .02]
    return [o[i] for i in k], [t[i] for i in k]
def area_of(p): p = A_(p); return .5 * abs(np.dot(p[:, 0], np.roll(p[:, 1], -1)) - np.dot(p[:, 1], np.roll(p[:, 0], -1))) if len(p) > 2 else 0
cor_ = open_.buffer(.45); shapely.prepare(cor_)
def lots(P, depth, wmin, wmax, setback=0, gap=0):
    """Cuts a block into plots along its streets. Yields (points, is-street per edge, block edge)."""
    c = A_(orient(P, 1.).exterior.coords)[:-1]; n_ = len(c); ed = []
    for i in range(n_):
        a, b = c[i], c[(i + 1) % n_]; d = unit(b - a); m = (a + b) / 2; inn = A_([-d[1], d[0]])
        ed.append(dict(a=a, d=d, L=np.hypot(*(b - a)), n=inn, street=cor_.contains(Point(m - inn * .2))))
    big = ([A_(q, float) for q in [(-E, -E), (E, -E), (E, E), (-E, E)]], [-1] * 4)
    def inside(P_, i, lo, hi): e = ed[i]; s = e['a'] @ e['n']; return clip(clip(P_, -e['n'], -(s + lo)), e['n'], s + hi)
    def finish(P_, i, prev, nxt):
        for j in range(n_): # never past the block's own outline, never past the middle towards a facing street
            e = ed[j]
            if j == i or not P_[0]: continue
            if e['street'] and j not in (prev, nxt) and e['d'] @ ed[i]['d'] < -.4:
                f = ed[i]; q = f['n'] - e['n']; l = np.hypot(*q); P_ = clip(P_, q / l, (f['a'] @ f['n'] - e['a'] @ e['n']) / l)
        if len(P_[0]) < 3: return None
        g = Polygon(P_[0]).intersection(P.buffer(.02))
        if g.geom_type != 'Polygon' or g.area < 22: return None
        g = orient(g.simplify(.05), 1.); q = A_(g.exterior.coords)[:-1]
        st = [bool(cor_.contains(Point((q[k] + q[(k + 1) % len(q)]) / 2 + unit([(q[(k + 1) % len(q)] - q[k])[1], -(q[(k + 1) % len(q)] - q[k])[0]]) * (.3 + setback)))) and np.hypot(*(q[(k + 1) % len(q)] - q[k])) > 1.2 for k in range(len(q))]
        return q, st
    for i in range(n_):
        e = ed[i]
        if not e['street']: continue
        p_, x_ = (i - 1) % n_, (i + 1) % n_; f = ed[x_]; cross = e['d'][0] * f['d'][1] - e['d'][1] * f['d'][0]; g_ = ed[p_]; crossp = g_['d'][0] * e['d'][1] - g_['d'][1] * e['d'][0]
        if cross > .35 and f['street'] and not setback: # a corner house owns both sides
            r = finish(inside(inside(big, i, 0, depth), x_, 0, depth), i, p_, x_)
            if r: yield (*r, i, True)
        s = 0.; s1 = e['L']
        while s < s1 - 2.5:
            w = rnd(wmin, wmax); w = s1 - s if s1 - s - w < wmin * .75 else w
            q = inside(big, i, setback, setback + depth - (rnd(0, 1.6) if not setback else 0)); u = e['a'] @ e['d']; q = clip(clip(q, -e['d'], -(u + s + gap)), e['d'], u + s + w - gap)
            if cross > .35 and f['street'] and q[0]: q = clip(q, -f['n'], -(f['a'] @ f['n'] + depth + setback))
            if crossp > .35 and g_['street'] and q[0]: q = clip(q, -g_['n'], -(g_['a'] @ g_['n'] + depth + setback))
            s += w; r = finish(q, i, p_, x_) if len(q[0]) > 2 else None
            if r: yield (*r, i, False)
def through(P, wmin, wmax):
    """A thin block: every plot reaches from one street to the other."""
    r = A_(P.minimum_rotated_rectangle.exterior.coords); a, b, c = r[0], r[1], r[2]
    if np.hypot(*(b - a)) < np.hypot(*(c - b)): a, b, c = b, c, r[3]
    d = unit(b - a); L = np.hypot(*(b - a)); n = unit(c - b); s = 0
    while s < L - 2:
        w = rnd(wmin, wmax); w = L - s if L - s - w < wmin * .75 else w; q = Polygon([a + d * s - n * 40, a + d * (s + w) - n * 40, a + d * (s + w) + n * 40, a + d * s + n * 40]).intersection(P); s += w
        if q.geom_type != 'Polygon' or q.area < 20: continue
        q = A_(orient(q.simplify(.05), 1.).exterior.coords)[:-1]; k = len(q); yield q, [bool(cor_.contains(Point((q[j] + q[(j + 1) % k]) / 2 + unit([(q[(j + 1) % k] - q[j])[1], -(q[(j + 1) % k] - q[j])[0]]) * .3))) for j in range(k)], 0, False

YARDS = [(-107, 62), (-107, 10), (-104, -38), (-70, 105), (12, 105), (72, 101), (102, 62), (103, 14), (105, -72), (-66, -106), (14, -104), (72, -105)] # where the infected come in
RUINS = [(-62, -8), (62, 46), (-14, -62), (30, 103)]
yards = {}; ruins = {}; B_ = []; gaps = []; sq_c = SQUARE.centroid
raw = []
for P in blocks:
    if P is CHURCH or P is PARK or P is PUMP: continue
    outer = P.area > 2500 and P.distance(box(-E + 1, -E + 1, E - 1, E - 1).exterior) < 2; r = P.minimum_rotated_rectangle.exterior.coords
    thin = min(math.dist(r[0], r[1]), math.dist(r[1], r[2])) < 15.5; lilas = outer and P.centroid.y < -60
    it = through(P, 7, 10.5) if thin else lots(P, 10.8, 6.6, 11.)
    for q, st, ei, corner in it: raw.append([q, st, corner, outer, thin])
def nearest(pts, ok):
    out = {}
    for x, z in pts: k = min((i for i, r in enumerate(raw) if ok(r) and i not in out), key=lambda i: Polygon(raw[i][0]).distance(Point(x, z))); out[k] = (x, z)
    return out
yards = nearest(YARDS, lambda r: r[3] and not r[2]); ruins = nearest(RUINS, lambda r: not r[2] and not r[4])
SHOPS = [('PHARMACIE', -46, -4), ('CAFÉ DE LA HALLE', 48, 6), ('TABAC', -30, -24), ('BOULANGERIE', 14, -25), ('BOUCHERIE', 24, -25), ('LIBRAIRIE', -14, -25), ('COIFFEUR', -46, 14), ('HÔTEL DU LION', 47, 24), ('QUINCAILLERIE', -60, -7),
         ('ÉPICERIE', -72, -26), ('PRESSING', -84, -10), ('FLEURISTE', 56, -5), ('OPTIQUE', 62, -22), ('GARAGE', 84, -4), ('MERCERIE', -54, -24), ('BANQUE', -46, 26), ('CAVISTE', 48, -24), ('RESTAURANT', 4, -25), ('ANTIQUITÉS', -34, 60), ('LAVERIE', 36, 60), ('BAR LE BEFFROI', -26, 40), ('AUTO-ÉCOLE', -44, -34), ('CRÊPERIE', 27, 40), ('PRIMEUR', -4, -30)]
for i, (q, st, corner, outer, thin) in enumerate(raw):
    p = Polygon(q); c = p.centroid; mid = [(A_(q[k]) + q[(k + 1) % len(q)]) / 2 for k in range(len(q)) if st[k]]
    if i in yards or not any(st) or p.area < 26: gaps.append(p) if i not in yards else None; continue
    near = min((Point(m).distance(SQUARE) for m in mid), default=99); g = min((Point(m).distance(line['grande']) for m in mid), default=99); lane = min((Point(m).distance(lanes) for m in mid), default=99) < 1.2
    south = c.y < -62; r = rnd(0, 1); k = RNG.randint(0, 99999)
    if near < 9 or g < 9: fl = 3 if r < .42 else 2; gf, fh = rnd(3.55, 4.0), rnd(2.9, 3.15); st_ = 'pierre' if rnd(0, 1) < .42 else 'enduit'
    elif lane: fl = 2 if r < .35 else 1; gf, fh = rnd(2.9, 3.3), rnd(2.6, 2.85); st_ = 'moellon' if rnd(0, 1) < .4 else 'enduit'
    elif south: fl = 1; gf, fh = rnd(2.9, 3.2), rnd(2.6, 2.8); st_ = 'brique' if rnd(0, 1) < .4 else 'enduit'
    else: fl = 2 if r < .55 else 1 if r < .9 else 3; gf, fh = rnd(3.0, 3.5), rnd(2.75, 2.95); st_ = 'enduit' if rnd(0, 1) < .6 else 'brique' if rnd(0, 1) < .55 else 'moellon'
    roof = 'mansard' if st_ == 'pierre' and fl > 2 and rnd(0, 1) < .75 else 'ardoise' if rnd(0, 1) < (.6 if st_ == 'pierre' else .33) else 'tuile'
    if corner and len(q) > 3: # a cut corner, as on every French crossroads
        for a in range(len(q)):
            if st[a] and st[a - 1]:
                P0, P1, P2 = A_(q[a - 1]), A_(q[a]), A_(q[(a + 1) % len(q)]); cut = min(2.6, .3 * np.hypot(*(P1 - P0)), .3 * np.hypot(*(P2 - P1)))
                q = [*q[:a], P1 + unit(P0 - P1) * cut, P1 + unit(P2 - P1) * cut, *q[a + 1:]]; st = [*st[:a], True, *st[a:]]; break
    B_.append(dict(p=[[round(float(x), 3), round(float(y), 3)] for x, y in q], street=[int(s) for s in st], floors=int(fl), gf=round(gf, 2), fh=round(fh, 2), style=st_, roof=roof, pitch=round({'mansard': 1.9, 'ardoise': rnd(.8, 1.05), 'tuile': rnd(.42, .6)}[roof], 2),
                   tone=int(RNG.randint(0, 6)), seed=int(k), shops={}, ruin=i in ruins, weak=bool(fl <= 1 or (fl == 2 and p.area < 75)), area=round(p.area)))
for name, x, z in SHOPS:
    best = None
    for b in B_:
        if b['ruin']: continue
        for k in range(len(b['p'])):
            a, c = A_(b['p'][k]), A_(b['p'][(k + 1) % len(b['p'])]); L = np.hypot(*(c - a))
            if not b['street'][k] or L < 4.2 or str(k) in b['shops']: continue
            s = LineString([a, c]).distance(Point(x, z)) - L * .1
            if best is None or s < best[0]: best = (s, b, k)
    best[1]['shops'][str(best[2])] = name
for b in B_: # a shopkeeper's house seldom has a second shop, but on the high street a plain ground floor would look dead
    for k in range(len(b['p'])):
        a, c = A_(b['p'][k]), A_(b['p'][(k + 1) % len(b['p'])])
        if b['street'][k] and np.hypot(*(c - a)) > 4.2 and LineString([a, c]).distance(line['grande']) < 9 and str(k) not in b['shops'] and rnd(0, 1) < .45: b['shops'][str(k)] = 'FERMÉ'
built = unary_union([Polygon(b['p']) for b in B_])
polys_ = [Polygon(b['p']).buffer(-.05) for b in B_ if not b['ruin']]; tree_ = shapely.STRtree(polys_)
for b in B_: # sides that look on a yard get windows of their own; sides against a neighbour stay blind
    q = b['p']
    for k in range(len(q)):
        a, c = A_(q[k]), A_(q[(k + 1) % len(q)]); d = unit(c - a); m = Point((a + c) / 2 + A_([d[1], -d[0]]) * .7)
        if not b['street'][k] and not any(polys_[i].contains(m) for i in tree_.query(m)): b['street'][k] = 2
print('buildings', len(B_), 'yards', len(yards), 'ruins', sum(b['ruin'] for b in B_), round(time.time() - T0, 1))

# ---------------------------------------------------------------- heights
def ras(g, s, n):
    im = Image.new('L', (n, n), 0); d = ImageDraw.Draw(im)
    for p in polys(g):
        d.polygon([((x + E) / s, (y + E) / s) for x, y in p.exterior.coords], fill=1)
        for h in p.interiors: d.polygon([((x + E) / s, (y + E) / s) for x, y in h.coords], fill=0)
    return np.asarray(im) > 0
G = .1; N = int(2 * E / G); inroad = ras(road, G, N); dk = distance_transform_edt(inroad) * G; dw = distance_transform_edt(~inroad) * G; inlane = ras(lanes, G, N); dl = distance_transform_edt(inlane) * G
dcor = distance_transform_edt(~ras(corridor.union(plaza), G, N)) * G
CROSS = [('grande', 52), ('grande', 87), ('grande', 108), ('grande', 142), ('grande', 168), ('grande', 184), ('mail', 11), ('halle', 11), ('mail', 47), ('halle', 49), ('moulin', 11), ('gare', 11), ('ouest', 104), ('est', 96), ('sud', 52), ('sud', 134), ('nord', 52), ('nord', 134), ('parc', 50), ('pompe', 9)]
crossings = []
for k, t in CROSS:
    l = line[k]; a, b = A_(l.interpolate(t).coords[0]), A_(l.interpolate(t + .5).coords[0]); d = unit(b - a); s = A_([-d[1], d[0]]); w = STREETS[k][1]; crossings.append((a, d, s, w))
drop = np.full((N, N), 9., np.float32); im = Image.new('L', (N, N), 0); dr = ImageDraw.Draw(im)
for a, d, s, w in crossings: dr.polygon([tuple((p + E) / G) for p in (a - d * 1.7 - s * (w + 1.2), a + d * 1.7 - s * (w + 1.2), a + d * 1.7 + s * (w + 1.2), a - d * 1.7 + s * (w + 1.2))], fill=1)
drop = distance_transform_edt(np.asarray(im) == 0) * G
sag = noise((N, N), 70, 11, 3); sag2 = noise((N, N), 24, 12, 2)
def smp(a, x, y): return map_coordinates(a, [(np.asarray(y) + E) / G - .5, (np.asarray(x) + E) / G - .5], order=1, mode='nearest')
def base(x, y): x, y = np.asarray(x, float), np.asarray(y, float); return .55 * np.sin(x / 47 + .6) * np.cos(y / 58) + .35 * np.sin(y / 39 - .8) + .004 * x
def smooth(t): t = np.clip(t, 0, 1); return t * t * (3 - 2 * t)
def dip(x, y): return .035 * smooth((smp(sag, x, y) - .55) * 3.) + .012 * smp(sag2, x, y)
def h_road(x, y): k = smp(dk, x, y); return base(x, y) - .02 + .085 * smooth(k / 3.6) - dip(x, y) * smooth(k / .5)
def h_walk(x, y): k = smp(dw, x, y); return base(x, y) + .02 + .115 * smooth(smp(drop, x, y) / 1.3) * 1. + np.minimum(k, 3.) * .012 - .012 * smp(sag2, x, y) * smooth(k / .6)
def h_plaza(x, y): k = smp(dw, x, y); return h_walk(x, y) - .05 * smooth((k - 3) / 12) - dip(x, y) * .8 * smooth(k / 2)
def h_lane(x, y): return base(x, y) + .15 - (.075 * smooth(smp(dl, x, y) / 2.4) + .01 * smp(sag2, x, y)) * smooth(smp(dcor, x, y) / 2.5)
def h_yard(x, y): return base(x, y) + .15 + .03 * (smp(sag, x, y) - .5)

# ---------------------------------------------------------------- ground meshes
B = Bag(); B.flat('terre', area, lambda x, y: base(x, y) - .22, 6, 0); B.flat('terre', box(-E - 160, -E - 160, E + 160, E + 160).difference(area.buffer(-1)), lambda x, y: base(np.clip(x, -E, E), np.clip(y, -E, E)) - .1, 40, 0); kerb = walk.union(plaza).buffer(0).intersection(road.buffer(.20)); gutter = road.intersection(walk.union(plaza).buffer(.34)).difference(unary_union([Polygon([a - d * 1.7 - s * (w + 1), a + d * 1.7 - s * (w + 1), a + d * 1.7 + s * (w + 1), a - d * 1.7 + s * (w + 1)]) for a, d, s, w in crossings]))
FOUNT = Point(1, 9); fount = FOUNT.buffer(4.6, 24)
free = lambda g: g.difference(built.buffer(-.4))
B.flat('asphalt', road.difference(gutter), h_road, 2.5, 1.2); B.flat('paves', gutter, h_road, 2.5, 1.2); B.flat('granit', kerb, h_walk, 2.5, .8)
B.flat('trottoir', free(walk.difference(kerb)), h_walk, 2.5, 1.2)
ring = FOUNT.buffer(9.2, 32).difference(FOUNT.buffer(7.6, 32)); cross_ = unary_union([LineString([(1, 9), (1, 34)]).buffer(1.5, cap_style='flat'), LineString([(-37, 9), (39, 9)]).buffer(1.1, cap_style='flat'), LineString([(1, 9), (1, -12)]).buffer(1.5, cap_style='flat')]).difference(FOUNT.buffer(9.2, 32))
TREES_SQ = [(x, z) for z in (-7.5, 27.5) for x in (-31, -23, -15, 17, 25, 33)]; pits = unary_union([box(x - .75, z - .75, x + .75, z + .75) for x, z in TREES_SQ])
bands = ring.union(cross_).intersection(plaza).difference(pits)
B.flat('dalle', bands, h_plaza, 2.5, 1.2); B.flat('place', plaza.difference(bands).difference(kerb).difference(pits), h_plaza, 2.5, 1.2); B.flat('terre', pits, lambda x, y: h_plaza(x, y) - .03, 0, .5)
B.flat('ruelle', free(lanes), h_lane, 2.5, 1.)
yardU = unary_union([Polygon(raw[i][0]) for i in yards]); rest = area.difference(unary_union([open_, PARK, PUMP, CHURCH])).difference(built.buffer(-.4))
B.flat('ruelle', rest.intersection(yardU.buffer(.02)), h_yard, 2.5, 1.); B.flat('gravier', rest.difference(yardU.buffer(.02)), h_yard, 5, 2.5)
# churchyard: setts in front and round the church, grass and graves behind it
nave = box(-10.5, 37.5, 10.5, 75.5); yard_c = CHURCH.buffer(-.5).intersection(box(-30, 77.5, 30, 100)); path_c = LineString([(0, 76), (0, 92)]).buffer(1.2).intersection(yard_c)
B.flat('ruelle', CHURCH.difference(yard_c).buffer(.02), h_yard, 2.5, 1.); B.flat('herbe', yard_c.difference(path_c), lambda x, y: h_yard(x, y) + .06, 2.5, 1.); B.flat('gravier', path_c, h_yard, 2.5, 1.)
# park: lawns, sand paths that meet at the bandstand
pc = PARK.centroid; bx0, bz0, bx1, bz1 = PARK.bounds; BAND = (pc.x + 1, pc.y); paths = unary_union([Point(BAND).buffer(7.5, 24), *[LineString([BAND, e]).buffer(1.5) for e in ((bx0, bz0 + 4), (bx1, bz1 - 4), (bx0 + 3, bz1), (bx1 - 5, bz0), (pc.x, bz1), (bx0, pc.y))], PARK.buffer(-3.2).difference(PARK.buffer(-5.4))]).intersection(PARK)
lawn = PARK.difference(paths); B.flat('gravier', paths, h_yard, 2.5, 1.); B.flat('herbe', lawn, lambda x, y: h_yard(x, y) + .07, 2.5, 1.)
for r in (r for p in polys(paths.buffer(-.02)) for r in [p.exterior, *p.interiors]):
    if r.length > 2: B.prism('granit', LineString(r.coords).buffer(.05, cap_style='flat').intersection(PARK), lambda x, y: h_yard(x, y) - .1, lambda x, y: h_yard(x, y) + .095, None, None, 2.5)
# petrol station: a concrete forecourt level with the pavement
B.flat('beton_sol', PUMP, h_yard, 2.5, 1.)
def shell(g, inner, outer):
    """Upright faces of the kerb where the pavement meets the road."""
    for p in polys(g):
        p = orient(p, 1.)
        for r in [p.exterior, *p.interiors]:
            q = r.intersection(road.buffer(.05)); q = linemerge(q) if q.geom_type == 'MultiLineString' else q
            for l in lines(q):
                if l.length > .1: B.wall('granit', shapely.segmentize(l, .8).coords, inner, outer)
shell(walk.union(plaza).buffer(0), lambda x, y: h_road(x, y) - .25, h_walk)
for a, d, s, w in crossings: # zebra crossings, half worn away
    n = int(2 * w / 1.0)
    for i in range(n):
        q = a + s * (-n / 2 + i + .5); B.flat('peinture', Polygon([q - s * .25 - d * 1.35, q + s * .25 - d * 1.35, q + s * .25 + d * 1.35, q - s * .25 + d * 1.35]), lambda x, y: h_road(x, y) + .006, 0, 1.)
def dashes(k, a, b, on, off, side=0., wide=.12):
    t = a
    while t < b: p, q = [A_(line[k].interpolate(v).coords[0]) for v in (t, t + on)]; d = unit(q - p); s = A_([-d[1], d[0]]); p, q = p + s * side, q + s * side; t += on + off; B.flat('peinture', Polygon([p - s * wide / 2, q - s * wide / 2, q + s * wide / 2, p + s * wide / 2]).intersection(road), lambda x, y: h_road(x, y) + .006, 0, 1.)
cross_t = {k: [t for q, t in CROSS if q == k] for k in STREETS}
for k in ('grande', 'ouest', 'est', 'nord', 'sud'):
    t = 6
    while t < line[k].length - 6:
        if min((abs(t + 1.5 - c) for c in cross_t[k]), default=99) > 4 and sum(line[o].distance(line[k].interpolate(t + 1.5)) < 7 for o in STREETS) < 2: dashes(k, t, t + .1, 3, 0)
        t += 8
print('ground', B.save(OUT + 'ground.bin'), round(time.time() - T0, 1))

# ---------------------------------------------------------------- what it is underfoot, and how high
M = int(2 * E / .25); gx, gy = np.meshgrid((np.arange(M) + .5) * .25 - E, (np.arange(M) + .5) * .25 - E); f = lambda fn: fn(gx.ravel(), gy.ravel()).reshape(M, M)
R_ = lambda g: ras(g, .25, M); H = f(h_yard); S = np.full((M, M), 1, np.uint8)
for g, fn, s in ((lanes, h_lane, 1), (plaza, h_plaza, 1), (walk, h_walk, 0), (road, h_road, 0), (lawn.union(yard_c).union(pits), lambda x, y: h_yard(x, y) + .06, 8), (paths.union(path_c), h_yard, 8)):
    m = R_(g); H[m] = f(fn)[m]; S[m] = s
H.astype('<f4').tofile(OUT + 'height.raw')

# ---------------------------------------------------------------- control map
C = 4096; cs = 2 * E / C; up = lambda a, o=1: np.asarray(Image.fromarray(a.astype(np.float32)).resize((C, C), Image.BILINEAR)); K = up(dk); W = up(dw); L_ = up(dl); wall = up(distance_transform_edt(~ras(built.union(nave), G, N)) * G)
n1, n2, n3, n4 = noise((C, C), 180, 21), noise((C, C), 60, 22), noise((C, C), 14, 23, 3), noise((C, C), 420, 24, 3); on = K > 0; lane_ = L_ > 0; sgu = up(sag)
dipn = np.clip((sgu - .52) * 3.2, 0, 1); pud = np.where(on, .85 * np.exp(-K / .42) + .75 * dipn + .30 * (n2 - .5) + .22 * np.clip(n1 - .55, 0, 1) * 3, .62 * dipn + .5 * (n1 - .45) + .25 * (n2 - .5)); pud = np.where(lane_, .70 * smooth((L_ - 1.4) / 1.2) + .5 * (n2 - .45) + .3 * dipn, pud); pud = pud + .10 * (n3 - .5) - .25 * np.exp(-wall / .5)
grass = up(ras(lawn.union(yard_c), .25, M).astype(np.float32)); pud = pud * (1 - .55 * grass)
dirt = .55 * np.exp(-wall / .7) + .6 * np.exp(-K / .5) * on + .35 * np.exp(-W / .3) * ~on + .55 * (n2 - .35) + .35 * (n1 - .4) + .2 * (n3 - .5)
tree_pts = list(TREES_SQ); im = Image.new('L', (C, C), 0); d = ImageDraw.Draw(im)
PARK_TREES = []; tries = 0
while len(PARK_TREES) < 17 and tries < 4000:
    tries += 1; p = Point(rnd(bx0, bx1), rnd(bz0, bz1))
    if lawn.buffer(-1.1).contains(p) and all(p.distance(Point(q)) > 5.6 for q in PARK_TREES): PARK_TREES.append((round(p.x, 2), round(p.y, 2)))
for x, z in tree_pts + PARK_TREES + [(-8, 84), (9, 86), (-60, 18), (-72, 24), (66, 14), (58, -35), (-20, -38), (20, -78)]: d.ellipse([(x - 6 + E) / cs, (z - 6 + E) / cs, (x + 6 + E) / cs, (z + 6 + E) / cs], fill=255)
trees_ = np.asarray(im.filter(ImageFilter.GaussianBlur(45))).astype(np.float32) / 255
leaf = (.35 + trees_ * 1.1) * (.75 * np.exp(-K / .55) * on + .55 * np.exp(-wall / .8) + .55 * trees_ + .1) + .75 * (n3 - .5) + .5 * (n2 - .5)
tone = Image.new('L', (C, C), 128); d = ImageDraw.Draw(tone); px = lambda p: ((p[0] + E) / cs, (p[1] + E) / cs)
def strip(pts, w, v): d.line([px(p) for p in pts], fill=int(v), width=max(1, int(w / cs)), joint='curve')
for k in STREETS: # trenches dug and filled again, square repairs
    l = line[k]
    for _ in range(int(l.length / 26)): t = rnd(4, l.length - 12); ln = rnd(3, 16); o = rnd(-.75, .75) * STREETS[k][1]; strip(l.parallel_offset(abs(o), 'left' if o > 0 else 'right').segmentize(2).coords if 0 else [A_(l.interpolate(t + j).coords[0]) + A_([0, 0]) for j in np.arange(0, ln, 1.)], rnd(.5, 1.6), rnd(84, 112) if rnd(0, 1) < .7 else rnd(140, 160))
    for _ in range(int(l.length / 20)):
        c = A_(l.interpolate(rnd(4, l.length - 4)).coords[0]) + RNG.uniform(-3, 3, 2); a = rnd(0, 3); u = A_([math.cos(a), math.sin(a)]); v = A_([-u[1], u[0]]); w, h = rnd(.4, 1.4), rnd(.4, 2.2); d.polygon([px(c + u * w * i + v * h * j) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))], fill=int(rnd(82, 118)))
tone = tone.filter(ImageFilter.GaussianBlur(.8)); tyre = Image.new('L', (C, C), 0); d = ImageDraw.Draw(tyre)
SKIDS = [((-30, -13), (1, -.1), 16, .05), ((58, -13), (1, .1), 14, -.07), ((-6, -18), (-1, .2), 12, .1), ((38, -40), (0, 1), 15, .06), ((95, -30), (0, -1), 13, -.08), ((-70, -96), (1, 0), 15, .05), ((20, -97), (-1, 0), 14, .06), ((-98, 20), (0, 1), 12, .08), ((44, 60), (0, -1), 12, .1), ((76, -13), (-1, 0), 16, .04), ((-37, -70), (0, 1), 12, -.09), ((60, 92), (1, 0), 14, .07), ((62, -72), (1, .4), 12, .12)]
for p, h, n, bend in SKIDS:
    h = unit(h); a = math.atan2(h[1], h[0]); p = A_(p, float); path = []
    for i in range(int(n / .4)): path.append((p.copy(), a)); a += bend * .4; p = p + A_([math.cos(a), math.sin(a)]) * .4
    for off in (-.74, .74): d.line([px(q + A_([-math.sin(b), math.cos(b)]) * off) for q, b in path], fill=150, width=3)
for k in STREETS: # where wheels run the road is polished darker
    for off in (.45, .72, -.45, -.72):
        o = off * STREETS[k][1] * 1.35; g = line[k].parallel_offset(abs(o), 'left' if o > 0 else 'right')
        for l in lines(g): d.line([px(q) for q in l.segmentize(2).coords], fill=26, width=int(.5 / cs))
for _ in range(260): x, z = rnd(-105, 105), rnd(-105, 105); r = rnd(.1, .5); d.ellipse([*px((x - r, z - r)), *px((x + r * rnd(.6, 1), z + r))], fill=int(rnd(40, 110)))
tyre = np.asarray(tyre.filter(ImageFilter.GaussianBlur(1.6))).astype(np.float32) / 255
ton = np.asarray(tone).astype(np.float32) / 255 + .16 * (n1 - .5) + .10 * (n4 - .5); ton = ton - tyre * .42 * (.55 + .8 * n3) * (on | (pud > -9))
img = np.dstack([np.clip(pud, 0, 1), np.clip(dirt, 0, 1), np.clip(leaf * .8, 0, 1), np.clip(ton, 0, 1)])
Image.fromarray((img[::-1] * 255).astype(np.uint8), 'RGBA').save(RES + 'ground_ctl.png', compress_level=4); print('control', [round(float(img[..., i].mean()), 3) for i in range(4)], round(time.time() - T0, 1))

deep = np.asarray(Image.fromarray(np.clip(pud, 0, 1).astype(np.float32)).resize((M, M), Image.BILINEAR)); S[(deep > .62) & (S < 2)] = 7; S.tofile(OUT + 'surface.raw')

# ---------------------------------------------------------------- placing things
props, lamps, cars, walls, ends, gates, caches = [], [], [], [], [], [], []
hh = lambda x, z: float(map_coordinates(H, [[(z + E) / .25 - .5], [(x + E) / .25 - .5]], order=1)[0])
def yaw_front(f): return math.degrees(math.atan2(-f[0], -f[1]))     # turns a front that faces -z towards f
def yaw_nose(h): return math.degrees(math.atan2(-h[1], h[0]))       # turns a nose at +x towards h
def put(name, x, z, yaw=0, s=1., y=0.): props.append([name, round(x, 3), round(hh(x, z) + y, 3), round(z, 3), round(yaw, 1), round(s, 3)])
def beside(k, t, off):
    """Point at distance t along a street, `off` to its left (+) or right (-), and the street's direction."""
    l = line[k]; t = min(max(t, .1), l.length - .1); a, b = A_(l.interpolate(t - .1).coords[0]), A_(l.interpolate(t + .1).coords[0]); d = unit(b - a); s = A_([-d[1], d[0]]); return (a + b) / 2 + s * off, d, s
clear_ = road.buffer(-.1).union(lanes)
def corner_free(k, t, r=8): p = line[k].interpolate(t); return all(line[o].distance(p) > r for o in {**STREETS, **LANES} if o != k)
for k, (_, w, sw) in STREETS.items(): # lamps every 24 m, changing sides
    t, side = 9., 1
    while t < line[k].length - 5:
        if corner_free(k, t, 6.5):
            p, d, s = beside(k, t, side * (w + .55))
            if max(abs(p)) < 126 and not (abs(p[0]) < 36 and -13.5 < p[1] < -8): lamps.append(['lampadaire', round(p[0], 2), round(p[1], 2), round(yaw_front(-s * side), 1)]); side = -side
            t += 19
        else: t += 3
for t in (114, 132, 150, 164): p, d, s_ = beside('grande', t, -4.75); lamps.append(['lampadaire', round(p[0], 2), round(p[1], 2), round(yaw_front(s_), 1)])
for x, z in ((-20, 0), (22, 0), (-20, 20), (22, 20), (-9, -4.5), (11.5, -5), (-8.5, 24.5), (11, 24), (-33.5, 11), (35, 9)): lamps.append(['lanterne', x, z, 0])
for k, (_, w) in LANES.items(): # wall lanterns
    t, side = 7., 1
    while t < line[k].length - 5:
        p, d, s = beside(k, t, side * (w + 3))
        if built.buffer(.3).contains(Point(p)): q, _, _ = beside(k, t, side * w); lamps.append(['console', round(q[0], 2), round(q[1], 2), round(yaw_front(-s * side), 1)])
        side = -side; t += 13
for p in PARK_TREES: put('tree', *p, rnd(0, 360), rnd(.8, 1.1))
for x, z in ((BAND[0] - 9, BAND[1] + 3), (BAND[0] + 9, BAND[1] - 3), (BAND[0] + 2, BAND[1] + 9.5)): lamps.append(['lanterne', round(x, 1), round(z, 1), 0])
for p in TREES_SQ: put('pollard', *p, rnd(0, 360), rnd(.9, 1.05)); put('grille', *p)
put('fontaine', 1, 9); put('eglise', 0, 37.5); put('kiosque_musique', *BAND)

# ---- cars: parked along the kerb, left in the road, burnt
taken = [Point(l[1], l[2]).buffer(1.1) for l in lamps]; keep_clear = unary_union([Polygon([a - d * 2.6 - s * 9, a + d * 2.6 - s * 9, a + d * 2.6 + s * 9, a - d * 2.6 + s * 9]) for a, d, s, w in crossings])
def footprint(x, z, h, L=4.6, W=1.9): h = unit(h); s = A_([-h[1], h[0]]); c = A_([x, z]); return Polygon([c + h * L / 2 + s * W / 2, c + h * L / 2 - s * W / 2, c - h * L / 2 - s * W / 2, c - h * L / 2 + s * W / 2])
def car(model, x, z, h, state='parked', force=False):
    f = footprint(x, z, h, 5.0 if model == 'fourgon' else 4.5)
    if not force and (any(f.intersects(t) for t in taken) or f.intersects(built)): return False
    taken.append(f.buffer(.35)); cars.append([model, round(float(x), 2), round(float(z), 2), round(yaw_nose(unit(h)), 1), state]); return True
car('berline', -54, -12.4, (1, .22), 'fire', True); car('citadine', -49.6, -16.4, (-.6, 1), 'wreck', True); car('fourgon', 22, -14.6, (1, -.35), 'open', True); car('citadine', 31, 27.5, (.5, 1), 'wreck', True); car('berline', 47, -33, (.12, 1), 'open', True); car('fourgon', 53, -15.6, (1, .1), 'parked', True)
car('citadine', 95.5, 26, (.25, -1), 'fire', True); car('berline', -99, 58, (.1, 1), 'open', True); car('citadine', -14, -95, (-1, .3), 'wreck', True); car('berline', 64.3, -70.4, (0, 1), 'open', True); car('fourgon', 76.7, -72.6, (0, -1), 'parked', True); car('citadine', 60, 92.6, (1, .5), 'open', True); car('citadine', -37, 74, (.2, 1), 'fire', True); car('berline', -70, -54.4, (1, -.2), 'wreck', True); car('citadine', 86, -88, (1, .9), 'wreck', True)
for k, share in (('sud', .62), ('ouest', .34), ('est', .34), ('nord', .40), ('moulin', .42), ('gare', .38), ('parc', .5), ('mail', .3), ('halle', .26), ('pompe', .25), ('grande', .16)):
    w = STREETS[k][1]
    for side in (1, -1):
        t = 8 + rnd(0, 4)
        while t < line[k].length - 8:
            p, d, s_ = beside(k, t, side * (w - 1.02))
            if rnd(0, 1) < share and max(abs(p)) < 104 and not footprint(*p, d, 5.4).intersects(keep_clear) and all(line[o].distance(Point(p)) > STREETS[o][1] + 3.6 for o in STREETS if o != k): h = d * (1 if side < 0 else -1); q = rnd(0, 1); car(['citadine', 'citadine', 'berline', 'fourgon'][RNG.randint(4)], *(p + s_ * rnd(-.12, .12)), h + s_ * rnd(-.05, .05), 'wreck' if q < .08 else 'parked')
            t += rnd(5.6, 8.4)
def free_at(x, z, r=.5): p = Point(x, z).buffer(r); return not p.intersects(built) and not any(p.intersects(t) for t in taken)
def item(name, x, z, yaw=None, s=1., y=0., r=.5, force=False):
    if not force and not free_at(x, z, r): return False
    taken.append(Point(x, z).buffer(r)); put(name, x, z, rnd(0, 360) if yaw is None else yaw, s, y); return True

# ---- the market square: stalls left standing, benches round the fountain
for x, z, y in ((-29, 3, 90), (-29, 8, 90), (-29, 13.4, 96), (-22.5, 4.5, -90), (-22.5, 9.6, -84), (-16, 14.5, 90), (-16.4, 20, 84), (24.5, 12.5, 90), (24.2, 18, 95), (31, 8.5, -90), (31, 16.5, -88)): item('etal%d' % (abs(int(x * 3 + z)) % 4), x, z, y, 1, 0, 1.4)
for x, z in ((-27, 5.6), (-24, 12), (-19, 17), (-14, 18), (26.6, 15), (29, 12), (-31, 10.5), (28.6, 20)):
    for n in RNG.choice(['plastic_crate_01', 'plastic_crate_02', 'wooden_crate_01', 'wooden_crate_02', 'cardboard_box_01', 'plastic_crate_03'], 4): item(str(n), x + rnd(-1.3, 1.3), z + rnd(-1.3, 1.3), None, rnd(.9, 1.1), 0, .32)
for a in range(0, 360, 60): c, s_ = math.cos(math.radians(a + 30)), math.sin(math.radians(a + 30)); item('banc', 1 + 8.4 * c, 9 + 8.4 * s_, yaw_front((c, s_)), 1, 0, 1)
item('morris', 33, -8.6, 0, 1, 0, .9); item('morris', -33, 30, 0, 1, 0, .9); item('kiosque', -29.5, -8.2, 0, 1, 0, 2.2); item('abribus', 14, -11.7, 180, 1, 0, 2.1); item('gothic_statue', -11, 31.6, 0, 1.2, 0, .7)
for x, z in ((-12.4, -8.6), (9.6, -8.8), (-34.6, 16), (36.8, 20), (12, 31)): item('corbeille', x, z)
for t in np.arange(100, 172, 1.55):
    p, d, s_ = beside('grande', t, 4.62)
    if min(abs(p[0] - c) for c in (-14, 1, 13.6)) > 2.4 and plaza.union(walk).buffer(-.2).contains(Point(p)) and not Point(p).within(keep_clear): item('potelet', p[0], p[1], 0, 1, 0, .12)
for x, z, y in ((9, -4, 20), (-7, -2, 100), (12.5, 22, 60)): item('barriere_metal', x, z, y, 1, 0, 1)
item('old_military_crate', 7, 25.5, 20, 1, 0, .7); item('wooden_military_crate', 8.6, 26.1, 75, 1, 0, .7); item('sacs_sable', 9, 28.4, 180, 1, 0, 1.6); item('sacs_sable', -9, 28.4, 180, 1, 0, 1.6); item('brasero', 5.4, 29.5, 0); item('tente', 12.4, 34.0 - .4, 0, 1, 0, 0, True) if False else None

# ---- the summer fair was never taken down: garlands across the Grande Rue and from lamp to lamp round the square
def garland(a, b, y):
    a, b = A_(a, float), A_(b, float); d = b - a; L = np.hypot(*d); m = (a + b) / 2; put('guirlande', m[0], m[1], math.degrees(math.atan2(-d[1], d[0])), L / 12, y)
for t in (46, 72, 100, 126, 146, 162, 206):
    p, d, s_ = beside('grande', t, 0); w = 7.3
    if built.distance(Point(p + s_ * w)) < 1.2 and built.distance(Point(p - s_ * w)) < 1.2: garland(p + s_ * w, p - s_ * w, 5.6)
SQ = [(-20, 0), (-9, -4.5), (11.5, -5), (22, 0), (35, 9), (22, 20), (11, 24), (-8.5, 24.5), (-20, 20), (-33.5, 11)]
for i in range(10):
    if i not in (1, 6): garland(SQ[i], SQ[(i + 1) % 10], 3.75)

# ---- the army checkpoint on the Grande Rue
for x, z, y in ((61, -16.6, 90), (61, -14.4, 88), (61.2, -12.3, 93), (68, -12.0, 90), (68.1, -9.8, 86), (67.9, -7.6, 91), (75.4, -17.4, 90), (75.3, -15.2, 92)): item('concrete_road_barrier', x, z, y, 1, 0, .9)
for x, z, y in ((57.4, -9.2, 80), (57.2, -12.4, 95), (89.2, -15.0, 85)): item('chevaux', x, z, y, 1, 0, 1.2)
for x, z, y in ((63.4, -8.0, -90), (72.4, -18.0, -90), (87.2, -9.4, 90)): item('sacs_sable_coin', x, z, y, 1, 0, 1.8)
for x, z, y in ((58.6, -6.6, 90), (73.8, -19.2, 60), (90.4, -18.6, -70), (81.5, -6.4, 0)): item('projecteur_mat', x, z, y + 0, 1, 0, .8)
item('tente', 80.8, -16.6, 90, 1, 0, 3.0, True); item('tente', 74.6, -8.3, -90, 1, 0, 2.9, True); item('camion', 86.2, -21.2, 4, 1, 0, 2.2) ; item('panneau_halte', 56.8, -17.6, 90); item('panneau_controle', 56.6, -7.4, 90); item('panneau_zone', 51.6, -10.2, 90); item('brasero', 70.6, -15.4); item('portable_generator', 77.6, -11.4, 30, 1, 0, .6)
for n, x, z in (('metal_jerrycan', 78.6, -12.0), ('metal_jerrycan', 78.9, -11.5), ('wooden_military_crate', 71.4, -10.6), ('old_military_crate', 71.6, -9.2), ('old_military_crate', 84.6, -13.6), ('medical_box', 79.6, -12.9), ('Barrel_01', 65.4, -17.6), ('Barrel_01', 66.0, -18.2), ('Barrel_02', 88.6, -11.8), ('lit_camp', 82.2, -12.8), ('lit_camp', 84.6, -11.6), ('hand_truck', 72.6, -11.8), ('wheelchair_01', 86.2, -12.4)): item(n, x, z, None, 1, 0, .4)
for x, z, y in ((54.4, -16.2, 90), (54.3, -13.8, 90), (90.8, -11.2, 80), (90.9, -8.9, 95)): item('barriere_metal', x, z, y, 1, 0, 1)
put('ruban', 52.6, -8.6, 80); put('ruban', 91.6, -14.8, 90); put('gyro', 86.2, -21.2, 0, 1, 3.4)

# ---- petrol station
item('auvent', 70.5, -71.2, 0, 1, 0, 0, True); [item('pompe', x, z, 90, 1, .2, .5, True) for x in (67.1, 73.9) for z in (-72.9, -69.5)]; item('garage', 71, -82.4, 180, 1, 0, 0, True); item('panneau_prix', 53.4, -61.4, -60, 1, 0, .8); taken.append(sbox_ := box(62.2, -92, 79.8, -81.8))
for n, x, z in (('Barrel_01', 60.6, -88), ('Barrel_01', 60.1, -87.2), ('Barrel_02', 61.2, -86.9), ('small_lpg_tank', 81.4, -84.2), ('small_lpg_tank', 81.9, -84.6), ('propane_tank', 82.6, -84.1), ('old_tyre', 82.2, -87.4), ('old_tyre', 82.9, -86.9), ('metal_trash_can', 61.4, -80.4), ('power_box_01', 81, -89.2), ('old_military_compressor', 77.4, -80.2), ('metal_toolbox', 72.8, -81), ('hand_truck', 65, -78.4), ('metal_jerrycan', 69.4, -79.2), ('plastic_crate_01', 64.6, -80.6), ('corbeille', 63.6, -72.2), ('trashbag', 61.8, -81.6), ('trashbag', 62.3, -82.2)): item(n, x, z, None, 1, 0, .35)
for x, z, y in ((56.4, -92.2, 0), (89, -62.5, 90), (57.5, -62.4, 10)): item('concrete_road_barrier_02', x, z, y, 1, 0, .9)

# ---- the park: benches, railings, a camp that did not last
for p in polys(PARK.buffer(-.25)):
    c = A_(shapely.segmentize(p.exterior, 1.5).coords) if False else A_([p.exterior.interpolate(t).coords[0] for t in np.arange(0, p.exterior.length, 1.5)])
    for a, b in zip(c, np.roll(c, -1, 0)):
        m = (a + b) / 2; d = b - a
        if np.hypot(*d) > .8 and not paths.buffer(.5).contains(Point(m)): put('cloture', m[0], m[1], math.degrees(math.atan2(-d[1], d[0])), np.hypot(*d) / 1.5)
for a in (20, 80, 140, 200, 260, 320): c, s_ = math.cos(math.radians(a)), math.sin(math.radians(a)); item('banc', BAND[0] + 8.1 * c, BAND[1] + 8.1 * s_, yaw_front((c, s_)), 1, 0, 1.1)
item('tente', BAND[0] - 14.5, BAND[1] + 5.4, 120, 1, 0, 2.6); item('tente', BAND[0] + 13.5, BAND[1] + 7.6, 250, 1, 0, 2.6); item('brasero', BAND[0] - 10.4, BAND[1] + 1.4); item('brasero', BAND[0] + 9.8, BAND[1] + 4.0)
for _ in range(150):
    x, z = rnd(bx0, bx1), rnd(bz0, bz1)
    if lawn.buffer(-.5).contains(Point(x, z)): item(['shrub_01', 'shrub_02', 'shrub_04', 'nettle_plant', 'dry_branches_medium_01', 'weed_plant_02', 'stone_01'][RNG.randint(7)], x, z, None, rnd(.7, 1.25), 0, .5)
for n, dx, dz in (('vintage_suitcase', -12, 2.6), ('plastic_monobloc_chair_01', -9, 3), ('lit_camp', -11.6, 6.8), ('trashbag', 10.6, 6), ('cardboard_box_01', 11.4, 4.6), ('wooden_crate_01', 8.6, 6.2), ('Barrel_02', 12.2, 2.4), ('medical_box', -13, .6)): item(n, BAND[0] + dx, BAND[1] + dz, None, 1, 0, .35)

# ---- churchyard
for i in range(6):
    for j in range(3):
        x, z = -11.5 + i * 4.3 + (1.2 if i > 2 else 0), 80.5 + j * 3.7
        if yard_c.buffer(-1).contains(Point(x, z)) and rnd(0, 1) < .85 and abs(x) > 1.8: put('tombe' if rnd(0, 1) < .75 else 'croix_pierre', x, z, 180 + rnd(-7, 7), rnd(.85, 1.1))
put('young', -9.5, 88, 20, 1.); put('young', 10, 83.5, 80, 1.1)
for _ in range(26):
    x, z = rnd(-14, 14), rnd(78, 93)
    if yard_c.buffer(-.6).contains(Point(x, z)): put(['nettle_plant', 'shrub_02', 'weed_plant_02'][RNG.randint(3)], x, z, rnd(0, 360), rnd(.7, 1.2))

# ---- what gathers along the walls
WALLSIDE = ['trashbag'] * 9 + ['metal_trash_can'] * 3 + ['cardboard_box_01'] * 5 + ['utility_box_01'] * 2 + ['utility_box_02'] * 2 + ['potted_plant_01', 'potted_plant_02', 'planter_box_01', 'planter_box_02', 'wooden_crate_01', 'wooden_crate_02', 'plastic_crate_01', 'plastic_crate_03', 'vintage_suitcase', 'old_tyre', 'plastic_monobloc_chair_01', 'cement_bag', 'wooden_ladder', 'hand_truck', 'Barrel_02', 'small_lpg_tank', 'power_box_01', 'nettle_plant', 'weed_plant_02', 'standing_chalkboard_01', 'television_02', 'industrial_pastic_container']
door_free = [Point(0, 0)]
for k, v in {**STREETS, **LANES}.items():
    off = v[1] + (v[2] if len(v) > 2 else 0) - .55
    for side in (1, -1):
        t = rnd(3, 8)
        while t < line[k].length - 3:
            p, d, s_ = beside(k, t, side * (off if k in STREETS else v[1] - .55)); n = str(RNG.choice(WALLSIDE)); m = 1 + RNG.randint(4) if n in ('trashbag', 'cardboard_box_01', 'wooden_crate_01') else 1
            if max(abs(p)) < 110 and built.distance(Point(p)) < 1.0:
                for j in range(m): item(n, *(p + d * (j * .62 + rnd(-.1, .1)) - s_ * side * rnd(0, .28)), math.degrees(math.atan2(-d[1], d[0])) + (rnd(-20, 20) if n in ('cardboard_box_01', 'trashbag') else 0) + (180 if side < 0 else 0), rnd(.9, 1.1), 0, .33)
            t += rnd(4.5, 11)
for k, t, side in (('grande', 58, 1), ('grande', 118, -1), ('ouest', 60, 1), ('nord', 88, -1), ('est', 70, -1), ('sud', 70, 1), ('moulin', 30, 1), ('gare', 62, -1), ('mail', 82, 1), ('halle', 80, -1)):
    p, d, s_ = beside(k, t, side * (STREETS[k][1] + .5)); item(['panneau_stop', 'panneau_sens', 'panneau_p', 'panneau_dir', 'panneau_attention'][RNG.randint(5)], *p, yaw_front(-d * side))
for k, t, o, y in (('mail', 30, 1.2, 80), ('halle', 28, -1.4, 95), ('sud', 88, .4, 10), ('ouest', 78, -.8, 70), ('nord', 66, 1., 20), ('est', 118, .6, 100), ('pompe', 30, -.7, 15), ('parc', 28, .8, 170)): p, d, s_ = beside(k, t, o); item('barricade', *p, y, 1, 0, 1.2)
for k, t in (('ouest', 98), ('est', 60), ('nord', 110), ('sud', 44), ('moulin', 52), ('gare', 40), ('mail', 58), ('halle', 66)): p, d, s_ = beside(k, t, rnd(-1.5, 1.5)); put('water_manhole_cover', *p, rnd(0, 360), 1, -.030)
for k in STREETS:
    for t in np.arange(6, line[k].length - 4, 17.): p, d, s_ = beside(k, t, rnd(-.9, .9)); put('water_manhole_cover', *p, rnd(0, 360), 1, -.032) if max(abs(p)) < 112 else None
for x, z in ((-62, 44.6), (74, 33.4), (-19.6, 74), (-4.6, -34)): item('brasero', x, z)

# ---- beyond the last houses: gardens and a line of trees, so that a fallen house does not open on nothing
for i in range(96):
    a = i / 96 * 4; s_ = a % 1 * 2 - 1; r = 131 + rnd(-3.5, 9); x, z = [(s_ * r, r), (r, -s_ * r), (-s_ * r, -r), (-r, s_ * r)][int(a)]; x, z = x + rnd(-2, 2), z + rnd(-2, 2)
    if built.distance(Point(x, z)) > 2.5 and corridor.distance(Point(x, z)) > 3 and min(abs(x), abs(z)) < 134: put('young' if rnd(0, 1) < .8 else 'pollard', x, z, rnd(0, 360), rnd(1.0, 1.5))
# ---- the four ways out are shut
def shut(x, z, d, across):
    d = unit(d); s_ = A_([-d[1], d[0]]); y = math.degrees(math.atan2(-s_[1], s_[0])); c = A_([x, z]); ends.append([round(float((c + d * 3.2)[0]), 2), round(float((c + d * 3.2)[1]), 2), round(math.degrees(math.atan2(d[0], d[1])), 1), 24])
    if across == 'bus': item('bus', *(c + d * 1.), y + 8, 1, 0, 0, True); item('concrete_road_barrier', *(c - d * 2 + s_ * 5.6), y, 1, 0, 0, True); item('concrete_road_barrier', *(c - d * 2 - s_ * 5.6), y, 1, 0, 0, True)
    if across == 'box': item('conteneur', *(c + d * 1.2 - s_ * 3.2), y, 1, 0, 0, True); item('conteneur', *(c + d * 1.2 + s_ * 3.1), y - 3, 1, 0, 0, True); item('conteneur', *(c + d * 1.3 + s_ * .4), y + 5, 1, 2.6, 0, True)
    if across == 'truck': item('camion', *(c + d * .8), y - 10, 1, 0, 0, True); item('palissade', *(c - d * .6 + s_ * 4.4), y, 1, 0, 0, True)
    if across == 'fence': [item('palissade', *(c + s_ * o), y + rnd(-3, 3), 1, 0, 0, True) for o in (-3.9, .1, 4.1)]
    for o in (-3.4, 0, 3.4): item('chevaux', *(c - d * 2.6 + s_ * o), y + rnd(-8, 8), 1, 0, 0, True)
    lamps.append(['lampadaire', round(float((c - d * 7 + s_ * 5.2)[0]), 2), round(float((c - d * 7 + s_ * 5.2)[1]), 2), round(yaw_front(-s_), 1)]); item('panneau_barree', *(c - d * 4 + s_ * 2.6), yaw_front(-d), 1, 0, 0, True); item('panneau_zone', *(c - d * 3.8 - s_ * 3.4), yaw_front(-d), 1, 0, 0, True); put('ruban', *(c - d * 3.6 + s_ * .4), y)
    gates.append([round(float((c - d * 5.2 + s_ * 4.9)[0]), 2), round(float((c - d * 5.2 + s_ * 4.9)[1]), 2)])
shut(-113, -19.2, (-1, -.08), 'bus'); shut(113, -15, (1, -.12), 'box'); shut(-41, 113, (-.05, 1), 'fence'); shut(42.7, -113, (.03, -1), 'truck')

# ---- walls between houses, round yards and round the churchyard
inner = rest.difference(yardU.buffer(.05)).difference(built.buffer(.03, join_style='mitre')).buffer(-.02).buffer(.02)
def wall_line(g, h):
    for l in lines(linemerge(g) if g.geom_type == 'MultiLineString' else g):
        l = l.simplify(.12)
        if l.length > .5: walls.append(dict(p=[[round(x, 2), round(y, 2)] for x, y in l.coords], h=h))
for p in polys(inner): wall_line(p.boundary.intersection(open_.union(PARK).union(PUMP).union(CHURCH).buffer(.12)), 2.5)
for i in yards:
    P_ = Polygon(raw[i][0]); wall_line(P_.boundary.difference(open_.buffer(.35)).difference(built.buffer(.22)), 3.1); c = P_.centroid; e = min(((A_(raw[i][0][k]) + raw[i][0][(k + 1) % len(raw[i][0])]) / 2 for k in range(len(raw[i][0])) if raw[i][1][k]), key=lambda m: c.distance(Point(m)), default=A_([c.x, c.y])); back = unit(A_([c.x, c.y]) - e); g = A_([c.x, c.y]) + back * .8; way = LineString([e, g]); gates.append([round(float(g[0]), 2), round(float(g[1]), 2)])
    for n in ('trashbag', 'trashbag', 'industrial_pastic_container', 'old_tyre', 'wooden_crate_01', 'metal_trash_can'): q_ = (c.x + rnd(-3.4, 3.4), c.y + rnd(-3.4, 3.4)); way.distance(Point(q_)) > 1.7 and P_.buffer(-.7).contains(Point(q_)) and item(n, *q_, None, 1, 0, .4)
wall_line(yard_c.boundary.difference(path_c.buffer(.8)).difference(box(-3, 60, 3, 79)), .85)
for x, z in ((-28, 24), (14, 4), (8.4, 26.8), (66, -10), (84, -13.5), (70.5, -78.6), (-66, -70), (-76, -84), (0, 88), (-70, 41.6), (70, 34), (-2.4, -46), (-96, -30), (94, 60), (-60, 93), (20, -93), (40, -60), (-38, -40)): caches.append([x, z])
papers, blood = [], []
for _ in range(1500):
    x, z = rnd(-108, 108), rnd(-104, 104); i, j = int((z + E) / cs), int((x + E) / cs); p = Point(x, z)
    if open_.contains(p) and not built.contains(p) and leaf[i, j] + (.5 if K[i, j] < .8 and K[i, j] > 0 else 0) + rnd(0, 1) > 1.05: papers.append([round(x, 2), round(z, 2)])
for x, z in ((66, -14), (78, -13.2), (59, -10.5), (-6, 26), (7, 29), (-49, -13), (-20, -19.5), (31, 4), (-66, -72), (-78, -80), (70, -70), (62, -83), (-98, 20), (95, 44), (10, -95), (-60, 42.5), (-2, -40), (20, 60), (-38, 60), (40, -70)):
    r = rnd(.8, 1.5); blood.append([x, z, r]); a = rnd(0, 6.28)
    for k in range(RNG.randint(0, 6)): blood.append([round(x + math.cos(a) * (r + k * .8), 2), round(z + math.sin(a) * (r + k * .8), 2), round(.55 - k * .05, 2)])
probes = [[0, 8, 84, 52], [-68, -16, 62, 22], [66, -13, 62, 24], [-20, -16, 40, 14], [0, 66, 50, 62], [-72, 66, 66, 70], [72, 62, 66, 70], [-66, -76, 66, 50], [68, -76, 66, 50], [0, -60, 84, 84], [0, 96, 220, 20], [0, -96, 220, 20], [-98, 20, 20, 220], [95, 20, 20, 220]]
json.dump(dict(size=E, buildings=B_, props=props, lamps=lamps, cars=cars, walls=walls, ends=ends, gates=gates, caches=caches, start=[[1, -4]], probes=probes, papers=papers, blood=blood, yards=[],
               streets={k: dict(p=[list(map(float, q)) for q in line[k].coords], w=(STREETS.get(k) or LANES[k])[1]) for k in line}), open(OUT + 'plan.json', 'w'), separators=(',', ':'))

# ---------------------------------------------------------------- a picture of the plan
im = Image.new('RGB', (1350, 1350), (40, 42, 40)); d = ImageDraw.Draw(im); q = lambda c: [((x + E) * 5, (E - y) * 5) for x, y in c]
for g, c in ((rest, (74, 74, 66)), (walk, (120, 120, 118)), (plaza, (140, 132, 120)), (lanes, (110, 100, 92)), (road, (66, 68, 74)), (PARK, (60, 92, 52)), (paths, (150, 140, 110)), (PUMP, (100, 100, 104)), (CHURCH, (110, 100, 92)), (yard_c, (60, 92, 52)), (nave, (200, 180, 150)), (fount, (70, 120, 160))):
    for p in polys(g): d.polygon(q(p.exterior.coords), fill=c); [d.polygon(q(h.coords), fill=(40, 42, 40)) for h in p.interiors if g is not rest]
COL = dict(pierre=(205, 195, 170), enduit=(196, 160, 130), moellon=(150, 135, 115), brique=(160, 84, 66))
for b in B_:
    d.polygon(q(b['p']), fill=(30, 20, 20) if b['ruin'] else COL[b['style']], outline=(20, 20, 20)); c = Polygon(b['p']).centroid; d.text(q([(c.x - 1, c.y + 1)])[0], str(b['floors']), fill=(0, 0, 0))
    for k, n in b['shops'].items(): a, e = b['p'][int(k)], b['p'][(int(k) + 1) % len(b['p'])]; d.line(q([a, e]), fill=(255, 80, 40), width=4); d.text(q([((a[0] + e[0]) / 2, (a[1] + e[1]) / 2)])[0], n[:9], fill=(255, 255, 0))
for l in lamps: x, y = q([(l[1], l[2])])[0]; d.ellipse([x - 4, y - 4, x + 4, y + 4], fill=(255, 190, 80))
for p in props: x, y = q([(p[1], p[3])])[0]; d.ellipse([x - 5, y - 5, x + 5, y + 5], outline=(90, 255, 90))
for i in yards: d.polygon(q(raw[i][0]), outline=(255, 0, 255))
for c in cars: d.polygon(q(footprint(c[1], c[2], (math.cos(math.radians(c[3])), -math.sin(math.radians(c[3])))).exterior.coords), fill=dict(parked=(120, 170, 220), wreck=(90, 50, 30), fire=(255, 90, 20), open=(240, 240, 160))[c[4]])
for w in walls: d.line(q(w['p']), fill=(255, 60, 60), width=3)
for g in gates: x, y = q([g])[0]; d.rectangle([x - 5, y - 5, x + 5, y + 5], fill=(255, 0, 255))
im.save('/tmp/zbw_plan.jpg', quality=88); print('plan', len(props), 'props', len(lamps), 'lamps', len(cars), 'cars', len(walls), 'walls', len(gates), 'gates', round(time.time() - T0, 1))

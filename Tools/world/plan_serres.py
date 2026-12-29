#!/usr/bin/env python3
"""Les Serres: the municipal garden, its glasshouses and the working quarter behind them.
Writes Assets/StreamingAssets/Town/les-serres/{ground.bin, solid.bin, plan.json, height.raw, surface.raw, ctl.png}. Run with Tools/.venv/bin/python.
2D points are (x, z), north is up. South: the tram avenue. Then the great lawns with the basin, the palm house across the middle, the nurseries and the gardeners' lane in the north.
The port's plan lends its small helpers: they are read from plan_port.py, piece by piece."""
import os
HERE = os.path.dirname(os.path.abspath(__file__)); PORT = open(os.path.join(HERE, 'plan_port.py')).read()
def lend(a, b): return PORT[PORT.index(a):PORT.index(b)]
exec(lend('import json', '# ---------------------------------------------------------------- land and water').replace('import kit_port as KP', 'import kit_serres as KP').replace('port-des-cendres', 'les-serres').replace('RandomState(1944)', 'RandomState(1871)'))
area = box(-E, -E, E, E)
# ---------------------------------------------------------------- where things are
def rbox(x0, z0, x1, z1, r): return box(x0 + r, z0 + r, x1 - r, z1 - r).buffer(r, 12)
AVENUE = box(-100, -99, 100, -82); LOOP = rbox(-83, -76, 83, 90, 14).difference(rbox(-77, -70, 77, 84, 9)); AXIS = box(-3.2, -84, 3.2, 20); BASIN = Point(0, -22).buffer(8.6, 32); ROUND = Point(0, -22).buffer(13, 32)
PALM = [box(-11, 22, 11, 44), box(11, 26.5, 37, 39.5), box(-37, 26.5, -11, 39.5)]; NURS = [box(x, 46, x + 7, 74) for x in (12, 23.2, 34.4, 45.6)]; ORANG = box(-72, 10.5, -44, 20.5); BOIL = box(46, 21, 60, 34); PUMP = box(63, 60, 71, 66.5); LODGE = box(9, -68.4, 16, -62.4); SHEDS = [box(-51, 46.5, -41, 52.5)]; HUTS = [box(-68, 46.5, -58, 52.5), box(-34, 46.5, -25, 52)]   # one shed to go into, two that come down like the houses
CROSS = box(-40, -24.6, 40, -19.4); SIDES = [box(s * 38 - 2.4, -72, s * 38 + 2.4, 22) for s in (-1, 1)]; TERRACE = box(-78, 3, 78, 6.4).union(box(-42, 16.6, 78, 22.2)).union(box(-78, 5, -40, 10.4)); GATES_S = [box(x - 3, -83, x + 3, -74) for x in (-69, 69)]
MAZE = box(43, -52, 73, -7); GROVE = box(-74, -58, -42, 0); LANE = box(-78, 53.4, 12, 60.4); YARD = unary_union([box(41, 17, 78, 48), box(10, 74, 78, 85), box(52, 46, 78, 85), box(-11, 44, 13, 85), box(-37, 40, 12, 47), box(-78, 41, -20, 54), box(-42, 20, -36, 48)])
glasshouses = unary_union(PALM + NURS); indoor = unary_union([glasshouses, ORANG, BOIL]); solid_ = unary_union([PUMP, LODGE, *SHEDS])
paths = unary_union([AXIS, ROUND, CROSS, TERRACE, *SIDES, *GATES_S, box(-78, 24, -42, 30), box(-46, 20, -41, 54), LANE]).intersection(box(-84, -84, 84, 91)); drive = LOOP
LAWN = box(-35.6, -66, 35.6, 3).difference(paths.buffer(.01)).difference(drive); BORDER = box(-92, -80, 92, 98)
G = .1; N = int(2 * E / G); sag = noise((N, N), 90, 15, 3); sag2 = noise((N, N), 26, 16, 2)
def smp(a, x, y): return map_coordinates(a, [(np.asarray(y) + E) / G - .5, (np.asarray(x) + E) / G - .5], order=1, mode='nearest')
dlawn = distance_transform_edt(ras(LAWN, G, N)) * G; dbas = distance_transform_edt(ras(BASIN, G, N)) * G
def base(x, y): x, y = np.asarray(x, float), np.asarray(y, float); return .05 * np.sin(x / 33) * np.cos(y / 29)
def h_way(x, y): return base(x, y) - .03 * smooth((smp(sag, x, y) - .55) * 3.) - .01 * smp(sag2, x, y)
def h_lawn(x, y): return base(x, y) + .05 + .34 * smooth(smp(dlawn, x, y) / 14) + .05 * smp(sag2, x, y)
def h_soil(x, y): return base(x, y) + .04 + .07 * smp(sag2, x, y)
def h_in(x, y): return np.full(np.shape(x), .08)
def h_bas(x, y): return base(x, y) - .26 * smooth(smp(dbas, x, y) / .5)
def h_kerb(x, y): return base(x, y) + .10

# ---------------------------------------------------------------- the ground
B = Bag(); left = area; parts = {}
h_land = h_way; exec(lend('def lay(', 'kerb = lay('))
rim = lay('bordure_jardin', BASIN.buffer(.55, 32).difference(BASIN), lambda x, y: base(x, y) + .20, 2.5, .8, 'rim'); lay('dalle', BASIN, h_bas, 2, 1., 'basin')
beds_c = [Point(0, 33).buffer(4.4, 20)] + [Polygon([(sx * 10, 33 + sz * 2.6), (sx * 10, 33 + sz * 10), (sx * 2.6, 33 + sz * 10), (sx * 2.6, 33 + sz * 7.4), (sx * 6.9, 33 + sz * 5.6)]) for sx in (-1, 1) for sz in (-1, 1)]; beds_w = [box(s * 24 - 11.6, 33 + k * 4.0 - 1.75, s * 24 - 1.9, 33 + k * 4.0 + 1.75) for s in (-1, 1) for k in (-1, 1)] + [box(s * 24 + 1.9, 33 + k * 4.0 - 1.75, s * 24 + 11.6, 33 + k * 4.0 + 1.75) for s in (-1, 1) for k in (-1, 1)]; beds = unary_union(beds_c + beds_w)
lay('bordure_jardin', beds.buffer(.16, join_style='mitre').difference(beds), lambda x, y: np.full(np.shape(x), .30), 2.5, 1., 'bedkerb'); lay('terre', beds, lambda x, y: .24 + .10 * smp(sag2, x, y), 1.5, 1., 'beds')
lay('dalle', unary_union(PALM), h_in, 5, 2.5, 'palm'); lay('beton_sol', unary_union(NURS + [BOIL]), h_in, 5, 2.5, 'nurs'); lay('dalle', ORANG, h_in, 5, 2.5, 'orang')
tk = [-93.6, -88.4]; steel = unary_union([LineString([(-100, z + o), (100, z + o)]).buffer(.036, cap_style='flat') for z in tk for o in (-.72, .72)]); B.flat('rail', steel, lambda x, y: h_way(x, y) + .012, 6, 3.); trk = unary_union([box(-100, z - 1.35, 100, z + 1.35) for z in tk])
lay('paves', trk, h_way); lay('trottoir', unary_union([box(-100, -84.2, 100, -82), box(-100, -99, 100, -97)]), h_kerb, 2.5, 1.2, 'walk'); lay('asphalt', AVENUE, h_way); edge_ = lay('bordure_jardin', drive.union(paths).buffer(.14).difference(drive.union(paths)).intersection(unary_union([LAWN, GROVE, BORDER])).difference(YARD).difference(solid_.buffer(.3)), lambda x, y: base(x, y) + .07, 2.5, 1., 'edge')
lay('allee', drive, h_way); PAVED = unary_union([AXIS, ROUND, TERRACE.intersection(box(-42, 16, 42, 23)), box(-3.2, -84, 3.2, 22)]).intersection(paths); lay('dalle_jardin', PAVED, h_way); lay('allee', paths, h_way); lay('pelouse', LAWN, h_lawn, 2., 1.); lay('ruelle', unary_union([box(-78, 41, -11, 60)]).intersection(YARD.union(LANE)), h_way); lay('allee', YARD, h_way); lay('allee', MAZE.buffer(1.5), h_way, 2.5, 1.2, 'maze')
lay('pelouse', unary_union([GROVE, box(-36, 6.4, 36, 16.6), box(-78, -70, 78, 84)]), h_soil, 2., 1., 'grass2'); lay('sous_bois', BORDER.union(box(-100, -99, 100, 100)), h_soil, 2.5, 1.2); lay('sous_bois', area, lambda x, y: base(x, y) - .05, 12, 0, 'far'); B.flat('sous_bois', box(-300, -300, 300, 300).difference(area), lambda x, y: np.full(np.shape(x), -.1), 60, 0); print('ground', B.save(OUT + 'ground.bin'), round(time.time() - T0, 1))

# ---------------------------------------------------------------- iron, glass and stone
S = Bag(); exec(lend('def stamp(', 'def sign(')); exec(lend('def pierced(', '# ---- the fish market'))
def sign(i, a, b, y, n, off=.07):
    L = math.dist(a, b); u, v = (i % 2) * .5, 1 - (i // 2 + 1) * .125; face('enseigne_serres~', a, b, y, y + L / 4, n, [(u + .002, v + .002), (u + .498, v + .002), (u + .498, v + .123), (u + .002, v + .123)], off)
IRON = 'fer_serre'; glass, halls = [], []
class Glass:
    """One glasshouse: its panes go to the plan (each breaks by itself), its iron to solid.bin."""
    def __init__(s, mat, lamps_, broken): s.mat, s.lamps, s.broken, s.f, s.F = mat, lamps_, broken, [], Part(); glass.append(s)
    def pane(s, a, b, c, d, w=1.1, h=1.25, broken=None): # corners seen from outside: low left, low right, high right, high left
        a, b, c, d = [A_(p, float) for p in (a, b, c, d)]; nu = max(1, round(max(np.linalg.norm(b - a), np.linalg.norm(c - d)) / w)); nv = max(1, round(np.linalg.norm(d - a) / h)); s.f.append([*[round(float(v), 3) for p in (a, b, c, d) for v in p], nu, nv, s.broken if broken is None else broken])
    def wall(s, a, b, y0, y1, holes=(), w=1.1, h=1.6, foot='pierre_b', low=.7):
        """From a to b, outside on the right. holes: (from, to, head)."""
        a, b = A_(a, float), A_(b, float); L = math.dist(a, b); d = unit(b - a); n = A_([d[1], -d[0]]); at = 0; P = lambda t, y: (a[0] + d[0] * t, y, a[1] + d[1] * t)
        for h0, h1, top in [*sorted(holes), (L, L, 0)]:
            if h0 - at > .2:
                s.pane(P(at, y0), P(h0, y0), P(h0, y1), P(at, y1), w, h); c = a + d * (at + h0) / 2
                if low: S.box(foot, (c[0], -.1, c[1]), d, h0 - at, low + .1, .34); S.box('pierre_b~', (c[0], low, c[1]), d, h0 - at + .1, .06, .44)
            if h1 > h0:
                if y1 - top > .3: s.pane(P(h0, top), P(h1, top), P(h1, y1), P(h0, y1), w, h)
                [S.box(IRON, P(t, 0), d, .16, top + .1, .3) for t in (h0, h1)]; m = a + d * (h0 + h1) / 2; S.box(IRON, (m[0], top, m[1]), d, h1 - h0 + .3, .16, .3)
            at = h1
        KP.bar(s.F, IRON, P(0, y1), P(L, y1), .14, .16)
        for t in np.linspace(0, L, max(2, round(L / 2.2) + 1)):
            if not any(h0 - .1 < t < h1 + .1 for h0, h1, _ in holes): KP.bar(s.F, IRON, P(t, y0 - .1), P(t, y1), .10, .14)
    def done(s, key): stamp(s.F, 0, 0, 0, 0, (key[0], 0, key[1]), True)
# the palm house: a square middle under a curved roof with a lantern, and two vaulted wings
AMBER, VIOLET = 'serre_ambre', 'serre_violette'; X0, X1, Z0, Z1 = -11, 11, 22, 44
c = Glass(AMBER, [], .07); low, y1, y2 = .75, 3.95, 7.15
for a, b, hl, inner in (((X1, Z0), (X0, Z0), [(8.8, 13.2, 3.3)], 0), ((X0, Z1), (X1, Z1), [(8.8, 13.2, 3.3)], 0), ((X0, Z0), (X0, Z1), [(4.6, 17.4, 3.95)], 1), ((X1, Z1), (X1, Z0), [(4.6, 17.4, 3.95)], 1)): c.wall(b, a, low, y1, hl); c.wall(b, a, y1, y2, low=0)
prof = [(2.5 + 8.5 * math.cos(t), 7.2 + 7.8 * math.sin(t)) for t in np.linspace(0, 1.48, 6)]; cz = 33.; prof[-1] = (2.5, prof[-1][1])
def corner(r, y, sx, sz): return (sx * r, y, cz + sz * r)
for (r0, h0), (r1, h1) in zip(prof[:-1], prof[1:]):
    for q in range(4): s0, s1 = ((-1, -1), (1, -1), (1, 1), (-1, 1))[q], ((1, -1), (1, 1), (-1, 1), (-1, -1))[q]; c.pane(corner(r0, h0, *s0), corner(r0, h0, *s1), corner(r1, h1, *s1), corner(r1, h1, *s0), 1.1, 1.3, .10)
    for q in ((-1, -1), (1, -1), (1, 1), (-1, 1)): KP.bar(c.F, IRON, corner(r0, h0, *q), corner(r1, h1, *q), .22, .26)
    for k in np.linspace(-1, 1, 6)[1:-1]:
        for f_ in (lambda r, y: (k * r, y, cz - r), lambda r, y: (k * r, y, cz + r), lambda r, y: (r, y, cz + k * r), lambda r, y: (-r, y, cz + k * r)): KP.bar(c.F, IRON, f_(r0, h0), f_(r1, h1), .10, .14)
    for q in range(4): s0, s1 = ((-1, -1), (1, -1), (1, 1), (-1, 1))[q], ((1, -1), (1, 1), (-1, 1), (-1, -1))[q]; KP.bar(c.F, IRON, corner(r1, h1, *s0), corner(r1, h1, *s1), .12, .14)
LT = prof[-1][1]
for q in range(4): s0, s1 = ((-1, -1), (1, -1), (1, 1), (-1, 1))[q], ((1, -1), (1, 1), (-1, 1), (-1, -1))[q]; c.pane(corner(2.4, LT, *s0), corner(2.4, LT, *s1), corner(2.4, LT + 1.5, *s1), corner(2.4, LT + 1.5, *s0), 1.2, 1.5, .1); a, b = corner(2.8, LT + 1.5, *s0), corner(2.8, LT + 1.5, *s1); n = np.cross(A_(b) - a, A_((0, LT + 3.1, cz)) - a); S.add('zinc', [a, b, (0, LT + 3.1, cz)], [n * np.sign(n[1]) / np.linalg.norm(n)] * 3, [(0, 0), (5, 0), (2.5, 3)], [[0, 2, 1]])
KP.bar(c.F, IRON, (0, LT + 3, cz), (0, LT + 5.6, cz), .08)
for x, z in ((-7, 26), (7, 26), (-7, 40), (7, 40)): S.box(IRON, (x, .08, z), (1, 0), .26, 7.1, .26); [KP.bar(c.F, IRON, (x, 5.6, z), (x + dx, 7.2, z + dz), .09) for dx, dz in ((1.6, 0), (-1.6, 0), (0, 1.6), (0, -1.6))]
for z in (26, 40): KP.bar(c.F, IRON, (-11, 7.15, z), (11, 7.15, z), .18, .3)
for x in (-7, 7): KP.bar(c.F, IRON, (x, 7.15, 22), (x, 7.15, 44), .18, .3)
c.done((0, 33)); sign(0, (-2.6, 22), (2.6, 22), 3.45, (0, -1), .12); halls.append([-11.4, 21.6, 11.4, 44.4, 2.0])
for s in (-1, 1):
    g = Glass(VIOLET, [], .12); a0, a1 = s * 11, s * 37; xl, xr = min(a0, a1), max(a0, a1); m = 13 - 1.1 if s > 0 else 13 - 1.1
    g.wall((xl, 26.5), (xr, 26.5), low, y1, [(11.9, 14.1, 2.7)]); g.wall((xr, 39.5), (xl, 39.5), low, y1, [(11.9, 14.1, 2.7)]); e = [(xr, 26.5), (xr, 39.5)] if s > 0 else [(xl, 39.5), (xl, 26.5)]; g.wall(*e, low, y1, [(5.3, 7.7, 2.7)])
    pr = [(.9 + 5.6 * math.cos(t), 4.0 + 3.4 * math.sin(t)) for t in np.linspace(0, pi / 2 if False else 1.5708, 5)]
    for (r0, h0), (r1, h1) in zip(pr[:-1], pr[1:]):
        g.pane((xl, h0, 33 - r0), (xr, h0, 33 - r0), (xr, h1, 33 - r1), (xl, h1, 33 - r1), 1.1, 1.3, .16); g.pane((xr, h0, 33 + r0), (xl, h0, 33 + r0), (xl, h1, 33 + r1), (xr, h1, 33 + r1), 1.1, 1.3, .16); k = (1, -1) if s > 0 else (-1, 1); g.pane((a1, h0, 33 - k[0] * r0), (a1, h0, 33 + k[0] * r0), (a1, h1, 33 + k[0] * r1), (a1, h1, 33 - k[0] * r1), 1.1, 1.2)
        for x in np.linspace(xl, xr, 13): KP.bar(g.F, IRON, (x, h0, 33 - r0), (x, h1, 33 - r1), .09, .13); KP.bar(g.F, IRON, (x, h0, 33 + r0), (x, h1, 33 + r1), .09, .13)
        for z_ in (-r1, r1): KP.bar(g.F, IRON, (xl, h1, 33 + z_), (xr, h1, 33 + z_), .10, .12)
    S.box('tole_larmee', ((xl + xr) / 2, 7.36, 33), (1, 0), 26, .10, 1.85); [KP.rail(g.F, IRON, [(xl, 7.45, 33 + k * .9), (xr, 7.45, 33 + k * .9)], .9, 2.2) for k in (-1, 1)]; g.done((s * 24, 33)); halls.append([xl - .2, 26.1, xr + .2, 39.9, 2.0])
# four nurseries, north of it
NM = [VIOLET, 'serre_morte', VIOLET, VIOLET]
for i, nb in enumerate(NURS):
    x0, z0, x1, z1 = nb.bounds; g = Glass(NM[i], [], (.10, .34, .14, .2)[i]); xm = (x0 + x1) / 2; cross_ = [(13., 15., 2.15)]
    g.wall((x1, z0), (x1, z1), .62, 2.25, cross_, 1.15, 1.63, 'brique', .58); g.wall((x0, z1), (x0, z0), .62, 2.25, cross_, 1.15, 1.63, 'brique', .58); g.wall((x0, z0), (x1, z0), .62, 2.25, [(2.4, 4.6, 2.25)], 1.15, 1.63, 'brique', .58); g.wall((x1, z1), (x0, z1), .62, 2.25, [(2.4, 4.6, 2.25)], 1.15, 1.63, 'brique', .58)
    g.pane((x1, 2.3, z0), (x1, 2.3, z1), (xm + .5, 4.55, z1), (xm + .5, 4.55, z0), 1.15, 1.25); g.pane((x0, 2.3, z1), (x0, 2.3, z0), (xm - .5, 4.55, z0), (xm - .5, 4.55, z1), 1.15, 1.25); g.pane((x0, 2.3, z0), (x1, 2.3, z0), (xm + .5, 4.55, z0), (xm - .5, 4.55, z0), 1.15, 1.2); g.pane((x1, 2.3, z1), (x0, 2.3, z1), (xm - .5, 4.55, z1), (xm + .5, 4.55, z1), 1.15, 1.2)
    for z in np.linspace(z0, z1, 13): KP.bar(g.F, IRON, (x0, 2.25, z), (xm - .5, 4.55, z), .07, .11); KP.bar(g.F, IRON, (x1, 2.25, z), (xm + .5, 4.55, z), .07, .11); KP.bar(g.F, IRON, (x0, 2.25, z), (x1, 2.25, z), .05)
    S.box('bois', (xm, 4.52, (z0 + z1) / 2), (0, 1), z1 - z0, .10, 1.15); g.done((xm, 60)); halls.append([x0 - .2, z0 - .3, x1 + .2, z1 + .3, 1.7])
# the orangery: tall arched windows to the south, a flat roof with a balustrade
ox0, oz0, ox1, oz1 = ORANG.bounds; OH = 5.9; wins = [(4 * k + .75, 4 * k + 3.25, .5, 4.4) for k in range(7)]; wins[3] = (12.6, 15.4, 0, 4.4); wins[0] = (.75, 3.25, 0, 4.4); wins[6] = (24.75, 27.25, 0, 4.4)
pierced('pierre_a', (ox0, oz0), (ox1, oz0), -.2, OH, wins, .5, 'enduit_b'); pierced('pierre_a', (ox1, oz0), (ox1, oz1), -.2, OH, [(3.6, 6.4, 0, 3.4)], .5, 'enduit_b'); pierced('pierre_a', (ox1, oz1), (ox0, oz1), -.2, OH, [(5, 7.4, 0, 3.0), (20, 22.4, 0, 3.0)], .5, 'enduit_b'); pierced('pierre_a', (ox0, oz1), (ox0, oz0), -.2, OH, [(3.6, 6.4, 0, 3.4)], .5, 'enduit_b')
for s0, s1, y0, y1_ in wins:
    S.box('pierre_b~', (ox0 + (s0 + s1) / 2, 4.4, oz0 - .06), (1, 0), s1 - s0 + .5, .3, .3)
    if y0 > 0: g_ = Glass('serre_morte', [], .3) if s0 < 5 else glass[-1]; g_.pane((ox0 + s0, y0, oz0 + .25), (ox0 + s1, y0, oz0 + .25), (ox0 + s1, y1_, oz0 + .25), (ox0 + s0, y1_, oz0 + .25), .84, 1.0, .3)
bx('beton', (ox0 + ox1) / 2, OH, (oz0 + oz1) / 2, 28, .3, 10); [bx('pierre_b~', (ox0 + ox1) / 2, OH - .12, z, 28.8, .42, .5) for z in (oz0 - .12, oz1 + .12)]
for a, b in (((ox0, oz0), (ox1, oz0)), ((ox0, oz1), (ox1 - 7.6, oz1)), ((ox0, oz0), (ox0, oz1)), ((ox1, oz0), (ox1, oz1))): L = math.dist(a, b); d = unit(A_(b) - a); m = (A_(a) + b) / 2; S.box('pierre_b~', (m[0], OH + .3, m[1]), d, L, .14, .36); S.box('pierre_b', (m[0], OH + 1.0, m[1]), d, L, .14, .36); [S.box('pierre_b~', (*(A_(a) + d * t)[:1], OH + .44, (A_(a) + d * t)[1]), d, .14, .56, .14) for t in np.arange(.3, L, .42)]; [S.box('pierre_b', (*(A_(a) + d * t)[:1], OH + .3, (A_(a) + d * t)[1]), d, .5, .9, .5) for t in np.linspace(0, L, max(2, round(L / 4) + 1))]
for x in (-65, -58, -51): S.box('pierre_b', (x, .08, 15.5), (1, 0), .5, OH - .1, .5)
halls.append([ox0 - .3, oz0 - .3, ox1 + .3, oz1 + .3, 2.0]); sign(1, (-60.6, oz0), (-55.4, oz0), 4.72, (0, -1), .1)
def stairs(x, z, d, top, wide=1.3, mat='tole_larmee'):
    """An iron stair from the ground at (x, z) along d up to a roof."""
    d = A_(d, float); n = math.ceil(top / .2); f = Part(); r = .235
    for i in range(n): c = A_([x, z]) + d * r * (i + .5); S.box(mat, (c[0], top * (i + 1) / n - .06, c[1]), d, r + .05, .06, wide)
    s = A_([-d[1], d[0]]) * wide / 2; e = A_([x, z]) + d * r * n
    for k in (-1, 1): p, q = A_([x, z]) + s * k, e + s * k; KP.bar(f, IRON, (p[0], -.1, p[1]), (q[0], top - .15, q[1]), .06, .22); KP.rail(f, IRON, [(p[0], .1, p[1]), (q[0], top, q[1])], .95, 1.5)
    stamp(f, 0, 0, 0, 0, (x, 0, z), True); return e
stairs(-58.5, oz1 + 1.3, (1, 0), OH + .3, 1.7); bx('tole_larmee', -50.0 + .1, OH + .245, oz1 + .95, 2.6, .06, 2.4)
# the boiler house
bx0, bz0, bx1, bz1 = BOIL.bounds; BH = 5.1
def brickbox(x0, z0, x1, z1, h, holes, mat='brique', roof='beton', inner='enduit_b'):
    """holes per side S, E, N, W as (from, to, foot, head)."""
    for k, (a, b) in dict(S=((x0, z0), (x1, z0)), E=((x1, z0), (x1, z1)), N=((x1, z1), (x0, z1)), W=((x0, z1), (x0, z0))).items(): pierced(mat, a, b, -.2, h, holes.get(k, []), .36, inner)
    bx(roof, (x0 + x1) / 2, h, (z0 + z1) / 2, x1 - x0 + .3, .24, z1 - z0 + .3); [bx('zinc~', (x0 + x1) / 2, h + .2, z, x1 - x0 + .5, .12, .3) for z in (z0 - .1, z1 + .1)]; [bx('zinc~', x, h + .2, (z0 + z1) / 2, .3, .12, z1 - z0 + .3) for x in (x0 - .1, x1 + .1)]
brickbox(bx0, bz0, bx1, bz1, BH, dict(S=[(1.2, 3.2, 1.4, 3.6), (5.2, 8.8, 0, 3.4), (10.8, 12.8, 1.4, 3.6)], W=[(2, 4.4, 0, 2.8), (7, 10.6, 1.4, 3.6)], E=[(8.5, 11.3, 0, 3.0), (2, 5, 1.4, 3.6)], N=[(5.8, 8.2, 0, 2.8)])); halls.append([bx0 - .3, bz0 - .3, bx1 + .3, bz1 + .3, 2.0]); sign(2, (50.8, bz0), (55.2, bz0), 3.62, (0, -1), .1)
stairs(bx1 + .95, 24.0, (0, 1), BH + .24); bx('tole_larmee', bx1 + .9, BH + .18, 24 + .235 * 27 + 1.2, 1.7, .06, 2.4); bx('verre_sale', 50, BH + .24, 28, 3.2, .7, 2.2); f = Part(); [KP.pipe(f, 'rouille', [(46, 4.4, z), (41.5, 4.4, z), (41.5, 4.4, z + .0), (37.2, 4.4 - .6, z)], .16) for z in (29.6, 30.2)]; [KP.bar(f, IRON, (41.5, 0, z), (41.5, 4.4, z), .16) for z in (29.6, 30.2)]; KP.pipe(f, 'rouille', [(50, 4.6, 34), (50, 4.6, 46.2)], .14); stamp(f, 0, 0, 0, 0, (42, 0, 30), True)
brickbox(*PUMP.bounds, 3.3, dict(S=[(3, 5, 0, 2.4)], W=[(2, 4.2, 0, 2.4)])); halls.append([62.8, 59.8, 71.2, 66.7, 1.9]); brickbox(*LODGE.bounds, 3.9, dict(W=[(2, 3.4, 0, 2.5), (4, 5.4, 1.0, 2.5)], S=[(1, 2.6, 1, 2.6), (4.4, 6, 1, 2.6)], N=[(2.6, 4.4, 0, 2.5)]), 'pierre_c', 'beton'); halls.append([8.8, -76.8, 16.2, -70.4, 1.9]); sign(4, (9, -66.2), (9, -68.0), 2.75, (-1, 0), .1)
for i, sb in enumerate(SHEDS): x0, z0, x1, z1 = sb.bounds; w = x1 - x0; brickbox(x0, z0, x1, z1, 3.2, dict(N=[(w / 2 - 1.4, w / 2 + 1.4, 0, 2.5)], S=[(1, 2.4, 1.1, 2.3), (w - 2.6, w - 1.2, 0, 2.3)]), 'moellon', 'beton'); halls.append([x0 - .2, z0 - .2, x1 + .2, z1 + .2, 1.9])
# the garden's wall: railings to the avenue, stone on the other sides
f = Part(); exits = [(-72, -66), (-4.4, 4.4), (66, 72)]; at = -92.
for g0, g1 in [*exits, (92, 92)]: L = g0 - at; S.box('pierre_c', ((at + g0) / 2, -.2, -80), (1, 0), L, .95, .4); S.box('pierre_b~', ((at + g0) / 2, .75, -80), (1, 0), L, .1, .5); S.box('fer_invisible', ((at + g0) / 2, .8, -80), (1, 0), L, 1.9, .06) if False else None; [KP.bar(f, IRON, (at, y, -80), (g0, y, -80), .05) for y in (.98, 2.35)]; [KP.bar(f, IRON, (x, .85, -80), (x, 2.62, -80), .026) for x in np.arange(at + .15, g0, .17)]; at = g1
for k in S.d: pass
for key_x in range(-90, 91, 30): pass
stamp(f, 0, 0, 0, 0, (0, 0, -80), True); print('panes', sum(q[12] * q[13] for g in glass for q in g.f), 'facets', sum(len(g.f) for g in glass))

# ---------------------------------------------------------------- houses
H_, gates, walls, ends = [], [], [], []; exec(lend('def house(', 'row((-96, 11)').replace("('enduit', 'enduit', 'moellon', 'enduit')", "('enduit', 'brique', 'enduit', 'pierre')"))
row((99, -99), (-99, -99), 9.5, 6.4, 9., ('RESTAURANT', None, 'TABAC', 'FLEURISTE', None, 'CAFÉ DE LA HALLE', None, 'ÉPICERIE', None, 'HÔTEL DU LION', None, 'JOURNAUX'), (44, 118), (6, 17), (1, 2, 2)); n_ave = len(H_)
row((-26, 70), (-74, 70), 8.4, 6.6, 8.4, (), (24,), (), (1, 1, 2)) if False else None
row((-74, 64), (-22, 64), 8.6, 6.4, 8.2, (None, 'GRAINETERIE'), (26,), (4,), (1, 1, 2)); H_[n_ave + 0]['shops'] = {}
n_row = len(H_)
for i, hb in enumerate(HUTS): x0, z0, x1, z1 = hb.bounds; house([(x0, z0), (x1, z0), (x1, z1), (x0, z1)], [2, 0, 1, 0], 0, 2.9, 2.7, 'brique', 'tuile', i, None, True)
for h in H_[n_ave:n_row]: h['ivy'] = 1
built = unary_union([Polygon(h['p']) for h in H_] + [solid_, indoor]); walls += [dict(p=[[-92, -80], [-92, 96]], h=2.9), dict(p=[[-92, 96], [92, 96]], h=2.9), dict(p=[[92, 96], [92, -80]], h=2.9), dict(p=[[-100, -80], [-92, -80]], h=2.9), dict(p=[[92, -80], [100, -80]], h=2.9), dict(p=[[-22, 64.4], [-12, 64.4], [-12, 78]], h=2.0)]
ends += [[-99.5, -90, 90, 24], [99.5, -90, 90, 24]]

# ---------------------------------------------------------------- things
props, lamps, cars, caches, taken, lights = [], [], [], [], [], []
M = int(2 * E / .25); gx, gy = np.meshgrid((np.arange(M) + .5) * .25 - E, (np.arange(M) + .5) * .25 - E); f_ = lambda fn: np.asarray(fn(gx.ravel(), gy.ravel())).reshape(M, M); R_ = lambda g: ras(g, .25, M); H = f_(h_way); SF = np.full((M, M), 8, np.uint8); U_ = lambda k: unary_union(parts.get(k, [Polygon()])); sea = Polygon()
for g, fn, s in ((U_('sous_bois'), h_soil, 8), (U_('grass2'), h_soil, 8), (U_('allee').union(U_('maze')), h_way, 8), (U_('ruelle').union(U_('dalle_jardin')), h_way, 1), (U_('asphalt'), h_way, 0), (trk, h_way, 1), (U_('walk'), h_kerb, 0), (LAWN, h_lawn, 8), (indoor, h_in, 1), (U_('beds'), lambda x, y: .24 + .1 * smp(sag2, x, y), 8), (BASIN, h_bas, 1), (rim, lambda x, y: base(x, y) + .2, 1)): m = R_(g); H[m] = f_(fn)[m]; SF[m] = s
exec(lend('hh = lambda', 'k_ = 0'))
BND = []; shapely.prepare(built)
def meets(p): # does it touch anything that stands already?
    while len(BND) < len(taken): BND.append(taken[len(BND)].bounds)
    if not BND: return False
    b = p.bounds; q = A_(BND); return any(p.intersects(taken[i]) for i in np.nonzero((q[:, 0] <= b[2]) & (q[:, 2] >= b[0]) & (q[:, 1] <= b[3]) & (q[:, 3] >= b[1]))[0])
def free_at(x, z, r=.5): p = Point(x, z).buffer(r, 4); return not built.intersects(p) and not meets(p)
def under(name, x, z, yaw, r=.6, s=1., y=0.):
    p = Point(x, z).buffer(r, 4)
    if meets(p): return False
    taken.append(p); put(name, x, z, yaw, s, y); return True
def lamp_in(kind, x, y, z, on=True, mood='steady'): put(dict(violet='lampe_violette' if on else 'lampe_eteinte', sodium='lampe_sodium')[kind], x, z, 90 if kind == 'violet' and False else 0, 1, 0, y); on and lights.append([kind, x, y - .05, z, mood])
# inside the palm house
P0 = Point(0, 33); inner = unary_union(PALM).buffer(-.6)
for x, z, k in ((0, 33, 1), (-1.9, 34.6, 0), (2.1, 31.6, 0), (-8, 25, 1), (8, 25, 0), (-8.2, 41, 0), (8.1, 41.2, 1), (5.2, 41.6, 2), (-5.4, 24.4, 2)): put('palmier%d' % k, x, z, rnd(0, 360), rnd(.95, 1.12)); taken.append(Point(x, z).buffer(.4))
for b in beds_w:
    for i in range(3): p = Point(rnd(b.bounds[0] + .8, b.bounds[2] - .8), rnd(b.bounds[1] + .5, b.bounds[3] - .5)); under(['palmier2', 'bananier', 'palmier2', 'bananier'][RNG.randint(4)], p.x, p.y, rnd(0, 360), .9, rnd(.9, 1.25))
for b in beds_c + beds_w:
    n = int(b.area / 2.4)
    for i in range(n * 3):
        p = Point(rnd(b.bounds[0], b.bounds[2]), rnd(b.bounds[1], b.bounds[3]))
        if n and b.buffer(-.35).contains(p) and under(['fougere', 'touffe', 'fougere', 'bananier' if abs(p.x) > 12 else 'palmier2', 'touffe'][RNG.randint(5)], p.x, p.y, rnd(0, 360), .55, rnd(.7, 1.25)): n -= 1
[put(n, x, z, y, s) for n, x, z, y, s in (('racines1', 3.6, 29.6, 200, .9), ('racines0', -4.4, 37.2, 30, .8), ('excroissance1', 1.4, 34.4, 0, .9), ('excroissance0', -15.6, 29.6, 0, 1), ('excroissance0', 30.2, 37.4, 0, 1.1), ('racines2', 22, 33.6, 40, 1), ('racines0', -28, 32.6, 0, .8), ('excroissance0', 9.4, 27.4, 0, .8))]
for x, z in ((-4, 27.6), (4.2, 38.4), (4.2, 27.4), (-4, 38.6)): lamp_in('sodium', x, 5.2, z, True, 'tired' if x < 0 and z > 30 else 'steady')
for s in (-1, 1):
    for i, x in enumerate((15, 20.2, 27.8, 33)): lamp_in('violet', s * x, 3.7, 33 + (-1) ** i * 3.6, (s, i) in ((1, 1), (1, 2), (-1, 0)), 'tired' if i == 1 and s > 0 else 'steady')
for x, z in ((14, 33), (-20, 33.2), (34.6, 31.8), (-34.6, 34.2), (0, 25)): put('banc', x, z + (1.3 if abs(x) > 12 else 0), 180 if abs(x) > 12 else 0); taken.append(Point(x, z + 1.3).buffer(.9))
for n, x, z in (('pots', -10, 32), ('brouette', 17.5, 32.6), ('pots', 36, 28), ('gaz', 35.6, 38.4), ('wooden_ladder', -9.6, 35.4), ('trashbag', -12.6, 28)): under(n, x, z, rnd(0, 360), .5)
# inside the nurseries
for i, nb in enumerate(NURS):
    x0, z0, x1, z1 = nb.bounds
    for j in range(8):
        z = z0 + 2.4 + j * 3.3 + (.4 if j > 3 else 0)
        if abs(z - 60) < 2.3: continue
        for sx in (x0 + 1.0, x1 - 1.0):
            if RNG.rand() < .1: continue
            under({0: 'table_semis0', 1: 'table_semis1', 2: 'table_semis2', 3: 'table_semis0'}[i] if RNG.rand() < .8 else 'table_vide', sx, z, 90 + rnd(-2, 2), .55)
        if j % 2 == 0: on = (i, j) in ((0, 0), (0, 2), (0, 6), (2, 4), (3, 2), (3, 0), (1, 2), (1, 6)); lamp_in('violet', (x0 + x1) / 2, 3.0, z, on, 'tired' if (i, j) in ((0, 6), (3, 2)) else 'steady')
    [under(n, (x0 + x1) / 2 + a, z0 + b, rnd(0, 360), .5) for n, a, b in ((['engrais', 'pots', 'brouette', 'gaz'][i], 1.9, 13.2), (['pots', 'fane', 'engrais', 'pots'][i], -2.2, 13.0))]
    under('excroissance0', x0 + 1.6, z1 - 1.4, 0, .5); under('racines2', (x0 + x1) / 2, z0 + 20, 0, .2)
# orangery, boiler house, pump room, lodge, sheds
taken.append(box(-60.5, oz1 + .3, -48.4, oz1 + 2.4)) # the foot of the stairs
for i in range(12): x, z = ox0 + 2.4 + (i % 6) * 4.6 + rnd(-.4, .4), oz0 + (2.6 if i < 6 else 7.4) + rnd(-.3, .3); under('oranger', x, z, rnd(0, 360), .7, rnd(.9, 1.1))
[under(*q) for q in (('gothic_statue', -70, 19, 140, .6), ('gothic_statue', -46, 19, 220, .6), ('table_vide', -58, 18.6, 0, .8), ('pots', -55.4, 18.8, 0), ('wooden_crate_01', -63, 18.8, 10), ('excroissance1', -48.6, 13.4, 0, .9), ('racines1', -50, 15, 160, .3), ('old_military_crate', -66.6, 12.8, 30))]; lights.append(['lampe', -58, 4.2, 15.4, 'steady']); lights.append(['lampe', -49, 4.2, 15.4, 'tired'])
put('chaudiere', 50, 30.2, 0); put('chaudiere', 56, 30.2, 0); taken += [box(48.6, 27.8, 51.4, 32.6), box(54.6, 27.8, 57.4, 32.6)]; lights += [['feu', 50, 1.0, 27.9, .3], ['feu', 56, 1.0, 27.9, .3], ['lampe', 53, 4.3, 25, 'steady']]
[under(*q) for q in (('Barrel_01', 47.4, 22.4, 0, .35), ('Barrel_01', 48.1, 22.2, 0, .35), ('gaz', 58.8, 24, 90, .8), ('hand_truck', 58, 22.4, 200, .4), ('metal_toolbox', 47.2, 26.2, 0, .3), ('wooden_ladder', 59, 27, 90, .3), ('portable_generator', 65.2, 64.2, 0, .8), ('power_box_01', 69.8, 65.6, 180, .4), ('metal_toolbox', 68, 61.6, 0, .4), ('round_wooden_table_01', 12.6, -65.4, 0, .7), ('television_02', 15, -63.4, 200, .4), ('plastic_monobloc_chair_01', 11.2, -63.8, 40, .4))]; lights += [['lampe', 67, 2.9, 63, 'tired'], ['lampe', 12.4, 3.4, -65.4, 'steady']]
for i, sb in enumerate(SHEDS): x0, z0, x1, z1 = sb.bounds; [under(['pots', 'engrais', 'brouette', 'table_vide', 'gaz', 'wooden_crate_02', 'table_semis1'][(i * 3 + k) % 7], x0 + 1.6 + k * (x1 - x0 - 3.2) / 2, z0 + 1.6, rnd(-8, 8), .7) for k in range(3)]; lights.append(['lampe', (x0 + x1) / 2, 2.8, (z0 + z1) / 2, 'tired' if i == 1 else 'steady'])
put('cheminee', 66.4, 30, 0); taken.append(Point(66.4, 30).buffer(2)); put('chateau_eau', 66.5, 49, 0); taken += [Point(66.5 + a * 2.6, 49 + b * 2.6).buffer(.4) for a in (-1, 1) for b in (-1, 1)]
# basin, fountain round, lawns
put('bassin_coeur', 0, -22, 0, .62); taken.append(Point(0, -22).buffer(3.2)); [put('racines1', 5.2 * math.cos(a), -22 + 5.2 * math.sin(a), -math.degrees(a), 1.0) for a in (.4, 2.1, 3.9, 5.3)]; [put('excroissance0', 7.4 * math.cos(a), -22 + 7.4 * math.sin(a), 0, .8) for a in (1.2, 3.1, 4.7)]
for a in np.arange(22, 360, 45): p = (11.6 * math.cos(math.radians(a)), -22 + 11.6 * math.sin(math.radians(a))); item('banc', *p, yaw_front((-math.cos(math.radians(a)), -math.sin(math.radians(a)))) + 180, 1, 0, 1.)
for x, z, y, n in ((-22, -44, 30, 'racines1'), (19, -52, 200, 'racines1'), (24, -8, 90, 'racines0'), (-15, -6, 0, 'racines0'), (-28, -34, 0, 'excroissance1'), (14, -38, 0, 'excroissance0'), (28, -58, 0, 'excroissance1'), (-9, -58, 0, 'excroissance0')): put(n, x, z, y, 1.2)
for x, z, y, lit in ((-20, -50, 210, 1), (-26, -12, 280, 0), (17, -46, 20, 1)):
    item('tente_lueur' if lit else 'tente_soin', x, z, y, 1, 0, 3.4); lit and lights.append(['lampe', x, 2.3, z, 'steady' if x > 0 else 'tired']); a_ = math.radians(y); put('lit_camp', x + 1.3 * math.cos(a_) + .7 * math.sin(a_), z - 1.3 * math.sin(a_) + .7 * math.cos(a_), y + 90); put('medical_box', x - 1.5 * math.cos(a_) + 1.4 * math.sin(a_), z + 1.5 * math.sin(a_) + 1.4 * math.cos(a_), y + 20)
for n, x, z in (('vintage_suitcase', -17, -47), ('trashbag', -22.6, -46.2), ('wheelchair_01', 12, -50), ('plastic_monobloc_chair_01', -24, -16), ('plastic_monobloc_chair_01', 21, -30), ('wicker_basket_01', 22, -31), ('medical_box', -19, -46), ('covered_car', 28.6, -40), ('brouette', -30, -56), ('wooden_barrels_01', 31, -12)): item(n, x, z, None, 1, 0, .6)
item('brasero', -16.6, -51.4); item('brasero', 20.4, -44)
for s in (-1, 1): # the parterres: box patterns, balls and cones, nobody has cut them for a year
    cx = s * 20
    for z in (7.2, 15.8): [item('haie_basse', cx - 13 + 2 * i, z, 0, 1, 0, .3, True) for i in range(14) if i not in (6, 7)]
    for x in (cx - 14, cx + 14): [item('haie_basse', x, 8.5 + 2 * i, 90, 1, 0, .3, True) for i in range(4)]
    for a in np.arange(0, 360, 30): (a % 90) and item('haie_basse', cx + 3.6 * math.cos(math.radians(a)), 11.5 + 3.2 * math.sin(math.radians(a)), 90 - a, .9, 0, .3, True)
    item('buis_cone', cx, 11.5, 0, 1.15); [item('buis_boule', cx + dx, 11.5 + dz, rnd(0, 360), rnd(.9, 1.2), 0, .6) for dx in (-11, -7.4, 7.4, 11) for dz in (-2.4, 2.4)]; [item(['touffe', 'fougere', 'shrub_02'][RNG.randint(3)], cx + rnd(-12, 12), rnd(8.4, 14.6), None, rnd(.7, 1.1), 0, .5) for _ in range(16)]
[item('oranger', x, 20.6, None, 1, 0, .6) for x in (-9, -5.4, 5.4, 9, 16, 32, -16, -32)]
# the maze: cells of five metres, hedges on the lines, every dead end opened
NX, NZ = 6, 9; CW = 5.; mx0, mz0 = 43., -52.; walls_h = {(i, j): 1 for i in range(NX) for j in range(NZ + 1)}; walls_v = {(i, j): 1 for i in range(NX + 1) for j in range(NZ)}; seen = {(0, 0)}; st = [(0, 0)]
def between(a, b): return ('v', (max(a[0], b[0]), a[1])) if a[1] == b[1] else ('h', (a[0], max(a[1], b[1])))
def nb_(c): return [(c[0] + d[0], c[1] + d[1]) for d in ((1, 0), (-1, 0), (0, 1), (0, -1)) if 0 <= c[0] + d[0] < NX and 0 <= c[1] + d[1] < NZ]
def opened(a, b): k, w = between(a, b); return not (walls_v if k == 'v' else walls_h).get(w)
def open_(a, b): k, w = between(a, b); (walls_v if k == 'v' else walls_h)[w] = 0
while st:
    o = [n for n in nb_(st[-1]) if n not in seen]
    if not o: st.pop(); continue
    n = o[RNG.randint(len(o))]; open_(st[-1], n); seen.add(n); st.append(n)
for i in range(NX):
    for j in range(NZ):
        o = [n for n in nb_((i, j)) if opened((i, j), n)]
        if len(o) < 2 or RNG.rand() < .16: sh = [n for n in nb_((i, j)) if n not in o]; sh and open_((i, j), sh[RNG.randint(len(sh))])
for k in ((0, 2), (0, 7), (NX, 4)): walls_v[k] = 0
for k in ((2, 0), (4, NZ)): walls_h[k] = 0
for c in ((2, 4), (3, 4), (2, 5)): open_((2, 4), (3, 4)); open_((2, 4), (2, 5)); open_((3, 4), (3, 5)); open_((2, 5), (3, 5))
hedge = []
for (i, j), w in walls_h.items(): w and hedge.append((mx0 + (i + .5) * CW, mz0 + j * CW, 0))
for (i, j), w in walls_v.items(): w and hedge.append((mx0 + i * CW, mz0 + (j + .5) * CW, 90))
for x, z, y in hedge: a = math.radians(y); [put('haie', x + math.cos(a) * o, z - math.sin(a) * o, y + 180 * (o > 0), .83 if False else 1) for o in (-1.25, 1.25)]; taken.append(foot(x, z, y, 5.6, 1.2))
item('gothic_statue', 58, -27, 0, 1.3); item('excroissance1', 60, -29.4); item('racines0', 56, -25)
# the grove with the bandstand
put('kiosque_musique', -58, -29); taken.append(Point(-58, -29).buffer(6)); [item('plastic_monobloc_chair_01', -58 + rnd(-10, 10), -29 + rnd(-11, 11), None, 1, 0, .4) for _ in range(16)]; item('guirlande', 0, 0, 0, 1, 0, 0) if False else None
trees = []; HARD = unary_union([paths, drive, YARD]).buffer(-.6); shapely.prepare(HARD)
def tree(x, z, kind='tree', s=None, r=.6):
    if free_at(x, z, r) and not HARD.contains(Point(x, z)): trees.append((x, z)); taken.append(Point(x, z).buffer(r)); put(kind, x, z, rnd(0, 360), s or rnd(.95, 1.2)); return True
for x in (-71, -63.5, -52.5, -45): [tree(x + rnd(-.8, .8), z + rnd(-.8, .8)) for z in (-53, -42, -16, -5)]
for x, z in ((-29, -60), (29.6, -20 - 8), (-31, -1), (-10, -40), (31, -62)): tree(x, z, 'tree', 1.35)
for z in np.arange(-64, 82, 13.5): [tree(s * 87.4 + rnd(-1, 1), z + rnd(-2, 2)) for s in (-1, 1)]
for x in np.arange(-76, 80, 14): tree(x + rnd(-2, 2), 93, 'tree'); abs(x) > 8 and tree(x + rnd(-1, 1), -78, 'pollard', 1.)
for x in np.arange(-96, 98, 16): p = (x, -83.1); all(abs(x - q) > 6 for q in (-69, 0, 69, 14)) and (put('pollard', *p, rnd(0, 360), .95), taken.append(Point(p).buffer(.5)), trees.append(p))
for _ in range(150):
    x, z = [(rnd(-91, -84), rnd(-74, 94)), (rnd(84, 91), rnd(-74, 94)), (rnd(-90, 90), rnd(91, 95)), (rnd(-76, -42), rnd(-68, 0))][RNG.randint(4)]; item(['shrub_01', 'shrub_02', 'shrub_04', 'touffe', 'fougere', 'touffe', 'fougere', 'fane', 'dry_branches_medium_01'][RNG.randint(9)], x, z, None, rnd(.8, 1.4), 0, .5) if not drive.contains(Point(x, z)) else None
# the working yards
for x, z, y in ((-73, 44, 0), (-54, 43.6, 90), (-73, 50, 90), (-20.5, 43.8, 0)): item('compost', x, z, y, 1, 0, 1.5)
for i in range(6): item('chassis_froid', -36 + (i % 3) * 3.2, 42 + (i // 3) * 2.2 - .4, 0, 1, 0, .9)
for _ in range(80):
    z_ = [(-76, -14, 41, 63), (-10, 11, 46, 84), (42, 76, 18, 47), (54, 76, 50, 84), (12, 54, 75.5, 83.5)][RNG.randint(5)]; x, z = rnd(*z_[:2]), rnd(*z_[2:]); item(['pots', 'pots', 'brouette', 'engrais', 'table_vide', 'gaz', 'wooden_crate_01', 'wooden_crate_02', 'trashbag', 'Barrel_01', 'Barrel_02', 'plastic_crate_01', 'hand_truck', 'planter_box_01', 'planter_box_02', 'fane'][RNG.randint(16)], x, z, None, 1, 0, 1.2)
for x, z, y in ((-6, 52, 90), (-6, 66, 90), (6, 66, 90)): item('pergola', x, z, y, 1, 0, 2.6)
item('panneau_jardin', -6.4, -70, 180); item('panneau_jardin', 40.8, -14, 90); item('panneau_jardin', -40.8, 8, -90)
# the avenue: the tram that stopped here
put('tram', 26, -93.6, 0); taken.append(foot(26, -93.6, 0, 11.6, 2.6)); put('tram', -58, -88.4, 3); taken.append(foot(-58, -88.4, 0, 11.6, 2.8)); put('abri_tram', 22, -84.4, 180, 1); taken.append(foot(22, -84.4, 0, 9.8, 3)); [put('poteau_tram', x, -83.4, 0) for x in np.arange(-88, 90, 22)]
wires = Part(); [wires.tube('noir_mat', [(-100, 6.3, z), (100, 6.3, z)], .012, 3) for z in (-93.6, -88.4) for _ in (0,)]; stamp(wires, 0, 0, 0, 0, (0, 0, -90), True)
for x, z, y in ((-1.05 - 3.5, -80, 0), (4.55, -80, 0)): put('pilier', x, z, 0); taken.append(Point(x, z).buffer(.8))
put('grille_g', -3.9, -80, 0); put('grille_d', 3.9, -80, 0); [put('pilier', x, -80, 0, .9) for x in (-72.4, -65.6, 65.6, 72.4)]
for x, y in ((-95, 82), (94.6, 97)): item('concrete_road_barrier', x, -86, y); item('concrete_road_barrier', x, -89.4, y + 6); item('chevaux', x - np.sign(x) * 2.6, -91, 90); item('concrete_road_barrier', x, -94.8, y)
item('panneau_barree', -91, -84.8, 90); item('panneau_zone', 8.2, -82.6, 0); item('panneau_zone', -8.4, -82.8, 0); item('sacs_sable', 10.6, -67.6, 180, 1, 0, 1.6); item('sacs_sable_coin', -10.4, -68, 0, 1, 0, 1.7); item('projecteur_mat', -12.6, -71, 200, 1, 0, .8); item('barriere_metal', 5.4, -66, 20); item('barriere_metal', -5.8, -65.4, -14)
CARS = (('berline', -26, -96.4, (1, .05), 'parked'), ('citadine', 47, -85.6, (-1, .1), 'wreck'), ('fourgon', -84, -96.2, (1, 0), 'open'), ('citadine', 70, -96.2, (1, .04), 'parked'), ('berline', -12, -96.3, (1, 0), 'fire'), ('fourgon', 73, 40, (.1, 1), 'parked'), ('citadine', -73, 58, (1, .2), 'parked'), ('citadine', 88, -90.8, (1, .5), 'open'))
for m, x, z, h, st in CARS: h = unit(h); y = math.degrees(math.atan2(-h[1], h[0])); taken.append(foot(x, z, y, 4.8, 2).buffer(.3)); cars.append([m, x, z, round(y, 1), st])
# what the quarantine left: a triage post in the orangery and on the lawns, tape, notices, tools
[under(*q) for q in (*[('lit_camp', -67.4 + i * 3.1, 15.6 + (i % 2) * .5, 90 + rnd(-8, 8), .8) for i in range(6) if i not in (3,)], ('medical_box', -60.6, 12.6, 20, .4), ('trashbag', -53.4, 18.9, 0, .4), ('trashbag', -52.8, 18.4, 60, .4), ('wheelchair_01', -57, 12.8, 130, .6), ('portable_searchlight', -47, 16.4, 240, .5))]
for x, z, y in ((-17.4, -44.6, 20), (-14.8, -46.4, 100), (-24.4, -9, 70), (21.6, -41, 160), (13.6, -44.4, 80), (-28.6, -9.8, 10)): item('lit_camp', x, z, y, 1, 0, .8)
for x, z, y, s_ in ((0, -78.4, 0, 1), (5.6, -20, 80, 1), (-5.4, 18.2, 20, 1), (4.6, 21.2, 0, 1), (-24, 25.4, 0, .9), (44.6, 27, 90, 1), (58, -5.6, 0, 1), (58, -53.6, 0, 1), (42.6, -39.6, 90, 1.2), (-58, 9.4, 4, 1), (-69, -79, 0, 1.2), (69, -79, 0, 1.2), (15.5, 45.4, 0, .9), (49, 45.2, 5, .9)): put('ruban', x, z, y, s_)
for x, z, y in ((-9, 19.4, 10), (24, 18.4, -14), (-38, 9, 60), (37, -4, 100), (-3.6, -60, 40), (2.6, -31, 200), (-41, 30, 80), (40, 24, 100), (-70, -60, 45), (60, 12, 0)): item('barriere_metal', x, z, y, 1, 0, .9)
for x, z, y in ((-4.6, 21.4, 180), (-12.4, -20, 270), (40.6, -33, 90), (-41, -36, 270), (12, 44.9, 180), (44.8, 24.6, 90)): item('panneau_controle' if RNG.rand() < .4 else 'panneau_zone', x, z, y, 1, 0, .4)
for x, z in ((-8, -52), (10, -60), (-30, -20), (30, 1), (-20, 20.6), (33, -30), (-60, -8), (-46, -20), (58, 14), (-70, 30), (22, 80), (-24, 60.4), (62, 74)): item(['wooden_ladder', 'brouette', 'hand_truck', 'metal_jerrycan', 'vintage_suitcase', 'trashbag', 'cardboard_box_01', 'medical_box', 'plastic_crate_02', 'old_tyre'][RNG.randint(10)], x, z, None, 1, 0, .7)
VEHICLES = [[-36, -86.0, 90, 'avenue'], [-81.6, 8, 0, 'allée ouest'], [71.5, 21, 0, 'cour de la chaufferie'], [2, 88.6, 90, 'allée nord'], [40, -74.6, 90, 'allée sud']]; taken += [foot(x, z, 90 - y, 12, 2.6) for x, z, y, _ in VEHICLES]
cars += [[m, x, z, round(y - 90, 1), 'parked'] for (x, z, y, _), m in zip(VEHICLES, ('berline', 'berline', 'fourgon', 'fourgon', 'berline'))]   # the game puts its own cars with keys where these stand (Scripts/Drive/Garage.cs): each has four metres free ahead and behind, at the side of the drive
# the working yard round the boiler house: coal, drums, crates, sacks
for q in (('charbon', 65, 24.4, 8, 1.1, 0, 2.4), ('charbon', 63.6, 35.4, 100, .8, 0, 1.9), ('hand_truck', 62.4, 27.4, 40), ('Barrel_01', 62, 21.8, 0), ('Barrel_02', 62.8, 22.4, 50), ('barrel_03', 61.4, 36.6, 0), ('wooden_crate_01', 45, 36.6, 20), ('wooden_crate_02', 46.3, 37.4, 70), ('old_tyre', 62.2, 38, 0), ('brouette', 67.6, 27.4, 215), ('gaz', 43.6, 29.6, 90), ('engrais', 58.4, 44.6, 10), ('engrais', 56.6, 45.2, 96), ('compost', 74.6, 44.6, 90, 1, 0, 1.6), ('compost', 74.6, 48.4, 90, 1, 0, 1.6), ('trashbag', 72.6, 57.6, 0), ('wooden_ladder', 61, 20.4, 0), ('portable_generator', 46.6, 19.6, 180), ('table_semis2', 70, 38, 96, 1, 0, 1.4), ('racines1', 66, 41.4, 30, 1, 0, .4), ('shrub_02', 74.8, 33, 0), ('shrub_04', 62.8, 45.4, 0), ('touffe', 45, 23.4, 0), ('dry_branches_medium_01', 69, 55.6, 20)): item(*q)
# the avenue after everyone ran for the last tram
for x, z, n in ((14, -87.4, 'vintage_suitcase'), (15.6, -86.8, 'vintage_suitcase'), (18.4, -88, 'cardboard_box_01'), (-4, -89.4, 'vintage_suitcase'), (6.4, -92, 'trashbag'), (-20, -90.6, 'barriere_metal'), (-22.6, -92, 'barriere_metal'), (33, -90, 'wheelchair_01'), (40, -88.2, 'cardboard_box_01'), (-42, -94.2, 'plastic_crate_02'), (-66, -93.8, 'vintage_suitcase'), (-70, -91, 'sacs_sable'), (-72.4, -92.4, 'sacs_sable'), (62, -89, 'chevaux'), (-33, -88.2, 'trashbag'), (3, -87.2, 'barriere_metal'), (54, -95.8, 'corbeille'), (-46, -86.4, 'old_tyre'), (80, -88, 'barriere_metal'), (10, -95.6, 'cardboard_box_01')): item(n, x, z, None, 1, 0, .5)
# old iron lamps along the walks (a warmer, greener gas light), a few wall lamps
for x, z in ((-4.6, -58), (4.6, -44), (-4.6, -36), (4.6, -8), (-4.6, 5), (14.6, -22), (-14.6, -22), (-35, -20), (35, -24), (-41, -50), (41, -60), (-41, 2), (41.4, 2), (-60, 7.6), (-75.6, -30), (-75.6, 28), (75.6, -40), (75.8, 12), (-75.6, -60), (75.6, 62), (-40, 82.6), (30, 82.6), (60, 82.6), (-6, 82.6), (-44, 38), (-52, 56), (-28, 56.4), (-6, 48), (57, 42), (57, 70), (-24, 20.8), (24, 20.8), (47, 19), (20, -68), (-26, -68), (60, -68)): lamps.append(['lanterne', x, z, 0]); taken.append(Point(x, z).buffer(.35))
for x, s_ in zip(np.arange(-90, 96, 24), [1, 1] * 5): lamps.append(['lampadaire', x, -97.6, yaw_front((0, 1))])
for h in H_[n_ave:n_row]: a, b = h['p'][0], h['p'][1]; RNG.rand() < .5 and lamps.append(['console', round((a[0] + b[0]) / 2 + 1.1, 2), 64, 0])
[lamps.append(['mur', x, z, yaw_front(f_n)]) for x, z, f_n in ((-46, 52.6, (0, 1)), (45.9, 27, (-1, 0)), (53, 20.9, (0, -1)), (67, 59.9, (0, -1)))]
# growths on walls, ivy on stone, roots through paving
for x, z, f_n, y in ((-62, 10.42, (0, -1), 0), (-50, 10.42, (0, -1), 0), (46, 25.6 + 7, (-1, 0), 90), (60.05, 27, (1, 0), -90), (-51, 49, (-1, 0), 90), (16.05, -64.8, (1, 0), -90)): put('excroissance_mur', x, z, yaw_front(f_n), rnd(.8, 1.2), 0, rnd(1.2, 2.4))
for a, b, n, f_n in (((-72, 10.45), (-44, 10.45), 9, (0, -1)), ((-43.95, 11), (-43.95, 20), 3, (1, 0)), ((-72.05, 11), (-72.05, 20), 3, (-1, 0)), ((46.4, 20.95), (59.6, 20.95), 4, (0, -1)), ((-51, 46.45), (-41, 46.45), 3, (0, -1)), ((9, -68.45), (16, -68.45), 2, (0, -1)), ((-91.8, -76), (-91.8, 92), 26, (1, 0)), ((91.8, -76), (91.8, 92), 26, (-1, 0)), ((-90, 95.8), (90, 95.8), 24, (0, -1)), ((62.95, 60), (62.95, 66), 2, (-1, 0))):
    for i in range(n): t = (i + rnd(.2, .8)) / n; put('lierre%d' % RNG.randint(3), a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, yaw_front(f_n), rnd(.8, 1.15))
for r_ in lines(unary_union([drive, paths, YARD]).simplify(.2).boundary): # weeds along every edge, where nobody has raked since spring
    for d_ in np.arange(rnd(0, 6), r_.length, 5.2): p_ = r_.interpolate(d_ + rnd(-2, 2)); RNG.rand() < .62 and not built.contains(p_) and not LAWN.buffer(-.4).contains(p_) and max(abs(p_.x), abs(p_.y)) < 90 and item(['touffe', 'weed_plant_02', 'fane', 'touffe', 'fougere'][RNG.randint(5)], p_.x + rnd(-.3, .3), p_.y + rnd(-.3, .3), None, rnd(.45, .85), 0, .15)
HARD2 = PAVED.buffer(.3).union(U_('palm')).union(U_('walk'))
for x, z in ((-1.6, -47), (2.4, -4), (-38, -30), (38, -40), (-80, -20), (80, 30), (-20, 19), (28, 19), (-64, 8), (-6, 58), (-40, 57), (44, 42), (0, 80), (-79, 56), (-14, -84.6), (52, -84), (1.8, -66), (9.4, -14.6), (-10.4, -30), (4, 19.2), (-1, 9), (2, 26.4), (-24, 32.4), (28.6, 33.2)): y_ = rnd(0, 360); put(['racines0', 'racines1', 'racines2'][RNG.randint(3)], x, z, y_, rnd(.8, 1.2), -.04); [HARD2.contains(Point(x + 1.7 * k * math.cos(math.radians(y_ + b)), z - 1.7 * k * math.sin(math.radians(y_ + b)))) and put('dalles_brisees', x + 1.7 * k * math.cos(math.radians(y_ + b)), z - 1.7 * k * math.sin(math.radians(y_ + b)), y_ + b + rnd(-9, 9), rnd(.85, 1.1), -.03) for k, b in ((0, 0), (1.5, 70), (1.4, 200))]
for x, z in ((-40, -14), (74.6, 4), (-76, 38), (16, 45), (43.4, 36), (-14.6, 45.6), (-30, 80), (62, 80), (-90, -40), (88, -20)): item('excroissance%d' % RNG.randint(2), x, z, None, rnd(.8, 1.2), 0, .8)

# ---------------------------------------------------------------- what the game needs
gates += [[-97, -86.4], [97, -92], [-90.4, 40], [90.4, 60], [-60, 94], [50, 94], [-15, 74], [66, 66.4 + 3], [75, 27], [58, -27], [-74.6, 52], [34, 36.8], [-58, 19.4], [-90, -50], [90, -56], [29, 76.4]]
caches = [[0, 37.6 + 2.6], [29.5, 33], [-24, 33], [15.5, 60], [38, 48.6], [49, 71.6], [-66, 15.6], [53, 23.6], [66.6, 62.6], [13, -63.8], [-63, 54.8], [-46, 49.6], [58, -31], [-58, -38.4], [-26, -30], [25, -52], [-48, 58], [2, 72], [80, -62], [-80, 70], [-86, -89], [60, 42]]
roofs = [dict(name=n, p=p, y=y, by=b) for n, p, y, b in (('orangerie', [-71.5, 11, -44.5, 20], OH + .3, 'escalier'), ('serre des palmiers, aile ouest', [-37, 32.1, -11, 33.9], 7.46, 'grappin'), ('serre des palmiers, aile est', [11, 32.1, 37, 33.9], 7.46, 'grappin'), ('chaufferie', [46, 21, 60, 34], BH + .24, 'escalier'), ('château d\'eau', [62.9, 45.4, 70.1, 52.6], 8.25, 'grappin'), ('serre 1', [15, 46, 16, 74], 4.62, 'grappin'), ('serre 2', [26.2, 46, 27.2, 74], 4.62, 'grappin'), ('serre 3', [37.4, 46, 38.4, 74], 4.62, 'grappin'), ('serre 4', [48.6, 46, 49.6, 74], 4.62, 'grappin'), ('pompes', [63, 60, 71, 66.5], 3.54, 'grappin'), ('remise', [-51, 46.5, -41, 52.5], 3.44, 'grappin'), ('loge', [9, -68.4, 16, -62.4], 4.14, 'grappin'), ('abri du tram', [17, -86.1, 27, -82.7], 3.21, 'grappin'))]
[put(n, x, z, yw, 1, 0, y) for n, x, z, yw, y in (('wooden_military_crate', -47, 18.4, 10, OH + .3), ('medical_box', -68, 12.4, 0, OH + .3), ('wooden_military_crate', 57.6, 32, 80, BH + .24), ('medical_box', 64.4, 46.6, 0, 8.25), ('old_military_crate', 69, 65, 20, 3.54), ('old_military_crate', -44, 48, 0, 3.44), ('medical_box', 15, -63.8, 0, 4.14))]
blood = []
for x, z in ((0, 27), (2, 45), (-24, 30.6), (26, 33.6), (16, 52), (38, 66), (-57, 14.6), (-17, -52), (22, -28), (8, -14), (-9, -30), (46, -29), (-60, -20), (54, 40), (-44, 57), (0, -74), (22, -87), (-60, -84.6), (-2, 62)):
    r = rnd(.8, 1.6); blood.append([x, z, round(r, 2)]); a = rnd(0, 6.28); [blood.append([round(x + math.cos(a) * (r + k * .8), 2), round(z + math.sin(a) * (r + k * .8), 2), round(.55 - k * .05, 2)]) for k in range(RNG.randint(2, 6))]
for a, b in (((-2, 10), (0, 26)), ((-20, -46), (-6, -26)), ((14, 47), (15, 58)), ((-52, 5), (-57, 13)), ((44, 19), (52, 25)), ((8, -80), (3, -60))): # somebody was dragged
    n_ = int(math.dist(a, b) / .55); a, b = A_(a, float), A_(b, float); s_ = A_([-(b - a)[1], (b - a)[0]]) / math.dist(a, b); [blood.append([*np.round(a + (b - a) * i / n_ + s_ * .5 * math.sin(i * .35), 2), round(rnd(.30, .46), 2)]) for i in range(n_)]
papers = [[round(rnd(-90, 90), 2), round(rnd(-98, 88), 2)] for _ in range(520)]; ok = unary_union([paths, drive, AVENUE, YARD]); papers = [p for p in papers if ok.contains(Point(p)) and not built.contains(Point(p))]
probes = [[0, 33, 24, 24], [24, 33, 27, 14], [-24, 33, 27, 14], [-18, -22, 44, 90], [20, -22, 40, 90], [58, -28, 34, 50], [-60, -28, 38, 60], [32, 60, 44, 32], [-46, 52, 66, 24], [-58, 15.5, 28, 10], [53, 28, 14, 13], [62, 40, 34, 48], [0, -90, 200, 18], [0, 70, 24, 40], [0, 12, 160, 20], [0, 88, 180, 12]]
streets = dict(avenue=dict(p=[[-98, -91], [98, -91]], w=7), axe=dict(p=[[0, -82], [0, 21]], w=3), ceinture=dict(p=[[-80, -62], [-69, -73], [69, -73], [80, -62], [80, 76], [69, 87], [-69, 87], [-80, 76], [-80, -62]], w=3), palmiers=dict(p=[[-37, 33], [37, 33]], w=5), semis=dict(p=[[10, 60], [56, 60]], w=8), labyrinthe=dict(p=[[58, -52], [58, -7]], w=12), kiosque=dict(p=[[-58, -54], [-58, -2]], w=10), jardiniers=dict(p=[[-76, 57], [-22, 57]], w=4), chaufferie=dict(p=[[44, 19], [76, 19], [76, 44]], w=5), orangerie=dict(p=[[-74, 7.5], [-42, 7.5]], w=3))

# the Bloom Mother's ground: nothing that stops a body or hides one within fourteen metres; the root heap stays, sixteen metres south, as her backdrop
ARENA = [0, -6]; FLAT = {'fane', 'dalles_brisees', 'touffe', 'ruban', 'weed_plant_02', 'racines2'}; away = lambda x, z, m=14.: math.hypot(x - ARENA[0], z - ARENA[1]) > m
props[:] = [p for p in props if away(p[1], p[3], 14.6 if p[0].startswith(('racines', 'banc')) else 14) or p[0] in FLAT and p[0] != 'ruban']; lamps[:] = [l for l in lamps if away(l[1], l[2])] + [['lanterne', x, z, 0] for x, z in ((-14.3, -9), (14.3, -9), (-4.6, 8.4), (4.6, 8.4))]; trees = [t for t in trees if away(t[0], t[1], 17)]; props[:] = [p for p in props if not p[0].startswith('tilleul') or away(p[1], p[3], 17)]
# ---------------------------------------------------------------- control map
def track(*p): # a vehicle's way through points, with its heading at every step
    p = A_(p, float); t = np.linspace(0, len(p) - 1.001, 40 * len(p)); i = t.astype(int); f = (t - i)[:, None]; q0, q1, q2, q3 = p[np.maximum(i - 1, 0)], p[i], p[i + 1], p[np.minimum(i + 2, len(p) - 1)]; c = .5 * (2 * q1 + (q2 - q0) * f + (2 * q0 - 5 * q1 + 4 * q2 - q3) * f ** 2 + (3 * q1 - q0 - 3 * q2 + q3) * f ** 3); g = np.gradient(c, axis=0); return list(zip(c, np.arctan2(g[:, 1], g[:, 0])))
TRACKS = [track((0, -92), (0, -80), (.4, -66), (-.5, -46), (-9, -32), (-12, -20), (-4, -6), (0, 10), (2, 18)), track((78, 12), (70, 18), (62, 19.5), (44, 18), (24, 18.6), (2, 18.4), (-30, 18.8), (-60, 8), (-79, 2)), track((79, 40), (72, 38), (66, 30), (68, 22), (76, 14)), track((-78, 57), (-40, 57), (-12, 57.6), (0, 70), (1, 85)), track((60, 38), (52, 39), (44, 43), (10, 44.4), (-20, 44)), track((-96, -90), (-30, -91.4), (-6, -88), (2, -80)), track((96, -91), (40, -89.4), (12, -90), (4, -84), (.6, -74)), track((58, 38), (70, 41), (79, 52))]
C = 2048; cs = 2 * E / C; up = lambda a: np.asarray(Image.fromarray(a.astype(np.float32)).resize((C, C), Image.BILINEAR)); n1, n2, n3, n4 = noise((C, C), 100, 41), noise((C, C), 34, 42), noise((C, C), 9, 43, 3), noise((C, C), 240, 44, 3); D = lambda g: up(distance_transform_edt(~ras(g, G, N)) * G); inh = up(ras(indoor, G, N).astype(np.float32)) > .5; lawn_ = up(ras(LAWN.union(U_('grass2')), G, N).astype(np.float32)) > .5; wall = D(built); way = D(paths.union(drive)); im = Image.new('L', (C, C), 0); d = ImageDraw.Draw(im); px = lambda p: ((p[0] + E) / cs, (p[1] + E) / cs)
for x, z in trees: d.ellipse([*px((x - 5, z - 5)), *px((x + 5, z + 5))], fill=255)
tr = np.asarray(im.filter(ImageFilter.GaussianBlur(22))).astype(np.float32) / 255; bas = D(BASIN) <= 0
pud = .50 * np.clip((up(sag) - .55) * 3.4, 0, 1) + .36 * (n1 - .52) + .36 * (n2 - .5) + .15 * (n3 - .5) - .25 * np.exp(-wall / .5); rut = np.zeros_like(n1); ruts = Image.new('L', (C, C), 0); q = ImageDraw.Draw(ruts); [q.line([px(k_) for k_ in A_(r.coords)], fill=255, width=3, joint='curve') for off in (-1.35, -.55, .75, 1.5) for r in lines(rbox(-80 - off, -73 - off, 80 + off, 87 + off, 11).exterior)]; [q.line([px(A_(p_) + s_ * A_([-math.sin(t_), math.cos(t_)])) for p_, t_ in arc], fill=220, width=3, joint='curve') for arc in TRACKS for s_ in (-.75, .75)]; rut = np.asarray(ruts.filter(ImageFilter.GaussianBlur(1.3))).astype(np.float32) / 255; open_ = up(ras(unary_union([paths, drive, YARD, AVENUE, MAZE]), G, N).astype(np.float32)) > .5; pud = np.where(open_, pud + .22 + .55 * rut * (n2 + .1) - .10 * (way > 0), pud); pud = np.where(lawn_, pud * .5 + .10 * (n1 > .6), pud); pud = np.where(inh, .8 * (n2 - .48) + .3 * (n1 - .45), pud); pud = np.where(bas, .55 + .5 * (n2 - .5), pud)
pud -= .16 * (up(ras(AVENUE, G, N).astype(np.float32)) > .5)
dirt = .5 * np.exp(-wall / .8) + .45 * (n2 - .38) + .3 * (n1 - .42) + .25 * (n3 - .5) + .3 * inh * n2; worn = np.zeros_like(n1)
for a, b in (((-34, -60), (-6, -24)), ((8, -26), (34, 0)), ((-30, 2), (-8, -20)), ((6, -62), (32, -36)), ((-34, -30), (-14, -24))): # where people cut across the grass
    im = Image.new('L', (C, C), 0); q = ImageDraw.Draw(im); m = (A_(a) + b) / 2 + RNG.uniform(-4, 4, 2); q.line([px(a), px(m), px(b)], fill=255, width=9, joint='curve'); worn = np.maximum(worn, np.asarray(im.filter(ImageFilter.GaussianBlur(5))).astype(np.float32) / 255)
dirt = np.where(lawn_, np.clip(.75 * worn + .55 * np.clip(n1 - .62, 0, 1) * 2 + .15 * (n2 - .5), 0, 1), dirt); dirt = np.clip(dirt + .6 * rut * open_, 0, 1); litter = np.where(inh, .30 * n2 + .25 * (n3 - .5), .50 * tr + .22 * np.exp(-wall / .8) + .40 * (n3 - .5) + .35 * (n2 - .55) - .02 + .12 * np.exp(-np.abs(way - .3) / .7))
tone = Image.new('L', (C, C), 128); d = ImageDraw.Draw(tone)
for _ in range(260): x, z = rnd(-98, 98), rnd(-98, 90); r = rnd(.12, .7); d.ellipse([*px((x - r, z - r)), *px((x + r * rnd(.6, 1), z + r))], fill=int(rnd(70, 110)))
for off in (-1.1, 1.1): [d.line([px(q) for q in A_(r.coords)], fill=108, width=4, joint='curve') for r in lines(rbox(-80 - off, -73 - off, 80 + off, 87 + off, 11).exterior)]
ton = np.asarray(tone.filter(ImageFilter.GaussianBlur(.9))).astype(np.float32) / 255 + .18 * (n1 - .5) + .12 * (n4 - .5) - .10 * inh; img = np.clip(np.dstack([pud, dirt, litter, ton]), 0, 1); img = (np.round(img * 42) / 42 * 255).astype(np.uint8); Image.fromarray(img[::-1], 'RGBA').save(OUT + 'ctl.png', compress_level=9)
deep = np.asarray(Image.fromarray(np.clip(pud, 0, 1).astype(np.float32)).resize((M, M), Image.BILINEAR)); SF[(deep > .62) & (SF < 2)] = 7; SF[R_(unary_union([LAWN, U_('grass2')]).difference(built.buffer(.6)).buffer(-.5))] |= 16; SF.tofile(OUT + 'surface.raw'); H.astype('<f4').tofile(OUT + 'height.raw'); print('solid', S.save(OUT + 'solid.bin'))
wide = lambda k: [k[0], k[1]]; json.dump(dict(size=E, buildings=H_, props=props, lamps=lamps, cars=cars, walls=walls, ends=ends, gates=[[round(float(v), 2) for v in g] for g in gates], caches=caches, start=[[0, -62]], probes=probes, papers=papers, blood=blood, streets=streets, folk=dict(mara=[-46, 64], lenoir=[-62, 64], nocturne=[12, -99]),
               garden=dict(glass=[dict(mat=g.mat, f=g.f) for g in glass], halls=[[round(v, 2) for v in h] for h in halls], lights=lights, boss=ARENA, arena=14, shun=[[0, -22, 3.2]], roofs=roofs, vehicles=VEHICLES, meadow=[[round(v, 1) for v in q.bounds] for q in polys(LAWN)] + [[-74, -58, -42, 0]])), open(OUT + 'plan.json', 'w'), separators=(',', ':'), default=float)

# ---------------------------------------------------------------- a picture of the plan
im = Image.new('RGB', (1200, 1200), (34, 44, 34)); d = ImageDraw.Draw(im); q = lambda c: [((x + 120) * 5, (120 - y) * 5) for x, y in c]
for g, c in ((U_('allee'), (166, 152, 120)), (U_('grass2'), (52, 84, 46)), (LAWN, (74, 118, 62)), (paths, (166, 152, 120)), (U_('maze'), (150, 140, 110)), (U_('ruelle'), (120, 110, 100)), (AVENUE, (70, 72, 78)), (indoor, (190, 170, 210)), (beds, (60, 90, 50)), (BASIN, (110, 130, 150)), (solid_, (150, 110, 90))):
    for p in polys(g): d.polygon(q(p.exterior.coords), fill=c); [d.polygon(q(h.coords), fill=(74, 118, 62)) for h in p.interiors if g is U_('allee') and False]
for b in H_: d.polygon(q(b['p']), fill=(190, 150, 120), outline=(20, 20, 20))
for t in taken: [d.polygon(q(p.exterior.coords), outline=(90, 255, 120)) for p in polys(t)]
for l in lamps: x, y = q([(l[1], l[2])])[0]; d.ellipse([x - 4, y - 4, x + 4, y + 4], fill=(255, 220, 130))
for w in walls: d.line(q(w['p']), fill=(255, 60, 60), width=3)
for g in gates: x, y = q([g])[0]; d.rectangle([x - 5, y - 5, x + 5, y + 5], fill=(255, 0, 255))
for g in caches: x, y = q([g])[0]; d.rectangle([x - 4, y - 4, x + 4, y + 4], fill=(80, 160, 255))
for v in VEHICLES: d.polygon(q(foot(v[0], v[1], 90 - v[2], 5, 2.2).exterior.coords), fill=(255, 160, 0))
im.save('/tmp/zbs_plan.jpg', quality=86); print('plan', len(props), 'props', len(H_), 'houses', len(lamps), 'lamps', len(lights), 'lights', len(gates), 'gates', len(trees), 'trees', round(time.time() - T0, 1))

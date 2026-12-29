#!/usr/bin/env python3
"""The things of Les Serres: palms and ferns, hedges, roots, pale growths, nursery benches, lamps, boilers, tram stop.
Writes Assets/StreamingAssets/Town/les-serres/kit.bin. Plants are shapes, not cut-out pictures, so that they cost no overdraw. Run with Tools/.venv/bin/python."""
import math, os
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); exec(open(os.path.join(HERE, 'kit_port.py')).read().split('# ---------------------------------------------------------------- containers')[0].replace('port-des-cendres', 'les-serres'))
R = np.random.RandomState(77); up_ = A_([0, 1., 0])
def u(a, b): return float(R.uniform(a, b))
def blade(o, mat, a, d, L, w, droop=.3, fold=.25, up=up_, n=1):
    """One leaflet: a folded sliver from a along d. Two triangles a side of the fold when n is 1, more when it has to bend."""
    d = unit(d); s = unit(np.cross(up, d)); nn = unit(np.cross(d, s))
    if n == 0: a = A_(a); m = a + d * L * .45 + nn * fold * w; o.add(mat, [a, m - s * w, a + d * L - up_ * droop * L, m + s * w], [unit(nn + s * .4), nn, nn, unit(nn - s * .4)], [(.5, 0), (0, .45), (.5, 1), (1, .45)], [[0, 1, 2], [0, 2, 3]], K0); return
    T = np.linspace(0, 1, n + 2); V, N = [], []; tri = []
    for i, t in enumerate(T): c = A_(a) + d * L * t - up_ * droop * L * t * t; k = w * (math.sin(math.pi * min(1, .18 + t * .82)) if n > 1 else (1 if 0 < t < 1 else .15 if t == 0 else 0)); V += [c - s * k + nn * fold * k, c, c + s * k + nn * fold * k]; N += [unit(nn + s * .5), nn, unit(nn - s * .5)]
    for i in range(len(T) - 1): p, q = i * 3, i * 3 + 3; tri += [[p, p + 1, q + 1], [p, q + 1, q], [p + 1, p + 2, q + 2], [p + 1, q + 2, q + 1]]
    UV_ = [(k_, t) for t in T for k_ in (0, .5, 1)]; tri = [t for t in tri if np.linalg.norm(np.cross(V[t[1]] - V[t[0]], V[t[2]] - V[t[0]])) > 1e-6]; o.add(mat, V, N, UV_, tri, K0)
def frond(o, mat, base, yaw, rise, L, w, n=15, stem='tige', droop=1.):
    """A feather leaf: an arching rib with leaflets down both sides."""
    h = A_([math.cos(yaw), 0, math.sin(yaw)]); P = [A_(base) + h * L * t * math.cos(rise) * (1 - .12 * t) + up_ * (L * t * math.sin(rise) - droop * L * .62 * t * t) for t in np.linspace(0, 1, n + 1)]; o.tube(stem, P[::3] + [P[-1]], np.linspace(.022, .006, len(P[::3]) + 1), 3)
    for i in range(1, n + 1):
        d = unit(P[i] - P[i - 1]); s = unit(np.cross(up_, d)); t = i / n; l = w * math.sin(math.pi * (.12 + .84 * t)) ** .7
        for k in (-1, 1): blade(o, mat, P[i], s * k + d * (.45 + .5 * t) + up_ * .12, l * u(.85, 1.1), .024 + .016 * (1 - t), .45)
def palm(name, H, L, n, mat, lean=.5):
    o = new(name); P = [A_([lean * (t ** 1.6), H * t, .2 * math.sin(t * 3)]) for t in np.linspace(0, 1, 9)]; o.tube('ecorce_tilleul', P, [.24, .19, .165, .16, .155, .15, .15, .155, .19], 9, 1.2)
    for i in range(n): a = i * 2.39996; k = i / n; frond(o, mat, P[-1], a + u(-.15, .15), 1.15 - 1.35 * k, L * u(.85, 1.1), L * .24, 14)
    for i in range(5): a = u(0, 6.28); frond(o, 'feuille_morte', P[-1] - (0, .15, 0), a, -.9, L * .7, L * .13, 8, 'tige', .3)
palm('palmier0', 5.4, 2.7, 15, 'feuille_palme'); palm('palmier1', 8.2, 3.1, 17, 'feuille_palme', .9); palm('palmier2', 2.2, 2.1, 12, 'feuille_palme', .15)
o = new('bananier')
for i in range(8):
    a = i * 2.39996; h = A_([math.cos(a), 0, math.sin(a)]); s = np.cross(up_, h); L, H = u(1.7, 2.4), u(1.2, 2.2); o.tube('tige', [(0, 0, 0), h * .08 + up_ * H * .6, h * .22 + up_ * H], [.09, .06, .03], 5); P, U = [], []
    for j, t in enumerate(np.linspace(0, 1, 15)): c = h * (.22 + L * t * .85) + up_ * (H + L * (.75 * t - .95 * t * t)); w = .30 * math.sin(math.pi * (.06 + .92 * t)) ** .55; r_ = lambda k: 1 - u(.05, .5) * (j % 2) * (t > .2); a_, b_ = r_(0), r_(1); P.append([c - s * w * a_ - up_ * w * .55 * a_, c - s * w * .5 - up_ * w * .02, c + up_ * .02, c + s * w * .5 - up_ * w * .02, c + s * w * b_ - up_ * w * .55 * b_]); U.append([(k_, t) for k_ in (0, .25, .5, .75, 1)])
    o.grid('feuille_serre', np.array(P), np.array(U))
o = new('fougere'); [frond(o, 'feuille_serre', (0, .05, 0), i * 2.39996 + u(-.2, .2), u(.75, 1.15), u(.8, 1.15), .24, 9, 'tige', 1.1) for i in range(13)]
o = new('touffe'); [blade(o, 'feuille_serre', (u(-.25, .25), 0, u(-.25, .25)), (math.cos(a), u(1.2, 2.4), math.sin(a)), u(.6, 1.15), .035, .5, .3, A_([math.sin(a), .2, -math.cos(a)]), 2) for a in np.linspace(0, 6.28, 30)]
def foliage(o, mat, pts, nor, size, n):
    """n small leaves standing off a surface."""
    for k in R.randint(0, len(pts), int(n * 1.7)): d = unit(A_(nor[k]) + R.normal(0, .55, 3)); blade(o, mat, A_(pts[k]) + R.normal(0, .03, 3), d + up_ * .15, size * u(.7, 1.3), size * .38, .3, .35, unit(A_(nor[k]) + R.normal(0, .5, 3)), 0)
def clipped(name, L, W, H, n, wild=.0, mat='feuille_haie'):
    """A length of clipped hedge along x: a dark lumpy core and a coat of leaves, with shoots that nobody cut."""
    o = new(name); xs = np.linspace(-L / 2, L / 2, max(3, int(L / .4) + 1)); sec = [(-W / 2, 0), (-W / 2 * 1.03, H * .5), (-W / 2 * .96, H * .93), (-W * .3, H), (W * .3, H), (W / 2 * .96, H * .93), (W / 2 * 1.03, H * .5), (W / 2, 0)]
    P = np.array([[(x, y + (.05 * math.sin(x * 2.1 + z) * (y > H * .8)), z + .045 * math.sin(x * 3.3 + y * 2)) for z, y in sec] for x in xs]); o.grid('haie_coeur', P); [o.raw('haie_coeur', [P[i][k] for k in range(8)], [(s, 0, 0)] * 8, [(0, 0)] * 8, [[0, k, k + 1] for k in range(1, 7)]) for i, s in ((0, -1), (-1, 1))]; pts, nor = [], []
    for _ in range(n * 3): i = R.randint(7); a, b = A_(sec[i]), A_(sec[i + 1]); t = R.rand(); q = a + (b - a) * t; e = b - a; m = unit(A_([0, -e[0], e[1]]) * (1 if True else 1)); m = A_([0, abs(m[1]) if q[1] > H * .9 else 0, np.sign(q[0]) * abs(m[2])]); pts.append((u(-L / 2, L / 2), q[1], q[0])); nor.append(m)
    for _ in range(int(n * 3 * W / (L + W))): s = R.choice([-1, 1]); pts.append((s * L / 2, u(.05, H), u(-W / 2, W / 2))); nor.append(A_([s, 0, 0]))   # the ends too
    for k in R.randint(0, len(pts), int(n * 1.7)): m = A_(nor[k]); t_ = np.cross(m, R.normal(0, 1, 3)); d = unit(unit(t_) + m * u(.25, .9) - up_ * .15); blade(o, mat, A_(pts[k]) + m * u(-.01, .05), d, .082 * u(.7, 1.3), .030, .3, .35, unit(m + R.normal(0, .45, 3)), 0)   # laid like tiles, so that the core hardly shows
    for _ in range(int(wild * L * 3)): x, z = u(-L / 2, L / 2), u(-W * .35, W * .35); h = u(.25, .8); d = A_([u(-.3, .3), 1, u(-.3, .3)]); o.tube('tige', [(x, H - .05, z), A_([x, H, z]) + d * h], [.008, .004], 3); [blade(o, mat, A_([x, H, z]) + d * h * t, (u(-1, 1), .5, u(-1, 1)), .14, .05) for t in np.linspace(.2, 1, 6)]
clipped('haie', 3., 1.1, 2.05, 760, .7); clipped('haie_basse', 2., .55, .62, 260, .6)
def ball(o, mat, c, r, n, sq=1.): P = np.array([[(c[0] + r * math.sin(p) * math.cos(t), c[1] + r * sq * math.cos(p), c[2] + r * math.sin(p) * math.sin(t)) for t in np.linspace(0, 2 * pi, 11)] for p in np.linspace(0, pi, 7)]); o.grid('haie_coeur', P * 1., None, True, True); D = R.normal(0, 1, (n * 2, 3)); D /= np.linalg.norm(D, axis=1, keepdims=True); foliage(o, mat, D * (r, r * sq, r) + A_(c), D, .085, int(n * 1.15))
o = new('buis_boule'); ball(o, 'feuille_haie', (0, .62, 0), .68, 380); o = new('buis_cone')
for y, r in ((.45, .62), (1.05, .48), (1.6, .34), (2.05, .2)): ball(o, 'feuille_haie', (0, y, 0), r, int(420 * r), .9)
o = new('oranger'); [o.bx('boiserie0', 0, .12, s * .42, .9, .78, .06) for s in (-1, 1)]; [o.bx('boiserie0', s * .42, .12, 0, .06, .78, .84) for s in (-1, 1)]; [o.bx('fer', x * .43, 0, z * .43, .1, 1.0, .1) for x in (-1, 1) for z in (-1, 1)]; o.bx('terre', 0, .8, 0, .8, .02, .8); o.tube('ecorce_tilleul', [(0, .8, 0), (.03, 1.4, 0), (0, 1.9, .02)], [.05, .045, .04], 6); ball(o, 'feuille_haie', (0, 2.35, 0), .60, 420, .94)
def ivy(name, W, H, n, seed):
    o = new(name); r = np.random.RandomState(seed); L = []
    for s in range(7):
        x, y = r.uniform(-W * .4, W * .4), 0.; P = [(x, y, -.03)]; top = H * r.uniform(.5, 1)
        while y < top: x += r.uniform(-.22, .22); y += r.uniform(.12, .3); P.append((x, y, -.03 - r.uniform(0, .03)))
        o.tube('tige', P, np.linspace(.018, .005, len(P)), 3); L += P
    for _ in range(int(n * 1.5)): p = A_(L[r.randint(len(L))]) + (r.normal(0, .24), r.normal(0, .2), -r.uniform(0, .12)); p[1] = max(.03, p[1]); blade(o, 'feuille_lierre', p, (r.uniform(-.8, .8), -r.uniform(.3, 1.2), -.35), r.uniform(.12, .2), .07, .1, .3, A_([0, .5, -1.]), 0)
ivy('lierre0', 2.4, 3.2, 300, 1); ivy('lierre1', 1.8, 4.4, 330, 2); ivy('lierre2', 2.8, 2.2, 260, 3)
def roots(name, n, L, r0, seed, mat='racine', lift=.25):
    o = new(name); r = np.random.RandomState(seed)
    def go(p, a, l, w, deep):
        P = [A_(p)]; m = max(4, int(l / .45)); h = r.uniform(.4, 1)
        for i in range(m): a += r.uniform(-.38, .38); q = P[-1] + A_([math.cos(a), 0, math.sin(a)]) * l / m; q[1] = w * .2 + lift * h * max(0, math.sin((i + 1) / m * pi * r.uniform(1.4, 2.2))) - .12 * (i == m - 1); P.append(q)
        o.tube(mat, P, np.linspace(w, w * .25, len(P)), 7 if w > .08 else 5, 1.)
        if deep:
            for _ in range(2 + r.randint(2)): k = r.randint(1, m); go(P[k], a + r.uniform(-1.3, 1.3), l * r.uniform(.35, .6), w * .5, deep - 1)
    for i in range(n): go((0, 0, 0), i / n * 6.28 + r.uniform(-.3, .3), L * r.uniform(.7, 1.1), r0 * r.uniform(.7, 1.1), 2)
roots('racines0', 5, 3.2, .16, 1); roots('racines1', 3, 5., .22, 5, lift=.4); roots('racines2', 7, 1.8, .09, 9)
o = new('dalles_brisees')   # paving that a root has lifted: slabs on edge, their beds of earth, crumbs
P = np.array([[(x, .20 * max(0, 1 - (z / .9) ** 2) * (1 - (x / 2.1) ** 4) + .015 * math.sin(x * 9 + z * 7), z) for z in np.linspace(-.95, .95, 7)] for x in np.linspace(-2.1, 2.1, 13)]); o.grid('terre', P, None, False)
for i in range(11):
    x, s = -1.9 + i * .38 + u(-.05, .05), 1 if i % 2 else -1; q = Part(); q.bx('dalle', 0, 0, 0, u(.42, .62), .07, u(.42, .6)); th = math.radians(s * u(14, 38)); yw = u(-18, 18); c, d = math.cos(th), math.sin(th)
    for k in q.d: V, N, U_, T = q.arrays(k); r_ = lambda a: np.stack([a[:, 0], a[:, 1] * c - a[:, 2] * d, a[:, 1] * d + a[:, 2] * c], 1); w = Part(); w.raw(k[2], r_(V), r_(N), U_, T); o.place(w, x, .10 + u(-.02, .05), s * u(.32, .62), yw)
[o.bx('dalle', u(-2.2, 2.2), 0, u(-1.1, 1.1), u(.08, .2), u(.04, .09), u(.08, .18), '', u(0, 180)) for _ in range(16)]
def mushroom(o, base, lean, H, Rr, r, seg=11):
    """One mushroom of the pale kind: a wavy cap, gills under it, a bent stem. uv: x round it, y 0..1 cap, 1..2 gills, 2..3 stem."""
    mat = 'excroissance'; b = A_(base); d = unit(A_([lean[0], 1.1, lean[1]])); top = b + A_([lean[0], 1, lean[1]]) * H; x = unit(np.cross(d, (0, .1, 1))); z = np.cross(d, x); th = np.linspace(0, 2 * pi, seg); ph, wv = r.uniform(0, 6), r.uniform(.05, .16); flat = r.uniform(.28, .62)
    def ring(R_, y, w=1.): return [top + (x * math.cos(t) + z * math.sin(t)) * R_ * (1 + w * wv * math.sin(3 * t + ph)) + d * (y + w * wv * R_ * .6 * math.sin(2 * t + ph)) for t in th]
    def sheet(rows, vs, out):
        P = np.array(rows); P[:, -1] = P[:, 0]; U = np.array([[(t / (2 * pi), v) for t in th] for v in vs]); c = (len(rows) - 1) // 2; N = np.cross(np.gradient(P, axis=0), np.gradient(P, axis=1))[c, 2]; o.grid(mat, P, U, bool(np.dot(N, out(P[c, 2])) < 0), True)
    sheet([ring(max(.004, Rr * math.sin(a)), Rr * flat * math.cos(a), a / 1.75) for a in (.02, .5, .95, 1.35, 1.75)], (0, .3, .58, .82, .999), lambda p: p - top + d * Rr * .3)
    sheet([ring(Rr * .985, Rr * flat * math.cos(1.75), 1), ring(Rr * .55, -Rr * .02, .5), ring(Rr * .16, -Rr * .10, 0)], (1.001, 1.5, 1.999), lambda p: -d)
    k = [(b, .17), (b + A_([lean[0] * .25, .5, lean[1] * .25]) * H, .12), (top - d * Rr * .08, .15)]; sheet([[c_ + (x * math.cos(t) + z * math.sin(t)) * Rr * w for t in th] for c_, w in k[::-1]], (2.001, 2.5, 3), lambda p: p - (b + top) / 2)
def growth(name, n, spread, seed, wall=False):
    """Pale mushrooms in tufts, the tallest in the middle, leaning outwards, with threads that hold on to what is round them."""
    o = new(name); r = np.random.RandomState(seed)
    if wall: # shelves on a wall: each grows out of the face (z = 0) and turns its cap up
        for i in range(n): d = spread * math.sqrt(i / n); a = i * 2.4 + r.uniform(-.3, .3); k = 1 - d / spread; mushroom(o, (d * math.cos(a) * .75, d * math.sin(a) * .95, .03), (r.uniform(-.35, .35), -r.uniform(.9, 1.5)), (.10 + .10 * k) * r.uniform(.8, 1.2), (.09 + .15 * k) * r.uniform(.75, 1.25), r)
        for i in range(7): a = r.uniform(0, 6.28); L = spread * r.uniform(.8, 1.6); o.tube('racine', [A_([math.cos(a + .3 * math.sin(t * 4)), math.sin(a + .3 * math.sin(t * 4)), 0]) * L * t - A_([0, 0, .015]) for t in np.linspace(.1, 1, 6)], np.linspace(.03, .006, 6), 5)
        return
    for i in range(n): d = spread * math.sqrt(i / n); a = i * 2.4 + r.uniform(-.3, .3); k = 1 - d / spread; mushroom(o, (d * math.cos(a) * .8, -.02, d * math.sin(a) * .8), (math.cos(a) * (.15 + .5 * (1 - k)), math.sin(a) * (.15 + .5 * (1 - k))), (.16 + .62 * k) * r.uniform(.7, 1.25), (.09 + .19 * k) * r.uniform(.7, 1.3), r)
    for i in range(7): a = r.uniform(0, 6.28); L = spread * r.uniform(.8, 1.7); o.tube('racine', [A_([math.cos(a + .3 * math.sin(t * 4)), 0, math.sin(a + .3 * math.sin(t * 4))]) * L * t + up_ * .02 for t in np.linspace(.15, 1, 6)], np.linspace(.035, .006, 6), 5)
growth('excroissance0', 13, .8, 3); growth('excroissance1', 26, 1.6, 4); growth('excroissance_mur', 20, 1.3, 5, True)

# ---------------------------------------------------------------- the nurseries
def bench(name, plants, mat='feuille_serre'):
    o = new(name); o.bx('zinc', 0, .78, 0, 3., .05, 1.15); [o.bx('zinc', 0, .82, s * .56, 3., .09, .03) for s in (-1, 1)]; [o.bx('fer_serre', x, 0, z, .05, .78, .05) for x in (-1.35, 0, 1.35) for z in (-.48, .48)]; o.bx('fer_serre', 0, .25, 0, 2.7, .03, .9)
    for i in range(10):
        for j in range(3):
            x, z = -1.32 + i * .293 + u(-.03, .03), -.36 + j * .36 + u(-.03, .03)
            if R.rand() < .12: continue
            o.lathe('terrecuite', [(.07, .83), (.10, 1.0), (.085, 1.0), (.08, .95), (0, .95)], 7, (x, z))
            if R.rand() < plants: [blade(o, mat, (x, .96, z), (math.cos(a), u(.8, 2), math.sin(a)), u(.22, .5), .05, .5, .3, up_) for a in np.linspace(0, 6.28, 7)[:-1] + R.rand()]
bench('table_semis0', .9); bench('table_semis1', .25); bench('table_semis2', .95, 'feuille_malade')
o = new('table_vide'); o.bx('zinc', 0, .78, 0, 3., .05, 1.15); [o.bx('fer_serre', x, 0, z, .05, .78, .05) for x in (-1.35, 0, 1.35) for z in (-.48, .48)]; [o.lathe('terrecuite', [(.10, .83), (.14, 1.05), (.12, 1.05), (.1, .98), (0, .98)], 9, (u(-1.3, 1.3), u(-.4, .4))) for _ in range(5)]
def hood(name, lit, L=1.8): o = new(name); [o.quad('gris_mat', (-L / 2, .14, s * .06), (L / 2, .14, s * .06), (L / 2, 0, s * .24), (-L / 2, 0, s * .24), (0, .8, s * .6), None, K0) for s in (-1, 1)]; [o.quad('blanc', (-L / 2, .135, s * .06), (L / 2, .135, s * .06), (L / 2, -.004, s * .235), (-L / 2, -.004, s * .235), (0, -.8, -s * .6), None, K0) for s in (-1, 1)]; [o.tube(lit, [(-L / 2 + .08, .05, z), (L / 2 - .08, .05, z)], .022, 6) for z in (-.09, .09)]; [o.tube('fer', [(x, .14, 0), (x, 1.5, 0)], .006, 3) for x in (-L * .4, L * .4)]
hood('lampe_violette', 'neon_violet'); hood('lampe_eteinte', 'feu_eteint')
o = new('lampe_sodium'); o.lathe('gris_mat', [(.06, .42), (.09, .3), (.16, .26), (.42, .02), (.43, 0)], 14); o.lathe('blanc', [(.415, 0), (.15, .24), (0, .25)], 14); o.lathe('globe', [(0, .02), (.09, .06), (.08, .2), (0, .24)], 8); o.tube('fer', [(0, .4, 0), (0, 3.4, 0)], .012, 4)
o = new('pots'); [[o.lathe('terrecuite', [(.12, y), (.17, y + .26), (.14, y + .26), (.13, y + .2), (0, y + .2)], 10, (x, z)) for y in np.arange(0, .09 * n, .09)] for x, z, n in ((0, 0, 7), (.38, .06, 5), (-.36, .1, 8), (.12, .4, 4), (-.2, -.36, 3))]
o = new('brouette'); P = np.array([[(x * (1 - .25 * k), .32 + .3 * (1 - k), z * (1 - .3 * k)) for x, z in ((-.45, -.32), (.5, -.3), (.5, .3), (-.45, .32), (-.45, -.32))] for k in (0, 1)]); o.grid('fer_vert', P); o.grid('fer_vert', P, None, True); o.bx('fer_vert', 0, .31, 0, .68, .02, .44); [o.tube('bois', [(.85, .2, s * .08), (-1.0, .58, s * .34)], .022, 5) for s in (-1, 1)]; [o.tube('fer', [(-.4, .42, s * .24), (-.45, 0, s * .28)], .014, 4) for s in (-1, 1)]; q = Part(); q.lathe('pneu', [(.12, -.04), (.2, -.04), (.2, .04), (.12, .04)], 14); [o.raw(k[2], np.stack([V[:, 0], V[:, 2], V[:, 1]], 1) + (.85, .2, 0), np.stack([N[:, 0], N[:, 2], N[:, 1]], 1), U_, T) for k in q.d for V, N, U_, T in [q.arrays(k)]]; o.grid('terre', np.array([[(x, .60 + .1 * math.cos(x * 3) * math.cos(z * 4), z) for z in np.linspace(-.28, .28, 5)] for x in np.linspace(-.42, .46, 6)]), None, False)
o = new('chassis_froid'); o.bx('bois', 0, 0, .55, 2.6, .5, .05); o.bx('bois', 0, 0, -.55, 2.6, .3, .05); [o.raw('bois', [(s * 1.3, 0, -.55), (s * 1.3, 0, .55), (s * 1.3, .5, .55), (s * 1.3, .3, -.55)], [(s, 0, 0)] * 4, [(0, 0), (1, 0), (1, .5), (0, .3)], [[0, 1, 2], [0, 2, 3]]) for s in (-1, 1)]; [o.quad('verre_sale', (x - .41, .32, -.56), (x + .41, .32, -.56), (x + .41, .52, .56), (x - .41, .52, .56), (0, 1, -.2), FULL, K0) for x in (-.86, 0)]; [o.bx('blanc', x, .33, 0, .05, .04, 1.1) for x in (-1.28, -.43, .43, 1.28)]; o.quad('terre', (.43, .12, -.5), (1.27, .12, -.5), (1.27, .14, .5), (.43, .14, .5), (0, 1, 0), None, K0)
o = new('engrais'); [([o.bx('bois', 0, .11, z, 1.2, .025, .13) for z in (-.34, 0, .34)], [o.bx('bois', x, 0, 0, .1, .11, .8) for x in (-.5, 0, .5)])]
for j in range(5):
    for i in range(2 if j < 4 else 1): q = Part(); P = np.array([[(x, .08 + .08 * (1 - abs(x / .3) ** 4) ** .5 * math.sin(a) if abs(x) < .3 else .08, z_ * math.cos(a)) for a in np.linspace(0, 2 * pi, 11)] for x, z_ in ((-.3, .30), (-.27, .37), (0, .39), (.27, .37), (.3, .30))]); q.grid('sac_engrais', P, None, False, True); o.place(q, (i - .5) * .58 if j < 4 else 0, .135 + j * .155, u(-.02, .02), 90 * 0 + u(-4, 4))
o = new('gaz'); o.bx('fer', 0, .02, 0, 1.6, .05, .7)
for x in (-.58, -.2, .2, .58): o.lathe('orange_use', [(.0, .07), (.15, .09), (.155, .14), (.155, 1.1), (.12, 1.25), (.05, 1.32), (0, 1.33)], 12, (x, 0)); o.lathe('acier', [(.05, 1.32), (.06, 1.5), (0, 1.5)], 8, (x, 0))
[o.tube('fer', [(-.8, y, z), (.8, y, z)], .015, 5) for y in (.5, 1.0) for z in (-.2, .2)]; [o.tube('fer', [(x, .05, .2), (x, 1.05, .2), (x, 1.05, -.2), (x, .05, -.2)], .018, 5) for x in (-.8, .8)]
o = new('compost'); [o.bx('bois', 0, .08 + .2 * i, s * .95, 2.6, .14, .05) for i in range(5) for s in (-1, 1)]; [o.bx('bois', -1.3, .08 + .2 * i, 0, .05, .14, 1.9) for i in range(5)]; P = np.array([[(x, .75 * (1 - (abs(x) / 1.5) ** 3) * (1 - .5 * (abs(z) / .95) ** 2) + .08 * math.sin(x * 5 + z * 4), z) for z in np.linspace(-.92, .92, 9)] for x in np.linspace(-1.25, 1.5, 12)]); o.grid('compost', P)

# ---------------------------------------------------------------- boiler house, water tower, tram stop
o = new('chaudiere'); q = Part(); q.lathe('fonte_brune', [(1.02, -2.1), (1.12, -2.1), (1.12, -1.96), (1.06, -1.94), (1.06, -.05), (1.10, -.04), (1.10, .04), (1.06, .05), (1.06, 1.94), (1.12, 1.96), (1.12, 2.1), (1.02, 2.1)], 24)
for k in q.d: V, N, U_, T = q.arrays(k); f = lambda a: np.stack([a[:, 0], a[:, 2], a[:, 1]], 1); o.raw(k[2], f(V) + (0, 1.45, 0), f(N), U_, T)

for s in (-1, 1): # the flat ends, plates with a ring of rivets
    ring = [(1.05 * math.cos(t), 1.45 + 1.05 * math.sin(t), s * 2.06) for t in np.linspace(0, 2 * pi, 25)[:-1]]; V = [(0, 1.45, s * 2.06)] + ring; o.raw('fer', V, [(0, 0, s)] * 25, [(p[0] * .6, p[1] * .6) for p in V], [t for i in range(24) for t in ([0, 1 + i, 1 + (i + 1) % 24], [0, 1 + (i + 1) % 24, 1 + i])[::1 if s > 0 else 1][(0 if s < 0 else 1):(1 if s < 0 else 2)]])
    [o.bx('fonte_brune', .93 * math.cos(t), 1.43 + .93 * math.sin(t), s * 2.075, .045, .045, .03) for t in np.linspace(0, 2 * pi, 21)[:-1]]; o.bx('fonte_brune', 0, 1.9, s * 2.075, .34, .34, .04)
o.bx('brique', 0, 0, 0, 2.4, .8, 4.1); [o.bx('fer', x, .95, -2.14, .62, .5, .08) for x in (-.4, .4)]; [o.quad('braise', (x - .2, 1.05, -2.19), (x + .2, 1.05, -2.19), (x + .2, 1.3, -2.19), (x - .2, 1.3, -2.19), (0, 0, -1), None, K0) for x in (-.4, .4)]; [o.lathe('laiton', [(0, 0), (.13, .0), (.13, .05), (0, .05)], 12, (0, 0)) for _ in ()]; pipe(o, 'rouille', [(0, 2.5, .8), (0, 3.6, .8), (0, 3.9, 1.1), (0, 3.9, 2.6)], .22, 12); pipe(o, 'rouge', [(.6, 2.3, -1), (.6, 3.2, -1), (.6, 3.2, 2.6)], .09, 8)
o = new('charbon'); P = np.array([[(x, 1.15 * max(0, 1 - (x * x / 4.4 + z * z / 2.4)) ** .8 + .06 * math.sin(x * 7 + z * 5) * math.sin(z * 9) - .04, z) for z in np.linspace(-1.55, 1.55, 13)] for x in np.linspace(-2.1, 2.1, 17)]); o.grid('charbon', P); [o.bx('charbon', u(-2.4, 2.4), .0, u(-1.9, 1.9), u(.08, .2), u(.06, .14), u(.08, .2), '', u(0, 90)) for _ in range(26)]
def tent(name, mat):
    # a ridge tent of the triage post: canvas slack between its poles, guy ropes, one end tied open
    o = new(name); TW, TD = 2.3, 3.1; zs = np.linspace(-TD, TD, 19); prof = [(-1, 0), (-1.02, .55), (-1.01, 1.1), (-1.0, 1.62), (-.8, 1.93), (-.55, 2.27), (-.28, 2.62), (0, 2.96)]; prof = prof + [(-a, b) for a, b in prof[-2::-1]]
    P = np.array([[(x * TW + .05 * math.sin(z * 5.3 + y * 1.7 + (x > 0) * 2) * (0 < y < 1.6) + np.sign(x) * .05 * math.sin(z * 11 + y * 5) * (y < 1.6), y - .10 * abs(math.sin(z / TD * pi * 1.0)) * (y > 1.7) - .05 * abs(math.sin(z * 2.4)) * (1.5 < y < 2.8), z) for x, y in prof] for z in zs]); o.grid(mat, P); o.grid(mat, P * (.995, .997, .999), None, True)
    E = P[-1]; [o.raw(mat, [(0, 1.2, TD - .02 * s)] + [tuple(p) for p in E], [(0, 0, s)] * (len(E) + 1), [(0, 1.2)] + [(p[0], p[1]) for p in E], [[0, i, i + 1] for i in range(1, len(E))]) for s in (-1, 1)]
    for s in (-1, 1): # the flaps, folded back
        F = np.array([[(s * (TW * (1 - t * (.34 + .10 * math.sin(h * 2.2))) + .03), h, -TD - .05 - .16 * abs(math.sin(t * 9 + h))) for h in (.02, .6, 1.2, 1.7)] for t in np.linspace(0, 1, 8)]); o.grid(mat, F); o.grid(mat, F + (0, 0, .01), None, True); T_ = [(s * TW, 1.62, -TD), (s * .1, 2.9, -TD), (s * TW * .62, 1.7, -TD - .12)]; [o.raw(mat, T_, [(0, 0, q)] * 3, [(p[0], p[1]) for p in T_], [[0, 1, 2]]) for q in (-1, 1)]
    [o.tube('bois', [(0, 0, z), (0, 2.95, z)], .035, 6) for z in (-TD + .06, 0, TD - .06)]; [(o.tube('jute', [(s * TW, 1.6, z), (s * (TW + 1.1), .02, z * 1.08)], .010, 3), o.bx('bois', s * (TW + 1.1), 0, z * 1.08, .05, .16, .05)) for s in (-1, 1) for z in (-TD, -1, 1, TD)]; o.bx('toile_kaki', 0, .005, 0, TW * 2, .012, TD * 2)
tent('tente_soin', 'toile_soin'); tent('tente_lueur', 'toile_lueur')
o = new('cheminee'); a_ = np.linspace(0, 1, 12); o.lathe('brique', [(1.6, 0), (1.6, 2.4), (1.45, 2.5)] + [(1.35 - .5 * t, 2.5 + 18 * t) for t in a_] + [(1.05, 20.7), (1.05, 21.3), (.62, 21.3), (.62, 20.6)], 16); [o.lathe('fer', [(1.36 - .5 * t, 2.5 + 18 * t), (1.40 - .5 * t, 2.5 + 18 * t), (1.40 - .5 * t, 2.62 + 18 * t), (1.36 - .5 * t, 2.62 + 18 * t)], 16) for t in (.2, .4, .6, .8)]
o = new('chateau_eau'); [bar(o, 'grue', (x * 2.6, 0, z * 2.6), (x * 2.0, 8.2, z * 2.0), .26) for x in (-1, 1) for z in (-1, 1)]
for y0, y1 in ((.6, 4.2), (4.2, 7.9)):
    k = lambda y: 2.6 - .6 * y / 8.2
    for (a, b), (c, d) in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))): bar(o, 'grue', (a * k(y0), y0, b * k(y0)), (c * k(y1), y1, d * k(y1)), .08); bar(o, 'grue', (c * k(y0), y0, d * k(y0)), (a * k(y1), y1, b * k(y1)), .08); bar(o, 'grue', (a * k(y1), y1, b * k(y1)), (c * k(y1), y1, d * k(y1)), .14)
o.bx('tole_larmee', 0, 8.15, 0, 7.2, .1, 7.2); rail(o, 'grue', [(-3.55, 8.25, -3.55), (3.55, 8.25, -3.55), (3.55, 8.25, 3.55), (-3.55, 8.25, 3.55), (-3.55, 8.25, -3.55)], 1.0, 1.75); o.lathe('cuve_peinte', [(2.1, 8.25), (2.1, 11.6), (2.2, 11.65), (.2, 12.7), (0, 12.72)], 24); [o.lathe('fer', [(2.1, y), (2.14, y), (2.14, y + .08), (2.1, y + .08)], 24) for y in (8.9, 10., 11.1)]; pipe(o, 'rouille', [(0, 0, 0), (0, 8.2, 0)], .14, 8)
o = new('abri_tram'); [o.lathe('fonte_verte', [(.12, 0), (.12, .2), (.06, .35), (.055, 2.7), (.11, 2.85), (.11, 2.95)], 10, (x, z)) for x in (-4.4, -1.5, 1.5, 4.4) for z in (-1.0, 1.1)]; o.bx('fonte_verte', 0, 2.95, 0, 9.6, .2, 3.1); o.bx('zinc', 0, 3.15, 0, 9.9, .06, 3.4); [o.bx('boiserie_blanche', x, 2.72, -1.5, .5, .25, .03) for x in np.arange(-4.5, 4.6, .6)]; [o.quad('verre_sale', (a, .5, 1.12), (b, .5, 1.12), (b, 2.5, 1.12), (a, 2.5, 1.12), (0, 0, s), FULL, K0) for a, b in ((-4.3, -1.6), (-1.4, 1.4), (1.6, 4.3)) for s in (-1, 1)]; o.bx('fonte_verte', 0, .42, 1.12, 8.8, .08, .06); [o.bx('latte', x, .46, .6, 2.4, .05, .42) for x in (-2.9, 2.9)]; [o.bx('fonte_verte', x + k, 0, .6, .06, .46, .36) for x in (-2.9, 2.9) for k in (-.9, .9)]; o.bx('enseigne_serres', 0, 0, 0, .01, .01, .01)
o.quad('enseigne_serres', (-1.6, 2.95, -1.58), (1.6, 2.95, -1.58), (1.6, 3.75, -1.58), (-1.6, 3.75, -1.58), (0, 0, -1), [(.002, .627), (.498, .627), (.498, .748), (.002, .748)], K0)
def side(o, x0, x1, y0, y1, z, wins, skin, s): # a tram's flank with its windows
    o.bx(skin, (x0 + x1) / 2, y0, z, x1 - x0, .85, .06); o.bx(skin, (x0 + x1) / 2, y1 - .35, z, x1 - x0, .35, .06); w = (x1 - x0) / wins
    for i in range(wins + 1): o.bx(skin, x0 + i * w, y0, z, .12, y1 - y0, .07)
    for i in range(wins): a, b = x0 + i * w, x0 + (i + 1) * w; (i * 5 + s) % 4 and o.quad('vitre_auto', (a, y0 + .85, z + s * .02), (b, y0 + .85, z + s * .02), (b, y1 - .35, z + s * .02), (a, y1 - .35, z + s * .02), (0, 0, s), FULL, K0)
o = new('tram'); [side(o, -5.2, 5.2, .95, 3.1, s * 1.1, 8, 'tram_creme', s) for s in (-1, 1)]; [o.bx('tram_vert', 0, .75, s * 1.1, 10.6, .75, .09) for s in (-1, 1)]; [(o.bx('tram_vert', s * 5.5, .75, 0, .5, 1.1, 2.1), o.bx('tram_creme', s * 5.45, 2.75, 0, .5, .35, 2.1), o.quad('vitre_auto_brisee', (s * 5.76, 1.85, -.9), (s * 5.76, 1.85, .9), (s * 5.7, 2.75, .9), (s * 5.7, 2.75, -.9), (s, 0, 0), FULL, K0), [o.bx('tram_creme', s * 5.6, 1.8, z, .14, 1.0, .14) for z in (-1, 1)], o.bx('phare', s * 5.78, 1.25, 0, .06, .3, .3)) for s in (-1, 1)]; o.bx('noir_mat', 0, .45, 0, 9.6, .4, 1.6); o.bx('tram_creme', 0, 3.1, 0, 11.4, .12, 2.5); o.bx('tram_creme', 0, 3.22, 0, 8, .3, 1.5); o.bx('bois', 0, .95, 0, 10.6, .06, 2.1); [o.bx('noir_mat', x, .1, z * .72, .8, .66, .12) for x in (-2.6, -1.5, 1.5, 2.6) for z in (-1, 1)]; [o.bx('latte', x, 1.4, z * .7, .9, .06, .5) for x in (-3.9, -2.6, -1.3, 0, 1.3, 2.6, 3.9) for z in (-1, 1)]; pipe(o, 'noir_mat', [(1, 3.5, 0), (-.2, 4.4, 0), (1.0, 5.4, 0)], .03, 5); bar(o, 'noir_mat', (1, 5.42, -.7), (1, 5.42, .7), .05)
o = new('poteau_tram'); o.lathe('fonte_verte', [(.2, 0), (.2, .5), (.11, .7), (.08, 7)], 10); o.tube('fonte_verte', [(0, 6.4, 0), (0, 6.6, -1.6), (0, 6.5, -3.4)], .035, 5); o.tube('fer', [(0, 6.95, 0), (0, 6.5, -3.4)], .012, 3)
def gate(name, open_): # one leaf of the park gate, 3.4 m, hinge at x = 0
    o = new(name); q = Part(); q.bx('fonte_verte', 1.7, .12, 0, 3.4, .07, .06); q.bx('fonte_verte', 1.7, 2.2, 0, 3.4, .06, .05); q.bx('fonte_verte', 1.7, 1.0, 0, 3.4, .05, .05); [q.tube('fonte_verte', [(x, .1, 0), (x, 2.7 + .5 * math.sin(x / 3.4 * pi * .5), 0)], .014, 5) for x in np.linspace(.08, 3.32, 20)]; [q.lathe('laiton', [(0, 0), (.03, .03), (0, .16)], 5, (0, 0)) for _ in ()]; q.bx('fonte_verte', .04, 0, 0, .09, 3.2, .09); o.place(q, 0, 0, 0, open_)
gate('grille_g', -62); gate('grille_d', 180 + 40)
o = new('pilier'); o.bx('pierre_b', 0, 0, 0, 1.2, .5, 1.2); o.bx('pierre_a', 0, .5, 0, 1.0, 3.0, 1.0); o.bx('pierre_b', 0, 3.5, 0, 1.3, .22, 1.3); o.lathe('pierre_b', [(.34, 3.72), (.2, 3.85), (.42, 4.15), (.42, 4.4), (.2, 4.7), (0, 4.75)], 14)
o = new('bassin_coeur'); o.lathe('pierre_b', [(1.5, 0), (1.5, .5), (1.2, .6), (1.0, 1.1), (1.15, 1.3)], 16); o.lathe('pierre_b', [(1.15, 1.3), (1.9, 1.7), (2.0, 1.85), (1.7, 1.8), (0, 1.5)], 20, (0, 0), .4, 4.9); ROOT = Part(); [ROOT.place(M['racines0'], 0, .9 * k, 0, 70 * k, .8 - .12 * k) for k in range(3)]; o.place(ROOT, 0, .6, 0); [o.tube('racine', [(math.cos(a) * 2.8, -.1, math.sin(a) * 2.8), (math.cos(a + .3) * 1.7, .7, math.sin(a + .3) * 1.7), (math.cos(a + .9) * 1.3, 1.7, math.sin(a + .9) * 1.3), (math.cos(a + 1.7) * .7, 2.8, math.sin(a + 1.7) * .7), (math.cos(a + 2.4) * .35, 3.7, math.sin(a + 2.4) * .35)], [.2, .19, .16, .12, .05], 7) for a in np.linspace(0, 6.28, 8)[:-1]]; o.place(M['excroissance1'], 0, 1.5, 0, 0, .8); o.place(M['excroissance0'], .2, 2.9, .1, 0, .7)
o = new('pergola'); [o.bx('bois', x, 0, z, .14, 2.5, .14) for x in (-2, 0, 2) for z in (-1.3, 1.3)]; [o.bx('bois', 0, 2.5, z, 4.6, .16, .1) for z in (-1.3, 1.3)]; [o.bx('bois', x, 2.66, 0, .07, .12, 3.4) for x in np.linspace(-2.2, 2.2, 9)]; [foliage(o, 'feuille_lierre', [(u(-2.2, 2.2), u(2.5, 2.9), u(-1.6, 1.6)) for _ in range(200)], [(0, 1, 0)] * 200, .17, 260)]
o = new('panneau_jardin'); [o.bx('bois', x, 0, 0, .09, 1.7, .09) for x in (-.75, .75)]; o.quad('enseigne_serres', (-.8, 1.0, -.06), (.8, 1.0, -.06), (.8, 1.4, -.06), (-.8, 1.4, -.06), (0, 0, -1), [(.502, .627), (.998, .627), (.998, .748), (.502, .748)], K0); o.bx('bois', 0, .98, 0, 1.7, .5, .07)
o = new('fane'); [blade(o, 'feuille_morte', (u(-.4, .4), .01, u(-.4, .4)), (u(-1, 1), u(.05, .9), u(-1, 1)), u(.3, .7), .05, .5, .3) for _ in range(20)]
print(save_kit(M, OUT + 'kit.bin')); print(' '.join(sorted({k[2] for q in M.values() for k in q.d}))); print({n: sum(sum(len(t) for t in L[3]) for L in q.d.values()) for n, q in M.items()})

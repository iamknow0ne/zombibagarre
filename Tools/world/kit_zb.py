#!/usr/bin/env python3
"""The things Saint-Roch needs that no library has: church, fountain, bandstand, petrol station, checkpoint, lamps, signs.
Writes Assets/StreamingAssets/Town/kit_zb.bin. Fronts face -z, x runs along the wall. Run with Tools/.venv/bin/python."""
import math, os, sys
import numpy as np
from shapely.geometry import Polygon, box as sbox
from meshlib import Part, save_kit, K0, FULL
HERE = os.path.dirname(os.path.abspath(__file__)); M = {}; R = np.random.RandomState(3); pi = math.pi
def new(n): M[n] = Part(); return M[n]
def rot(o, yaw, x=0, y=0, z=0): q = Part(); q.place(o, x, y, z, yaw); return q
def arch(w, h, n=8, pointed=True, x=0, y=0):
    """Outline of a door or window: straight sides, then a pointed (or round) head. h is the full height."""
    r = w if pointed else w / 2; top = math.sqrt(r * r - (w / 2) ** 2) if pointed else w / 2; s = h - top; L = [(-w / 2, 0), (w / 2, 0)]
    if pointed: L += [(-w / 2 + r * math.cos(a), s + r * math.sin(a)) for a in np.linspace(0, pi / 3, n)] + [(w / 2 - r * math.cos(a), s + r * math.sin(a)) for a in np.linspace(pi / 3, 0, n)[1:]]
    else: L += [(w / 2 * math.cos(a), s + w / 2 * math.sin(a)) for a in np.linspace(0, pi, n * 2)]
    return [(px + x, py + y) for px, py in L]
def grow(pts, d): return list(Polygon(pts).buffer(d, join_style='mitre').exterior.coords)[:-1]
def frame(o, mat, pts, wide, z0, z1): o.plate(mat, Polygon(grow(pts, wide)).difference(Polygon(pts)).buffer(0), z0, z1) if False else ring(o, mat, pts, wide, z0, z1)
def ring(o, mat, inner, wide, z0, z1):
    g = Polygon(grow(inner, wide), [inner]); shape(o, mat, g, z0, z1)
def shape(o, mat, g, z0, z1):
    """Slab with holes, cut from a flat drawing (x, y), between two depths."""
    from meshlib import triangulate, orient; g = orient(g, 1.); v, t = triangulate(g)
    for z, n in ((z0, -1), (z1, 1)): o.raw(mat, np.c_[v, np.full(len(v), z)], np.tile((0, 0, n), (len(v), 1)), v, t)
    for r in [g.exterior, *g.interiors]:
        c = np.asarray(r.coords); u = 0
        for a, b in zip(c[:-1], c[1:]):
            d = b - a; l = np.hypot(*d)
            if l > 1e-4: o.quad(mat, (*a, z0), (*b, z0), (*b, z1), (*a, z1), (d[1], -d[0], 0), [(u, 0), (u + l, 0), (u + l, abs(z1 - z0)), (u, abs(z1 - z0))], K0); u += l
def extrude(o, mat, pts, x0, x1, caps=True, smooth=True):
    """A closed section (z, y) drawn out along x."""
    p = np.array(pts + pts[:1], float); P = np.stack([np.c_[np.full(len(p), x), p[:, 1], p[:, 0]] for x in np.linspace(x0, x1, max(2, int(abs(x1 - x0) / .8) + 1))])
    c = np.array(pts).mean(0); u = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); xs = P[:, 0, 0]
    N = np.gradient(p, axis=0); N[0] = N[-1] = p[1] - p[-2]; N = np.stack([-N[:, 1], N[:, 0]], 1); N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-9
    if ((p - c) * N).sum() < 0: N = -N
    r, k = P.shape[:2]; NN = np.tile(np.c_[np.zeros(k), N[:, 1], N[:, 0]], (r, 1)); U = np.stack([np.tile(u, r), np.repeat(xs, k)], 1); i = np.arange(r * k).reshape(r, k); T = np.stack([i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[:-1, :-1], i[1:, 1:], i[1:, :-1]], -1).reshape(-1, 3); o.raw(mat, P.reshape(-1, 3), NN, U, T)
    if caps:
        for x, s in ((x0, -1), (x1, 1)): k = len(pts); o.raw(mat, np.r_[[(x, c[1], c[0])], np.c_[np.full(k, x), p[:-1, 1], p[:-1, 0]]], np.tile((np.sign(x1 - x0) * s, 0, 0), (k + 1, 1)), np.r_[[c], p[:-1]], [[0, j + 1, (j + 1) % k + 1] for j in range(k)])
def rrect(w, h, r, y0=0, n=4): # rounded rectangle section (z, y)
    L = []
    for cx, cy, a0 in ((w / 2 - r, y0 + h - r, 0), (-w / 2 + r, y0 + h - r, pi / 2), (-w / 2 + r, y0 + r, pi), (w / 2 - r, y0 + r, 1.5 * pi)): L += [(cx + r * math.cos(a0 + a), cy + r * math.sin(a0 + a)) for a in np.linspace(0, pi / 2, n + 1)]
    return L
def wheel(o, x, y, z, r, w, side):
    q = Part(); q.lathe('pneu', [(r * .6, -w / 2), (r * .9, -w / 2), (r, -w * .32), (r, w * .32), (r * .9, w / 2), (r * .6, w / 2)], 22); q.lathe('jante', [(r * .62, w * .42), (r * .5, w * .2), (r * .2, w * .28), (0, w * .3)], 16)
    for k in q.d: V, N, U, T = q.arrays(k); f = lambda a: np.stack([a[:, 0], a[:, 2] * -side, a[:, 1] * side], 1); o.raw(k[2], f(V) + (x, y, z), f(N), U, T)

# ---------------------------------------------------------------- parts of houses
o = new('descente'); o.lathe('zinc', [(.045, 0), (.045, 1)], 10)
o = new('planches')
for i, y in enumerate((.1, .55, .98, 1.4, 1.84)): a = R.uniform(-5, 5); q = Part(); q.bx('bois', 0, -.09, 0, 1.32, .19, .03); th = math.radians(a); V = {}; [o.raw(k[2], (lambda v: np.stack([v[:, 0] * math.cos(th) - v[:, 1] * math.sin(th), v[:, 0] * math.sin(th) + v[:, 1] * math.cos(th) + y, v[:, 2] - .02 * (i % 2)], 1))(q.arrays(k)[0]), q.arrays(k)[1], q.arrays(k)[2] + i * .37, q.arrays(k)[3]) for k in q.d]
o = new('velux'); [o.bx('alu', x, -.02, 0, .07, .1, 1.18) for x in (-.39, .39)]; [o.bx('alu', 0, -.02, z, .78, .1, .07) for z in (-.56, .56)]; o.quad('vitre_auto', (-.36, .05, -.53), (.36, .05, -.53), (.36, .05, .53), (-.36, .05, .53), (0, 1, 0), None, K0)
def cross(s, t): return [(-t, -s), (t, -s), (t, -t), (s, -t), (s, t), (t, t), (t, s), (-t, s), (-t, t), (-s, t), (-s, -t), (-t, -t)]
o = new('croix'); q = Part(); q.plate('noir_mat', cross(.46, .17), -.06, .06)
for k_, m_ in ((.43, 'neon_vert'), (.31, 'noir_mat'), (.27, 'neon_vert'), (.14, 'noir_mat')): q.plate(m_, cross(k_, k_ * .36), -.07 - (.43 - k_) * .02, .07 + (.43 - k_) * .02)
o.place(q, 0, 0, -.72, 90); o.bx('fer', 0, .1, -.13, .05, .05, .3); o.bx('fer', 0, -.18, -.13, .05, .05, .3)
o = new('carotte'); q = Part(); q.plate('rouge', [(0, -.55), (.22, 0), (0, .55), (-.22, 0)], -.05, .05); q.plate('neon_rouge', [(0, -.44), (.17, 0), (0, .44), (-.17, 0)], -.06, .06); q.plate('blanc', [(-.13, -.07), (.13, -.07), (.13, .07), (-.13, .07)], -.065, .065); o.place(q, 0, 0, -.42, 90); o.bx('fer', 0, 0, -.13, .04, .04, .26)

# ---------------------------------------------------------------- lamps
G = 'fonte_verte'
o = new('candelabre_zb'); o.lathe(G, [(.19, 0), (.19, .12), (.15, .2), (.14, .72), (.17, .78), (.12, .86), (.085, 1.1), (.075, 2.6), (.1, 2.68), (.07, 2.76), (.058, 5.6), (.085, 5.66), (.05, 5.75)], 14); o.tube(G, [(0, 5.6, 0), (0, 6.1, -.05), (0, 6.42, -.3), (0, 6.5, -.75), (0, 6.42, -1.2), (0, 6.32, -1.5)], [.05, .045, .04, .038, .036, .034], 8); o.tube(G, [(0, 5.75, -.04), (0, 5.95, -.45), (0, 6.3, -.7), (0, 6.42, -.95)], .016, 6)
o.lathe(G, [(.0, 6.42), (.09, 6.40), (.13, 6.30), (.27, 6.20), (.29, 6.15), (.26, 6.15)], 18, (0, -1.55)); o.lathe('lampe', [(.0, 6.06), (.12, 6.08), (.2, 6.13), (.25, 6.16)], 16, (0, -1.55))
o = new('lanterne'); o.lathe(G, [(.17, 0), (.17, .1), (.12, .2), (.11, .6), (.14, .66), (.07, .8), (.055, 2.9), (.09, 3.0), (.05, 3.1)], 12)
for i in range(4): a = i * pi / 2 + pi / 4; o.tube(G, [(.10 * math.cos(a), 3.15, .10 * math.sin(a)), (.21 * math.cos(a), 3.72, .21 * math.sin(a))], .012, 5)
o.lathe('globe', [(.0, 3.2), (.075, 3.22), (.13, 3.6), (.12, 3.68), (0, 3.7)], 8); o.lathe(G, [(.27, 3.70), (.29, 3.74), (.16, 3.92), (.07, 3.98), (.05, 4.08), (0, 4.12)], 8); o.lathe(G, [(.12, 3.12), (.13, 3.16), (.05, 3.1)], 8)
o = new('console_zb'); o.bx(G, 0, -.35, -.02, .16, .6, .05); o.tube(G, [(0, .1, -.03), (0, .34, -.12), (0, .44, -.4), (0, .38, -.7)], .022, 7); o.tube(G, [(0, -.25, -.03), (0, .0, -.2), (0, .3, -.32)], .014, 6); o.lathe('globe', [(0, .02), (.06, .04), (.11, .26), (0, .28)], 8, (0, -.72)); o.lathe(G, [(.21, .27), (.22, .30), (.1, .42), (0, .46)], 8, (0, -.72))
o = new('projecteur_mat'); o.lathe('kaki', [(.05, 0), (.045, 4.9)], 8)
for i in range(3): a = i * 2 * pi / 3; o.tube('kaki', [(.75 * math.cos(a), .0, .75 * math.sin(a)), (0, 1.3, 0)], .02, 5)
o.bx('kaki', 0, 4.86, 0, 1.3, .06, .06)
for x in (-.42, .42): o.bx('noir_mat', x, 4.92, -.08, .52, .4, .16); o.quad('projecteur', (x - .22, 4.97, -.165), (x + .22, 4.97, -.165), (x + .22, 5.27, -.165), (x - .22, 5.27, -.165), (0, -.2, -1), None, K0)
o.tube('noir_mat', [(0, 4.8, .06), (.05, 2.5, .08), (.02, .4, .1), (.4, .02, .5), (1.2, .02, .7)], .014, 5)

# ---------------------------------------------------------------- the square
W_ = 'pierre'; o = new('fontaine'); a8 = lambda r, y: (r, y)
o.lathe(W_, [(4.6, 0), (4.6, .16), (4.2, .16), (4.2, .30), (3.95, .30)], 8); o.lathe(W_, [(3.95, .30), (3.9, .42), (3.72, .5), (3.72, .82), (3.86, .92), (3.98, .98), (3.98, 1.08), (3.4, 1.08), (3.4, .5), (0, .5)], 8); o.lathe('eau', [(3.41, .92), (0, .92)], 32)
o.lathe(W_, [(1.0, .5), (1.0, 1.1), (.8, 1.2), (.62, 1.5), (.55, 1.9), (.7, 2.05), (1.0, 2.12), (1.55, 2.32), (1.62, 2.42), (1.5, 2.44), (.4, 2.30)], 24); o.lathe('eau', [(1.5, 2.40), (0, 2.40)], 24); o.lathe(W_, [(.42, 2.3), (.34, 2.6), (.26, 3.1), (.34, 3.2), (.6, 3.28), (.88, 3.42), (.92, 3.5), (.84, 3.51), (.25, 3.4)], 20); o.lathe(W_, [(.25, 3.4), (.2, 3.7), (.28, 3.8), (.22, 3.95), (.3, 4.05), (.34, 4.25), (.26, 4.5), (.12, 4.62), (.1, 4.75), (0, 4.9)], 16)
for i in range(4): a = i * pi / 2 + .4; c, s = math.cos(a), math.sin(a); o.tube('bronze', [(.6 * c, 1.72, .6 * s), (.86 * c, 1.76, .86 * s), (1.0 * c, 1.70, 1.0 * s)], [.05, .04, .045], 8)
o = new('grille'); g = Polygon([(-.75, -.75), (.75, -.75), (.75, .75), (-.75, .75)], [[(.24 * math.cos(a), .24 * math.sin(a)) for a in np.linspace(0, 2 * pi, 17)[:-1]]]); bars = g
for r in (.36, .48, .60): bars = bars.difference(Polygon([(1.0 * r * math.cos(a) * 1.1, r * math.sin(a) * 1.1) for a in np.linspace(0, 2 * pi, 33)]).difference(Polygon([((r - .05) * math.cos(a) * 1.1, (r - .05) * math.sin(a) * 1.1) for a in np.linspace(0, 2 * pi, 33)])).difference(sbox(-.03, -1, .03, 1)).difference(sbox(-1, -.03, 1, .03)))
from meshlib import polys
for p in polys(bars): o.prism('fonte_brune', p, -.02, .02, None, K0, 0)
o = new('kiosque_musique'); o.lathe(W_, [(4.6, 0), (4.6, .95), (4.75, 1.0), (4.75, 1.1), (0, 1.1)], 8)
for i in range(8):
    a = (i) * pi / 4; c, s = math.cos(a), math.sin(a); o.lathe(G, [(.11, 1.1), (.11, 1.4), (.07, 1.5), (.055, 4.1), (.12, 4.25), (.12, 4.35)], 10, (4.35 * c, 4.35 * s)); b = a + pi / 4; p, q = np.array([4.35 * c, 4.35 * s]), np.array([4.35 * math.cos(b), 4.35 * math.sin(b)]); d = q - p; L = np.hypot(*d); d /= L
    o.box(G, ((p + q)[0] / 2, 4.2, (p + q)[1] / 2), d, L, .22, .08, K0)
    if i not in (6,):
        o.box(G, ((p + q)[0] / 2, 2.05, (p + q)[1] / 2), d, L, .05, .06, K0); [o.box(G, (*(p + d * L * (j + .5) / 14)[:1], 1.1, (p + d * L * (j + .5) / 14)[1]), d, .02, .95, .02, K0) for j in range(14)]
    P_ = lambda r, y, t: (r * math.cos(t), y, r * math.sin(t))
    for (r0, y0), (r1, y1) in (((5.1, 4.32), (3.2, 5.3)), ((3.2, 5.3), (1.2, 5.75)), ((1.2, 5.75), (.0, 6.6))): n = np.cross(np.subtract(P_(r0, y0, b), P_(r0, y0, a)), np.subtract(P_(r1, y1, a), P_(r0, y0, a))); n = n if n[1] > 0 else -n; o.quad('zinc', P_(r0, y0, a), P_(r0, y0, b), P_(r1, y1, b), P_(r1, y1, a), n, None, K0); o.quad('boiserie_blanche', P_(r0, y0 - .06, a), P_(r0, y0 - .06, b), P_(r1, y1 - .06, b), P_(r1, y1 - .06, a), -n, None, K0)
for i in range(4): o.bx(W_, 0, .22 * i, -(5.55 - .3 * i), 2.2, .22, .32 + .6)
for k_ in range(4):
  o = new('etal%d' % k_); [o.lathe('acier', [(.018, 0), (.018, 2.3 + (.25 if z > 0 else 0))], 6, (x, z)) for x in (-1.2, 1.2) for z in (-.8, .8)]; o.bx('bois', 0, .82, 0, 2.4, .04, 1.3); o.bx('toile_kaki', 0, .15, -.66, 2.4, .68, .02)
  xs = np.linspace(-1.35, 1.35, 13); zs = np.linspace(-1.05, .95, 7); P = np.array([[(x, 2.36 + .13 * (z + 1) - .07 * math.sin((x + 1.35) / 2.7 * pi * 4) ** 2 - .05 * math.sin((z + 1) / 2 * pi), z) for x in xs] for z in zs]); u = np.array([[(x * 1.1, (z + 1.05) / 2) for x in xs] for z in zs]); o.grid('banne%d' % k_, P, u); o.grid('banne%d' % k_, P - (0, .01, 0), u, True)

o = new('guirlande'); f_ = lambda x: -.55 * (1 - (x / 6) ** 2); o.tube('noir_mat', [(x, f_(x), 0) for x in np.linspace(-6, 6, 25)], .009, 4)
for i in range(30):
    x = -5.8 + i * .4; c = ('rouge', 'blanc', 'jaune', 'bleu')[i % 4]
    if i % 5 == 4: o.lathe('ampoule' if i % 10 == 4 else 'feu_eteint', [(0, f_(x) - .11), (.034, f_(x) - .08), (.03, f_(x) - .03), (0, f_(x))], 7, (x, 0)); continue
    if R.rand() < .12: continue
    y, tw = f_(x), R.uniform(-.09, .09); V = [(x - .13, y, 0), (x + .13, y, 0), (x + tw * .4, y - R.uniform(.24, .34), tw)]; [o.raw(c, V, [(0, 0, s)] * 3, [(0, 0), (.2, 0), (.1, .3)], [[0, 1, 2]]) for s in (-1, 1)]

# ---------------------------------------------------------------- church: tower porch, nave, apse
C = 'eglise_mur'; T_ = 'pierre_b'; o = new('eglise')
def wall_panel(w, h, holes, z0=0, z1=.55): q = Part(); shape(q, C, Polygon([(-w / 2, 0), (w / 2, 0), (w / 2, h), (-w / 2, h)], holes), z0, z1); return q
# tower, four faces
for i in range(4):
    door = arch(2.6, 4.6) if i == 0 else None; bel = [arch(1.05, 3.6, 6, True, x, 16.2) for x in (-1.15, 1.15)]; slit = arch(.55, 2.2, 5, True, 0, 9.6); holes = [slit, *bel] + ([door] if i == 0 else [])
    q = wall_panel(8, 21.5, holes, 0, .7)
    if i == 0:
        for k in range(3): ring(q, T_, arch(2.6 + k * .5, 4.6 + k * .45), .25, -.10 - .16 * (2 - k) * 0 - .13 * k, .1)
        q.quad('boiserie2', (-1.3, 0, .55), (1.3, 0, .55), (1.3, 4.6, .55), (-1.3, 4.6, .55), (0, 0, -1), None, K0); [q.bx('fer', 0, y, .5, 2.4, .09, .04) for y in (.8, 2.1, 3.2)]; q.bx('fer', 0, 0, .49, .05, 4.5, .04)
        shape(q, T_, Polygon([(-2.6, 4.9), (2.6, 4.9), (0, 7.6)], [[(-1.9, 5.15), (1.9, 5.15), (0, 7.1)]]), -.35, .02)
        cl = [(1.0 * math.cos(a), 13.4 + 1.0 * math.sin(a)) for a in np.linspace(0, 2 * pi, 29)[:-1]]; q.plate(T_, grow(cl, .16), -.12, .02); q.plate('neon_clock', cl, -.14, 0); [q.bx('noir_mat', .82 * math.sin(a), 13.4 + .82 * math.cos(a) - .07, -.16, .045, .14, .03) for a in np.linspace(0, 2 * pi, 13)[:-1]]
        q.raw('noir_mat', [(-.05, 13.4, -.17), (.05, 13.4, -.17), (.34, 14.0, -.17)], [(0, 0, -1)] * 3, [(0, 0)] * 3, [[0, 1, 2]]); q.raw('noir_mat', [(-.03, 13.36, -.17), (-.03, 13.46, -.17), (-.74, 13.2, -.17)], [(0, 0, -1)] * 3, [(0, 0)] * 3, [[0, 1, 2]])
    ring(q, T_, slit, .18, -.05, .1); q.quad('noir_mat', (-.3, 9.6, .5), (.3, 9.6, .5), (.3, 11.8, .5), (-.3, 11.8, .5), (0, 0, -1), None, K0)
    for b, x in zip(bel, (-1.15, 1.15)): ring(q, T_, b, .16, -.06, .1); [q.raw('ardoise', [(x - .52, 16.3 + j * .36, .1), (x + .52, 16.3 + j * .36, .1), (x + .52, 16.62 + j * .36, .5), (x - .52, 16.62 + j * .36, .5)], [(0, .7, -.7)] * 4, [(0, 0), (1, 0), (1, .5), (0, .5)], [[0, 1, 2], [0, 2, 3]]) for j in range(9)]
    for y in (.0, 8.6, 15.2, 21.1): q.bx(T_, 0, y, -.02, 8.5 if y else 8.6, .32 if y else .7, .4)
    for s in (-1, 1): q.bx(C, s * 3.75, 0, -.35, .9, 12.5, .9); q.raw(T_, [(s * 3.75 - .5, 12.5, -.82), (s * 3.75 + .5, 12.5, -.82), (s * 3.75 + .5, 13.6, .02), (s * 3.75 - .5, 13.6, .02)], [(0, .6, -.8)] * 4, [(0, 0), (1, 0), (1, 1.3), (0, 1.3)], [[0, 1, 2], [0, 2, 3]])
    a = math.radians(-90 * i); o.place(q, -4 * math.sin(math.radians(90 * i)), 0, 4 - 4 * math.cos(math.radians(90 * i)), 90 * i)
sp = [(4.35, 21.4), (3.6, 22.6), (2.2, 27), (.0, 37.5)]; SP = Part(); SP.lathe('ardoise', sp, 8, (0, 0), pi / 8); o.place(SP, 0, 0, 4); o.lathe('fer', [(.05, 37.2), (.04, 39.6)], 6, (0, 4)); o.bx('fer', 0, 38.7, 4, .9, .07, .07)
[o.lathe(T_, [(.35, 21.4), (.35, 22.4), (.0, 24.2)], 6, (x, 4 + z)) for x in (-3.8, 3.8) for z in (-3.8, 3.8)]
# nave
NW, NH, Z0, Z1, RH = 18., 9., 7.5, 30., 8.4; bays = 5; bl = (Z1 - Z0) / bays
for s, yw in ((-1, 90), (1, -90)):
    ws = [arch(1.5, 5.2, 7, True, -(Z1 - Z0) / 2 + bl * (j + .5), 2.6) for j in range(bays)]; q = wall_panel(Z1 - Z0, NH, ws, 0, .6)
    for w in ws:
        ring(q, T_, w, .2, -.06, .12); c = np.array(w); x0, x1 = c[:, 0].min(), c[:, 0].max(); q.quad('vitrail', (x0, 2.6, .38), (x1, 2.6, .38), (x1, 7.8, .38), (x0, 7.8, .38), (0, 0, -1), [(0, 0), (1, 0), (1, 1), (0, 1)], K0); q.bx(T_, (x0 + x1) / 2, 2.6, .3, .1, 4.4, .14)
    for j in range(bays + 1): x = -(Z1 - Z0) / 2 + bl * j; q.bx(C, x, 0, -.5, .85, 5.4, 1.1); q.raw(T_, [(x - .46, 5.4, -1.08), (x + .46, 5.4, -1.08), (x + .46, 6.9, .02), (x - .46, 6.9, .02)], [(0, .6, -.8)] * 4, [(0, 0), (1, 0), (1, 1.6), (0, 1.6)], [[0, 1, 2], [0, 2, 3]]); q.bx(C, x, 5.4, -.12, .8, 1.4, .3)
    q.bx(T_, 0, NH - .35, -.12, Z1 - Z0, .35, .5); q.bx(T_, 0, 0, -.06, Z1 - Z0, .8, .3); o.place(q, s * NW / 2, 0, (Z0 + Z1) / 2, yw)
    n = (s * RH, NW / 2, 0); o.quad('ardoise', (s * (NW / 2 + .4), NH - .35, Z0 - .2), (s * (NW / 2 + .4), NH - .35, Z1), (0, NH + RH, Z1), (0, NH + RH, Z0 - .2), n, [(0, 0), (Z1 - Z0, 0), (Z1 - Z0, 12.5), (0, 12.5)], K0)
o.plate(C, [(-NW / 2, 0), (NW / 2, 0), (NW / 2, NH), (0, NH + RH - .1), (-NW / 2, NH)], Z0, Z0 + .6); o.bx('zinc', 0, NH + RH - .08, (Z0 + Z1) / 2, .3, .16, Z1 - Z0)
# apse: half of an eight-sided ring
aps = [(NW / 2 * math.cos(a), Z1 + NW / 2 * .92 * math.sin(a)) for a in np.linspace(0, pi, 6)]
for (x0, z0), (x1, z1) in zip(aps[:-1], aps[1:]):
    d = np.array([x1 - x0, z1 - z0]); L = np.hypot(*d); w = arch(1.3, 4.8, 6, True, 0, 2.8); q = wall_panel(L, NH, [w], 0, .5); ring(q, T_, w, .18, -.06, .1); q.quad('vitrail', (-.65, 2.8, .35), (.65, 2.8, .35), (.65, 7.6, .35), (-.65, 7.6, .35), (0, 0, -1), FULL, K0); q.bx(T_, 0, NH - .35, -.1, L, .35, .45); q.bx(C, L / 2, 0, -.35, .8, 6.5, .9)
    m = np.array([(x0 + x1) / 2, (z0 + z1) / 2]); out = m - (0, Z1); out = out / np.hypot(*out); o.place(q, m[0], 0, m[1], math.degrees(math.atan2(-out[0], -out[1]))); n = np.cross((x1 - x0, 0, z1 - z0), (-x0, RH, Z1 - z0)); n = n if n[1] > 0 else -n; k = 1.05; V = [(x0 * k, NH - .35, Z1 + (z0 - Z1) * k), (x1 * k, NH - .35, Z1 + (z1 - Z1) * k), (0, NH + RH, Z1)]; o.raw('ardoise', V, [n / np.linalg.norm(n)] * 3, [(0, 0), (L, 0), (L / 2, 12)], [[0, 1, 2]])
for i in range(3): o.bx(T_, 0, -.1 + .13 * i, -1.5 + .42 * i, 6.4 - .5 * i, .16, 2.4 - .5 * i)
o = new('tombe'); o.bx('pierre', 0, 0, 0, .95, .22, 2.0); shape(o, 'pierre', Polygon(arch(.8, 1.15, 6, False)), .85, 1.0); o = new('croix_pierre'); o.bx('pierre', 0, 0, 0, .9, .3, .6); o.bx('pierre', 0, .3, 0, .2, 1.6, .18); o.bx('pierre', 0, 1.25, 0, .85, .2, .18)

# ---------------------------------------------------------------- petrol station and garage
o = new('auvent'); o.bx('blanc', 0, 4.6, 0, 13, .75, 7.4); o.bx('rouge', 0, 4.78, 0, 13.06, .26, 7.46); [o.bx('acier', x, 0, 0, .34, 4.6, .34) for x in (-3.4, 3.4)]; [o.quad('neon_blanc', (x - .6, 4.59, z - .3), (x + .6, 4.59, z - .3), (x + .6, 4.59, z + .3), (x - .6, 4.59, z + .3), (0, -1, 0), None, K0) for x in (-3.2, 3.2) for z in (-1.7, 1.7)]; [o.bx('beton', x, 0, 0, 1.3, .2, 5.6) for x in (-3.4, 3.4)]
o = new('pompe'); extrude(o, 'blanc', rrect(.5, 1.75, .08, .0), -.42, .42); o.bx('rouge', 0, 1.42, 0, .86, .28, .54); [o.bx('noir_mat', 0, .82, s * .235, .56, .46, .05) for s in (-1, 1)]; [o.quad('neon_blanc', (-.2, 1.08, s * .262), (.2, 1.08, s * .262), (.2, 1.22, s * .262), (-.2, 1.22, s * .262), (0, 0, s), None, K0) for s in (-1, 1)]
for s in (-1, 1): o.bx('noir_mat', s * .45, .95, 0, .07, .26, .16); o.tube('noir_mat', [(s * .47, 1.0, 0), (s * .62, .6, .05), (s * .60, .25, .08), (s * .5, .3, .1), (s * .44, .7, .1)], .018, 6)
o = new('garage'); GW, GD, GH = 17., 9., 4.6
def gate_(x): return [(x - 1.7, 0), (x + 1.7, 0), (x + 1.7, 3.3), (x - 1.7, 3.3)]
q = Part(); shape(q, 'enduit_b', Polygon([(-GW / 2, 0), (GW / 2, 0), (GW / 2, GH), (-GW / 2, GH)], [gate_(-5.6), gate_(-1.4), [(1.6, .7), (6.2, .7), (6.2, 2.9), (1.6, 2.9)], [(6.9, 0), (8.0, 0), (8.0, 2.4), (6.9, 2.4)]]), 0, .25); o.place(q)
o.quad('rideaufer', (-7.3, 0, .2), (-3.9, 0, .2), (-3.9, 3.3, .2), (-7.3, 3.3, .2), (0, 0, -1), FULL, K0); o.quad('rideaufer', (-3.1, 1.9, .2), (.3, 1.9, .2), (.3, 3.3, .2), (-3.1, 3.3, .2), (0, 0, -1), [(0, .5), (1, .5), (1, 1), (0, 1)], K0); o.quad('boutique', (1.6, .7, .2), (6.2, .7, .2), (6.2, 2.9, .2), (1.6, 2.9, .2), (0, 0, -1), FULL, K0); [o.bx('alu', x, .7, .1, .06, 2.2, .1) for x in (1.62, 3.1, 4.7, 6.18)]; o.bx('boiserie3', 7.45, 0, .12, 1.1, 2.4, .08)
for x0, z0, x1, z1, n in ((-GW / 2, 0, -GW / 2, GD, (-1, 0, 0)), (GW / 2, GD, GW / 2, 0, (1, 0, 0)), (GW / 2, GD, -GW / 2, GD, (0, 0, 1))): o.quad('enduit_b', (x0, 0, z0), (x1, 0, z1), (x1, GH, z1), (x0, GH, z0), n, None, K0)
o.quad('bac_acier', (-GW / 2, GH - .3, .2), (GW / 2, GH - .3, .2), (GW / 2, GH - .3, GD), (-GW / 2, GH - .3, GD), (0, 1, 0), None, K0); [o.bx('blanc', *c) for c in ((0, GH - .1, .1, GW + .3, .35, .4), (0, GH - .1, GD - .1, GW + .3, .3, .3), (-GW / 2, GH - .1, GD / 2, .3, .3, GD), (GW / 2, GH - .1, GD / 2, .3, .3, GD))]
o.quad('dedans', (-3.1, 0, 3.5), (.3, 0, 3.5), (.3, 3.3, 3.5), (-3.1, 3.3, 3.5), (0, 0, -1), None, K0); [o.quad('dedans', (x, 0, .25), (x, 0, 3.5), (x, 3.3, 3.5), (x, 3.3, .25), (-s, 0, 0), None, K0) for x, s in ((-3.1, -1), (.3, 1))]; o.bx('zinc', 5, GH, 5, 1.6, .9, 1.2); o.bx('zinc', -5, GH, 6, .8, .6, .8); i = 24; o.quad('enseigne_lum', (-2.6, 3.62, -.03), (3.2, 3.62, -.03), (3.2, 4.33, -.03), (-2.6, 4.33, -.03), (0, 0, -1), [(.002, 1 - 13 / 16 + .002), (.498, 1 - 13 / 16 + .002), (.498, 1 - 12 / 16 - .002), (.002, 1 - 12 / 16 - .002)], K0)

# ---------------------------------------------------------------- checkpoint
def bag(l=.64, w=.36, h=.175, seed=0):
    r = np.random.RandomState(seed); th = np.linspace(0, 2 * pi, 15); xs = np.linspace(-1, 1, 9); f = r.uniform(-1, 1, 4) * .012; P = []
    for x in xs: k = max(.30, (1 - abs(x) ** 5) ** .40); P.append([(x * l / 2, h * .5 + h * .5 * k * np.sign(math.sin(t)) * abs(math.sin(t)) ** .7 * (1 if math.sin(t) > 0 else .9) + f[0] * math.sin(7 * x + t * 2), w / 2 * k * np.sign(math.cos(t)) * abs(math.cos(t)) ** .75 + f[1] * math.cos(5 * x)) for t in th])
    q = Part(); q.grid('jute', np.array(P), None, False, True); V = np.concatenate([q.arrays(k)[0] for k in q.d]); N = np.concatenate([q.arrays(k)[1] for k in q.d])
    if ((V - V.mean(0)) * N).sum() < 0: q = Part(); q.grid('jute', np.array(P), None, True, True)
    return q
BAGS = [bag(seed=i) for i in range(5)]
def bags(o, n, rows, arc=0.):
    for j in range(rows):
        m = n - (j % 2) * .5
        for i in range(int(m)): s = (i - (int(m) - 1) / 2) * .58; a = arc * s; o.place(BAGS[R.randint(5)], (math.sin(a) / arc if arc else s) + R.uniform(-.02, .02), j * .145, ((1 - math.cos(a)) / arc if arc else 0) + R.uniform(-.03, .03), -math.degrees(a) + R.uniform(-5, 5))
        if j < 2:
            for i in range(int(m)): s = (i - (int(m) - 1) / 2) * .58; a = arc * s; o.place(BAGS[R.randint(5)], math.sin(a) / arc if arc else s, j * .145, ((1 - math.cos(a)) / arc if arc else 0) + .33, -math.degrees(a) + R.uniform(-6, 6))
bags(new('sacs_sable'), 5, 7); bags(new('sacs_sable_coin'), 7, 7, .55)
o = new('tente'); TW, TD, TH = 4.8, 6.4, 1.9; sec = [(-TW / 2, 0), (-TW / 2 - .04, TH), (-.9, 2.75), (0, 2.95), (.9, 2.75), (TW / 2 + .04, TH), (TW / 2, 0)]
zs = np.linspace(-TD / 2, TD / 2, 13); fine = []
for a, b in zip(sec[:-1], sec[1:]): fine += [tuple(np.array(a) + (np.array(b) - a) * t) for t in np.linspace(0, 1, 5)[:-1]]
fine.append(sec[-1]); P = np.array([[(x * (1 - .012 * math.sin((j % 3) * pi / 3)), y - .06 * math.sin((j % 3) / 3 * pi) * (y > .3), z) for x, y in fine] for j, z in enumerate(zs)]); o.grid('toile_blanche', P); o.grid('toile_blanche', P * (.995, .995, 1), None, True)
V = Part(); V.grid('toile_blanche', P); 
for s in (-1, 1):
    g = Polygon(fine, [[(-.75, .02), (.75, .02), (.75, 2.0), (-.75, 2.0)]] if s < 0 else None); shape(o, 'toile_blanche', g, s * TD / 2 - .01, s * TD / 2 + .01)
o.card('toile_blanche', (-.75, 0, -TD / 2 - .02), (-1.5, .05, -TD / 2 - .3), (-1.35, 1.95, -TD / 2 - .15), (-.75, 2.0, -TD / 2 - .02), [(0, 0), (.8, 0), (.8, 2), (0, 2)]); o.card('panneaux', (.95, 1.2, -TD / 2 - .02), (1.75, 1.2, -TD / 2 - .02), (1.75, 1.85, -TD / 2 - .02), (.95, 1.85, -TD / 2 - .02), [(.25, .25), (.5, .25), (.5, .5), (.25, .5)], False)
[o.tube('acier', [(x, 0, z), (x, 1.9, z), (0, 2.93, z), (-x, 1.9, z), (-x, 0, z)], .022, 6) for x in (2.3,) for z in (-3.1, 0, 3.1)]
o = new('barricade'); [o.bx('bois', 0, .55 + .42 * i, -.03 * i, 2.5, .2, .035) for i in range(3)]; [o.bx('bois', x, 0, .12, .09, 1.7, .06) for x in (-1, .1, 1.05)]; [o.tube('bois', [(x, 0, .9), (x, 1.2, .14)], .035, 5) for x in (-1, 1.05)]; o.card('panneaux', (-.42, .72, -.12), (.42, .72, -.12), (.42, 1.42, -.12), (-.42, 1.42, -.12), [(.5, .75), (.75, .75), (.75, 1), (.5, 1)], False)
o = new('chevaux'); o.tube('rouille', [(-1.5, .62, 0), (1.5, .62, 0)], .05, 8)
for i in range(9): x = -1.35 + i * .3375; a = pi / 4 + (i % 2) * pi / 2; o.tube('rouille', [(x, .62 - .85 * math.sin(a), -.85 * math.cos(a)), (x, .62 + .85 * math.sin(a), .85 * math.cos(a))], [.028, .012], 6)
t_ = np.linspace(0, 1, 160); o.tube('acier', [(-1.5 + 3 * t, .72 + .30 * math.sin(t * 2 * pi * 9), .30 * math.cos(t * 2 * pi * 9)) for t in t_], .005, 4)
o = new('barriere_metal'); o.tube('acier', [(-1.15, .1, 0), (-1.15, 1.0, 0), (-1.07, 1.08, 0), (1.07, 1.08, 0), (1.15, 1.0, 0), (1.15, .1, 0)], .02, 7); o.tube('acier', [(-1.15, .25, 0), (1.15, .25, 0)], .016, 6); [o.tube('acier', [(x, .25, 0), (x, 1.08, 0)], .008, 5) for x in np.linspace(-1, 1, 15)]; [o.tube('acier', [(x, .02, -.3), (x, .12, 0), (x, .02, .3)], .016, 6) for x in (-.9, .9)]
def tape(L): q = Part(); n = 14; P = np.array([[(x, 1.02 - .16 * math.sin((x + L / 2) / L * pi) + dy, .04 * math.sin(x * 2.1)) for x in np.linspace(-L / 2, L / 2, n)] for dy in (0, .075)]); u = np.array([[(x * .62, .5 + v) for x in np.linspace(-L / 2, L / 2, n)] for v in (.02, .48)]); q.grid('ruban', P, u); q.grid('ruban', P, u, True); return q
M['ruban'] = tape(4.); 
def sign(name, cell, w=.72, h=.72, pole=2.35):
    o = new(name); o.lathe('acier', [(.03, 0), (.03, pole)], 8); u, v = (cell % 4) * .25, 1 - (cell // 4 + 1) * .25; o.card('panneaux', (-w / 2, pole - h, -.035), (w / 2, pole - h, -.035), (w / 2, pole, -.035), (-w / 2, pole, -.035), [(u, v), (u + .25, v), (u + .25, v + .25), (u, v + .25)], False); o.card('alu', (-w / 2 * .8, pole - h * .8, -.03), (w / 2 * .8, pole - h * .8, -.03), (w / 2 * .8, pole - h * .2, -.03), (-w / 2 * .8, pole - h * .2, -.03), FULL)
for n, c in (('panneau_sens', 0), ('panneau_stop', 1), ('panneau_zone', 2), ('panneau_controle', 3), ('panneau_halte', 4), ('panneau_p', 5), ('panneau_dir', 6), ('panneau_attention', 8), ('panneau_barree', 11)): sign(n, c)
sign('panneau_prix', 7, 1.3, 1.3, 4.6); M['panneau_prix'].bx('rouge', 0, 4.6, 0, 1.36, .3, .12); [M['panneau_prix'].bx('acier', x, 0, .03, .08, 4.6, .08) for x in (-.55, .55)]
o = new('brasero'); o.lathe('rouille', [(.27, .06), (.29, .1), (.28, .3), (.29, .32), (.28, .55), (.29, .57), (.28, .84), (.25, .84), (.24, .5), (0, .5)], 18); [o.bx('noir_mat', R.uniform(-.12, .12), .62 + .05 * i, R.uniform(-.1, .1), .5, .06, .07, '', i * 50) for i in range(4)]
o = new('conteneur'); L, Wd, Hh = 6.06, 2.44, 2.59; n = 60; xs = np.linspace(-L / 2 + .1, L / 2 - .1, n)
for s in (-1, 1): P = np.array([[(x, y, s * (Wd / 2 - .02 - .035 * (i % 6 > 2))) for i, x in enumerate(xs)] for y in (.16, Hh - .1)]); u = np.array([[(x, y) for x in xs] for y in (0, 2.4)]); o.grid('kaki', P, u, s < 0)
[o.bx('kaki', x, 0, z, .16, Hh, .16) for x in (-L / 2 + .08, L / 2 - .08) for z in (-Wd / 2 + .08, Wd / 2 - .08)]; [o.bx('kaki', 0, y, z, L, .16, .12) for y in (0, Hh - .16) for z in (-Wd / 2 + .06, Wd / 2 - .06)]; o.bx('kaki', 0, Hh - .1, 0, L - .1, .08, Wd - .1); [o.bx('kaki', s * (L / 2 - .06), .1, 0, .06, Hh - .2, Wd - .2) for s in (-1, 1)]; [o.tube('acier', [(L / 2, .2, z), (L / 2, Hh - .2, z)], .02, 6) for z in (-.75, -.3, .3, .75)]
o = new('lit_camp'); [o.tube('acier', [(-.95, .42, z), (.95, .42, z)], .018, 6) for z in (-.35, .35)]; o.bx('toile_kaki', 0, .41, 0, 1.9, .02, .68); [o.tube('acier', [(x, 0, -.35), (x, .42, .3)], .014, 5) for x in (-.8, 0, .8)]; [o.tube('acier', [(x, 0, .35), (x, .42, -.3)], .014, 5) for x in (-.8, 0, .8)]; o.bx('toile_blanche', -.7, .43, 0, .4, .1, .5)
o = new('palissade'); [o.bx('tole', x, 0, 0, 1.02, 2.4 + .05 * (i % 2), .05, '', 0) for i, x in enumerate((-1.5, -.5, .5, 1.5))]; [o.bx('bois', 0, y, .07, 4.1, .1, .07) for y in (.5, 1.9)]; [o.bx('bois', x, 0, .12, .1, 2.6, .1) for x in (-1.95, 0, 1.95)]

# ---------------------------------------------------------------- big vehicles, nose at +x
def panes(o, L, y0, y1, w, xs, mat='vitre_auto'):
    for a, b in xs:
        for s in (-1, 1): z = s * (w / 2 + .012); o.quad(mat, (a, y0, z), (b, y0, z), (b, y1, z), (a, y1, z), (0, 0, s), FULL, K0); [o.bx('noir_mat', x, y0 - .03, s * (w / 2 + .01), .05, y1 - y0 + .06, .02) for x in (a, b)]
o = new('bus'); L, W = 11.2, 2.5; body = rrect(W, 2.6, .22, .42, 5); extrude(o, 'blanc', body, -L / 2, L / 2 - .12); o.bx('bleu', 0, .62, 0, L - .3, .5, W + .02); o.bx('noir_mat', 0, .3, 0, L - .5, .3, W - .2); panes(o, L, 1.52, 2.55, W, [(-5.2 + i * 1.42, -5.2 + i * 1.42 + 1.34) for i in range(6)] + [(4.35, 5.2)]); panes(o, L, .55, 2.6, W, [(3.35, 4.25)])
x = L / 2 - .09; o.quad('vitre_auto_brisee', (x, 1.25, -1.08), (x, 1.25, 1.08), (x, 2.55, 1.08), (x, 2.55, -1.08), (1, 0, 0), FULL, K0); o.bx('noir_mat', x + .02, 2.6, 0, .06, .3, 1.9); o.bx('noir_mat', x + .06, .38, 0, .16, .34, W * .98); [o.bx('phare', x + .05, .85, s * .92, .06, .2, .36) for s in (-1, 1)]; [o.bx('feu_arriere', -L / 2 - .01, y, s * 1.02, .05, .3, .18) for s in (-1, 1) for y in (.9, 1.3)]; o.quad('vitre_auto', (-L / 2 - .01, 1.6, -.95), (-L / 2 - .01, 1.6, .95), (-L / 2 - .01, 2.6, .95), (-L / 2 - .01, 2.6, -.95), (-1, 0, 0), FULL, K0); [o.bx('blanc', xx, 3.0, 0, 1.6, .22, 1.5) for xx in (-3, 1.6)]
[wheel(o, xx, .5, s * (W / 2 - .12), .5, .28, s) for xx in (3.0 - .3, -3.1) for s in (-1, 1)]; [o.bx('noir_mat', s_, 1.7, z * 1.42, .1, .5, .22) for s_ in (5.35,) for z in (-1, 1)]; [o.bx('noir_mat', xx, .3, 0, 1.25, .8, W + .025) for xx in (2.7, -3.1)]
o = new('camion'); W = 2.4; extrude(o, 'kaki', rrect(W, 1.75, .14, .95, 4), 1.35, 3.0); extrude(o, 'kaki', rrect(W - .1, .85, .12, .85, 4), 2.95, 3.55); panes(o, 0, 1.8, 2.45, W, [(1.75, 2.7)]); o.quad('vitre_auto', (3.012, 1.82, -1.02), (3.012, 1.82, 1.02), (3.012, 2.5, 1.02), (3.012, 2.5, -1.02), (1, 0, 0), FULL, K0); o.bx('noir_mat', 3.6, .55, 0, .2, .3, W); [o.bx('phare', 3.56, 1.1, s * .85, .05, .22, .24) for s in (-1, 1)]; o.bx('noir_mat', 3.565, 1.0, 0, .03, .5, 1.1); o.bx('noir_mat', 0, .7, 0, 7, .22, .9); o.bx('kaki', -1.2, 1.0, 0, 4.7, .12, W); [o.bx('kaki', -1.2, 1.12, s * (W / 2 - .03), 4.7, .55, .05) for s in (-1, 1)]; o.bx('kaki', -3.52, 1.12, 0, .05, .55, W)
top = [(-W / 2, 1.6), (-W / 2, 2.6), (-W / 2 + .25, 2.95), (-.4, 3.12), (.4, 3.12), (W / 2 - .25, 2.95), (W / 2, 2.6), (W / 2, 1.6)]; xs = np.linspace(-3.5, 1.1, 17); P = np.array([[(x, y - .045 * (i % 4 == 2) - .02 * (i % 4 in (1, 3)), z * (1 - .015 * (i % 4 == 2))) for z, y in top] for i, x in enumerate(xs)]); o.grid('toile_kaki', P); o.grid('toile_kaki', P * (1, .997, .99), None, True); shape(M['camion'], 'toile_kaki', Polygon([(p[0], p[1]) for p in top]), 0, 0) if False else None
o.raw('toile_kaki', [(1.1, y, z) for z, y in top], [(1, 0, 0)] * 8, [(z, y) for z, y in top], [[0, i, i + 1] for i in range(1, 7)]); [wheel(o, x, .52, s * (W / 2 - .14), .52, .3, s) for x in (2.35, -1.6, -2.75) for s in (-1, 1)]; [o.bx('feu_arriere', -3.56, .85, s * .95, .04, .14, .22) for s in (-1, 1)]
print(save_kit(M, os.path.join(HERE, '../../Assets/StreamingAssets/Town/kit_zb.bin'))); mats = sorted({k[2] for o in M.values() for k in o.d}); print(' '.join(mats)); print({n: sum(sum(len(t) for t in L[3]) for L in o.d.values()) for n, o in M.items()})

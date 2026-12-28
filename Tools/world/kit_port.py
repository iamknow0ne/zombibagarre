#!/usr/bin/env python3
"""The things of Port des Cendres: containers, the gantry crane, boats, the lighthouse, fuel tanks, nets, crates, lamps.
Writes Assets/StreamingAssets/Town/port-des-cendres/kit.bin. Fronts face -z, noses and long sides run along x. Boats have their waterline at y = 0.
Run with Tools/.venv/bin/python."""
import math, os
import numpy as np
from shapely.geometry import Polygon
from meshlib import Part, save_kit, K0, FULL
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '../../Assets/StreamingAssets/Town/port-des-cendres/'); os.makedirs(OUT, exist_ok=True)
M = {}; R = np.random.RandomState(11); pi = math.pi; A_ = np.array
def new(n): M[n] = Part(); return M[n]
def unit(v): v = A_(v, float); return v / (np.linalg.norm(v) or 1)
def bar(o, mat, a, b, w, h=None):
    """A straight square beam between two points."""
    a, b = A_(a, float), A_(b, float); d = unit(b - a); up = A_([0, 1., 0]) if abs(d[1]) < .95 else A_([1., 0, 0]); s = unit(np.cross(up, d)); u = np.cross(d, s); h = h or w; c = [s * w / 2 * i + u * h / 2 * j for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; L = np.linalg.norm(b - a)
    for i in range(4): p, q = c[i], c[(i + 1) % 4]; o.quad(mat, a + p, a + q, b + q, b + p, p + q, [(0, 0), (.3, 0), (.3, L), (0, L)], K0)
    o.quad(mat, *[a + k for k in c], -d, None, K0); o.quad(mat, *[b + k for k in c], d, None, K0)
def truss(o, mat, a, b, w, h, n, t=.22, r=.11, top=True):
    """A lattice girder: four chords and zigzag braces."""
    a, b = A_(a, float), A_(b, float); d = unit(b - a); s = unit(np.cross([0, 1., 0], d)); u = np.cross(d, s); C = [s * w / 2 * i + u * h * j for i, j in ((-1, 0), (1, 0), (1, 1), (-1, 1))]
    for c in C: bar(o, mat, a + c, b + c, t)
    P = [a + (b - a) * i / n for i in range(n + 1)]
    for i in range(n):
        for k in (0, 1, 2, 3) if top else (1, 3, 0): p, q = C[k], C[(k + 1) % 4]; bar(o, mat, P[i] + (p if i % 2 else q), P[i + 1] + (q if i % 2 else p), r)
        for k in (1, 3): bar(o, mat, P[i] + C[k], P[i] + C[(k + 1) % 4], r)
def pipe(o, mat, pts, r, n=10): o.tube(mat, pts, r, n)
def rail(o, mat, pts, h=1.05, step=1.6, r=.024):
    """A handrail along a line of points."""
    pts = [A_(p, float) for p in pts]; up = A_([0, 1., 0])
    for a, b in zip(pts[:-1], pts[1:]):
        L = np.linalg.norm(b - a); n = max(1, int(L / step))
        for k in (h, h * .52): o.tube(mat, [a + up * k, b + up * k], r, 5)
        for i in range(n + 1): p = a + (b - a) * i / n; o.tube(mat, [p, p + up * h], r, 5)

# ---------------------------------------------------------------- containers
W_, H_ = 2.44, 2.59; WAVE = ((0, .0), (.07, .0), (.105, .036), (.175, .036), (.21, .0), (.28, .0))
def ribs(L): n = int((L - .3) / .28); x0 = -n * .14; return [(x0 + i * .28 + a, x0 + i * .28 + b, da, db) for i in range(n) for (a, da), (b, db) in zip(WAVE[:-1], WAVE[1:]) if b - a > .001], n * .14
def box_(name, L, mat, mark, through=False):
    o = new(name); f, e = ribs(L); y0, y1 = .16, H_ - .12
    for s in (-1, 1):
        z = s * (W_ / 2 - .02)
        for a, b, da, db in f:
            n = (-(db - da) * s * 0 + (db - da), 0, s * (b - a)); o.quad(mat, (a, y0, z - s * da), (b, y0, z - s * db), (b, y1, z - s * db), (a, y1, z - s * da), (n[0], 0, n[2]), [(a, y0), (b, y0), (b, y1), (a, y1)], K0)
            if through: o.quad('cont_dedans', (a, y0, z - s * (da + .02)), (b, y0, z - s * (db + .02)), (b, y1, z - s * (db + .02)), (a, y1, z - s * (da + .02)), (-n[0], 0, -n[2]), [(a, y0), (b, y0), (b, y1), (a, y1)], K0)
        for x in (-1, 1): o.bx(mat, x * (L / 2 + e) / 2, y0, s * (W_ / 2 - .03), L / 2 - e, y1 - y0, .03)
        o.bx(mat, 0, 0, s * (W_ / 2 - .06), L, .17, .12); o.bx(mat, 0, H_ - .13, s * (W_ / 2 - .04), L, .11, .08)
        for x in (-1, 1): o.bx(mat, x * (L / 2 - .08), 0, s * (W_ / 2 - .08), .16, H_, .16); [o.bx('noir_mat', x * (L / 2 - .09), y, s * (W_ / 2 - .08), .185, .12, .17) for y in (-.004, H_ - .114)]
        if mark is not None:   # painted name and number
            u, v = (mark % 2) * .5, 1 - (mark // 2 + 1) * .125; w = 1.9 if L < 8 else 3.4; x = -.2 * s if L < 8 else -1.4 * s; h = w / 4; y = 1.38 if L < 8 else 1.2; a, b = (x - w / 2 * s, x + w / 2 * s) if s < 0 else (x + w / 2, x - w / 2); a, b = (x - w / 2, x + w / 2) if s < 0 else (x + w / 2, x - w / 2); zz = z + s * .012; o.quad('marques', (a, y, zz), (b, y, zz), (b, y + h, zz), (a, y + h, zz), (0, 0, s), [(u, v), (u + .5, v), (u + .5, v + .125), (u, v + .125)], K0)
            k = 8 + mark % 4; u, v = (k % 2) * .5, 1 - (k // 2 + 1) * .125; w = 1.0; x = (L / 2 - .85) * s; a, b = (x - w / 2, x + w / 2) if s < 0 else (x + w / 2, x - w / 2); o.quad('marques', (a, 2.05, zz), (b, 2.05, zz), (b, 2.30, zz), (a, 2.30, zz), (0, 0, s), [(u, v), (u + .5, v), (u + .5, v + .125), (u, v + .125)], K0)
    for a, b, da, db in f: y = H_ - .03; w = W_ / 2 - .08; o.quad(mat, (a, y - da * .7, -w), (b, y - db * .7, -w), (b, y - db * .7, w), (a, y - da * .7, w), ((db - da), b - a, 0), [(a, 0), (b, 0), (b, 2.3), (a, 2.3)], K0)
    [o.bx(mat, x * (L / 2 + e) / 2, H_ - .06, 0, L / 2 - e, .04, W_ - .16) for x in (-1, 1)]; [o.bx(mat, x * (L / 2 - .06), y, 0, .12, .13, W_ - .3) for x in (-1, 1) for y in ((0, H_ - .13) if not through else (H_ - .13,))]
    if through:
        o.bx('bois', 0, .02, 0, L - .06, .13, W_ - .12); o.quad('cont_dedans', (-L / 2, H_ - .1, -1.15), (L / 2, H_ - .1, -1.15), (L / 2, H_ - .1, 1.15), (-L / 2, H_ - .1, 1.15), (0, -1, 0), None, K0)
        for x in (-1, 1):
            for s in (-1, 1):
                q = Part(); q.bx(mat, .58, .1, 0, 1.12, H_ - .25, .05); [q.tube('acier', [(k, .14, -.05), (k, H_ - .2, -.05)], .018, 6) for k in (.35, .8)]; o.place(q, x * (L / 2 - .03), 0, s * (W_ / 2 - .06), {(1, 1): -28, (1, -1): 14, (-1, 1): 200, (-1, -1): 165}[(x, s)])
        return
    n = 7   # closed end, then the doors
    for i in range(n): a, b = -1.06 + i * 2.12 / n, -1.06 + (i + 1) * 2.12 / n; m = (a + b) / 2; d = .035 * (i % 2); o.quad(mat, (-L / 2 + .05 + d, y0, a), (-L / 2 + .05 + d, y0, b), (-L / 2 + .05 + d, y1, b), (-L / 2 + .05 + d, y1, a), (-1, 0, 0), None, K0); o.quad(mat, (-L / 2 + .05, y0, b), (-L / 2 + .085, y0, b), (-L / 2 + .085, y1, b), (-L / 2 + .05, y1, b), (0, 0, 1 if i % 2 else -1), None, K0)
    x = L / 2 - .05
    for s in (-1, 1):
        o.bx(mat, x, y0, s * .56, .05, y1 - y0, 1.08); [o.bx(mat, x + .025, y, s * .56, .02, .42, .94) for y in (.32, .95, 1.6)]; [o.tube('acier', [(x + .06, .12, s * k), (x + .06, H_ - .1, s * k)], .017, 6) for k in (.22, .84)]; [o.bx('acier', x + .07, 1.02, s * (k + .12), .02, .03, .3) for k in (.22, .72)]
for i in range(6): box_('conteneur%d' % i, 6.06, 'cont%d' % i, [0, 1, 2, None, 4, 5][i])
for i in range(6): box_('long%d' % i, 12.19, 'cont%d' % ((i * 5 + 1) % 6), [3, 6, 0, 7, None, 2][i])
box_('tunnel0', 6.06, 'cont3', 1, True); box_('tunnel1', 12.19, 'cont0', 6, True)
o = new('chassis'); [o.bx('noir_mat', 0, .95, z, 12.2, .28, .16) for z in (-.5, .5)]; [o.bx('noir_mat', x, .98, 0, .14, .2, 2.4) for x in (-5.9, -2, 2, 5.9)]; [o.bx('noir_mat', 4.0, 0, z, .14, 1.0, .14) for z in (-.7, .7)]
def wheel(o, x, y, z, r, w, side):
    q = Part(); q.lathe('pneu', [(r * .6, -w / 2), (r * .9, -w / 2), (r, -w * .32), (r, w * .32), (r * .9, w / 2), (r * .6, w / 2)], 16); q.lathe('jante', [(r * .62, w * .42), (r * .5, w * .2), (r * .2, w * .28), (0, w * .3)], 12)
    for k in q.d: V, N, U, T = q.arrays(k); f = lambda a: np.stack([a[:, 0], a[:, 2] * -side, a[:, 1] * side], 1); o.raw(k[2], f(V) + (x, y, z), f(N), U, T)
[wheel(o, x, .5, s * 1.02, .5, .36, s) for x in (-5.0, -3.75, -2.5) for s in (-1, 1)]; o.bx('feu_arriere', -6.12, .9, .9, .04, .14, .3); o.bx('feu_arriere', -6.12, .9, -.9, .04, .14, .3)

# ---------------------------------------------------------------- the gantry crane: rails run along x, the boom reaches out over the water (+z)
G = 'grue'; o = new('portique')
for x in (-7, 7):
    for z in (-5, 5): bar(o, G, (x, 1.3, z), (x * .82, 13, z * .92), .85, .85); o.bx('noir_mat', x, .55, z, 3.6, .75, .7); [o.lathe('acier', [(.0, -.1), (.3, -.1), (.3, .1), (0, .1)], 14, (0, 0)) if False else o.bx('acier', x + k, .06, z, .5, .5, .24) for k in (-1.3, -.55, .55, 1.3)]
    bar(o, G, (x, 1.6, -5), (x, 1.6, 5), .5, .6); bar(o, G, (x * .82, 13, -4.6), (x * .82, 13, 4.6), .8, .9); bar(o, G, (x, 1.9, -4.9), (x * .85, 12.4, 4.4), .3); bar(o, G, (x, 1.9, 4.9), (x * .85, 12.4, -4.4), .3)
for z in (-4.6, 4.6): bar(o, G, (-5.74, 13, z), (5.74, 13, z), .8, 1.1); bar(o, G, (-6.6, 6.6, z * 1.05), (6.6, 6.6, z * 1.05), .4, .5)
for x in (-1.9, 1.9): truss(o, G, (x, 14, -15), (x, 14, 30), .9, 1.7, 24, .16, .08)
[bar(o, G, (-1.9, 14.1, z), (1.9, 14.1, z), .22) for z in range(-15, 31, 5)]; o.bx('bac_acier', 0, 14.2, -11.5, 5.6, 3.1, 6.4); o.bx('gris_mat', 0, 17.3, -11.5, 5.9, .16, 6.7); o.bx('vitre_auto', 0, 15.4, -8.28, 3.4, .9, .04)
for x in (-1.9, 1.9): bar(o, G, (x, 15.7, -4), (x * .5, 25, 0), .36); bar(o, G, (x, 15.7, 5), (x * .5, 25, 0), .36); pipe(o, 'acier', [(x * .5, 24.8, 0), (x, 15.9, 28)], .05, 5); pipe(o, 'acier', [(x * .5, 24.8, 0), (x, 15.9, 15)], .05, 5); pipe(o, 'acier', [(x * .5, 24.8, 0), (x, 15.9, -14)], .05, 5)
bar(o, G, (-1, 25, 0), (1, 25, 0), .4); o.bx('neon_rouge', 0, 25.2, 0, .18, .26, .18); o.bx('gyro', 0, 15.95, 29.6, .2, .24, .2)
o.bx('blanc', 0, 11.0, 9.4, 1.9, 2.2, 2.0); o.bx('vitre_auto', 0, 11.4, 10.42, 1.7, 1.4, .04); [o.bx('vitre_auto', s * .97, 11.5, 9.5, .04, 1.1, 1.5) for s in (-1, 1)]; o.bx('noir_mat', 0, 13.2, 9.4, 3.9, .7, 2.2); [bar(o, G, (s * .7, 13.2, 9.4), (s * .7, 14.1, 9.4), .14) for s in (-1, 1)]; o.bx('projecteur', 0, 10.9, 10.1, .9, .06, .3)
z = 17.; o.bx('noir_mat', 0, 13.3, z, 3.9, .7, 2.6); [pipe(o, 'noir_mat', [(sx * 1.0, 13.3, z + sz * .8), (sx * 1.5, 8.35, z + sz * .7)], .03, 5) for sx in (-1, 1) for sz in (-1, 1)]; o.bx('jaune', 0, 7.95, z, 6.0, .34, .5); [o.bx('jaune', sx * 2.9, 7.85, z, .3, .4, 2.4) for sx in (-1, 1)]
q = Part(); q.place(M['conteneur1'], 0, -2.62, 0, 0); o.place(q, 0, 7.85, z, 0)
y = 0.; pts = []   # stairs up one leg
for k in range(5): a = (7.9, 1.3 + k * 2.3, -4.2 + (k % 2) * 3.4); b = (7.9, 1.3 + (k + 1) * 2.3, -4.2 + ((k + 1) % 2) * 3.4); bar(o, 'jaune', a, b, .7, .06); rail(o, 'jaune', [A_(a) + (.35, 0, 0), A_(b) + (.35, 0, 0)], 1.0, 1.7); o.bx('tole_larmee', 7.9, b[1] - .04, b[2] + (.5 if k % 2 == 0 else -.5), .9, .06, 1.0)

# ---------------------------------------------------------------- boats
def hull(o, L, B, free, draft, mats, bow=1., stern=.82, deck=.9, sheer=.55, bulwark=.8, n=26, deckmat='pont'):
    """Lofted from sections. free: height of the side amidships above the water; deck: height of the deck. mats: above water, stripe, below water."""
    S = np.linspace(0, 1, n); up, stripe, under = mats; rows = []
    def half(s): # breadth of the deck line
        a = np.where(s < .55, stern + (1 - stern) * np.sin(np.clip(s / .55, 0, 1) * pi / 2), np.maximum(0, 1 - np.clip((s - .55) / .45, 0, 1) ** (2.3 * bow))); return a * B / 2
    top = free + sheer * (np.clip((S - .45) / .55, 0, 1) ** 2 * 2.2 + np.clip((.35 - S) / .35, 0, 1) ** 2 * .5)
    X = -L / 2 + L * S; b = half(S)
    def at(h, i): # h: 0 keel, 1 deck line: the section's shape at one station
        s = S[i]; flare = np.interp(h, [0, .25, .5, .75, 1], [.05, .72, .92, .97, 1]); narrow = np.interp(s, [0, .5, 1], [.35, .1, .8]); w = b[i] * (flare * (1 - narrow * (1 - h) ** 1.6)); y = -draft + (top[i] + draft) * h; rake = max(0, s - .8) / .2 * (h - .4) * L * .055 - max(0, .12 - s) / .12 * (.75 - h) * L * -.03; return A_([X[i] + rake, y, w])
    H = np.linspace(0, 1, 15); P = np.array([[at(h, i) for i in range(n)] for h in H]); water = np.array([[p[1] for p in r] for r in P])
    for s in (-1, 1):
        Q = P * (1, 1, s); U = np.dstack([Q[..., 0], Q[..., 1]])
        for r in range(len(H) - 1): y = Q[r:r + 2, :, 1].mean(); m = under if y < .12 else stripe if y < .32 else up; o.grid(m, Q[r:r + 2], U[r:r + 2], s > 0)
        T = Q[-1]; I = T - A_([0, 0, s * .10]) * (np.abs(T[:, 2:3]) > .2); o.grid(stripe, np.stack([T + (0, .06, s * .03), I + (0, .06, 0)]), None, s > 0); In = I.copy(); In[:, 1] = deck + sheer * .0; In[:, 1] = np.minimum(In[:, 1], I[:, 1] - .05); o.grid(up, np.stack([In, I + (0, .06, 0)]), None, s < 0); o.grid(stripe, np.stack([T + (0, -.02, s * .05), T + (0, .06, s * .05)]), None, s > 0)
    T = P[-1]; tr = [tuple(p) for p in P[:, 0]]; V = [(p[0], p[1], p[2] * s) for p in P[:, 0] for s in (-1, 1)]; o.raw(up, V, [(-1, .1, 0)] * len(V), [(v[2], v[1]) for v in V], [t for r in range(len(H) - 1) for t in ([2 * r, 2 * r + 1, 2 * r + 3], [2 * r, 2 * r + 3, 2 * r + 2])])
    D = np.array([[(p[0], min(deck, p[1] - .05), p[2] * s * .985) for p in T] for s in (-1, 1)]); o.grid(deckmat, D, np.dstack([D[..., 2] , D[..., 0]]), False); V = D.reshape(-1, 3)
    return lambda s: (float(np.interp(s, S, b)), float(np.interp(s, S, top)), -L / 2 + L * s)
def fix_up(o, mat):   # a deck looks up, whatever way the sheet was bent
    for k in o.d:
        if k[2] == mat: L = o.d[k]; L[1] = [np.where(n[:, 1:2] < 0, -n, n) for n in L[1]]; V = np.concatenate(L[0]); T = np.concatenate(L[3]); f = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); T[f[:, 1] < 0] = T[f[:, 1] < 0][:, [0, 2, 1]]; L[0] = [V]; L[1] = [np.concatenate(L[1])]; L[2] = [np.concatenate(L[2])]; L[3] = [T]
def windows(o, x, z, s, axis, n, w, h, y, gap=.12):
    for i in range(n): k = (i - (n - 1) / 2) * (w + gap); a, b = k - w / 2, k + w / 2; P = [(x, y, z + a), (x, y, z + b), (x, y + h, z + b), (x, y + h, z + a)] if axis == 'x' else [(x + a, y, z), (x + b, y, z), (x + b, y + h, z), (x + a, y + h, z)]; o.quad('vitre_auto', *P, (s, 0, 0) if axis == 'x' else (0, 0, s), FULL, K0)
o = new('chalutier'); hull(o, 24, 7, 1.7, 1.6, ('coque_bleue', 'blanc_use', 'coque_rouge'), deck=1.0, sheer=.9); fix_up(o, 'pont')
o.bx('blanc_use', 3.0, 1.0, 0, 7.4, 2.35, 4.4); o.bx('blanc_use', 4.2, 3.35, 0, 4.2, 2.1, 3.7); o.bx('coque_bleue', 4.2, 5.45, 0, 4.8, .14, 4.2); o.bx('coque_bleue', 3.0, 3.32, 0, 7.7, .1, 4.7); windows(o, 6.315, 0, 1, 'x', 4, .72, .85, 4.2); [windows(o, 4.2, s * 1.865, s, 'z', 4, .8, .8, 4.2) for s in (-1, 1)]; windows(o, 2.085, 0, -1, 'x', 3, .6, .7, 4.3); [windows(o, 3.4, s * 2.215, s, 'z', 4, .42, .42, 2.2, .9) for s in (-1, 1)]; o.bx('boiserie3', -.72, 1.0, .9, .05, 1.9, .75); o.bx('neon_blanc', -.76, 2.95, .9, .06, .08, .4)
bar(o, 'jaune', (3.4, 5.5, 0), (3.0, 11.4, 0), .2); bar(o, 'jaune', (3.2, 8.8, -1.4), (3.2, 8.8, 1.4), .1); [pipe(o, 'acier', [(3.05, 11.2, 0), p], .018, 4) for p in ((10.6, 3.4, 0), (-9.3, 6.6, 1.6), (-9.3, 6.6, -1.6), (2.2, 3.4, 2.2), (2.2, 3.4, -2.2))]; o.bx('blanc_use', 3.3, 9.6, 0, 1.6, .14, .22); o.bx('gyro', 3.02, 11.4, 0, .14, .2, .14); [o.bx('projecteur', 2.1, 5.62, s * 1.2, .16, .2, .3) for s in (-1, 1)]
for s in (-1, 1): bar(o, 'jaune', (-9.6, 1.0, s * 2.5), (-9.3, 6.4, s * 1.9), .28); bar(o, 'jaune', (-6.4, 1.0, s * 2.7), (-9.2, 5.6, s * 2.0), .18); q = Part(); q.bx('rouille', 0, 0, 0, 1.7, 1.15, .1); [q.bx('rouille', x, .1, -.08, .08, .95, .08) for x in (-.6, 0, .6)]; o.place(q, -10.9, 1.6, s * 1.6, 78 * s)
bar(o, 'jaune', (-9.3, 6.4, -2.1), (-9.3, 6.4, 2.1), .32); [pipe(o, 'acier', [(-9.3, 6.3, s * 1.5), (-10.9, 2.7, s * 1.6)], .02, 4) for s in (-1, 1)]
q = Part(); q.lathe('filets_v', [(.0, -1.5), (.75, -1.5), (.86, -.8), (.8, 0), (.88, .7), (.74, 1.5), (0, 1.5)], 16); [q.lathe('jaune', [(0, y - .04), (1.05, y - .04), (1.05, y + .04), (0, y + .04)], 16) for y in (-1.56, 1.56)]
for k in q.d: V, N, U, T = q.arrays(k); f = lambda a: np.stack([a[:, 0], a[:, 2], a[:, 1]], 1); o.raw(k[2], f(V) + (-7.3, 2.15, 0), f(N), U, T)
[o.bx('jaune', -7.3, 1.0, s * 1.75, .5, 1.3, .12) for s in (-1, 1)]; o.bx('gris_mat', -2.6, 1.0, 0, 1.5, .5, 1.8); o.bx('rouille', -4.7, 1.0, .1, 1.4, .8, 1.6); pipe(o, 'noir_mat', [(7.2, 1.2, 0), (7.2, 2.0, 0)], .16, 10)
[o.lathe('orange_bouee', [(0, 0), (.22, .08), (.27, .3), (.2, .5), (.07, .6), (0, .62)], 10, (x, z)) if False else None for x, z in ()]
for i in range(9): x = -9.5 + i * 2.3; s = 1 if i % 2 else -1; w = 3.45 if x < 2 else 3.45 - (x - 2) ** 2 * .035; q = Part(); q.lathe('pneu', [(.24, -.1), (.40, -.1), (.43, 0), (.40, .1), (.24, .1), (.24, -.1)], 14); [o.raw(k[2], np.stack([V[:, 0], V[:, 2], V[:, 1] * s2], 1) + (x, .95, s2 * (w + .08)), np.stack([N[:, 0], N[:, 2], N[:, 1] * s2], 1), U, T) for s2 in (-1, 1) for k in q.d for V, N, U, T in [q.arrays(k)] if x < 7]
o = new('barge'); hull(o, 27, 7.4, 1.5, 1.5, ('rouille_coque', 'rouille_coque', 'coque_rouge'), bow=2.6, stern=.95, deck=1.35, sheer=.25, deckmat='pont_rouille'); fix_up(o, 'pont_rouille'); [o.bx('rouille', 1.5, 1.35, s * 2.55, 17, .85, .12) for s in (-1, 1)]; [o.bx('rouille', x, 1.35, 0, .12, .85, 5.1) for x in (-7, 10)]; o.quad('noir_mat', (-6.9, 1.42, -2.5), (9.9, 1.42, -2.5), (9.9, 1.42, 2.5), (-6.9, 1.42, 2.5), (0, 1, 0), None, K0); [o.bx('tole_larmee', x, 2.2, .1 * k, 2.7, .08, 5.3) for k, x in enumerate((-5.4, -2.6, 8.4))]; o.bx('blanc_use', -10.3, 1.35, 0, 3.6, 2.2, 4.2); windows(o, -8.49, 0, 1, 'x', 3, .8, .7, 2.4); [windows(o, -10.3, s * 2.115, s, 'z', 3, .7, .6, 2.4) for s in (-1, 1)]; o.bx('rouille', -10.3, 3.55, 0, 4.0, .1, 4.6); bar(o, 'rouille', (-9, 3.6, 0), (-8.6, 8, .3), .14)
def small(name, c1, c2): o = new(name); hull(o, 6.6, 2.3, .72, .45, (c1, c2, 'coque_rouge'), deck=.22, sheer=.28, n=16); fix_up(o, 'pont'); [o.bx('bois', x, .5, 0, .26, .05, w) for x, w in ((-2.2, 1.9), (-.4, 2.0), (1.4, 1.6))]; o.bx('noir_mat', -3.45, .3, 0, .32, .8, .3)
small('canot0', 'canot_vert', 'blanc_use'); small('canot1', 'blanc_use', 'rouge'); o = new('canot_ber'); o.place(M['canot0'], 0, .95, 0); [(o.bx('bois', x, 0, 0, .16, .5, 2.1), [bar(o, 'bois', (x, .45, s * .9), (x, 1.15, s * 1.0), .13) for s in (-1, 1)]) for x in (-1.7, 1.5)]
o = new('vedette'); hull(o, 11, 3.5, 1.15, .7, ('blanc_use', 'orange', 'coque_rouge'), deck=.6, sheer=.5, n=20); fix_up(o, 'pont'); o.bx('blanc_use', .6, .6, 0, 3.6, 2.1, 2.5); o.bx('orange', .6, 2.7, 0, 4.0, .1, 2.9); windows(o, 2.42, 0, 1, 'x', 3, .7, .75, 1.65); [windows(o, .6, s * 1.265, s, 'z', 4, .72, .7, 1.65) for s in (-1, 1)]; bar(o, 'acier', (.2, 2.8, 0), (0, 5.2, 0), .08); rail(o, 'acier', [(-4.9, .7, -1.5), (-4.9, .7, 1.5)], .9, 1.); o.bx('gyro', .1, 5.2, 0, .1, .16, .1)
o = new('chaland'); hull(o, 17, 5.2, 1.5, .8, ('kaki', 'kaki', 'noir_mat'), bow=3.2, stern=.97, deck=.45, sheer=.12, n=18, deckmat='tole_larmee'); fix_up(o, 'tole_larmee'); o.bx('kaki', -6.3, .45, 0, 3.2, 2.7, 3.0); windows(o, -4.69, 0, 1, 'x', 3, .7, .6, 2.3); o.bx('kaki', -6.3, 3.15, 0, 3.5, .12, 3.4); bar(o, 'kaki', (-7, 3.2, 0), (-7.2, 6.2, 0), .1); [o.bx('projecteur', -4.6, 3.3, s * 1.1, .16, .24, .34) for s in (-1, 1)]

# ---------------------------------------------------------------- the lighthouse
o = new('phare'); r_ = lambda y: 2.55 - .055 * y; o.lathe('pierre_b', [(3.6, 0), (3.6, .55), (3.25, .6), (3.25, 1.1), (2.75, 1.25), (2.62, 1.3)], 28)
for i in range(5): y0, y1 = 1.3 + i * 2.3, 1.3 + (i + 1) * 2.3; o.lathe('phare_blanc' if i % 2 == 0 else 'phare_rouge', [(r_(y0), y0), (r_(y1), y1)], 28)
y = 12.8; o.lathe('pierre_b', [(r_(y), y), (2.3, y + .3), (2.75, y + .5), (2.75, y + .7), (0, y + .7)], 28); P = [(2.62 * math.cos(a), y + .7, 2.62 * math.sin(a)) for a in np.linspace(0, 2 * pi, 17)]; rail(o, 'phare_fer', P, 1.0, 1.1); o.lathe('phare_blanc', [(1.45, y + .7), (1.45, y + 1.3), (1.55, y + 1.35)], 16); o.lathe('verre_phare', [(1.4, y + 1.35), (1.4, y + 3.1)], 16); [o.tube('phare_fer', [(1.42 * math.cos(a), y + 1.3, 1.42 * math.sin(a)), (1.42 * math.cos(a), y + 3.1, 1.42 * math.sin(a))], .035, 5) for a in np.linspace(0, 2 * pi, 9)[:-1]]; o.lathe('phare_rouge', [(1.7, y + 3.05), (1.72, y + 3.2), (1.2, y + 3.75), (.35, y + 4.15), (.2, y + 4.4), (.24, y + 4.6), (0, y + 4.75)], 16); o.lathe('lampe_phare', [(0, y + 1.8), (.42, y + 1.9), (.5, y + 2.3), (.42, y + 2.7), (0, y + 2.8)], 12); o.tube('phare_fer', [(0, y + 4.6, 0), (0, y + 6.4, 0)], .03, 5)
o.bx('pierre_b', 0, .0, -2.75, 1.9, 3.3, .7); o.bx('boiserie1', 0, 1.0, -3.05, 1.1, 2.1, .16); [o.bx('pierre_b', 0, 0, -3.4 - .35 * i, 1.7, .95 - .32 * i, .36) for i in range(3)]; [(o.bx('pierre_b', 0, h, -r_(h) + .1, .8, 1.1, .35), o.bx('vitre_auto', 0, h + .2, -r_(h) - .08, .46, .7, .04)) for h in (5.2, 9.6)]

# ---------------------------------------------------------------- the fuel depot
def number(o, k, r, y, w, a0=-pi / 2):
    h = w / 4; u, v = (k % 2) * .5, 1 - (k // 2 + 1) * .125; n = 10; t = w / r; A = np.linspace(-t / 2, t / 2, n + 1) + a0; P = np.array([[(r * math.cos(a), yy, r * math.sin(a)) for a in A] for yy in (y, y + h)]); U = np.array([[(u + .5 * i / n, vv) for i in range(n + 1)] for vv in (v, v + .125)]); N = P * (1, 0, 1) / r; i = np.arange(2 * (n + 1)).reshape(2, -1); T = np.stack([i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[:-1, :-1], i[1:, 1:], i[1:, :-1]], -1).reshape(-1, 3); o.raw('marques', P.reshape(-1, 3), N.reshape(-1, 3), U.reshape(-1, 2), T)
CR, CH = 4.3, 7.4
def ladder(o):
    n = 30; A = np.linspace(.4, 3.0, n + 1); P = [A_([(CR + .45) * math.cos(a), .2 + (CH - .2) * i / n, (CR + .45) * math.sin(a)]) for i, a in enumerate(A)]
    for i, a in enumerate(A[:-1]): o.box('tole_larmee', P[i], (math.cos(a), math.sin(a)), .8, .05, .36, K0)
    Q = [p + A_([math.cos(a), 0, math.sin(a)]) * .38 for p, a in zip(P, A)][::3]; rail(o, 'jaune', Q, 1.0, 9.)
o = new('cuve'); o.lathe('beton', [(CR + .35, 0), (CR + .35, .22), (CR, .22)], 36); o.lathe('cuve_peinte', [(CR, .2), (CR, CH)], 36); [o.lathe('cuve_peinte', [(CR + .005, y), (CR + .05, y + .02), (CR + .05, y + .08), (CR + .005, y + .10)], 36) for y in (2.4, 4.8, CH - .1)]; o.lathe('cuve_peinte', [(CR + .02, CH), (CR * .5, CH + .55), (0, CH + .8)], 36); ladder(o); rail(o, 'jaune', [((CR - .1) * math.cos(a), CH, (CR - .1) * math.sin(a)) for a in np.linspace(0, 2 * pi, 19)], .95, 2.); number(o, 12, CR + .02, 4.9, 4.6); number(o, 13, CR + .02, 4.9, 4.6, pi / 2); o.lathe('acier', [(.35, CH + .6), (.35, CH + 1.0), (.42, CH + 1.0), (.42, CH + 1.08), (0, CH + 1.1)], 12, (1.4, .8)); pipe(o, 'rouge', [(CR * .9, .9, -.0), (CR + .9, .9, 0), (CR + .9, .28, 0), (CR + 2.0, .28, 0)], .13, 10)
o = new('cuve_morte'); n, m = 44, 9; th = np.linspace(0, 2 * pi, n + 1); nz = lambda a, y: math.sin(3 * a + y) * .5 + math.sin(7 * a - 1.7 * y) * .3 + math.sin(2 * a + 2.1 * y + 1) * .4; tp = [CH * (.55 + .28 * nz(a, 0) + .10 * math.sin(11 * a)) for a in th]
P = np.array([[((CR - .55 * max(0, nz(a, y * 5)) * y ** 1.4 + .5 * y * y * math.sin(5 * a)) * math.cos(a), .2 + (tp[i] - .2) * y, (CR - .55 * max(0, nz(a, y * 5)) * y ** 1.4 + .5 * y * y * math.sin(5 * a)) * math.sin(a)) for i, a in enumerate(th)] for y in np.linspace(0, 1, m)]); P[:, -1] = P[:, 0]; U = np.array([[(a * CR, p[1]) for a, p in zip(th, r)] for r in P]); o.grid('carcasse', P, U, False, True); o.grid('carcasse', P * (.985, 1, .985), U, True, True); o.lathe('beton', [(CR + .35, 0), (CR + .35, .22), (CR, .22), (0, .24)], 36); [o.bx('carcasse', R.uniform(-2.6, 2.6), .2, R.uniform(-2.6, 2.6), R.uniform(1, 3), .1, R.uniform(.6, 1.6), '', R.uniform(0, 180)) for _ in range(7)]
def lying(o, mat, x0, x1, r, y, caps=.5, n=22):
    t = np.linspace(0, 2 * pi, n + 1); prof = [(x0 - caps, .02), (x0 - caps * .8, r * .55), (x0 - caps * .35, r * .88), (x0, r), (x1, r), (x1 + caps * .35, r * .88), (x1 + caps * .8, r * .55), (x1 + caps, .02)]; P = np.array([[(x, y + q * math.sin(a), q * math.cos(a)) for a in t] for x, q in prof]); U = np.array([[(a * r, x) for a in t] for x, q in prof])
    q = Part(); q.grid(mat, P, U, False, True); V, N, _, _ = [x for k in q.d for x in q.arrays(k)][:4]; out = ((V - (0, y, 0)) * (0, 1, 1) * N).sum() > 0; o.grid(mat, P, U, not out, True)
o = new('wagon_citerne'); lying(o, 'cuve_peinte', -4.4, 4.4, 1.35, 2.35); o.bx('noir_mat', 0, .85, 0, 11.2, .2, 1.6); [o.bx('noir_mat', x, .55, s * .95, 2.4, .34, .12) for x in (-3.8, 3.8) for s in (-1, 1)]; [wheel(o, x + k, .46, s * .72, .46, .13, s) for x in (-3.8, 3.8) for k in (-.8, .8) for s in (-1, 1)]; o.lathe('acier', [(.4, 3.65), (.4, 3.95), (0, 4.0)], 12); [o.bx('acier', s * 5.75, 1.0, z, .35, .3, .3) for s in (-1, 1) for z in (-.8, .8)]; rail(o, 'jaune', [(-1.6, 3.7, .35), (1.6, 3.7, .35)], .6, 1.); [bar(o, 'rouille', (x, 1.0, s * .75), (x, 1.5, s * 1.1), .16) for x in (-3.4, 3.4) for s in (-1, 1)]
o = new('wagon_plat'); o.bx('bois', 0, 1.06, 0, 12.4, .1, 2.7); [o.bx('rouille', 0, .82, s * 1.2, 12.6, .3, .14) for s in (-1, 1)]; [o.bx('noir_mat', x, .55, s * .95, 2.4, .3, .12) for x in (-4.4, 4.4) for s in (-1, 1)]; [wheel(o, x + k, .46, s * .72, .46, .13, s) for x in (-4.4, 4.4) for k in (-.8, .8) for s in (-1, 1)]; [o.bx('rouille', x, 1.1, s * 1.32, .1, .9, .1) for x in (-5.8, -3.4, -1.1, 1.1, 3.4, 5.8) for s in (-1, 1)]; [o.bx('acier', s * 6.4, .95, z, .3, .3, .3) for s in (-1, 1) for z in (-.8, .8)]
o = new('camion_citerne'); lying(o, 'orange_use', -3.9, 1.3, 1.12, 2.0, .25); o.bx('noir_mat', -.3, .72, 0, 8.6, .22, 1.0); o.bx('orange_use', 3.35, .85, 0, 1.9, 2.0, 2.4); o.bx('orange_use', 3.2, 2.85, 0, 1.5, .14, 2.3); windows(o, 4.315, 0, 1, 'x', 1, 2.0, .85, 1.8); [windows(o, 3.4, s * 1.215, s, 'z', 1, 1.1, .75, 1.85) for s in (-1, 1)]; o.bx('noir_mat', 4.36, .55, 0, .16, .34, 2.4); [o.bx('phare', 4.33, 1.1, s * .9, .05, .2, .3) for s in (-1, 1)]; [wheel(o, x, .5, s * 1.02, .5, .34, s) for x in (3.2, -1.9, -3.1) for s in (-1, 1)]; number(o, 12, 1.0, 90, .01)

# ---------------------------------------------------------------- the quay
o = new('bitte'); o.lathe('bitte', [(.34, 0), (.34, .05), (.2, .09), (.165, .2), (.18, .27), (.29, .32), (.30, .37), (.2, .40), (0, .405)], 16)
o = new('chaine'); [o.lathe('bitte', [(.09, 0), (.07, .05), (.06, .72), (.09, .78), (.05, .86), (0, .88)], 8, (x, 0)) for x in (-1.5, 1.5)]; o.tube('bitte', [(x, .72 - .24 * (1 - (x / 1.5) ** 2), 0) for x in np.linspace(-1.5, 1.5, 11)], .024, 5)
o = new('echelle_quai'); [o.tube('rouille', [(x, .25, 0), (x, -2.4, 0)], .03, 5) for x in (-.22, .22)]; [o.tube('rouille', [(-.22, y, 0), (.22, y, 0)], .018, 5) for y in np.arange(-2.2, .2, .3)]
o = new('mat_quai'); o.lathe('gris_mat', [(.26, 0), (.26, .5), (.17, .6), (.10, 9.6)], 12); o.bx('gris_mat', 0, 9.55, 0, 2.7, .1, .12)
for s in (-1, 1): o.bx('gris_mat', s * 1.25, 9.36, -.28, .46, .16, .72); o.bx('lampe_froide', s * 1.25, 9.33, -.3, .38, .035, .56)
o = new('tube_neon'); o.bx('gris_mat', 0, .05, 0, 1.6, .07, .2); [o.tube('neon_froid', [(-.74, .02, z), (.74, .02, z)], .02, 6) for z in (-.05, .05)]
o = new('suspension'); o.bx('gris_mat', 0, .06, 0, 1.7, .10, .26); [o.quad('gris_mat', (-.85, .07, s * .13), (.85, .07, s * .13), (.85, -.02, s * .24), (-.85, -.02, s * .24), (0, .8, s * .6), None, K0) for s in (-1, 1)]; [o.quad('blanc', (-.85, .065, s * .13), (.85, .065, s * .13), (.85, -.022, s * .235), (-.85, -.022, s * .235), (0, -.8, -s * .6), None, K0) for s in (-1, 1)]; [o.tube('neon_froid', [(-.78, .025, z), (.78, .025, z)], .019, 6) for z in (-.06, .06)]; [o.tube('noir_mat', [(x, .16, 0), (x, 2.4, 0)], .008, 3) for x in (-.6, .6)]
def crate(o, x, y, z, mat, yaw=0., open_=True, k=1.):
    q = Part(); W, D, Hh = .80 * k, .46 * k, .27 * k; t = .025
    for s in (-1, 1): q.bx(mat, 0, .0, s * (D / 2 - t / 2), W, Hh, t); q.bx(mat, s * (W / 2 - t / 2), 0, 0, t, Hh, D - 2 * t); q.bx(mat, 0, Hh - .04, s * D / 2, W + .02, .04, .03)
    if open_: q.bx(mat, 0, .01, 0, W - .05, .02, D - .05)
    o.place(q, x, y, z, yaw)
CM = ('caisse_bleue', 'caisse_blanche', 'caisse_rouge', 'caisse_verte')
for v in range(4):
    o = new('caisses%d' % v); r = np.random.RandomState(40 + v)
    for i, (x, z) in enumerate([(-.45, -.25), (.42, -.28), (-.42, .27), (.45, .25)][:4 if v != 2 else 2]):
        n = r.randint(1, 7) if v else r.randint(4, 8); m = CM[(v + (i // 2)) % 4]; [crate(o, x + r.uniform(-.02, .02), j * .25, z + r.uniform(-.02, .02), m if r.rand() < .85 else CM[r.randint(4)], r.uniform(-3, 3), j == n - 1) for j in range(n)]
o = new('caisse_seule'); crate(o, 0, 0, 0, 'caisse_blanche')
o = new('bac'); [o.bx('caisse_grise', x, .14, 0, .06, .72, 1.0) for x in (-.57, .57)]; [o.bx('caisse_grise', 0, .14, z, 1.2, .72, .06) for z in (-.47, .47)]; o.bx('caisse_grise', 0, .14, 0, 1.1, .08, .9); [o.bx('caisse_grise', x, 0, 0, .16, .14, 1.0) for x in (-.5, 0, .5)]; o.bx('glace', 0, .6, 0, 1.08, .04, .88)
def fish(o, x, y, z, yaw, L=.42):
    q = Part(); P = np.array([[(s * L / 2, .045 + .055 * w * math.sin(a) * L / .42, .035 * w * math.cos(a) * L / .42) for a in np.linspace(0, 2 * pi, 9)] for s, w in ((-1, .05), (-.8, .5), (-.3, 1), (.2, .85), (.7, .3), (.8, .16))]); q.grid('poisson', P, None, False, True); q.card('poisson', (.36 * L, .04, -.01), (.52 * L, 0, 0), (.52 * L, .12, 0), (.36 * L, .06, .01)); o.place(q, x, y, z, yaw)
o = new('poissons'); [fish(o, R.uniform(-.8, .8), .02 + R.uniform(0, .05), R.uniform(-.34, .34), R.uniform(-30, 30) + 180 * R.randint(2), R.uniform(.34, .55)) for _ in range(16)]; P = np.array([[(x, .035 * (1 - (abs(x)) ** 4) * (1 - (abs(z) / .45) ** 4) + .012 * math.sin(x * 17 + z * 23), z) for x in np.linspace(-1, 1, 13)] for z in np.linspace(-.45, .45, 7)]); o.grid('glace', P, None, True); fix_up(o, 'glace')
o = new('table_criee'); o.bx('inox', 0, .80, 0, 2.4, .05, 1.1); [o.bx('inox', 0, .84, s * .53, 2.4, .06, .03) for s in (-1, 1)]; [o.bx('inox', x, 0, z, .05, .8, .05) for x in (-1.1, 1.1) for z in (-.48, .48)]; o.bx('inox', 0, .25, 0, 2.2, .03, .95)
o = new('tapis'); o.bx('inox', 0, .72, 0, 6, .12, .8); o.bx('noir_mat', 0, .84, 0, 5.9, .02, .62); [o.bx('inox', x, 0, s * .34, .06, .72, .06) for x in (-2.8, -.9, .9, 2.8) for s in (-1, 1)]; [o.bx('inox', 0, .84, s * .38, 6, .09, .03) for s in (-1, 1)]
def pot(o, x, y, z, yaw=0.):
    q = Part(); [q.tube('bois', [(-.42, .02 + .36 * math.sin(a), .26 * math.cos(a)), (.42, .02 + .36 * math.sin(a), .26 * math.cos(a))], .013, 4) for a in np.linspace(0, pi, 7)]; q.bx('bois', 0, 0, 0, .9, .03, .56)
    P = np.array([[(x_, .02 + .35 * math.sin(a), .25 * math.cos(a)) for a in np.linspace(0, pi, 8)] for x_ in (-.42, 0, .42)]); U = np.array([[(a * .5, x_ * 1.2) for a in np.linspace(0, pi, 8)] for x_ in (-.42, 0, .42)]); q.grid('filet', P, U); q.grid('filet', P, U, True); o.place(q, x, y, z, yaw)
for v in range(2):
    o = new('casiers%d' % v)
    for j in range(3 + v):
        for i in range(3 - (j > 1) - (j > 2)): pot(o, (i - 1 + .5 * (j > 1)) * .95 + R.uniform(-.04, .04), j * .37, R.uniform(-.05, .05), R.uniform(-5, 5)); pot(o, (i - 1 + .5 * (j > 1)) * .95 + R.uniform(-.04, .04), j * .37, .64 + R.uniform(-.05, .05), R.uniform(-5, 5)) if v else None
def heap(name, mat, w, d, h, seed, floats):
    o = new(name); r = np.random.RandomState(seed); ph = r.uniform(0, 6, 8); f = lambda x, z: h * max(0, 1 - (x / w) ** 2 - (z / d) ** 2) ** .55 * (1 + .22 * math.sin(3.1 * x + ph[0]) * math.cos(2.7 * z + ph[1]) + .13 * math.sin(6.5 * x + ph[2] + 4 * z)); n = 18
    P = np.array([[(q * w * math.cos(a) * (1 + .1 * math.sin(4 * a + ph[3])), f(q * w * math.cos(a), q * d * math.sin(a)) - .03 * (q > .99), q * d * math.sin(a) * (1 + .1 * math.sin(3 * a + ph[4]))) for a in np.linspace(0, 2 * pi, 29)] for q in np.linspace(.02, 1, n // 2)]); U = P[..., [0, 2]] * .9 + P[..., 1:2] * .6; o.grid(mat, P, U, True, True); fix_up(o, mat)
    for _ in range(floats): a, q = r.uniform(0, 6.28), r.uniform(.2, .95); x, z = q * w * math.cos(a), q * d * math.sin(a); o.lathe('orange_bouee', [(0, 0), (.07, .02), (.10, .10), (.07, .18), (0, .2)], 7, (x, z)) if False else o.place(ball_, x, f(x, z) - .09, z)
ball_ = Part(); ball_.lathe('orange_bouee', [(0, 0), (.07, .02), (.10, .10), (.07, .18), (0, .2)], 8)
heap('filet_tas0', 'filets_v', 1.5, 1.0, .75, 1, 5); heap('filet_tas1', 'filets_b', 1.9, 1.2, .9, 2, 7); heap('filet_tas2', 'filets_o', 1.1, .9, .55, 3, 3)
o = new('sechoir'); [o.bx('bois', x, 0, 0, .12, 2.7, .12) for x in (-2.4, 0, 2.4)]; o.bx('bois', 0, 2.62, 0, 5.2, .1, .1); [bar(o, 'bois', (x, 1.9, 0), (x, .05, .9 * s), .07) for x in (-2.4, 2.4) for s in (-1, 1)]
xs = np.linspace(-2.4, 2.4, 25); ys = np.linspace(0, 1, 7); P = np.array([[(x, 2.62 - v * (2.2 + .25 * math.sin(x * 2.3)), .10 + .16 * v * math.sin(x * 3.7) + .05 * math.sin(x * 9)) for x in xs] for v in ys]); U = np.array([[(x * .9, v * 2.2) for x in xs] for v in ys]); o.grid('filet', P, U); o.grid('filet', P, U, True); [o.place(ball_, x, 2.62 - (2.2 + .25 * math.sin(x * 2.3)), .1) for x in np.linspace(-2.2, 2.2, 9)]
o = new('cabane')
def hut(o, w, d, h, mat, r=1.0):
    [o.quad(mat, *P, n, None, K0) for P, n in (([(-w, 0, -d), (w, 0, -d), (w, h, -d), (-w, h, -d)], (0, 0, -1)), ([(w, 0, d), (-w, 0, d), (-w, h, d), (w, h, d)], (0, 0, 1)), ([(-w, 0, d), (-w, 0, -d), (-w, h, -d), (-w, h, d)], (-1, 0, 0)), ([(w, 0, -d), (w, 0, d), (w, h, d), (w, h, -d)], (1, 0, 0)))]
    [o.raw(mat, [(-w, h, s * d), (w, h, s * d), (0, h + r, s * d)], [(0, 0, s)] * 3, [(-w, h), (w, h), (0, h + r)], [[0, 1, 2]]) for s in (-1, 1)]; e = .25; t = r / w
    for s in (-1, 1): a, b = (s * (w + e), h - e * t, -d - e), (0, h + r + .02, -d - e); o.quad('tole', a, (a[0], a[1], d + e), (0, b[1], d + e), b, (s * r, w, 0), [(0, 0), (2 * d, 0), (2 * d, 2), (0, 2)], K0); o.quad('tole', (a[0], a[1] - .04, a[2]), (a[0], a[1] - .04, d + e), (0, b[1] - .04, d + e), (0, b[1] - .04, b[2]), (-s * r, -w, 0), None, K0)
    o.bx('boiserie3', 0, 0, -d - .02, .95, 1.95, .06); o.bx('fer', .32, .95, -d - .08, .05, .12, .05); [o.bx('blanc_use', s * w, 0, k * d, .1, h, .1) for s in (-1, 1) for k in (-1, 1)]; o.bx('vitre_auto', w * .66, 1.05, -d - .02, .5, .6, .05); o.bx('blanc_use', w * .66, 1.0, -d - .03, .62, .06, .08)
for i, m in enumerate(('bardage_noir', 'bardage_rouge', 'bardage_bleu')): hut(new('cabane%d' % i), 1.55, 2.0, 2.15, m)
del M['cabane']
o = new('chariot'); o.bx('jaune_use', -.2, .35, 0, 1.7, .7, 1.05); o.bx('noir_mat', -.85, .45, 0, .5, .85, 1.0); o.bx('noir_mat', -.1, 1.05, 0, .5, .12, .5); o.bx('noir_mat', -.4, 1.1, 0, .1, .5, .5); [bar(o, 'noir_mat', (x, 1.0, s * .46), (x * .7, 2.1, s * .44), .07) for x in (-.75, .55) for s in (-1, 1)]; o.bx('noir_mat', -.05, 2.08, 0, 1.2, .06, 1.0); [o.bx('noir_mat', .78, .1, s * .3, .1, 2.3, .12) for s in (-1, 1)]; [o.bx('noir_mat', .8, y, 0, .08, .12, .8) for y in (.4, 1.2, 2.3)]; [o.bx('acier', 1.4, .12, s * .24, 1.15, .05, .13) for s in (-1, 1)]; [wheel(o, x, r, s * .5, r, .2, s) for x, r in ((.45, .33), (-.8, .24)) for s in (-1, 1)]
o = new('horloge_criee'); o.bx('noir_mat', 0, 0, 0, 3.2, 1.3, .22); o.quad('enseigne_port_lum', (-1.5, .1, -.12), (1.5, .1, -.12), (1.5, 1.2, -.12), (-1.5, 1.2, -.12), (0, 0, -1), [(.502, .002), (.998, .002), (.998, .123), (.502, .123)], K0); [pipe(o, 'acier', [(x, 1.3, 0), (x, 3.2, 0)], .015, 4) for x in (-1.2, 1.2)]
o = new('heurtoir'); [bar(o, 'rouille', (s * .72, 0, 0), (s * .72, 1.25, 0), .16) for s in (-1, 1)]; [bar(o, 'rouille', (s * .72, 1.1, 0), (s * .72, .05, 1.5), .14) for s in (-1, 1)]; o.bx('rouge', 0, .8, -.12, 2.3, .4, .2)
o = new('palettes'); [([o.bx('bois', 0, j * .145 + .11, z, 1.2, .022, .13) for z in (-.34, -.17, 0, .17, .34)], [o.bx('bois', x, j * .145, 0, .1, .11, .8) for x in (-.5, 0, .5)]) for j in range(5)]
o = new('bobine'); q = Part(); [q.lathe('bois', [(0, y - .04), (.8, y - .04), (.8, y + .04), (0, y + .04)], 20) for y in (-.45, .45)]; q.lathe('noir_mat', [(.55, -.41), (.55, .41)], 18); [o.raw(k[2], np.stack([V[:, 0], V[:, 2] + .8, V[:, 1]], 1), np.stack([N[:, 0], N[:, 2], N[:, 1]], 1), U, T) for k in q.d for V, N, U, T in [q.arrays(k)]]
o = new('cordage'); [o.tube('cordage', [((.42 - .02 * j) * math.cos(a), .04 + .075 * j, (.42 - .02 * j) * math.sin(a)) for a in np.linspace(0, 2 * pi, 17)], .04, 6) for j in range(4)]
o = new('ancre'); o.tube('rouille', [(0, .1, 0), (0, 1.5, .5)], .07, 8); o.tube('rouille', [(-.6, .62, .1), (-.35, .2, .02), (0, .08, 0), (.35, .2, .02), (.6, .62, .1)], [.03, .07, .08, .07, .03], 8); o.tube('rouille', [(-.5, 1.4, .47), (.5, 1.4, .47)], .035, 6)
o = new('mat_signaux'); o.lathe('blanc_use', [(.12, 0), (.1, 3), (.05, 11)], 10); bar(o, 'blanc_use', (-2.2, 8, 0), (2.2, 8, 0), .08); [pipe(o, 'acier', [(s * 2.1, 8, 0), (s * .5, .8, 0)], .008, 4) for s in (-1, 1)]; [o.card(c, (s * (2.02 - .21 * j), 7.5 - .85 * j, 0), (s * (2.02 - .21 * j) + .7, 7.45 - .85 * j, .12), (s * (2.02 - .21 * j) + .66, 6.95 - .85 * j, .10), (s * (2.02 - .21 * j) - .1, 6.95 - .85 * j, 0)) for s in (-1, 1) for j, c in enumerate(('rouge', 'jaune', 'bleu') if s > 0 else ('blanc', 'bleu', 'rouge'))]; o.bx('neon_rouge', 0, 11, 0, .12, .18, .12)
# ---------------------------------------------------------------- the far shore: only shapes and a few lights
o = new('horizon'); xs = np.linspace(-420, 420, 85); hills = [15 + 9 * abs(math.sin(x * .011 + 1)) + 4 * math.sin(x * .031) + 2 * math.sin(x * .09) for x in xs]; [o.quad('loin', (a, -2, 0), (b, -2, 0), (b, hb, 0), (a, ha, 0), (0, 0, -1), None, K0) for a, b, ha, hb in zip(xs[:-1], xs[1:], hills[:-1], hills[1:])]; r = np.random.RandomState(8)
for x, s in ((-190, .9), (-150, .7), (170, .8), (206, 1.)):
    for k in (-6, 6): bar(o, 'loin', (x + k * s, 0, -6), (x + k * s * .8, 24 * s, -6), 1.3)
    bar(o, 'loin', (x - 26 * s, 25 * s, -6), (x + 34 * s, 25 * s, -6), 1.6); bar(o, 'loin', (x, 25 * s, -6), (x, 39 * s, -6), 1.0); bar(o, 'loin', (x, 38 * s, -6), (x + 33 * s, 26 * s, -6), .4); bar(o, 'loin', (x, 38 * s, -6), (x - 25 * s, 26 * s, -6), .4); o.bx('neon_rouge', x, 39.2 * s, -6, .8, .8, .8)
[o.bx('loin', x, 0, -4, r.uniform(8, 26), r.uniform(12, 21), 5) for x in r.uniform(-250, 260, 26)]; [o.bx('lampe_froide' if r.rand() < .55 else 'lampe', x, r.uniform(5, 14), -9, .5, .35, .3) for x in r.uniform(-260, 260, 30)]

print(save_kit(M, OUT + 'kit.bin')); print(' '.join(sorted({k[2] for o in M.values() for k in o.d}))); print({n: sum(sum(len(t) for t in L[3]) for L in o.d.values()) for n, o in M.items()})

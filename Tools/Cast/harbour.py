"""What people wear on the docks: sou'wester, watch cap, peaked cap, hard hat, hi-vis vest, chest waders."""
import numpy as np, mh
from build import *
from kit import Skin, strap, outward, dome, frame, box, catmull

def turned(c, prof, col, name='hat', kind=CLOTH, tex='own_canvas', detail=D_CANVAS, dscale=5., lift=.050, wear_=.3, n=40, shape=None):
    """A hat turned round the head: prof = (how much wider than the head, height). shape(a, i) may move a ring point: (wider, higher)."""
    import wear as wr
    W = mh.weights(); e = (c.P[IDX['eyeL']] + c.P[IDX['eyeR']]) / 2; hd = c.B[:13380]; hd = hd[(hd[:, 1] > e[1] + .02) & (W[:13380, IDX['head']] > .5)]; cen = np.array([0, e[1] + lift, hd[:, 2].mean() - .004]); V = []
    for i, (k, y) in enumerate(prof):
        for j in range(n): a = j / n * 2 * np.pi; d = np.array([np.sin(a), 0, np.cos(a)]); r = ((hd - cen) @ d).max() + .010; w, up = shape(a, i) if shape else (0, 0); V.append(cen + d * r * (k + w) + [0, y + up, 0])
    F = [[j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i] for j in range(len(prof) - 1) for i in range(n)]; V = np.array(V); p = Part(name, V, F, np.stack([V[:, 0], V[:, 2] + V[:, 1]], 1), None, None, kind=kind, tex=tex, detail=detail, dscale=dscale, bone='head', frays=False); p = outward(p, cen[None] + [[0, .05, 0]]); p.col = wr.worn(p.V, p.F, col, wear_); c.parts.append(p); return p

def souwester(c, col):
    def f(a, i): b = (0, .2, 1, 1, 1, .2, 0, 0, 0, 0, 0, 0)[i]; bk = max(0, -np.cos(a)); return .30 * bk * b, -b * (.030 * bk + .012 * np.sin(a * 3 + 1) + .02 * abs(np.sin(a))) + .004 * np.sin(a * 7)
    return turned(c, [(1.0, .045), (1.12, .040), (1.50, .012), (1.55, .004), (1.51, .0), (1.12, .026), (1.02, .032), (1.02, .055), (.98, .082), (.80, .112), (.48, .130), (.0, .134)], col, kind=RUBBER, shape=f)
def beanie(c, col): return turned(c, [(1.03, -.030), (1.10, -.026), (1.11, -.006), (1.10, .012), (1.05, .016), (1.05, .050), (1.0, .086), (.82, .118), (.50, .136), (.0, .142)], col, tex='own_wool', detail=D_KNIT, dscale=7., lift=.045, shape=lambda a, i: (.012 * np.sin(a * 5 + i), .006 * np.sin(a * 2 + 1)))
def peaked(c, col, band=(.03, .03, .035)):
    from heroes import lin
    turned(c, [(1.03, .0), (1.05, .002), (1.05, .036), (1.06, .038), (1.20, .066), (1.24, .076), (1.20, .086), (.95, .098), (.5, .104), (.0, .106)], col, name='cap', tex='own_wool', detail=D_WOOL, lift=.034, shape=lambda a, i: (0, .016 * np.cos(a) * (i > 3) + .004 * np.sin(a * 3)))
    e = (c.P[IDX['eyeL']] + c.P[IDX['eyeR']]) / 2; W = mh.weights(); hd = c.B[:13380]; hd = hd[(hd[:, 1] > e[1] + .02) & (W[:13380, IDX['head']] > .5)]; cen = np.array([0, e[1] + .034, hd[:, 2].mean() - .004]); V, T = [], []; n, m = 17, 5
    for i in range(n):
        a = np.radians(-64 + 128 * i / (n - 1)); d = np.array([np.sin(a), 0, np.cos(a)]); r = ((hd - cen) @ d).max() + .012
        for j in range(m): t = j / (m - 1); L = .050 * np.cos(a * .95) ** .8; V.append(cen + d * (r + L * t) + [0, .004 - .026 * t * t - .010 * t, 0]); T.append((i * .012, t * .05))
    F = [[i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j] for i in range(n - 1) for j in range(m - 1)]; V = np.array(V); lo = V - [0, .004, 0]; k = len(V); F = F + [[v + k for v in f[::-1]] for f in F]; p = Part('peak', np.vstack([V, lo]), F, np.array(T + T), None, None, kind=LEATHER, tex='own_leather', detail=D_LEATHER, dscale=5., col=band, bone='head', frays=False); c.parts.append(outward(p, cen[None] + [[0, .0, .10]]))
    t = turned(c, [(1.058, .004), (1.066, .006), (1.066, .032), (1.058, .034)], lin('6d1f1f'), name='band', tex='own_wool', detail=D_WOOL, lift=.034)
def hardhat(c, col):
    def f(a, i): return (.16 * max(0, np.cos(a)) ** 2 if i in (1, 2) else 0), (-.012 * max(0, np.cos(a)) if i in (1, 2) else 0) + (.007 * np.exp(-(np.sin(a) / .10) ** 2) if i > 4 else 0)
    return turned(c, [(1.10, .0), (1.26, -.006), (1.27, -.002), (1.14, .010), (1.13, .040), (1.08, .078), (.92, .112), (.62, .134), (.30, .143), (.0, .145)], col, name='helmet', kind=RUBBER, tex='own_leather', detail=D_LEATHER, lift=.040, shape=f)

def vest(c, col, over):
    """A waistcoat cut from the garment it is worn over, with two grey bands round it and one over each shoulder."""
    import wear as wr
    src = [p for p in c.parts if p.name.startswith(over)][0]; u, h, nk = c.P[IDX['upper']], c.P[IDX['hips']], c.P[IDX['neck']]; sh = abs(c.P[IDX['armL']][0]); arm = src.W[:, [i for i, n in enumerate(NAMES) if n[:3] in ('arm', 'for', 'han')]].sum(1); N = mh.normals(src.V, src.F); used = np.unique([v for f in src.F for v in f]); V = src.V + N * .016
    for _ in range(3):   # hangs in one piece over the folds below
        t = cKDTree(V[used]); d, i = t.query(V, k=9); V = V * .4 + V[used][i].mean(1) * .6
    t = cKDTree(src.V[used]); d, i = t.query(V, k=5); gap = ((V[:, None] - src.V[used][i]) * N[used][i]).sum(2).min(1); V = V + N * np.clip(.013 - gap, 0, .05)[:, None]
    y = V[:, 1]; vn = np.abs(V[:, 0]) - np.clip((y - (u[1] - .16)) / .20, 0, 1) * .085; ok = (y > h[1] - .06) & (y < nk[1] + .01) & (arm < .42) & ~((V[:, 2] > h[2]) & (np.abs(V[:, 0]) < .012 + np.clip((y - (u[1] - .14)) / .16, 0, 1) * .075)); keep = [i for i, f in enumerate(src.F) if ok[f].all()]
    p = Part('vest', V, [src.F[i] for i in keep], np.stack([np.arctan2(V[:, 0], V[:, 2] - h[2]) * .17, V[:, 1]], 1), None, src.W, kind=CLOTH, tex='own_canvas', detail=D_POPLIN, dscale=6., frays=True); k = np.unique([v for f in p.F for v in f]); m_ = -np.ones(len(V), int); m_[k] = np.arange(len(k)); p.V, p.T, p.W = p.V[k], p.T[k], p.W[k].copy(); p.F = [[int(m_[v]) for v in f] for f in p.F]; p.FT = p.F; p.W[:, [i for i, n in enumerate(NAMES) if n[:3] in ('arm', 'for', 'han', 'thu', 'ind', 'mid', 'rin', 'pin')]] *= .15; p.W /= p.W.sum(1, keepdims=True); p.col = wr.worn(p.V, p.F, col, .15); c.parts.append(p); sk = Skin(c, [p]); q4 = np.array([f if len(f) == 4 else list(f) + [f[-1]] for f in p.F]); X = [sk.V]; Y = [sk.W]; Z = [sk.N]
    for a_ in (.17, .5, .83):   # the garment is coarse: more points for the bands to lie on
        for b_ in (.17, .5, .83):
            for L_, A_ in ((X, sk.V), (Y, sk.W), (Z, sk.N)): A0 = A_[q4]; L_.append((A0[:, 0] * (1 - a_) + A0[:, 1] * a_) * (1 - b_) + (A0[:, 3] * (1 - a_) + A0[:, 2] * a_) * b_)
    sk.V, sk.W, sk.N = (np.concatenate(L_) for L_ in (X, Y, Z)); sk.t = cKDTree(sk.V); G = dict(kind=CLOTH, tex='own_canvas', detail=D_POPLIN, col=(.80, .82, .80)); m = h * [0, 0, 1]
    for y0 in (h[1] + .10, h[1] + .235): q, _, _ = strap(sk, [(np.sin(a) * .4, y0, m[2] + np.cos(a) * .4) for a in np.arange(14) * 2 * np.pi / 14], lambda q: m + [0, q[1], 0], .048, .0025, 72, closed=True, name='stripe', **G); c.parts.append(q)
    for g in (-1, 1): q, _, _ = strap(sk, [(.105 * g, h[1] + .25, .4), (.105 * g, u[1] - .05, .4), (.105 * g, u[1] + .16, m[2]), (.105 * g, u[1] - .05, -.4), (.105 * g, h[1] + .25, -.4)], lambda q: np.array([q[0], min(q[1], u[1] - .02), m[2]]), .048, .0025, 40, name='stripe', **G); c.parts.append(q)

def bib(c, col):
    """The top of chest waders: a band of rubber round the ribs, higher in front, and two braces."""
    import wear as wr
    sk = Skin(c, None, True); u, h = c.P[IDX['upper']], c.P[IDX['hips']]; n, m = 56, 14; V, T = [], []
    for i in range(n):
        a = i / n * 2 * np.pi; d = np.array([np.sin(a), 0, np.cos(a)]); top = u[1] - .10 - .09 * (1 - max(0, np.cos(a)) ** .7)
        for j in range(m): y = h[1] - .07 + (top - h[1] + .07) * j / (m - 1); s, _ = sk.out(d * .4 + [0, y, h[2]], np.array([0, y, h[2]]), .04); s = s + d * (.012 + .005 * np.sin(a * 6 + y * 25)); s[1] = y; V.append(s); T.append((a * .17, y))
    F = [[i * m + j, ((i + 1) % n) * m + j, ((i + 1) % n) * m + j + 1, i * m + j + 1] for i in range(n) for j in range(m - 1)]; V = np.array(V); p = Part('bib', V, F, np.array(T), None, None, kind=RUBBER, tex='own_canvas', detail=D_CANVAS, dscale=6., frays=True); p = outward(p, np.array([[0, h[1] + y, h[2]] for y in (0, .1, .2, .3)])); p.W = sk.w(p.V, 8); p.col = wr.worn(p.V, p.F, col, .3); c.parts.append(p)
    s2 = Skin(c, None, True)
    for g in (-1, 1): q, _, _ = strap(s2, [(.085 * g, u[1] - .12, .4), (.095 * g, u[1] + .05, .3), (.10 * g, u[1] + .16, h[2]), (.06 * g, u[1] - .02, -.4), (.01 * g, u[1] - .18, -.4)], lambda q: np.array([q[0] * .8, min(q[1], u[1]), h[2]]), .036, .004, 34, name='brace', kind=LEATHER, tex='own_leather', col=(.09, .08, .07)); c.parts.append(q)

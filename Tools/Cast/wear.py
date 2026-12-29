"""Bigger pieces of clothing and kit put together from kit.py: pockets, collars, scarves, packs, caps, holsters, gloves."""
import numpy as np, mh, own, sew
from cloth import relax_uv, calm, iron
from mh import IDX, NAMES
from kit import *
from scipy.spatial import cKDTree

J = lambda c, n: c.P[IDX[n]].copy()
def worn(V, F, base, amount=.35):
    """Colour per vertex: cloth fades where folds stick out and stays dark in the hollows."""
    N = mh.normals(V, F); nb = [set() for _ in V]
    for f in F:
        for i in f: nb[i].update(f)
    nb = [np.array(sorted(x)) if x else np.array([0]) for x in nb]; X = V.copy()
    for _ in range(3): X = np.array([X[j].mean(0) for j in nb])
    h = ((V - X) * N).sum(1); h = h / max(np.percentile(np.abs(h), 92), 1e-6); return np.array(base) * (1 + amount * np.clip(h, -1, 1.2))[:, None]

def tailor_uv(c, V, F, W):
    """Pattern pieces in metres: the trunk unrolled round the body, each sleeve round its arm. Splits only at the seams."""
    ids = lambda s: [i for i, n in enumerate(NAMES) if n in ('arm' + s, 'armT' + s, 'fore' + s, 'foreT' + s, 'hand' + s)]; U = np.zeros((len(V), 3, 2)); cen = J(c, 'hips'); a = np.arctan2(V[:, 0] - cen[0], cen[2] - V[:, 2]); U[:, 0] = np.stack([a * .17, V[:, 1]], 1)
    for k, s in ((1, 'L'), (2, 'R')):
        A, E, H = J(c, 'arm' + s), J(c, 'fore' + s), J(c, 'hand' + s); fore = np.linalg.norm(V - H, axis=1) < np.linalg.norm(V - A, axis=1); o = np.where(fore[:, None], E, A); ax = np.where(fore[:, None], H - E, E - A); L = np.linalg.norm(ax, axis=1, keepdims=True); ax = ax / L; d = V - o; y = (d * ax).sum(1); r = d - ax * y[:, None]; e1 = np.cross(ax, [0, 0, 1.]); e1 /= np.linalg.norm(e1, axis=1, keepdims=True); e2 = np.cross(ax, e1); U[:, k] = np.stack([np.arctan2((r * e2).sum(1), (r * e1).sum(1)) * .065, y + fore * np.linalg.norm(E - A)], 1)
    w = np.stack([1 - W[:, ids('L')].sum(1) - W[:, ids('R')].sum(1), W[:, ids('L')].sum(1), W[:, ids('R')].sum(1)], 1); T, FT, key = [], [], {}
    for f in F:
        k = int(w[f].sum(0).argmax()); q = U[f, k].copy(); turn_ = 2 * np.pi * (.17 if k == 0 else .065); u0 = q[0, 0]; q[:, 0] -= np.round((q[:, 0] - u0) / turn_) * turn_; g = []
        for v, (x, y) in zip(f, q):
            j = (v, k, round(x, 3))
            if j not in key: key[j] = len(T); T.append((x, y))
            g.append(key[j])
        FT.append(g)
    return np.array(T), FT

def sewn(c, name, spec, col, tex, detail, dscale=5., kind=CLOTH, thick=.004, wear=.20, tails=None, **k):
    V, F, T, FT = sew.garment(c, name, spec); W0 = sew.skin(c, V); V = iron(V, F, J(c, 'hips'), J(c, 'spine')[1], seed=len(c.id), arm=W0[:, [i for i, m in enumerate(NAMES) if m[:3] in ('arm', 'for', 'han')]].sum(1)); W = sew.skin(c, V); T, FT = tailor_uv(c, V, F, W); T, FT = relax_uv(V, F, T, FT, say=c.id + ' ' + name); h = J(c, 'hips')[1]; W = calm(V, F, W, h + .04, h - .10)
    if tails: W = tails(V, W)
    # give the cloth a turned edge and an inside
    N = mh.normals(V, F); n = len(V); rim = [e for e, m in edges(F).items() if m == 1]; r = rims(F); inner = V - N * thick; m = {v: n + i for i, v in enumerate(r)}; ring2 = V[r] - N[r] * thick - (V[r] - V[r]).copy(); V2 = np.vstack([V, ring2]); F2 = [list(f) for f in F]; FT2 = [list(f) for f in FT]; T2 = np.vstack([T, np.zeros((len(r), 2))]); own_ = {frozenset((a, b)): (a, b) for f in F for a, b in zip(f, f[1:] + f[:1])}
    vt = {}; [vt.setdefault(v, t) for f, g in zip(F, FT) for v, t in zip(f, g)]
    for i, v in enumerate(r): T2[len(T) + i] = T[vt[v]] + .01
    for e in rim: a, b = own_[frozenset(e)]; F2.append([b, a, m[a], m[b]]); FT2.append([vt[b], vt[a], len(T) + m[a] - n, len(T) + m[b] - n])
    p = Part(name, V2, F2, T2, FT2, np.vstack([W, W[r]]), kind=kind, tex=tex, detail=detail, dscale=dscale, col=worn(V2, F2, col, wear), frays=False, **k); d = cKDTree(V[r]).query(V2)[0]; p.col = p.col * (1 - .30 * np.exp(-((d - .026) / .005) ** 2) - .10 * (d < .021))[:, None]; c.parts.append(p); return p   # the line of the turned hem

def patch(sk, at, out, w, h, t=.012, up=(0, 1, 0), nx=9, ny=9, flap=0, sag=0., name='pocket', over=None, **k):
    """A flat piece laid on the clothes: pocket, badge, flap."""
    R = frame(out, up); V, T, F = [], [], []; at = np.array(at, float)
    for j in range(ny + 1):
        for i in range(nx + 1):
            u, v = i / nx * 2 - 1, j / ny * 2 - 1; q = at + R[:, 0] * u * w / 2 + R[:, 1] * v * h / 2; s, d = sk.out(q, q - R[:, 2] * .16, .02)
            if over is not None:   # lies on the pocket where there is one, on the coat elsewhere
                o_, _ = over.out(q, q - R[:, 2] * .16, .02); s = o_ if (o_ - s) @ R[:, 2] > 0 and np.linalg.norm(o_ - q) > 1e-4 else s
            e = min(1, (1 - max(abs(u), abs(v))) * 3.2 + .0); V.append(s + R[:, 2] * (t * np.sqrt(max(0, e * (2 - e))) + .0015 + sag * (1 - v) * .5 * (1 - u * u))); T.append((u * w / 2, v * h / 2))
    for j in range(ny):
        for i in range(nx): a = j * (nx + 1) + i; F.append([a, a + 1, a + nx + 2, a + nx + 1])
    V = np.array(V); lo = V.copy(); V[:, :] = V; k.setdefault('dscale', 5.); p = Part(name, V, F, np.array(T), None, None, frays=False, **k); n = mh.normals(p.V, p.F)
    if (n @ R[:, 2]).mean() < 0: p.F = [f[::-1] for f in p.F]; p.FT = [f[::-1] for f in p.FT]
    p.W = sk.w(p.V); return p

def pocket(c, sk, at, out, w, h, col, tex, detail, flap=.42, t=.013, **k):
    c.parts.append(patch(sk, at, out, w, h, t, name='pocket', col=col, tex=tex, detail=detail, **k)); s2 = Skin(c, [c.parts[-1]]); up = np.array([0, 1, 0.]); q = np.array(at) + up * (h / 2 - h * flap / 2 + .006); f = patch(sk, q, out, w * 1.06, h * flap, .006, name='flap', over=s2, col=np.array(col) * .93, tex=tex, detail=detail, **k); c.parts.append(f)
    R = frame(out); b = np.array(at) + up * (h / 2 - h * flap + .016); s, d = sk.out(b, b - R[:, 2] * .16, .02); c.parts.append(dome(s + R[:, 2] * (t + .008), R, .008, .004, 10, 3, name='button', kind=METAL, detail=D_LEATHER, col=(.25, .22, .16))); c.parts[-1].W = sk.w(c.parts[-1].V)

def collar(c, sk, h, col, tex, detail, open_=.5, flare=.35, stand=.0, back=0., n=54, **k):
    """A turned-down collar: up from the neckline, over, and out onto the shoulders."""
    neck = (J(c, 'neck') * .6 + J(c, 'upper') * .4); neck[1] = J(c, 'neck')[1] - .012 + stand; body = sk.c.B; q = body[(np.abs(body[:, 1] - neck[1] - .01) < .015) & (np.abs(body[:, 0]) < .12)] - neck; an = np.arctan2(q[:, 0], q[:, 2]); r = np.hypot(q[:, 0], q[:, 2]); prof = [(0, 0, 0), (.004, .018, 0), (.006, .036, 0), (.013, .042, 0), (.024, .036, .1), (.040, .016, .45), (.052, -.008, .8), (.060, -.028, 1)]; V, T, F = [], [], []; m = len(prof); A = np.linspace(open_ * .55, 2 * np.pi - open_ * .55, n)
    for i, a in enumerate(A):
        k0 = np.cos(an - a) > .8; R0 = (r[k0] * np.cos(an[k0] - a)).max() + .013 if k0.any() else .07; d = np.array([np.sin(a), 0, np.cos(a)]); fr = np.clip((np.cos(a) + .2) / 1.2, 0, 1); lift = -.020 * fr
        for j, (o_, y, f) in enumerate(prof): s = h / .07; e = 1 + flare * fr * f; p = neck + d * (R0 + o_ * s * e) + [0, y * s + lift - f * .012 * fr, 0]; V.append(p); T.append((a * .10, (o_ + abs(y))))
    V = np.array(V); body = cKDTree(sk.V)
    for i in range(n):  # the fall rests on the shoulders
        for j in (5, 6, 7):
            g = i * m + j; d, w = sk.t.query(V[g], k=3); q = sk.V[w[0]]; nn = sk.N[w].mean(0); dep = (V[g] - q) @ nn; 
            if dep < .007: V[g] += nn * (.007 - dep)
    for i in range(n - 1):
        for j in range(m - 1): a = i * m + j; F.append([a, a + 1, a + m + 1, a + m])
    p = Part('collar', V, F, np.array(T), None, None, frays=False, tex=tex, detail=detail, dscale=5., **k); p = outward(p, np.repeat(neck[None], 2, 0)); W = np.zeros((len(V), len(NAMES))); W[:, IDX['upper']] = .62; W[:, IDX['neck']] = .38; p.W = W; p.col = worn(p.V, p.F, col, .2); c.parts.append(p); return p

def scarf(c, col, tex, detail, turns=2, thick=.030, drop=.0, seed=3, ends=True, y=0., **k):
    """Loops of bunched cloth round the neck, with two ends hanging in front."""
    neck = J(c, 'neck'); r = np.random.RandomState(seed); body = c.B; n = 72; V, T, F = [], [], []; m = 18
    for t in range(turns):
        yy = neck[1] - .012 + t * .026 + y; q = body[(np.abs(body[:, 1] - yy) < .015) & (np.abs(body[:, 0]) < .12)] - [0, 0, neck[2]]; an = np.arctan2(q[:, 0], q[:, 2]); rr = np.hypot(q[:, 0], q[:, 2]); ph = r.rand(5) * 6.28; b = len(V)
        for i in range(n):
            a = i / n * 2 * np.pi; k0 = np.cos(an - a) > .7; R0 = (rr[k0] * np.cos(an[k0] - a)).max() if k0.any() else .06; front = max(0, np.cos(a)); th = thick * (1 + .18 * np.sin(3 * a + ph[0]) + .12 * np.sin(7 * a + ph[1])) * (1 - .10 * t); cen = np.array([np.sin(a), 0, np.cos(a)]) * (R0 + th * (.75 - .18 * t)) + [0, yy - front * (.030 - .012 * t) + .008 * np.sin(2 * a + ph[2]), neck[2]]; d = np.array([np.sin(a), 0, np.cos(a)])
            for j in range(m): s = j / m * 2 * np.pi; f = 1 + .16 * np.sin(5 * s + a * 2.0 + ph[3]) + .11 * np.sin(8 * s - a * 3 + ph[4]) + .05 * np.sin(13 * s + a * 5); V.append(cen + d * np.cos(s) * th * .86 * f + np.array([0, 1, 0]) * np.sin(s) * th * .95 * f); T.append((a * .12, s * thick))
        for i in range(n):
            for j in range(m): A = lambda i, j: b + (i % n) * m + j % m; F.append([A(i, j), A(i, j + 1), A(i + 1, j + 1), A(i + 1, j)])
    V = np.array(V); p = Part('scarf', V, F, np.array(T), None, None, frays=False, tex=tex, detail=detail, dscale=6., **k); p = outward(p, np.concatenate([V[i * m:(i + 1) * m].mean(0)[None] for i in range(len(V) // m)])); W = np.zeros((len(V), len(NAMES))); W[:, IDX['neck']] = .45; W[:, IDX['upper']] = .55; p.W = W; p.col = worn(p.V, p.F, col, .30); c.parts.append(p)
    if ends:
        sk = Skin(c, None, True)
        for i, (x, L) in enumerate(((.030, .24), (-.035, .17))):
            y0 = neck[1] - .045; q, U, S = strap(sk, [(x * .4, y0, .3), (x, y0 - L * .5, .3), (x * 1.5, y0 - L, .3)], lambda p: p * [1, 1, 0], w=.085, t=.010, n=16, lift=.004, name='scarfend', kind=CLOTH, tex=tex, detail=detail, dscale=6., col=np.array(col) * .95); c.parts.append(q)

def soles(c): return min(p.V[:, 1].min() for p in c.parts)

def gloves(c, name='toigo_gloves_short', col=(.08, .055, .035), cut=False, **k):
    """Leather gloves; cut = fingertips bare."""
    def only(p, t):
        if not cut: return True
        s = 'L' if p[0] > 0 else 'R'; return min(np.linalg.norm(p - c.P[IDX[f'{f}3{s}']]) for f in ('index', 'mid', 'ring', 'pinky')) > .016
    g = c.wear(name, grow=.0012, tex=None, only=only if cut else None, kind=LEATHER, detail=D_LEATHER, dscale=5., col=col, frays=False, **k); return g

def belt(c, sk, y, w=.045, col=(.10, .055, .03), buckle_=True, **k):
    m = J(c, 'hips') * [0, 1, 1]; m[1] = y; a = np.arange(14) * 2 * np.pi / 14; pts = [(np.sin(x) * .32, y + .006 * np.cos(x), m[2] + np.cos(x) * .32) for x in a]; p, Q, U = strap(sk, pts, lambda q: m * [0, 0, 1] + [0, q[1], 0], w=w, t=.006, n=70, closed=True, name='belt', col=col, tex='own_leather', **k); c.parts.append(p)
    if buckle_: i = Q[:, 2].argmax(); c.parts.append(buckle(sk, Q[i], U[i], np.array([1., 0, 0]), w * 1.25))
    return Q, U

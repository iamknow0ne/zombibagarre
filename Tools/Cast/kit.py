"""Straps, pouches, packs, caps, braids and fur: small modelling helpers. Everything returns Parts with uv in metres."""
import numpy as np, mh
from mh import IDX, NAMES
from scipy.spatial import cKDTree
from build import *

class Skin:
    """The outside of what is already worn: things are laid on it and take its weights."""
    def __init__(s, c, parts=None, noarms=False, limb=None):
        ps = [p for p in (parts or c.parts) if not p.alpha]; s.V = np.concatenate([p.V for p in ps]); m = max(p.W.shape[1] for p in ps); s.W = np.concatenate([np.pad(p.W, ((0, 0), (0, m - p.W.shape[1]))) for p in ps]); s.N = np.concatenate([mh.normals(p.V, p.F) for p in ps]); s.c = c
        if noarms: k = s.W[:, [i for i, n in enumerate(NAMES) if n[:4] in ('armL', 'armR', 'armT', 'fore', 'hand', 'thum', 'inde', 'mid1', 'mid2', 'mid3', 'ring', 'pink')]].sum(1) < .3; s.V, s.W, s.N = s.V[k], s.W[k], s.N[k]
        if limb: k = s.W[:, [IDX[n] for n in limb]].sum(1) > .45; s.V, s.W, s.N = s.V[k], s.W[k], s.N[k]
        s.t = cKDTree(s.V)
    def out(s, p, axis, r=.028):
        """Push point p outwards from an axis point until it lies on the clothes."""
        d = p - axis; L = np.linalg.norm(d); d = d / max(L, 1e-6); v = s.V - axis; a = v @ d; k = (np.linalg.norm(v - np.outer(a, d), axis=1) < r) & (a > 0) & (a < L + .16); return axis + d * (a[k].max() if k.any() else L), d
    def w(s, V, k=8):
        d, i = s.t.query(V, k=k); w = 1 / (d + .01) ** 2; w /= w.sum(1, keepdims=True); return (s.W[i] * w[..., None]).sum(1)

def catmull(P, n):
    P = np.array(P, float); Q = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]]); out = []; m = len(P) - 1
    for x in np.linspace(0, m - 1e-6, n): i = int(x); t = x - i; a, b, c, d = Q[i:i + 4]; out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - 3 * c + d - a) * t ** 3))
    return np.array(out)

def sweep(C, U, sect, closed=False, taper=None, name='tube', bone=None, W=None, **k):
    """Carry a cross-section (list of (side, up)) along points C with up-vectors U."""
    n = len(C); T = np.gradient(C, axis=0) if not closed else np.roll(C, -1, 0) - np.roll(C, 1, 0); T /= np.maximum(np.linalg.norm(T, axis=1, keepdims=True), 1e-9); U = U - T * (U * T).sum(1, keepdims=True); U /= np.maximum(np.linalg.norm(U, axis=1, keepdims=True), 1e-9); S = np.cross(T, U)
    sect = np.array(sect, float); m = len(sect); tp = np.ones(n) if taper is None else taper; V = (C[:, None] + S[:, None] * sect[None, :, :1] * tp[:, None, None] + U[:, None] * sect[None, :, 1:] * tp[:, None, None]).reshape(-1, 3)
    per = np.r_[0, np.cumsum(np.linalg.norm(np.diff(np.vstack([sect, sect[:1]]), axis=0), axis=1))]; ln = np.r_[0, np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))]; uv = []; F, FT = [], []; R = n if closed else n - 1
    for i in range(n + (1 if closed else 0)):
        for j in range(m + 1): uv.append((per[j], ln[i] if i < n else ln[-1] + np.linalg.norm(C[0] - C[-1])))
    for i in range(R):
        for j in range(m): a, b = i * m + j, i * m + (j + 1) % m; c, d = ((i + 1) % n) * m + j, ((i + 1) % n) * m + (j + 1) % m; F.append([a, c, d, b]); FT.append([i * (m + 1) + j, (i + 1) * (m + 1) + j, (i + 1) * (m + 1) + j + 1, i * (m + 1) + j + 1])
    if not closed:
        for e, f in ((0, 1), (n - 1, -1)): F.append([e * m + j for j in range(m)][::f]); FT.append([e * (m + 1) + j for j in range(m)][::f])
    k.setdefault('dscale', 6.); k.setdefault('frays', False); p = Part(name, V, F, np.array(uv), FT, W, bone=bone, **k); return outward(p, C)

def outward(p, C):
    """Make sure faces look away from the core line."""
    t = mh.tris(p.F); n = np.cross(p.V[t[:, 1]] - p.V[t[:, 0]], p.V[t[:, 2]] - p.V[t[:, 0]]); m = p.V[t].mean(1); d, i = cKDTree(C).query(m)
    if ((m - C[i]) * n).sum() < 0: p.F = [f[::-1] for f in p.F]; p.FT = [f[::-1] for f in p.FT]
    return p

def flat(w, t, r=None):  # rounded strap section, w wide, t thick, sitting on 0
    r = r or t * .45; return [(-w / 2, 0), (-w / 2, t - r), (-w / 2 + r, t), (-w * .17, t * 1.04), (w * .17, t * 1.04), (w / 2 - r, t), (w / 2, t - r), (w / 2, 0)]
def disc(r, n=8, sq=1): a = np.arange(n) * 2 * np.pi / n; return np.stack([np.cos(a) * r, np.sin(a) * r * sq], 1)

def strap(sk, pts, axis, w=.038, t=.005, n=60, lift=.001, closed=False, name='strap', **k):
    """A belt or sling through rough points; each point is pressed onto the clothes from its axis (function of point)."""
    C = catmull(pts + [pts[0]] if closed else pts, n + (1 if closed else 0)); C = C[:-1] if closed else C; Q, U = [], []
    for p in C: q, d = sk.out(p, axis(p), max(.02, w * .6)); Q.append(q + d * lift); U.append(d)
    Q = np.array(Q); U = np.array(U); 
    for _ in range(4):  # taut leather bridges the hollows
        M = (np.roll(Q, 1, 0) + np.roll(Q, -1, 0)) / 2; g = ((M - Q) * U).sum(1); g = np.where(g > 0, g, g * .25)
        if not closed: g[[0, -1]] = 0
        Q += U * g[:, None] * .7
    k.setdefault('kind', LEATHER); k.setdefault('detail', D_LEATHER); p = sweep(Q, U, flat(w, t), closed, name=name, **k); p.W = sk.w(p.V); return p, Q, U

def box(at, R, size, name='box', e=.32, seg=9, puff=0., crease=0., seed=0, sk=None, bone=None, **k):
    """A soft box: size is the full width, height, depth; e = how round its edges are; puff = how stuffed."""
    r = np.random.RandomState(seed); V, F, T, FT = [], [], [], []; size = np.array(size, float); key = {}
    for ax in range(3):
        for sg in (-1, 1):
            u, v = (ax + 1) % 3, (ax + 2) % 3; g = np.linspace(-1, 1, seg); idx = np.zeros((seg, seg), int); tdx = np.zeros((seg, seg), int)
            for i, a in enumerate(g):
                for j, b in enumerate(g):
                    p = np.zeros(3); p[ax] = sg; p[u] = a; p[v] = b; kk = tuple(np.round(p, 5))
                    if kk not in key: key[kk] = len(V); V.append(p.copy())
                    idx[i, j] = key[kk]; tdx[i, j] = len(T); T.append((a * size[u] / 2 + ax * 3, b * size[v] / 2))
            for i in range(seg - 1):
                for j in range(seg - 1): q = [idx[i, j], idx[i + 1, j], idx[i + 1, j + 1], idx[i, j + 1]]; t = [tdx[i, j], tdx[i + 1, j], tdx[i + 1, j + 1], tdx[i, j + 1]]; F.append(q if sg > 0 else q[::-1]); FT.append(t if sg > 0 else t[::-1])
    P = np.array(V); h = size / 2; rad = min(h) * e * 2; rad = min(rad, min(h) * .98); inner = np.clip(P * h, -(h - rad), h - rad); d = P * h - inner; L = np.linalg.norm(d, axis=1, keepdims=True); X = inner + d / np.maximum(L, 1e-9) * np.where(L > 1e-9, np.minimum(L, rad) , 0); X = np.where(L > rad, inner + d / np.maximum(L, 1e-9) * rad, X)
    if puff: q = 1 - np.clip(np.abs(P), 0, 1) ** 2; X += np.sign(P) * (np.abs(P) > .999) * puff * np.stack([q[:, 1] * q[:, 2], q[:, 0] * q[:, 2], q[:, 0] * q[:, 1]], 1)
    if crease:
        f = r.randn(14, 3) * [9, 14, 9] / np.maximum(h, .04) * .05; ph = r.rand(14) * 7; s = sum(np.sin(X @ f[i] * 1. + ph[i]) for i in range(14)) / 14; nn = X / np.maximum(np.linalg.norm(X, axis=1, keepdims=True), 1e-9); X += nn * (s[:, None] * crease)
    V = X @ np.asarray(R).T + at; k.setdefault('dscale', 6.); k.setdefault('frays', False); p = Part(name, V, F, np.array(T), FT, None, bone=bone, **k)
    if sk is not None: w = sk.w(np.asarray(at)[None], 24); p.W = np.repeat(w, len(V), 0)
    return p

def frame(out, up=(0, 1, 0)):  # axes for box(): x across, y up, z outwards
    z = np.array(out, float); z /= np.linalg.norm(z); x = np.cross(up, z); x /= np.linalg.norm(x); return np.stack([x, np.cross(z, x), z], 1)

def ring(at, R, r, t, n=28, sq=1., name='ring', **k):
    a = np.arange(n) * 2 * np.pi / n; C = np.stack([np.cos(a) * r, np.sin(a) * r * sq, a * 0], 1) @ R.T + at; U = np.repeat([R[:, 2]], n, 0); return sweep(C, U, disc(t, 8), True, name=name, **k)
def dome(at, R, r, h, n=20, m=6, name='dome', **k):
    V, F = [], []
    for j in range(m + 1): b = j / m * np.pi / 2; V += [(np.cos(a) * r * np.cos(b), np.sin(a) * r * np.cos(b), h * np.sin(b)) for a in np.arange(n) * 2 * np.pi / n]
    for j in range(m):
        for i in range(n): F.append([j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i])
    V = np.array(V); T = V[:, :2].copy(); k.setdefault('frays', False); return Part(name, V @ R.T + at, F, T, None, None, **k)

def buckle(sk, at, d, along, w=.05, **k):
    R = np.stack([np.cross(along, d), along, d], 1); C = np.array([(-w * .5, -w * .38, 0), (w * .5, -w * .38, 0), (w * .5, w * .38, 0), (-w * .5, w * .38, 0)]); C = np.vstack([C[i] + (C[(i + 1) % 4] - C[i]) * f for i in range(4) for f in (0.08, .5, .92)]) @ R.T + at + d * .006; p = sweep(C, np.repeat([d], len(C), 0), disc(.0028, 6), True, name='buckle', kind=METAL, detail=D_LEATHER, col=(.52, .40, .22), **k); p.W = sk.w(p.V); return p

def braid(P0, P1, side, n=46, r=.0085, seed=0, sag=.02, curl=0.):
    """A plait: a rope whose section swells left and right in turn."""
    rs = np.random.RandomState(seed); M = (np.array(P0) + P1) / 2 + np.array(side) * sag; C = catmull([P0, M, P1], n); C += np.stack([np.sin(np.linspace(0, 5 + rs.rand() * 3, n) + rs.rand() * 6) * .004, np.zeros(n), np.cos(np.linspace(0, 4 + rs.rand() * 3, n)) * .004], 1); T = np.gradient(C, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); U = np.cross(T, [1, .1, .2]); U /= np.linalg.norm(U, axis=1, keepdims=True); S = np.cross(T, U); a = np.arange(7) * 2 * np.pi / 7; ph = np.linspace(0, np.pi * n / 3.0, n); tp = np.minimum(1, (np.linspace(1, 0, n) * 6 + .35)); V, F, uv = [], [], []
    for i in range(n):
        for j, q in enumerate(a): b = 1 + .34 * np.sin(ph[i] + (0 if np.cos(q) > 0 else np.pi)) * abs(np.cos(q)) ; V.append(C[i] + (S[i] * np.cos(q) * 1.15 + U[i] * np.sin(q) * .85) * r * tp[i] * b)
    for i in range(n - 1):
        for j in range(7): F.append([i * 7 + j, (i + 1) * 7 + j, (i + 1) * 7 + (j + 1) % 7, i * 7 + (j + 1) % 7])
    V = np.array(V); T = np.stack([np.tile(a / 7, n), np.repeat(np.linspace(0, 1, n), 7) * 3], 1); return V, F, T, C

def fur(c, src, mask, layers, length, tex, name='fur', tint=0, col=(1, 1, 1), scale=1., comb=(0, -.35, 0), **k):
    """Stacked see-through copies of a patch of surface; the shader thins them outwards."""
    F = [i for i, f in enumerate(src.F) if all(mask[v] > .02 for v in f)]; N = mh.normals(src.V, src.F); comb = np.array(comb)
    for l in range(layers):
        x = (l + 1) / layers; V = src.V + (N * x + comb * x * x) * length * np.clip(mask, 0, 1)[:, None]; p = Part(f'{name}{l}', V, [src.F[i] for i in F], src.T * scale, [src.FT[i] for i in F], src.W, kind=HAIR, tex=tex, detail=0, dscale=1., tint=tint, col=np.array(col) * (.55 + .45 * x), alpha=True, frays=False, **k); p.edge = np.clip(1 - x * .85 * 1.0 - (1 - np.clip(mask * 1.6, 0, 1)) * .8, 0, 1); c.parts.append(p)

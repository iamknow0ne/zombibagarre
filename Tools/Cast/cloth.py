"""Flat pattern pieces that keep the size of the cloth, and skirt weights that bend between the legs."""
import numpy as np, mh
from mh import IDX, NAMES
from scipy.sparse import coo_matrix, diags
from scipy.sparse.linalg import splu
from scipy.sparse.csgraph import connected_components

def relax_uv(V, F, T, FT, rounds=30, say=''):
    """As rigid as possible, starting from the unrolled pattern. The grain stays upright."""
    a, b = [], []
    for f, t in zip(F, FT):
        for i in range(1, len(f) - 1): a.append((f[0], f[i], f[i + 1])); b.append((t[0], t[i], t[i + 1]))
    a, b = np.array(a), np.array(b); P = V[a]; e1 = P[:, 1] - P[:, 0]; e2 = P[:, 2] - P[:, 0]; L1 = np.maximum(np.linalg.norm(e1, axis=1), 1e-7); x = e1 / L1[:, None]; n = np.cross(e1, e2); A2 = np.maximum(np.linalg.norm(n, axis=1), 1e-10); y = np.cross(n / A2[:, None], x)
    X = np.zeros((len(a), 3, 2)); X[:, 1, 0] = L1; X[:, 2, 0] = (e2 * x).sum(1); X[:, 2, 1] = (e2 * y).sum(1)
    def area(U): q = U[b]; return (q[:, 1, 0] - q[:, 0, 0]) * (q[:, 2, 1] - q[:, 0, 1]) - (q[:, 1, 1] - q[:, 0, 1]) * (q[:, 2, 0] - q[:, 0, 0])
    # a piece may be mirrored as a whole, never in part
    N = len(T); lab = connected_components(coo_matrix((np.ones(len(b) * 2), (np.r_[b[:, 0], b[:, 1]], np.r_[b[:, 1], b[:, 2]])), (N, N)), False)[1]; sg = np.sign(np.bincount(lab[b[:, 0]], area(T), minlength=lab.max() + 1)); sg[sg == 0] = 1; X[:, :, 1] *= sg[lab[b[:, 0]]][:, None]
    def strain(U):
        D = np.stack([X[:, 1], X[:, 2]], 2); q = U[b]; E = np.stack([q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]], 2); ok = np.abs(np.linalg.det(D)) > 1e-9; sv = np.linalg.svd(E[ok] @ np.linalg.inv(D[ok]), compute_uv=False); w = A2[ok]; r = sv[:, 0] / np.maximum(sv[:, 1], 1e-4); i = np.argsort(r); c = np.cumsum(w[i]) / w.sum(); return [round(float(r[i][np.searchsorted(c, k)]), 2) for k in (.5, .9, .97)]
    w = np.zeros((len(a), 3))   # w[:, k]: the edge opposite corner k
    for k in range(3): u = X[:, (k + 1) % 3] - X[:, k]; v = X[:, (k + 2) % 3] - X[:, k]; w[:, k] = np.clip((u * v).sum(1) / A2, .05, 8)
    I, K, S = [], [], []
    for k in range(3): i, j = b[:, (k + 1) % 3], b[:, (k + 2) % 3]; I += [i, j]; K += [j, i]; S += [w[:, k]] * 2
    Wm = coo_matrix((np.concatenate(S), (np.concatenate(I), np.concatenate(K))), (N, N)).tocsr(); dg = np.asarray(Wm.sum(1)).ravel(); lone = dg == 0; eps = 2e-4; lu = splu((diags(dg + eps + lone) - Wm).tocsc()); T0 = T.copy(); U = T.copy()
    for _ in range(rounds):
        q = U[b]; C = np.zeros((len(b), 2, 2))
        for k in range(3): i, j = (k + 1) % 3, (k + 2) % 3; C += w[:, k][:, None, None] * np.einsum('ni,nj->nij', q[:, i] - q[:, j], X[:, i] - X[:, j])
        su, _, vt = np.linalg.svd(C); su[:, :, 1] *= np.sign(np.linalg.det(su @ vt))[:, None]; R = su @ vt; B = T0 * (eps + lone)[:, None]
        for k in range(3): i, j = (k + 1) % 3, (k + 2) % 3; g = w[:, k][:, None] * np.einsum('nij,nj->ni', R, X[:, i] - X[:, j]); np.add.at(B, b[:, i], g); np.add.at(B, b[:, j], -g)
        U = lu.solve(B)
    for l in np.unique(lab):   # each piece upright again
        m = lab == l
        if m.sum() < 4: continue
        a0, a1 = T0[m] - T0[m].mean(0), U[m] - U[m].mean(0); su, _, vt = np.linalg.svd(a1.T @ a0); R = su @ np.diag([1, np.linalg.det(su @ vt)]) @ vt; U[m] = a1 @ R + T0[m].mean(0)
    print('cloth', say, 'stretch (half, 90 %, 97 % of the cloth)', strain(T0), '->', strain(U), flush=True); return U, FT

def calm(V, F, W, y0, y1, rounds=40):
    """Below y0 the weights are smoothed over the cloth: a skirt bends between the legs instead of tearing along a line."""
    E = np.array(sorted({(min(a, b), max(a, b)) for f in F for a, b in zip(f, list(f[1:]) + [f[0]])})); n = len(V); A = coo_matrix((np.ones(len(E) * 2), (np.r_[E[:, 0], E[:, 1]], np.r_[E[:, 1], E[:, 0]])), (n, n)).tocsr(); A = diags(1 / np.maximum(np.asarray(A.sum(1)).ravel(), 1)) @ A; k = np.clip((y0 - V[:, 1]) / max(y0 - y1, 1e-3), 0, 1)[:, None] * .9; W = W.copy()
    arm = W[:, [i for i, m in enumerate(NAMES) if m[:3] in ('arm', 'for', 'han', 'cla')]].sum(1); k[arm > .3] = 0
    for s in 'LR':   # cloth is carried by the thigh; the shin only nudges it
        i, j = IDX['shin' + s], IDX['thigh' + s]; W[:, j] += W[:, i] * .65; W[:, i] *= .35
        for m in ('foot', 'toe'): W[:, j] += W[:, IDX[m + s]]; W[:, IDX[m + s]] = 0
    for _ in range(rounds): W = W * (1 - k) + (A @ W) * k
    return W

def iron(V, F, cen, waist, rounds=34, top=5, folds=9, deep=.016, seed=0, arm=None):
    """Takes the fine ripple out of simulated cloth, which reads as stretched streaks, and leaves a few soft folds that open towards the hem."""
    c = {}
    for f in F:
        for a, b in zip(f, list(f[1:]) + [f[0]]): k = (min(a, b), max(a, b)); c[k] = c.get(k, 0) + 1
    E = np.array(list(c)); once = np.array([c[tuple(e)] == 1 for e in E]); n = len(V)
    def avg(E): A = coo_matrix((np.ones(len(E) * 2), (np.r_[E[:, 0], E[:, 1]], np.r_[E[:, 1], E[:, 0]])), (n, n)).tocsr(); return diags(1 / np.maximum(np.asarray(A.sum(1)).ravel(), 1)) @ A
    A, B = avg(E), avg(E[once]); rim = np.zeros(n, bool); rim[E[once].ravel()] = True; V = V.copy(); low = np.clip((waist - V[:, 1]) / .05, 0, 1); low = low * (1 - np.clip((arm if arm is not None else 0 * low) * 2, 0, 1)); L = max(waist - V[:, 1].min(), .05)
    t0 = np.clip((waist - V[:, 1]) / L, 0, 1); r0 = np.hypot(V[:, 0] - cen[0], V[:, 2] - cen[2])
    for i in range(rounds):   # rims are smoothed along themselves only; shrink and grow by turns, so nothing gets thinner
        for g in (.55, -.56): D = np.where(rim[:, None], B @ V, A @ V) - V; V = V + D * g * (low if i >= top else np.maximum(low, .8))[:, None]
    # what is left of the narrowest folds: plain averaging of the distance from the axis, a little
    for i in range(10): D = np.where(rim[:, None], B @ V, A @ V) - V; V = V + D * .5 * low[:, None]
    d = V - np.asarray(cen); r = np.hypot(d[:, 0], d[:, 2]); u = np.stack([d[:, 0] / r, 0 * r, d[:, 2] / r], 1); V += u * (np.maximum(r0 - r, 0) * .0 + .006 * low)[:, None]
    a = np.arctan2(d[:, 0], d[:, 2]); ph = np.random.RandomState(seed).rand(4) * 6.28; w = np.cos(a * folds + ph[0] + .5 * np.sin(a * 2 + ph[1])) * .65 + np.cos(a * (folds * 2 - 5) + ph[2]) * .25 + np.cos(a * 4 + ph[3]) * .3; V += u * (deep * w * t0 ** .9 * low)[:, None]; return V

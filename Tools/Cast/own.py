"""Garments and kit that do not come from MakeHuman: the Adventure pack's modular outfit re-cut to any body, and pieces modelled here."""
import os, numpy as np
import mh
from mh import IDX, NAMES
from scipy.spatial import cKDTree
HERE = os.path.dirname(os.path.abspath(__file__)); _man = None

def man():
    global _man
    if _man is None: _man = np.load(HERE + '/../dl/man.npz')
    return _man
Z2Y = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]], float)          # Blender axes -> ours
def _mb(n):  # Unreal style names -> our bones
    s = n[-1].upper() if n[-2:] in ('_l', '_r') else ''; b = n[:-2] if s else n
    m = {'root': 'hips', 'pelvis': 'hips', 'spine_01': 'spine', 'spine_02': 'chest', 'spine_03': 'upper', 'neck_01': 'neck', 'head': 'head'}
    if b in m: return m[b]
    m = {'clavicle': 'clav', 'upperarm': 'arm', 'lowerarm': 'fore', 'hand': 'hand', 'lowerarm_twist_01': 'foreT', 'thigh': 'thigh', 'calf': 'shin', 'foot': 'foot', 'ball': 'toe'}
    if b in m: return m[b] + s
    f, i = b.rsplit('_', 1); return {'middle': 'mid'}.get(f, f) + str(int(i)) + s

def man_rig():
    d = man(); P = np.zeros((len(NAMES), 3)); H = {str(n): Z2Y @ h for n, h in zip(d['bone_names'], d['bone_head'])}; T = {str(n): Z2Y @ h for n, h in zip(d['bone_names'], d['bone_tail'])}; tail = {}
    for n, h in H.items(): P[IDX[_mb(n)]] = h if _mb(n) not in ('hips',) else H['pelvis']
    P[IDX['hips']] = H['pelvis']
    for s in 'LR':
        l = s.lower(); P[IDX['armT' + s]] = P[IDX['arm' + s]]; P[IDX['foreT' + s]] = (P[IDX['fore' + s]] + P[IDX['hand' + s]]) / 2; P[IDX['eye' + s]] = H['head'] + [.03 if s == 'L' else -.03, .08, .08]
        for f, g in zip(mh.FING, ('thumb', 'index', 'middle', 'ring', 'pinky')): tail[f'{f}3{s}'] = P[IDX[f'{f}3{s}']] * 2 - P[IDX[f'{f}2{s}']]
        tail['toe' + s] = P[IDX['toe' + s]] + [0, 0, .07]
    P[IDX['jaw']] = H['head'] + [0, .02, .03]; tail['head'] = H['head'] + [0, .2, 0]; return P, tail

def man_item(name, c, grow=0., clear=.004, thick=None, girth=None, **k):
    """One piece of the Adventure outfit, moved bone by bone onto character c and pushed clear of its skin."""
    from build import Part
    d = man(); V = d[name + '_v'] @ Z2Y.T; F = [[int(v) for v in f if v >= 0] for f in d[name + '_f']]; t = d[name + '_t']; T, FT, o = [], [], 0
    for f, uv in zip(F, t): T += list(uv[:len(f)]); FT.append(list(range(o, o + len(f)))); o += len(f)
    T, inv = np.unique(np.round(np.array(T), 5), axis=0, return_inverse=True); FT = [[int(inv[i]) for i in f] for f in FT]
    W = np.zeros((len(V), len(NAMES)))
    for j, g in enumerate(d[name + '_g']): W[:, IDX[_mb(str(g))]] += d[name + '_w'][:, j]
    for s in 'LR':  # share the upper arm with its twist bone
        a, b, e = (IDX[x + s] for x in ('arm', 'armT', 'fore')); P0 = _rig()[0]; u = P0[e] - P0[a]; f = np.clip(1.15 - ((V - P0[a]) @ u) / (u @ u) * 1.3, 0, 1); W[:, b] = W[:, a] * f; W[:, a] *= 1 - f
    W /= np.maximum(W.sum(1, keepdims=True), 1e-9)
    P0, t0 = _rig(); Q0 = mh.bindrot(P0, t0); P1, Q1 = c.P, c.Q; out = np.zeros_like(V); child = {}
    for i, p in enumerate(mh.PAR):
        if p >= 0 and NAMES[i][:-1] in ('fore', 'hand', 'shin', 'foot', 'mid1') : child[p] = i
    for b in range(len(NAMES)):
        w = W[:, b:b + 1]
        if w.max() < 1e-4: continue
        R = Q1[b] @ Q0[b].T; v = V - P0[b]; ch = child.get(b)
        if ch is not None:   # stretch along the bone to the new length, keep the girth
            a = P0[ch] - P0[b]; L0 = np.linalg.norm(a); a /= L0; s = np.linalg.norm(P1[ch] - P1[b]) / L0; v = v + np.outer(v @ a, a) * (s - 1)
        if thick is not None: v = v * thick
        if girth is not None: a_ = a if ch is not None else np.array([0, 1., 0]) if NAMES[b] in ('hips', 'spine', 'chest', 'upper') else None; v = v * girth if a_ is None else np.outer(v @ a_, a_) + (v - np.outer(v @ a_, a_)) * girth   # wider, not longer
        out += w * (v @ R.T + P1[b])
    N = mh.normals(out, F); out = out + N * grow
    if clear is not None: out = push(out, F, c.B, clear)
    p = Part(name, out, F, T, FT, W, **k); c.parts.append(p); return p
_r = None
def _rig():
    global _r
    if _r is None: _r = man_rig()
    return _r

def push(V, F, B, gap, rounds=3):
    """Move cloth points that sank into the body out along the body's normal; spread the shift so no dents remain."""
    bf, _ = mh.body_faces(('body',)); u = np.array(sorted({v for f in bf for v in f})); BN = mh.normals(B, bf); tr = cKDTree(B[u]); nb = [set() for _ in V]
    for f in F:
        for i in f: nb[i].update(f)
    nb = [np.array(sorted(x)) if x else np.array([0]) for x in nb]
    for _ in range(rounds):
        d, i = tr.query(V, k=4); w = 1 / np.maximum(d, 1e-4); w /= w.sum(1, keepdims=True); p = (B[u][i] * w[..., None]).sum(1); n = (BN[u][i] * w[..., None]).sum(1); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
        depth = gap - ((V - p) * n).sum(1); near = d[:, 0] < .09; m = np.where((depth > 0) & near, np.minimum(depth, .06), 0)[:, None] * n
        sm = np.array([m[j].mean(0) for j in nb]); V = V + np.where(np.linalg.norm(m, axis=1, keepdims=True) > 0, m, sm)
    return V

# ---------- painting ----------
def nd_y(a, n): from scipy import ndimage as nd; b = nd.uniform_filter1d(a, n, axis=0, mode='wrap'); return b / b.std()
def nd_x(a, n): from scipy import ndimage as nd; b = nd.uniform_filter1d(a, n, axis=1, mode='wrap'); return b / b.std()
def paint(name, S):
    from tex import img, lum, nrm_of, noise, soft, mix
    import tex; tex.S = S
    T = HERE + '/../../Assets/ThirdParty/Adventure_Character/Textures/Man_'; one = np.ones((S, S)); o = np.zeros((S, S)); q = name.split('_')
    if q[0] == 'man':   # man_up1 man_down2 man_body, optionally _grey (tinted in the game) or a colour name
        part = {'u': 'Cloth_Up', 'd': 'Cloth_Down', 'b': 'Body'}[q[1][0]]; a = img(T + part + ('_Albedo_0%s.tga' % q[1][-1] if part != 'Body' else '_Albedo.tga')); n = img(T + part + '_Normals.tga')[..., :2]; m = img(T + part + '_Metallic.tga', mode='RGBA'); ao = lum(img(T + part + '_Ao.tga')); sm = m[..., 3]
        if 'grey' in q: L = lum(a); a = np.repeat(np.clip(L / max(np.percentile(L, 60), .04) * .73, 0, 1)[..., None], 3, 2)
        if 'cloth' in q: sm = .25 + (sm - sm.mean()) * .5     # the leather jacket as canvas: dull, worn on the folds
        return a, one, n, np.stack([m[..., 0], ao, o, sm], 2)
    if name == 'mutant':
        T2 = HERE + '/../../Assets/ThirdParty/MonsterMutant 7/Texture/textures skin2 body v2/2_'; a = img(T2 + 'Albedo.tga'); n = img(T2 + 'Normal.tga')[..., :2]; m = img(T2 + 'metalic+gloss.tga', mode='RGBA'); ao = lum(img(T2 + 'Occlusion.tga')); L = lum(a)
        pale = np.stack([L * 1.02 + .02, L * .98 + .02, L * .86 + .02], 2); a = mix(a, pale, .45); return a, one, n, np.stack([o, ao, o, .30 + m[..., 3] * .35], 2)
    # fabrics for the pieces cut and modelled here: one metre square, average brightness .5 linear, stained and worn
    gray = lambda L: np.clip(L, 0, 1) ** (1 / 2.2); big = noise(150, 1, S) * .5 + noise(60, 2, S) * .35 + noise(20, 3, S) * .2; fine = noise(2.2, 4, S); flat_ = np.full((S, S, 2), .5)
    if name in ('canvas', 'wool', 'leather'):
        k = dict(canvas=.075, wool=.055, leather=.10)[name]; L = .5 * (1 + k * big + .03 * fine); st = soft(noise(45, 7, S) + .5 * noise(12, 8, S), 1.0, 1.9); L *= 1 - .30 * st; scr = np.zeros((S, S)); h = big * .4
        if name == 'leather':
            r = np.random.RandomState(9)
            for _ in range(260): a = r.rand() * 6.3; x, y = r.randint(0, S, 2); n_ = r.randint(20, 160); ii = np.arange(n_); scr[(y + np.sin(a) * ii + 3 * np.sin(ii * .04)).astype(int) % S, (x + np.cos(a) * ii).astype(int) % S] = r.uniform(.3, 1)
            from scipy import ndimage as nd
            scr = nd.gaussian_filter(scr, 1.0); L += scr * .55; h = h - scr * 3; cr = np.abs(noise(9, 11, S) + .4 * noise(4, 12, S)); L *= 1 - .22 * np.exp(-(cr / .10) ** 2)
        tone = np.stack([L * (1 + .03 * noise(80, 5, S)), L, L * (1 - .03 * noise(80, 6, S))], 2); return gray(tone), one, nrm_of(h, .8), np.stack([o, one, o, dict(canvas=.20, wool=.14, leather=.42)[name] + .05 * big - .06 * st + (scr * .2 if name == 'leather' else 0)], 2)
    if name in ('bronze', 'iron', 'wood'):
        n1, n2 = noise(70, 21, S) * .6 + noise(22, 22, S) * .4, noise(5, 23, S) * .6 + noise(2, 24, S) * .4; yy, xx = np.mgrid[0:S, 0:S] / S
        if name == 'bronze':   # dark cast metal, verdigris in runs, rubbed bright on the high spots
            run = soft(noise(16, 25, S) * .5 + nd_y(noise(9, 26, S), 90) * 1.4 + n1 * .5, .2, 1.3); base = np.array([.185, .112, .048]) * (1 + .22 * n1 + .10 * n2)[..., None]; green = np.array([.085, .165, .130]) * (1 + .2 * n2)[..., None]; c = mix(base, green, (run * .55)[..., None]); dark = soft(n1 - n2 * .3, .7, 1.8); c = c * (1 - .55 * dark)[..., None]; return np.clip(c, 0, 1) ** (1 / 2.2), one, nrm_of(n2 * .35 + run * .8 + n1 * .6, .9), np.stack([1 - run * .85, one, o, .52 + .10 * n1 - .30 * run], 2)
        if name == 'iron': rust = soft(n1 + n2 * .5, -.4, 1.0); c = mix(np.array([.42, .42, .43]) * (1 + .15 * n2)[..., None], np.array([.55, .30, .16]) * (1 + .3 * n2)[..., None], (rust * .8)[..., None]); return np.clip(c, 0, 1) ** (1 / 2.2), one, nrm_of(n2 * .8, .9), np.stack([1 - rust * .8, one, o, .50 - .28 * rust], 2)
        g = np.sin((yy * 38 + noise(60, 27, S) * .5) * 6.283) * .5 + nd_x(noise(1.5, 28, S), 60) * .6; L = .5 * (1 + .22 * g + .12 * n1); return gray(np.stack([L] * 3, 2)), one, nrm_of(g * .8, 1.), np.stack([o, one, o, .22 + .04 * n1], 2)
    if name in ('fuzz', 'curl'):   # hairs seen end-on: random dots, each with its own height in the alpha
        r = np.random.RandomState(5); a = np.zeros((S, S)); n_ = 70000 if name == 'fuzz' else 6500; y, x = r.randint(0, S, (2, n_)); v = r.uniform(.45, 1, n_); R = 1.9 if name == 'fuzz' else 6.0; rr = int(R * 2) + 1
        for dy in range(-rr, rr + 1):
            for dx in range(-rr, rr + 1): w = np.clip(1.25 - np.hypot(dx, dy) / (R * 1.5), 0, 1); np.maximum.at(a, ((y + dy) % S, (x + dx) % S), v * w)
        L = .5 * (.7 + .6 * a); a = .62 + .38 * a; return gray(np.stack([L] * 3, 2)), a, flat_, np.stack([o, one, o, one * .35], 2)
    if name == 'plait':  # strands running along a braid
        yy, xx = np.mgrid[0:S, 0:S] / S; L = .5 * (.75 + .35 * np.sin((xx * 26 + .8 * np.sin(yy * 60)) * 6.283) * .5 + .12 * noise(1.2, 3, S)); return gray(np.stack([L] * 3, 2)), one, nrm_of(L * 6, .7), np.stack([o, one, o, one * .42], 2)
    if name == 'net':   # knotted twine, meshes of 9 cm on the giant, cut out by the alpha
        yy, xx = np.mgrid[0:S, 0:S] / S; n_ = 22; w1, w2 = noise(40, 31, S) * .10, noise(40, 32, S) * .10; a_, b_ = (xx + yy) * n_ / 2 * 1. + w1, (xx - yy) * n_ / 2 + w2; d = np.minimum(np.abs((a_ + .5) % 1 - .5), np.abs((b_ + .5) % 1 - .5)); k = np.hypot((a_ + .5) % 1 - .5, (b_ + .5) % 1 - .5); al = np.clip(np.maximum((.085 - d) / .03 + .5, (.16 - k) / .03 + .5), 0, 1); L = .5 * (.62 + .5 * np.clip(1 - d / .085, 0, 1) + .10 * noise(3, 33, S)); return gray(np.stack([L] * 3, 2)), al, nrm_of(np.clip(1 - d / .085, 0, 1) * 4, .8), np.stack([o, one, o, one * .24], 2)
    if name == 'stripes':   # a sailor's jersey, long washed
        yy, xx = np.mgrid[0:S, 0:S] / S; w = noise(60, 35, S) * .0012; s_ = soft(np.sin((yy + w) * 6.283 * 34), .10, .35); L = .52 * (1 + .06 * big + .04 * fine); c = np.stack([L * .98, L * .95, L * .86], 2); c = mix(c, np.array([.045, .060, .110]) * (1 + .2 * big)[..., None], s_[..., None]); return np.clip(c, 0, 1) ** (1 / 2.2), one, nrm_of(big * .3, .8), np.stack([o, one, o, one * .16], 2)
    if name == 'glass':   # an old pressed lamp glass, bright in the middle, salt and soot at the rim
        yy, xx = np.mgrid[0:S, 0:S] / S; L = .85 + .15 * np.sin(xx * 6.283 * 24) * .4 - .20 * soft(noise(30, 34, S), .6, 1.6); return np.clip(np.stack([L] * 3, 2), 0, 1), one, flat_, np.stack([o, one, o, one * .92], 2)
    if name == 'lens': yy, xx = np.mgrid[0:S, 0:S] / S; c = np.stack([.10 + .05 * yy, .085 + .04 * yy, .05 + .02 * yy], 2); return c, one, flat_, np.stack([o, one, o, one * .96], 2)
    raise KeyError(name)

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
    if name in ('bark', 'root', 'rib', 'moss', 'straw'):   # scans, wetted and aged
        import scans
        from scipy import ndimage as nd
        G = lambda n_, k: scans.get(n_, k, S); lin_ = lambda a_: a_ ** 2.2; big = noise(110, 41, S) * .6 + noise(40, 42, S) * .4
        if name == 'moss':
            a = lin_(G('moss_wood', 'diff')); L = lum(a)[..., None]; a = mix(a, L * [.62, .78, .20] * 1.15, .55) * [.62, .66, .55]; hz = noise(2.0, 43, S) * .6 + noise(5, 44, S) * .5; a = a * (1 + .38 * hz)[..., None]; al = np.clip((big + .45 * noise(9, 45, S) + .30) / .18 + .5, 0, 1); return np.clip(a, 0, 1) ** (1 / 2.2), al, nrm_of(hz, 1.4), np.stack([o, np.clip(.72 + .28 * hz, .2, 1), o, .16 + .03 * hz], 2)
        n_ = dict(bark='bark_willow_02', root='bark_willow_02', rib='japanese_camphor_bark', straw='thatch_roof_angled')[name]; a = lin_(G(n_, 'diff')); n = G(n_, 'nor')[..., :2]; rg = lum(G(n_, 'rough')); L = lum(a); hi = L - nd.gaussian_filter(L, 25, mode='wrap'); ao = np.clip(.75 + hi * 5, .25, 1)
        if name == 'straw': L = L / L.mean() * .5; return gray(np.stack([L] * 3, 2)), one, .5 + (n - .5) * 1.3, np.stack([o, np.clip(.4 + L, .3, 1), o, .24 + .1 * (L - .5)], 2)
        if name == 'rib': L2 = L[..., None] / L.mean(); a = L2 * [.40, .335, .245] * (1 + .10 * big)[..., None]; st = soft(big + .4 * noise(14, 46, S), .5, 1.5); a = mix(a, a * [.50, .40, .30], (st * .7)[..., None]); return np.clip(a, 0, 1) ** (1 / 2.2), one, .5 + (n - .5) * 1.4, np.stack([o, ao, o, .46 + .10 * st], 2)
        d = lin_(G('bark_willow', 'diff')); a = a * ([.55, .47, .37] if name == 'bark' else [.80, .70, .56]); a = mix(a, d * [1.2, 1.05, .9], (soft(big, .0, 1.2) * (.75 if name == 'bark' else .35))[..., None]); alg = soft(noise(70, 47, S) + .5 * noise(16, 48, S), .5, 1.6); a = mix(a, L[..., None] * [.34, .42, .16], (alg * (.55 if name == 'bark' else .25))[..., None])
        return np.clip(a, 0, 1) ** (1 / 2.2), one, .5 + (n - .5) * 1.7, np.stack([o, ao, o, .40 + .18 * soft(big, -.5, 1.) - .2 * (rg - rg.mean())], 2)
    if name == 'weave':    # plaited straw sewn in rounds: v counts the rounds, u runs along them; old, stained, mouldy
        yy, xx = np.mgrid[0:S, 0:S] / S; N_ = 26; row = np.floor(yy * N_); y = yy * N_ - row; x = xx * 46 + row * .37; zig = np.abs(y - .5) * 1.1; st = np.floor(x + zig); fx = (x + zig) % 1; rnd = np.random.RandomState(81).rand(4096); tone = rnd[(st.astype(int) * 7 + row.astype(int) * 131) % 4096]; prof_ = np.sin(np.pi * fx) ** .5 * np.sin(np.pi * np.clip(y, .02, .98)) ** .35; fib = .5 + .5 * np.sin((fx * 5 + tone * 3) * 6.283); L = .5 * (.42 + .62 * prof_) * (.72 + .5 * tone) * (.93 + .10 * fib); big = noise(90, 82, S); gone = (tone > .955) & (y > .12); L = np.where(gone, L * .25, L); c = np.stack([L * 1.02, L, L * .93], 2); damp = soft(big + .45 * noise(22, 83, S), .55, 1.35); c = mix(c, c * [.40, .36, .28], (damp * .85)[..., None]); mould = soft(noise(16, 84, S) + .6 * big, 1.35, 2.1); c = mix(c, np.array([.10, .13, .07]) * (.7 + .5 * prof_)[..., None], (mould * .75)[..., None]); al = 1 - soft(noise(20, 85, S) + .5 * noise(7, 86, S), 2.35, 2.45); return np.clip(c, 0, 1) ** (1 / 2.2), al, nrm_of(prof_ * 5 + fib * .8, 1.), np.stack([o, np.clip(.25 + .85 * prof_, 0, 1), o, .20 + .16 * damp], 2)
    if name == 'petal':    # skin that thinks it is a petal: veins that fan out from the base, bruised rims, brown where it dies
        yy, xx = np.mgrid[0:S, 0:S] / S; yy = 1 - yy; x = (xx - .5) * 2; v = np.zeros((S, S)); w1 = noise(26, 51, S) * .010
        for k in range(-9, 10): c0 = k / 9.5 * (yy ** .75) * 1.02 + w1 * 1.5 + .02 * np.sin(yy * 14 + k); v = np.maximum(v, np.exp(-((x - c0) / (.0065 + .010 * (1 - yy) * (k % 3 == 0))) ** 2) * (.9 if k % 3 == 0 else .55) * soft(yy, .0, .1))
        net = np.abs(noise(7, 52, S) + .5 * noise(3.2, 53, S)); v = np.maximum(v, np.exp(-(net / .07) ** 2) * .38 * soft(yy, .15, .5)); big = noise(80, 54, S); e = np.maximum(np.abs(x) ** 3, soft(yy, .80, 1.0)); c = mix(np.array([.66, .47, .37]), np.array([.58, .30, .25]), np.clip(e * .9 + .18 * big, 0, 1)[..., None]); c = mix(c, np.array([.40, .33, .15]), (soft(.32 - yy, 0, .3) * .75)[..., None]); c = c * (1 + .05 * noise(3, 55, S) + .06 * big)[..., None]; c = mix(c, np.array([.30, .10, .085]), (v * .72)[..., None]); dead = soft(e + .26 * noise(18, 56, S) + .12 * noise(6, 57, S), .74, 1.05); c = mix(c, np.array([.115, .062, .030]) * (1 + .2 * noise(4, 58, S))[..., None], (dead * .9)[..., None]); sp = soft(noise(8, 59, S) + .4 * noise(30, 60, S), 1.9, 2.5); c = mix(c, np.array([.17, .07, .05]), (sp * .7)[..., None]); al = 1 - soft(e + .24 * noise(14, 61, S), 1.10, 1.12); return np.clip(c, 0, 1) ** (1 / 2.2), al, nrm_of(v * 3.0 + noise(4, 62, S) * .35, 1.), np.stack([o, one * .95, np.clip(v * .4, 0, 1), .52 - .20 * dead + .05 * big], 2)
    if name == 'heart':    # a membrane, lit from inside, with dark vessels
        big = noise(60, 63, S); r1 = np.abs((noise(46, 64, S) + .30 * noise(14, 65, S))[:, (np.arange(S) * 2) % S]); r2 = np.abs(noise(12, 66, S) + .4 * noise(4.5, 67, S)); v = np.maximum(np.exp(-(r1 / .060) ** 2) * (.25 + .75 * soft(noise(34, 78, S), -.5, .6)), .60 * np.exp(-(r2 / .075) ** 2) * soft(noise(20, 79, S), -.6, .8)); r3 = np.abs((noise(70, 69, S) + .30 * noise(18, 70, S))[:, (np.arange(S) * 3) % S]); v = np.maximum(v, np.exp(-(r3 / .06) ** 2) * soft(noise(50, 80, S), -.3, .5)); L = .62 + .09 * big + .04 * noise(4, 68, S); fat = soft(noise(26, 76, S) + .5 * big, .4, 1.5); c = np.stack([L * 1.02, L * .70, L * .60], 2); c = mix(c, np.array([.74, .60, .42]), (fat * .6)[..., None]); c = mix(c, np.array([.46, .15, .13]), (soft(noise(48, 77, S), .3, 1.7) * .5)[..., None]); c = mix(c, np.array([.17, .022, .030]), np.clip(v * .90, 0, 1)[..., None]); return np.clip(c, 0, 1) ** (1 / 2.2), one, nrm_of(v * 3.4 + big * .5, 1.), np.stack([o, one, v * .5, .74 - .08 * v], 2)
    if name == 'milk':     # an eye gone blind: the front of it lies round (.934, .073) on this sheet
        yy, xx = np.mgrid[0:S, 0:S] / S; d = np.hypot(xx - .934, np.minimum(yy, 1 - yy) - .073) / .040; w = noise(24, 91, S) * .10; c = np.array([.80, .77, .66]) * (1 + .05 * noise(40, 92, S))[..., None]; c = mix(c, np.array([.50, .56, .55]), (soft(1.05 - d + w, 0, .25) * .85)[..., None]); c = mix(c, np.array([.25, .30, .31]), (np.exp(-((d - .98 + w) / .13) ** 2) * .6)[..., None]); c = mix(c, np.array([.86, .88, .82]), (soft(.62 - d + w * 1.5, 0, .35) * .85)[..., None]); vein = np.exp(-(np.abs(noise(14, 93, S)) / .05) ** 2); c = mix(c, np.array([.45, .10, .07]), (vein * .5 * soft(d, 1.1, 1.8))[..., None]); return np.clip(c, 0, 1) ** (1 / 2.2), one, flat_, np.stack([o, one, o, one * .9], 2)
    if name == 'fungus':   # v 0..0.5 the cap from middle to rim, 0.5..1 the pores beneath and the stalk
        yy, xx = np.mgrid[0:S, 0:S] / S; yy = 1 - yy; f = np.clip(yy / .5, 0, 1); w = noise(30, 71, S) * .03; ring_ = .5 + .5 * np.sin((f + w) * 46); c = mix(np.array([.40, .235, .115]), np.array([.66, .52, .33]), (ring_ * .5 + soft(f, .55, 1.) * .5)[..., None]); c = mix(c, np.array([.80, .70, .52]), soft(f, .88, 1.)[..., None]); und = yy > .5; g = .5 + .5 * np.sin(xx * 6.283 * 60 + noise(12, 72, S)); c = np.where(und[..., None], np.array([.70, .60, .44]) * (.78 + .22 * g)[..., None], c) * (1 + .07 * noise(5, 73, S))[..., None]; return np.clip(c, 0, 1) ** (1 / 2.2), one, nrm_of(np.where(und, g * 1.2, ring_ * 1.5), .9), np.stack([o, one * .9, o, np.where(und, .30, .46)], 2)
    if name == 'leaf':     # four quarters: ivy, ivy that is dying, fern, a white blossom
        from PIL import Image, ImageDraw
        Q = S; al = Image.new('L', (Q * 2, Q * 2), 0); co = Image.new('RGB', (Q * 2, Q * 2), (40, 52, 20)); da, dc = ImageDraw.Draw(al), ImageDraw.Draw(co); r = np.random.RandomState(8)
        def cell(i, pts): x0, y0 = (i % 2) * Q, (1 - i // 2) * Q; return [(x0 + (p[0] * .5 + .5) * Q * .96 + Q * .02, y0 + (1 - p[1]) * Q * .96 + Q * .02) for p in pts]
        ivy = [(0, .10), (.30, .02), (.62, .16), (.92, .30), (.70, .46), (.62, .60), (.34, .62), (.16, .80), (0, 1.0), (-.16, .80), (-.34, .62), (-.62, .60), (-.70, .46), (-.92, .30), (-.62, .16), (-.30, .02)]
        for i, base, vein in ((0, (52, 82, 34), (120, 138, 84)), (1, (110, 84, 38), (150, 126, 74))):
            da.polygon(cell(i, ivy), fill=255); dc.polygon(cell(i, [(x * 1.1, y * 1.06 - .03) for x, y in ivy]), fill=base); da.line(cell(i, [(0, 0), (0, .2)]), fill=255, width=Q // 40)
            for e in ((0, .97), (.85, .30), (-.85, .30), (.55, .56), (-.55, .56)): dc.line(cell(i, [(0, .10), e]), fill=vein, width=max(2, Q // 90))
        dc.rectangle(cell(2, [(-1, 1.0)]) + cell(2, [(1, 0.0)]), fill=(66, 96, 40)); da.line(cell(2, [(0, 0), (.02, .98)]), fill=255, width=Q // 60)
        for k in range(26):
            y = .08 + k * .034; w_ = .62 * np.sin(np.pi * min(1, .15 + .85 * (1 - k / 26))) ** .8 + .04
            for g in (-1, 1): p = [(0, y), (w_ * .5 * g, y + .055), (w_ * g, y + .075), (w_ * .5 * g, y + .012)]; da.polygon(cell(2, p), fill=255); dc.line(cell(2, [(0, y), (w_ * g, y + .06)]), fill=(120, 142, 80), width=max(1, Q // 200))
        for k in range(5):
            a_ = k * 2 * np.pi / 5 + .3; d_ = np.array([np.sin(a_), np.cos(a_)]); s_ = np.array([d_[1], -d_[0]]); pts = [np.array([0, .5]) * 1 + (d_ * l_ + s_ * q_) * [1, .5] for l_, q_ in ((.06, 0), (.36, .26), (.72, .30), (.90, .10), (.84, 0), (.90, -.10), (.72, -.30), (.36, -.26))]; da.polygon(cell(3, pts), fill=255); dc.polygon(cell(3, [np.array([0, .5]) + (p - [0, .5]) * 1.05 for p in pts]), fill=(236 - k * 5, 222 - k * 6, 208 - k * 6)); dc.line(cell(3, [(0, .5), tuple(np.array([0, .5]) + d_ * .75 * [1, .5])]), fill=(206, 170, 160), width=max(1, Q // 150))
        x0, y0 = cell(3, [(0, .5)])[0]; q = Q * .055; dc.ellipse([x0 - q, y0 - q, x0 + q, y0 + q], fill=(170, 120, 36))
        A = np.asarray(al.resize((S, S), Image.LANCZOS), float) / 255; c = np.asarray(co.resize((S, S), Image.LANCZOS), float) / 255; c = np.clip(c * (1 + .10 * noise(20, 74, S) + .07 * noise(4, 75, S))[..., None], 0, 1); L = lum(c); return c, A, nrm_of(L * 5, .9), np.stack([o, one, o, one * .42], 2)
    if name == 'glass':   # an old pressed lamp glass, bright in the middle, salt and soot at the rim
        yy, xx = np.mgrid[0:S, 0:S] / S; L = .85 + .15 * np.sin(xx * 6.283 * 24) * .4 - .20 * soft(noise(30, 34, S), .6, 1.6); return np.clip(np.stack([L] * 3, 2), 0, 1), one, flat_, np.stack([o, one, o, one * .92], 2)
    if name == 'lens': yy, xx = np.mgrid[0:S, 0:S] / S; c = np.stack([.10 + .05 * yy, .085 + .04 * yy, .05 + .02 * yy], 2); return c, one, flat_, np.stack([o, one, o, one * .96], 2)
    raise KeyError(name)

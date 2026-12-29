"""Les Serres: what grows on the infected of the gardens, and the few clothes nobody else wears."""
import numpy as np, mh
from build import *
from kit import Skin, strap, outward, dome, frame, box, catmull, sweep, disc
from scipy.spatial import cKDTree

def unit(v): v = np.asarray(v, float); return v / max(np.linalg.norm(v), 1e-9)
def turn_of(c, name, prof, cen, R, n=24, m_uv=(1., 1.), wob=.0, seed=0, **k):
    """A shape turned round an axis: prof = (radius, height, v); R's columns are side, up, side."""
    r = np.random.RandomState(seed); ph = r.rand(4) * 6.28; V, T = [], []; a = np.arange(n + 1) * 2 * np.pi / n
    for q, y, v in prof:
        for x in a: g = 1 + wob * (np.sin(x * 3 + ph[0]) + .6 * np.sin(x * 7 + ph[1])); V.append(np.asarray(cen) + np.asarray(R) @ np.array([np.sin(x) * q * g, y + wob * .3 * q * np.sin(x * 2 + ph[2]), np.cos(x) * q * g])); T.append((x / 6.283 * m_uv[0], v * m_uv[1]))
    F = [[j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i] for j in range(len(prof) - 1) for i in range(n)]; k.setdefault('frays', False); p = Part(name, np.array(V), F, np.array(T), None, None, **k); c.parts.append(p); return p
def facing(p, away):   # faces look away from these points
    t = mh.tris(p.F); n = np.cross(p.V[t[:, 1]] - p.V[t[:, 0]], p.V[t[:, 2]] - p.V[t[:, 0]]); m = p.V[t].mean(1)
    if ((m - np.asarray(away)) * n).sum() < 0: p.F = [f[::-1] for f in p.F]; p.FT = [f[::-1] for f in p.FT]
    return p

def overgrow(c, seed, much=.5, caps=True):
    """much 0..1: first moss in the folds that face the rain, then shoots and ivy, then fungus through the skin."""
    from bloom import cards
    r = np.random.RandomState(seed); solid = [p for p in c.parts if not p.alpha and p.name not in ('eyes', 'teeth', 'puff', 'split', 'sac', 'rim', 'stem', 'nettle', 'tendril', 'wound')]; y0 = min(p.V[:, 1].min() for p in solid); N = max(p.W.shape[1] for p in solid); pad = lambda W: np.pad(W, ((0, 0), (0, N - W.shape[1]))); V, F, T, W = [], [], [], []; o = 0; seeds = [r.rand(3) * 6.28 for _ in range(3)]
    for p in solid:
        n = mh.normals(p.V, p.F); f = np.sin(p.V @ [9, 7, 11] + seeds[0][0]) + .8 * np.sin(p.V @ [-13, 17, 8] + seeds[0][1]) + .5 * np.sin(p.V @ [31, -23, 27] + seeds[0][2]); ok = (n[:, 1] * 1.1 + f * .45 > 1.25 - much * 1.35) & (p.V[:, 1] > y0 + .3)
        if p.name == 'head': e = (c.P[IDX['eyeL']] + c.P[IDX['eyeR']]) / 2; ok &= (p.V[:, 2] < e[2] - .055) | (p.V[:, 1] > e[1] + .055)
        k = [i for i, q in enumerate(p.F) if ok[q].all()]
        if not k: continue
        u = np.unique([v for i in k for v in p.F[i]]); m = -np.ones(len(p.V), int); m[u] = np.arange(len(u)); q = p.V[u] + n[u] * .009; V.append(q); W.append(pad(p.W[u])); hz = c.P[IDX['hips']][2]; rad = np.hypot(q[:, 0], q[:, 2] - hz); T.append(np.stack([np.arctan2(q[:, 0], q[:, 2] - hz) * .16, q[:, 1] - rad * .8], 1) * 4.6); F += [[int(m[v]) + o for v in p.F[i]] for i in k]; o += len(u)
    if V: c.parts.append(Part('moss', np.concatenate(V), F, np.concatenate(T), None, np.concatenate(W), kind=CLOTH, tex='own_moss', detail=D_FLEECE, dscale=9., col=(.52, .56, .36), frays=True))
    Vs = np.concatenate([p.V for p in solid]); Ns = np.concatenate([mh.normals(p.V, p.F) for p in solid]); Ws = np.concatenate([pad(p.W) for p in solid]); used = np.concatenate([np.isin(np.arange(len(p.V)), np.unique([v for f in p.F for v in f])) for p in solid]); h = Vs[:, 1] - y0; face_ = np.linalg.norm(Vs - (c.P[IDX['jaw']] + [0, .03, .05]), axis=1) < .13; hand = Ws[:, [i for i, n in enumerate(NAMES) if n[:3] in ('han', 'thu', 'ind', 'mid', 'rin', 'pin')]].sum(1) > .3
    def pick(n, w): w = w * used * ~face_ * ~hand; return r.choice(len(Vs), n, True, w / w.sum())
    i = pick(int(20 + 90 * much), np.clip(Ns[:, 1] + .5, 0, 2) * (h > .5)); cards(c, 'ivy', Vs[i] + Ns[i] * .008, Ns[i], .052, (0, 0, 1, 2), Ws[i], seed + 1, hang=.3)
    for i in pick(int(3 + 11 * much), np.clip(Ns[:, 1] * 1.2 + .25, 0, 2) * (h > 1.0)):   # young shoots, straight out of the shoulder, the neck, the back
        d = unit(Ns[i] * .6 + [0, .9, 0] + r.randn(3) * .25); L = r.uniform(.05, .16); C = catmull([Vs[i] - d * .01, Vs[i] + d * L * .5 + r.randn(3) * .008, Vs[i] + d * L + r.randn(3) * .015], 6); p = sweep(C, np.repeat([[.2, .1, .97]], 6, 0), disc(.0032, 5), taper=np.linspace(1.2, .4, 6), name='shoot', kind=CLOTH, tex='own_canvas', detail=D_LINEN, col=(.20, .24, .10)); p.W = np.repeat(Ws[i][None], len(p.V), 0); c.parts.append(p); cards(c, 'sprout', C[[2, 3, 4, 5, 5]], [unit(d + r.randn(3)) for _ in range(5)], .040, (0, 0, 2), np.repeat(Ws[i][None], 5, 0), seed + 5 + i % 97, col=(1.5, 1.6, 1.0))
    if not caps: return
    up = np.array([0, 1., 0])
    for i in pick(int(1 + 9 * max(0, much - .25)), (1 - np.abs(Ns[:, 1])) ** 2 * (h > .7)):   # shelves
        d = unit(Ns[i] * [1, 0, 1] + 1e-6); s = np.cross(d, up)
        for j in range(r.randint(2, 4)):
            R_ = r.uniform(.022, .052); q = Vs[i] - d * .010 + up * (j * .026 - .02) + s * r.uniform(-.02, .02); nn, mm = 9, 3; V, T = [], []
            for top in (1, 0):
                for a_ in range(nn):
                    a = np.pi * (a_ / (nn - 1) - .5)
                    for b_ in range(mm): f = b_ / (mm - 1); V.append(q + (d * np.cos(a) + s * np.sin(a)) * R_ * f * (1 + .06 * np.sin(a * 5 + i)) + up * ((.012 * (1 - f * f)) if top else -.004 * (1 - f))); T.append((a_ / (nn - 1), f * .48 + (0 if top else .5)))
            F = [[t * nn * mm + a_ * mm + b_, t * nn * mm + a_ * mm + b_ + 1, t * nn * mm + (a_ + 1) * mm + b_ + 1, t * nn * mm + (a_ + 1) * mm + b_] for t in range(2) for a_ in range(nn - 1) for b_ in range(mm - 1)]; F = [f if k < (nn - 1) * (mm - 1) else f[::-1] for k, f in enumerate(F)]; p = Part('shelf', np.array(V), F, np.array(T), None, np.repeat(Ws[i][None], len(V), 0), kind=RUBBER, tex='own_fungus', detail=D_PORES, dscale=6., col=(1, .96, .88), frays=False); a, b, e = (p.V[x] for x in p.F[3][:3])
            if np.cross(b - a, e - a)[1] < 0: p.F = [f[::-1] for f in p.F]; p.FT = p.F
            c.parts.append(p)
    for i in pick(int(1 + 8 * much), np.clip(Ns[:, 1] + .2, 0, 2) * (h > .9)):   # small caps in tufts
        for _ in range(r.randint(3, 6)):
            q = Vs[i] + r.randn(3) * [.018, .005, .018]; d = unit(up + Ns[i] * .6 + r.randn(3) * .25); s = unit(np.cross(d, [.3, .1, .9])); L, R_ = r.uniform(.018, .050), r.uniform(.007, .017); p = turn_of(c, 'cap', [(R_ * .2, 0, .98), (R_ * .17, L * .8, .98), (R_ * .9, L * .75, .55), (R_, L * .82, .30), (R_ * .7, L * 1.0, .15), (0, L * 1.1, .02)], q, np.stack([s, d, np.cross(s, d)], 1), 6, seed=i, kind=RUBBER, tex='own_fungus', detail=D_PORES, dscale=6., col=(1.05, .98, .86)); facing(p, q + d * L * .5); p.W = np.repeat(Ws[i][None], len(p.V), 0)

def straw(c, col, seed=1):
    """A working hat: plaited straw, brim broken on one side."""
    from harbour import turned
    r = np.random.RandomState(seed); ph = r.rand(3) * 6.28; return turned(c, [(1.0, .036), (1.10, .030), (1.45, .018), (1.85, .004), (1.88, .001), (1.84, .010), (1.45, .026), (1.12, .038), (1.05, .044), (1.03, .078), (.96, .104), (.72, .122), (.36, .128), (.0, .129)], col, tex='own_weave', detail=D_LINEN, dscale=5., lift=.044, n=48, shape=lambda a, i: ((-.30 * np.exp(-((a - 4.2) / .25) ** 2) - .12 * np.exp(-((a - 1.1) / .15) ** 2) + .03 * np.sin(a * 17)) * (i in (3, 4, 5)), (.020 * np.sin(a * 2 + ph[0]) + .010 * np.sin(a * 5 + ph[1])) * (1 < i < 7)))
def skirts(c, col, top, bottom, tex='own_canvas', detail=D_POPLIN, open_=.28, ease=.030, flare=.16, name='tails', kind=CLOTH):
    """The hanging half of a long coat, open in front: rings laid round hips and thighs."""
    import wear as wr
    sk = Skin(c, None, True); h = c.P[IDX['hips']]; n, m = 44, 18; V, T = [], []; last = np.zeros(n)
    for j in range(m):
        y = top + (bottom - top) * j / (m - 1); t = j / (m - 1)
        for i in range(n):
            a = open_ * (1 + .8 * t) + (2 * np.pi - 2 * open_ * (1 + .8 * t)) * i / (n - 1); d = np.array([np.sin(a), 0, np.cos(a)]); yy = max(y, h[1] - .10); s, _ = sk.out(d * .09 + [0, yy, h[2]], np.array([0, yy, h[2]]), .05); q = np.linalg.norm((s - [0, yy, h[2]]) * [1, 0, 1]) + ease * min(1, .25 + t * 5); q = max(q, last[i]) if j else q; last[i] = q; g = q + flare * t * (top - bottom) * .5 + .012 * t * np.sin(a * 9 + 1); V.append(d * g + [0, y, h[2]]); T.append((a * .19, y))
    F = [[j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i] for j in range(m - 1) for i in range(n - 1)]; V = np.array(V); p = outward(Part(name, V, F, np.array(T), None, None, kind=kind, tex=tex, detail=detail, dscale=6., frays=True), np.array([[0, y, h[2]] for y in np.linspace(bottom, top, 5)])); W = sk.w(p.V, 10); t = np.clip((h[1] + .02 - p.V[:, 1]) / .30, 0, 1)[:, None]; H = np.zeros_like(W); left = np.clip(.5 + p.V[:, 0] / .16, 0, 1); H[:, IDX['hips']] = .36; H[:, IDX['thighL']] = .64 * left; H[:, IDX['thighR']] = .64 * (1 - left); p.W = W * (1 - t) + H * t; p.col = wr.worn(p.V, p.F, col, .35); c.parts.append(p); return p
def torch(c, y):
    """A watchman's lamp and his keys, on the belt."""
    sk = Skin(c, None, True); h = c.P[IDX['hips']]
    for g, what in ((-1, 'torch'), (1, 'keys')):
        yy = y - (.07 if g > 0 else 0); q = np.array([.10 * g, yy, h[2] + .04]); s, d = sk.out(q, np.array([0, yy, h[2]]), .05); K = dict(kind=METAL, tex='own_iron', detail=D_LEATHER, dscale=6., col=(.16, .16, .17))
        ps = [box(s + d * .024 + [0, -.075, 0], frame(d), (.034, .19, .034), 'torch', .95, 7, **K), box(s + d * .026 + [0, -.180, 0], frame(d), (.052, .045, .052), 'torch', .9, 7, **K)] if what == 'torch' else [box(s + d * .016 + [.012 * i * g, -.05 - .012 * (i % 3), .004 * i], frame(d, (.12 * (i - 2), 1, 0)), (.014, .062, .003), 'key', .3, 4, **{**K, 'col': (.55, .45, .26)}) for i in range(5)]
        for p in ps: p.W = np.repeat(sk.w(s[None], 24), len(p.V), 0); c.parts.append(p)
def satchel(c, col):
    """A courier's bag, slung across."""
    from heroes import lin
    sk = Skin(c, None, True); u, h = c.P[IDX['upper']], c.P[IDX['hips']]; q = np.array([.24, h[1] - .02, h[2] - .05]); s, d = sk.out(q, np.array([.02, q[1], h[2]]), .06); R = frame(d * [1, 0, 1]); K = dict(kind=RUBBER, tex='own_canvas', detail=D_CANVAS, dscale=5.); w = sk.w(s[None], 24)
    for p in (box(s + d * .06, R, (.34, .25, .11), 'bag', .35, 11, .010, .006, 3, col=col, **K), box(s + d * .066 + [0, .045, 0], R, (.35, .17, .11), 'flap', .35, 9, .006, .004, 4, col=np.array(col) * .8, **K), box(s + d * .124 + [0, .02, 0], R, (.24, .022, .004), 'tape', .3, 4, kind=CLOTH, tex='own_canvas', detail=D_POPLIN, col=(.75, .77, .75))): p.W = np.repeat(w, len(p.V), 0); c.parts.append(p)
    p, _, _ = strap(sk, [(.24, h[1] + .10, .20), (.06, u[1] - .16, .4), (-.10, u[1] + .05, .3), (-.115, u[1] + .16, h[2]), (-.08, u[1] - .02, -.4), (.10, u[1] - .22, -.4), (.24, h[1] + .10, -.22)], lambda q: np.array([q[0] * .5, min(q[1], u[1]), h[2]]), .042, .005, 60, name='sling', kind=CLOTH, tex='own_canvas', detail=D_CANVAS, col=lin('23262b')); c.parts.append(p)

# ---- the two that kill from a distance and up close ----
def lumpy(V, cen, seed, much=.16):
    """Pushes a smooth thing in and out until nothing about it is round."""
    r = np.random.RandomState(seed); d = V - cen; L = np.linalg.norm(d, axis=1, keepdims=True); u = d / np.maximum(L, 1e-6); f = np.zeros(len(V))
    for a, k in ((1., 2.1), (.8, 3.7), (.5, 6.3), (.28, 11.)): f += a * np.sin((u @ r.randn(3)) * k + r.rand() * 6.28) * np.sin((u @ r.randn(3)) * k * .8 + r.rand() * 6.28)
    return cen + d * (1 + much * f[:, None])
def sapped(c, seed):
    """The spitter of the gardens: a whole face, and under it a throat and a chest blown up into one taut sac of sap. Nettle stems come out along the collarbones and the forearms, the sap has run down the clothes."""
    from bloom import cards
    r = np.random.RandomState(seed); P = c.P; c.extra = getattr(c, 'extra', []); u, j = P[IDX['upper']], P[IDX['jaw']]; B0 = len(NAMES) + len(c.extra); top, low = j[1] - .015, u[1] - .075; q = np.array([0, (top + low) / 2, j[2] - .012]); h = (top - low) / 2
    c.extra += [('sac', 'upper', q + [0, 0, -.05]), ('glow', 'upper', q + [0, -.02, .02])]; N = len(NAMES) + len(c.extra); sk = Skin(c, None, True); pad = lambda W: np.pad(W, ((0, 0), (0, N - W.shape[1])))
    solid = [p for p in c.parts if not p.alpha and p.name not in ('eyes', 'teeth')]; Vs = np.concatenate([p.V for p in solid]); Ns = np.concatenate([mh.normals(p.V, p.F) for p in solid]); Ws = np.concatenate([pad(p.W) if p.W.shape[1] < N else p.W for p in solid]); T_ = cKDTree(Vs)
    for p in solid:   # what ran down the front: dark and wet, in streaks
        if p.name in ('body', 'head', 'moss'): continue
        n = mh.normals(p.V, p.F); x = p.V[:, 0]; y = p.V[:, 1]; run = .5 + .5 * np.sin(x * 95 + 2 * np.sin(y * 7)) * np.sin(x * 41 + 1.3); k = np.zeros(len(x))
        for x0, wd, end in ((0, .085, .40), (.085, .028, .92), (-.115, .020, .70), (.150, .016, .55)): k = np.maximum(k, np.clip(1.25 - np.abs(x - x0 - .014 * np.sin(y * 9 + x0 * 40)) / (wd * (.7 + .7 * run)), 0, 1) * np.clip((y - (u[1] - end + .08 * run)) / .10, 0, 1))
        k *= np.clip(n[:, 2] * 1.6 + .3, 0, 1) * (.55 + .45 * run) * (y < top); C = np.ones((len(p.V), 1)) * np.asarray(p.col, float) if np.ndim(p.col) == 1 else np.array(p.col, float); p.col = C * (1 - .80 * k[:, None]) + np.array([.24, .155, .026]) * k[:, None]
    for rim in (1, 0):   # the skin that is left round it, then the sac
        n, m = (30, 16) if rim else (44, 26); prof = [(np.sin(b) ** .85 * (.118 + .020 * np.cos(b)), -np.cos(b) * h, .04 + .9 * b / 3.1416) for b in np.linspace(.03, 3.11, m)]; a = turn_of(c, 'rim' if rim else 'sac', prof, np.zeros(3), np.eye(3), n, (2., 1.), 0, kind=RUBBER if rim else EYE, tex='own_heart', detail=D_PORES, dscale=6., col=(.78, .74, .68) if rim else (.80, .72, .30)); V = lumpy(a.V, np.zeros(3), seed, .045)
        V[:, 2] *= .80 if rim else .92; a.V = V * (1.10 if rim else 1.) + q + ([0, .004, -.022] if rim else [0, 0, 0]); a.V[:, 2] = np.maximum(a.V[:, 2], q[2] - .045); facing(a, q); a.col = a.col if rim else np.array([.20, .235, .050]) * (1 - .35 * np.clip((q[1] - a.V[:, 1]) / h, 0, 1))[:, None]; a.W = np.zeros((len(a.V), N)); t = np.clip((a.V[:, 1] - (top - .07)) / .07, 0, 1) * .55; a.W[:, B0] = 1 - t; a.W[:, IDX['jaw']] = t * .5; a.W[:, IDX['neck']] = t * .5
    def near(q_): i = T_.query(q_)[1]; return Vs[i], unit(Ns[i]), Ws[i]
    def stem(v, d, L, w, R=.0026, leaf=.038, k=0):
        C = catmull([v - d * .012, v + d * L * .45 + r.randn(3) * .010, v + d * L * .8 + r.randn(3) * .014 + [0, -.004, 0], v + d * L + r.randn(3) * .018 + [0, -.03 * L / .1, 0]], 9); p = sweep(C, np.repeat([[.2, .1, .97]], 9, 0), disc(R, 5), taper=np.linspace(1.5, .35, 9), name='stem', kind=CLOTH, tex='own_canvas', detail=D_LINEN, col=(.21, .17, .085)); p.W = np.repeat(w[None], len(p.V), 0); c.parts.append(p)
        T0 = unit(C[-1] - C[0]); side = unit(np.cross(T0, r.randn(3))); V, F, K_ = [], [], []
        for z, m in enumerate((3, 5, 7, 8)):   # leaves in pairs, each pair across the last, toothed and pointed, smaller towards the tip
            for g_ in (-1, 1):
                x = unit(np.cross(T0, side)) if z % 2 else side; o = unit(x * g_ + T0 * .45 + r.randn(3) * .15); y = unit(np.cross(o, T0)); up_ = unit(np.cross(y, o)); S_ = leaf * (1.25 - .22 * z) * r.uniform(.75, 1.2); b = len(V); tint = r.uniform(.7, 1.15)
                for a_, (t, w0) in enumerate(((0, .04), (.16, .20), (.22, .16), (.36, .27), (.43, .21), (.56, .24), (.63, .17), (.76, .15), (.82, .09), (1., .0))):
                    m_ = C[m] + o * S_ * t - np.array([0, 1, 0]) * S_ * .35 * t * t
                    for e in (-1, 0, 1): V.append(m_ + y * e * S_ * w0 + up_ * abs(e) * S_ * w0 * .35); K_.append(np.array([.80, 1.0, .55]) * tint * (1.25 if e == 0 else 1))
                    if a_: q0 = b + a_ * 3; F += [[q0 - 3, q0 - 2, q0 + 1, q0], [q0 - 2, q0 - 1, q0 + 2, q0 + 1]]
        uv = np.random.RandomState(k).uniform(-.03, .03, (len(V), 2)) + [.20, .22]; p = Part('nettle', np.array(V), F, uv, None, np.repeat(w[None], len(V), 0), kind=CLOTH, tex='own_leaf', detail=D_LINEN, dscale=3., col=np.array(K_), frays=False); c.parts.append(p)
        o = turn_of(c, 'wound', [(.0, .002, .5), (.005, .003, .4), (.011, -.002, .2)], v, np.stack([unit(np.cross(d, [.31, .2, .93])), d, unit(np.cross(unit(np.cross(d, [.31, .2, .93])), d))], 1), 8, seed=k, kind=RUBBER, tex='own_heart', detail=D_PORES, dscale=6., col=(.20, .05, .04)); facing(o, v - d * .02); o.W = np.repeat(w[None], len(o.V), 0)
    k = 0
    for S in 'LR':
        a, f, w_, cl = P[IDX['arm' + S]], P[IDX['fore' + S]], P[IDX['hand' + S]], u * [0, 1, 1] + [0, .045, .02]; g = np.sign(a[0])
        for t in np.linspace(.30, 1.02, 8): v, n, w = near(cl + (a + [0, .05, .01] - cl) * t + r.randn(3) * [.008, 0, .018] + [0, .03, .02]); k += 1; stem(v, unit(n * .7 + [g * .25, .8, .15] + r.randn(3) * .22), r.uniform(.07, .19), w, k=k)
        ax = unit(w_ - f)
        for t in np.linspace(.12, .92, 8): d = unit(r.randn(3) - ax * (r.randn(3) @ ax) + [0, .5, 0]); v, n, w = near(f + (w_ - f) * t + d * .05); k += 1; stem(v, unit(n + ax * .5 + r.randn(3) * .2), r.uniform(.035, .095), w, .0021, .026, k)
        e1 = unit(np.cross(ax, [0, 0, 1.])); e2 = np.cross(ax, e1)
        for z in range(2):   # tendrils wound round the forearm, under the skin here, over it there
            Q, W_ = [], []
            for t in np.linspace(.06, 1.0, 26): b = t * 6.28 * (1.5 + z * .6) + z * 2.4 + g; d = e1 * np.cos(b) + e2 * np.sin(b); o = f + (w_ - f) * t; I = T_.query_ball_point(o, .10); X = Vs[I] - o; al = X @ ax; ra = X - np.outer(al, ax); L = np.linalg.norm(ra, axis=1); ok = (np.abs(al) < .015) & ((ra @ d) > .85 * L); R_ = np.percentile(L[ok], 70) if ok.any() else .036; Q.append(o + d * (R_ + .0005 + .0035 * np.sin(t * 17 + z))); W_.append(near(Q[-1])[2])
            p = sweep(np.array(Q), np.repeat([ax], 26, 0), disc(.0046, 6), taper=np.linspace(1.3, .45, 26), name='tendril', kind=CLOTH, tex='own_canvas', detail=D_LINEN, col=(.19, .20, .075)); W_ = np.array(W_); p.W = W_[cKDTree(np.array(Q)).query(p.V)[1]]; c.parts.append(p)
def sap_look():
    """A puddle of what she loses as she walks, one metre wide; the game makes it small."""
    from bloom import Prop
    c = Prop('sap'); c.meta = dict(set='foe', district='garden'); r = np.random.RandomState(4); n = 40; ph = r.rand(6) * 6.28; a = np.arange(n) * 2 * np.pi / n; f = 1 + .22 * np.sin(a * 2 + ph[0]) + .15 * np.sin(a * 3 + ph[1]) + .09 * np.sin(a * 7 + ph[2]) + .05 * np.sin(a * 13 + ph[3]); V, T, F = [[0, .020, 0]], [[.5, .5]], []
    for q, y in ((.45, .019), (.80, .014), (.95, .007), (1., -.004)):
        for i in range(n): V.append([np.sin(a[i]) * f[i] * q * .5, y, np.cos(a[i]) * f[i] * q * .5]); T.append([.5 + np.sin(a[i]) * q * .5, .5 + np.cos(a[i]) * q * .5])
    F = [[0, 1 + i, 1 + (i + 1) % n] for i in range(n)] + [[1 + j * n + i, 1 + (j + 1) * n + i, 1 + (j + 1) * n + (i + 1) % n, 1 + j * n + (i + 1) % n] for j in range(3) for i in range(n)]; W = np.zeros((len(V), len(NAMES))); W[:, IDX['hips']] = 1; p = Part('sap', np.array(V, float), F, np.array(T, float), None, W, kind=EYE, tex='own_canvas', detail=D_POPLIN, dscale=1., col=(.155, .084, .008), frays=False); facing(p, [0, -1, 0]); c.parts.append(p); return c
def puffs(c, seed):
    """The volatile of the gardens: pale balls that fill the back and the belly, and swell before they go."""
    r = np.random.RandomState(seed); P = c.P; c.extra = getattr(c, 'extra', []); sk = Skin(c, None, True); u, h = P[IDX['upper']], P[IDX['hips']]; B0 = len(NAMES) + len(c.extra)
    spots = [((-.08, u[1] - .05, -1), .175), ((.11, u[1] - .15, -1), .130), ((-.04, u[1] - .28, -1), .105), ((.05, u[1] + .09, -1), .120), ((.14, h[1] + .16, -1), .070), ((-.15, h[1] + .20, -.8), .085), ((.9, u[1] + .09, -.25), .110), ((-.9, u[1] + .12, .0), .075), ((-.9, h[1] + .24, .1), .095), ((.12, u[1] + .15, -.5), .060), ((-.16, u[1] + .10, -.9), .070), ((.17, u[1] - .02, -.9), .065)]; at = []
    for i, ((x, y, z), R) in enumerate(spots): ax = np.array([x * .6 if abs(x) < .5 else 0, y, h[2]]); s, d = sk.out(ax + unit([x if abs(x) > .5 else x * .3, 0, z]) * .5, ax, .05); at.append((s + d * R * .55, d, R, s)); w = sk.w(s[None], 24)[0]; host = NAMES[int(np.argmax(w[:len(NAMES)]))]; c.extra.append((f'puff{i}', host, s))
    N = len(NAMES) + len(c.extra)
    for i, (q, d, R, s) in enumerate(at):
        side = unit(np.cross(d, [.2, .97, .1])); Rm = np.stack([side, d, np.cross(side, d)], 1); prof = [(np.sin(b) * R * (1 - .10 * np.cos(b)), -np.cos(b) * R * .92, .02 + .40 * (1 - b / 3.1416)) for b in np.linspace(.35, 3.1416, 15)]; p = turn_of(c, 'puff', prof, q, Rm, 26, (2., 1.), .055, seed + i, kind=RUBBER, tex='own_fungus', detail=D_FLEECE, dscale=5., col=(1.25, 1.16, .98)); facing(p, q); p.V = lumpy(p.V, q, seed + 20 + i, .11); f = (p.V - q) @ d / R; crack = np.sin(p.V @ [60, 40, 50] + i) + np.sin(p.V @ [-45, 70, 30]); p.col = np.array([.98, 1.12, 1.34]) * (1 - .70 * np.clip((f - .62) / .25, 0, 1))[:, None] * (1 - .62 * (crack > .75))[:, None] * (.85 + .3 * r.rand(len(p.V)))[:, None]; p.W = np.zeros((len(p.V), N)); p.W[:, B0 + i] = 1
        if R < .10: continue   # only the big ones have begun to split: a ragged dark star, no lip
        m = turn_of(c, 'split', [(R * .42, R * .80, .9), (R * .30, R * .915, .8), (R * .14, R * .935, .6), (0, R * .94, .5)], q, Rm, 28, (1., 1.), .42, seed + i, kind=EYE, tex='own_heart', detail=D_PORES, dscale=6., col=(.20, .085, .04)); facing(m, q); m.W = np.zeros((len(m.V), N)); m.W[:, B0 + i] = 1
    c.extra.append(('glow', 'spine', np.array([0, h[1] + .12, h[2]])))

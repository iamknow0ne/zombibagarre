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

def overgrow(c, seed, much=.5):
    """much 0..1: first moss in the folds that face the rain, then shoots and ivy, then fungus through the skin."""
    from bloom import cards
    r = np.random.RandomState(seed); solid = [p for p in c.parts if not p.alpha and p.name not in ('eyes', 'teeth')]; y0 = min(p.V[:, 1].min() for p in solid); N = max(p.W.shape[1] for p in solid); pad = lambda W: np.pad(W, ((0, 0), (0, N - W.shape[1]))); V, F, T, W = [], [], [], []; o = 0; seeds = [r.rand(3) * 6.28 for _ in range(3)]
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
def parasol(c, seed):
    """The spitter of the gardens: a sulphur cap as wide as her arms has come up through the neck. Under it a sac hangs, green and lit."""
    r = np.random.RandomState(seed); P = c.P; c.extra = getattr(c, 'extra', []); u, hd = P[IDX['upper']], P[IDX['head']]; B0 = len(NAMES) + len(c.extra); top = hd + [0, .235, -.10]; c.extra += [('capA', 'upper', u + [0, .05, -.10]), ('capB', 'capA', top + [0, -.06, 0])]; N = len(NAMES) + len(c.extra); tilt = mh.turn(np.array([0, 1., 0]), np.array([.10, 1., -.16])); K = dict(kind=RUBBER, tex='own_fungus', detail=D_PORES, dscale=5.)
    one = lambda i, n: (lambda w: (w.__setitem__((slice(None), i), 1.), w)[1])(np.zeros((n, N)))
    C = catmull([u + [.01, -.10, -.11], u + [.0, .06, -.15], hd + [-.01, .04, -.16], top], 16); p = sweep(C, np.repeat([[.1, .1, .97]], 16, 0), disc(.052, 12), taper=np.linspace(1.45, .85, 16) * (1 + .06 * np.sin(np.arange(16) * 1.6)), name='stalk', **{**K, 'col': (.86, .84, .56)}); p.T = np.stack([p.T[:, 0], .75 + 0 * p.T[:, 1]], 1); p.W = np.zeros((len(p.V), N)); t = np.repeat(np.linspace(0, 1, 16), 12)[:len(p.V)]; p.W[:, B0] = 1 - np.clip(t * 1.6 - .5, 0, 1); p.W[:, B0 + 1] = 1 - p.W[:, B0]; c.parts.append(p)
    R = .43; prof = [(.05, .0, .98), (R * .35, .012, .85), (R * .72, -.012, .70), (R * .97, -.062, .56), (R, -.070, .47), (R * .985, -.052, .44), (R * .88, .002, .36), (R * .66, .050, .26), (R * .40, .082, .15), (R * .16, .096, .06), (0, .098, .01)]; p = turn_of(c, 'parasol', prof, top, tilt, 44, (3., 1.), .035, seed, **K); facing(p, top + [0, -.01, 0]); d = (p.V - top) @ tilt; q = np.hypot(d[:, 0], d[:, 2]) / R; under = p.T[:, 1] > .5; col = np.where(under[:, None], [1.05, 1.15, .50], np.array([1.45, 1.25, .30]) * (1 - .62 * np.clip(1 - q / .55, 0, 1))[:, None] + np.array([.0, .10, .02]) * np.clip(q, 0, 1)[:, None]); p.col = col * (.9 + .2 * r.rand(len(p.V)))[:, None]; p.W = one(B0 + 1, len(p.V)); c.parts[-1] = p
    for i in range(34):   # warts, darker, in rings: they read from above
        a, q = i * 2.4, .16 + .76 * np.sqrt(i / 34.); h = np.interp(q * R, [x[0] for x in prof[:3:-1]], [x[1] for x in prof[:3:-1]]); o = top + tilt @ np.array([np.sin(a) * q * R, h, np.cos(a) * q * R]); s = r.uniform(.012, .026); w = dome(o - tilt[:, 1] * .003, np.stack([tilt[:, 0], tilt[:, 2], tilt[:, 1]], 1), s, s * .6, 7, 2, name='wart', **{**K, 'col': (.42, .34, .12)}); w.W = one(B0 + 1, len(w.V)); c.parts.append(facing(w, o - tilt[:, 1] * .02))
    for i in range(26):   # what drips from the rim
        a = r.uniform(0, 6.28); o = top + tilt @ np.array([np.sin(a) * R * .97, -.066, np.cos(a) * R * .97]); L = r.uniform(.03, .13); p = sweep(np.array([o, o - [0, L * .5, 0], o - [0, L, 0]]), np.repeat([[1., 0, 0]], 3, 0), disc(.005, 5), taper=np.array([1., .5, 1.4]), name='drip', kind=RUBBER, tex='own_glass', detail=D_POPLIN, col=(.55, .85, .16)); p.W = one(B0 + 1, len(p.V)); c.parts.append(p)
    j = P[IDX['jaw']]; q = np.array([0, j[1] - .085, j[2] + .055]); a = turn_of(c, 'sac', [(np.sin(b) * .092 * (1 + .12 * np.sin(b * 2)), -np.cos(b) * .105, b / 3.1416) for b in np.linspace(0, 3.1416, 12)], q, np.eye(3), 18, (1., 1.), .05, seed, kind=EYE, tex='own_heart', detail=D_PORES, dscale=6., col=(.70, 1.15, .22)); a.W = np.zeros((len(a.V), N)); a.W[:, IDX['jaw']] = .55; a.W[:, IDX['neck']] = .45; facing(a, q); c.lamp = q; c.extra.append(('glow', 'neck', q))
def puffs(c, seed):
    """The volatile of the gardens: pale balls that fill the back and the belly, and swell before they go."""
    r = np.random.RandomState(seed); P = c.P; c.extra = getattr(c, 'extra', []); sk = Skin(c, None, True); u, h = P[IDX['upper']], P[IDX['hips']]; B0 = len(NAMES) + len(c.extra)
    spots = [((-.08, u[1] - .05, -1), .175), ((.11, u[1] - .15, -1), .130), ((-.04, u[1] - .28, -1), .105), ((.05, u[1] + .09, -1), .120), ((.14, h[1] + .16, -1), .070), ((-.15, h[1] + .20, -.8), .085), ((.9, u[1] + .09, -.25), .110), ((-.9, u[1] + .12, .0), .075), ((-.9, h[1] + .24, .1), .095), ((.12, u[1] + .15, -.5), .060), ((-.16, u[1] + .10, -.9), .070), ((.17, u[1] - .02, -.9), .065)]; at = []
    for i, ((x, y, z), R) in enumerate(spots): ax = np.array([x * .6 if abs(x) < .5 else 0, y, h[2]]); s, d = sk.out(ax + unit([x if abs(x) > .5 else x * .3, 0, z]) * .5, ax, .05); at.append((s + d * R * .55, d, R, s)); w = sk.w(s[None], 24)[0]; host = NAMES[int(np.argmax(w[:len(NAMES)]))]; c.extra.append((f'puff{i}', host, s))
    N = len(NAMES) + len(c.extra)
    for i, (q, d, R, s) in enumerate(at):
        side = unit(np.cross(d, [.2, .97, .1])); Rm = np.stack([side, d, np.cross(side, d)], 1); prof = [(np.sin(b) * R * (1 - .10 * np.cos(b)), -np.cos(b) * R * .92, .02 + .40 * (1 - b / 3.1416)) for b in np.linspace(.35, 3.1416, 15)]; p = turn_of(c, 'puff', prof, q, Rm, 26, (2., 1.), .055, seed + i, kind=RUBBER, tex='own_fungus', detail=D_FLEECE, dscale=5., col=(1.25, 1.16, .98)); facing(p, q); f = (p.V - q) @ d / R; crack = np.sin(p.V @ [60, 40, 50] + i) + np.sin(p.V @ [-45, 70, 30]); p.col = np.array([.98, 1.12, 1.34]) * (1 - .70 * np.clip((f - .62) / .25, 0, 1))[:, None] * (1 - .62 * (crack > .75))[:, None] * (.85 + .3 * r.rand(len(p.V)))[:, None]; p.W = np.zeros((len(p.V), N)); p.W[:, B0 + i] = 1
        if R < .10: continue   # only the big ones have begun to split: a ragged dark star, no lip
        m = turn_of(c, 'split', [(R * .42, R * .80, .9), (R * .30, R * .915, .8), (R * .14, R * .935, .6), (0, R * .94, .5)], q, Rm, 28, (1., 1.), .42, seed + i, kind=EYE, tex='own_heart', detail=D_PORES, dscale=6., col=(.20, .085, .04)); facing(m, q); m.W = np.zeros((len(m.V), N)); m.W[:, B0 + i] = 1
    c.extra.append(('glow', 'spine', np.array([0, h[1] + .12, h[2]])))

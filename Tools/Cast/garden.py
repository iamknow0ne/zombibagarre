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
    r = np.random.RandomState(seed); solid = [p for p in c.parts if not p.alpha and p.name not in ('eyes', 'teeth', 'puff', 'split', 'sac', 'mass', 'bracket')]; y0 = min(p.V[:, 1].min() for p in solid); N = max(p.W.shape[1] for p in solid); pad = lambda W: np.pad(W, ((0, 0), (0, N - W.shape[1]))); V, F, T, W = [], [], [], []; o = 0; seeds = [r.rand(3) * 6.28 for _ in range(3)]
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
def lumpy(V, cen, seed, much=.16):
    """Pushes a smooth thing in and out until nothing about it is round."""
    r = np.random.RandomState(seed); d = V - cen; L = np.linalg.norm(d, axis=1, keepdims=True); u = d / np.maximum(L, 1e-6); f = np.zeros(len(V))
    for a, k in ((1., 2.1), (.8, 3.7), (.5, 6.3), (.28, 11.)): f += a * np.sin((u @ r.randn(3)) * k + r.rand() * 6.28) * np.sin((u @ r.randn(3)) * k * .8 + r.rand() * 6.28)
    return cen + d * (1 + much * f[:, None])
def bracket(c, q, d, R_, w, seed, col, tilt=.0, nn=19, mm=5):
    """A shelf of bracket fungus: half a plate with a wavy, broken rim."""
    r = np.random.RandomState(seed); up = unit(np.array([0, 1., 0]) + np.array([d[0], 0, d[2]]) * -tilt); s = unit(np.cross(d, up)); d = unit(np.cross(up, s)); d = d if d @ q >= -9 else -d; ph = r.rand(3) * 6.28; V, T, C = [], [], []
    for top in (1, 0):
        for a_ in range(nn):
            a = np.pi * (a_ / (nn - 1) - .5) * 1.1; edge = 1 + .16 * np.sin(a * 3 + ph[0]) + .07 * np.sin(a * 7 + ph[1]) - .22 * np.clip(np.sin(a * 5 + ph[2]) * 4 - 3, 0, 1)
            for b_ in range(mm): f = b_ / (mm - 1); V.append(q + (d * np.cos(a) + s * np.sin(a)) * R_ * f * edge + up * (R_ * (.20 * (1 - f * f) + .05 * np.sin(a * 6 + ph[1]) * f) if top else R_ * (-.10 * (1 - f) + .05 * np.sin(a * 6 + ph[1]) * f - .012))); T.append((a_ / (nn - 1), f * .48 + (0 if top else .5))); C.append(np.array(col) * (1 - .45 * (f < .3) + .20 * (f > .9)) * r.uniform(.88, 1.1))
    g = lambda t, a_, b_: t * nn * mm + a_ * mm + b_; F = [[g(t, a_, b_), g(t, a_, b_ + 1), g(t, a_ + 1, b_ + 1), g(t, a_ + 1, b_)] for t in range(2) for a_ in range(nn - 1) for b_ in range(mm - 1)]; F = [x if k < (nn - 1) * (mm - 1) else x[::-1] for k, x in enumerate(F)]; p = Part('bracket', np.array(V), F, np.array(T), None, np.repeat(np.asarray(w)[None], len(V), 0), kind=RUBBER, tex='own_fungus', detail=D_PORES, dscale=6., frays=False); p.col = np.array(C); a, b, e = (p.V[x] for x in p.F[mm + 1][:3])
    if np.cross(b - a, e - a) @ up < 0: p.F = [f[::-1] for f in p.F]; p.FT = p.F
    c.parts.append(p); return p
def taken(c, seed):
    """The spitter of the gardens: somebody whom the fungus has half eaten. One shoulder, the neck and half the skull are its flesh now, the skin split round it; a sac hangs under the jaw."""
    r = np.random.RandomState(seed); P = c.P; c.extra = getattr(c, 'extra', []); g = np.sign(P[IDX['armR']][0]); u, hd, a0, a1 = P[IDX['upper']], P[IDX['head']], P[IDX['armR']], P[IDX['foreR']]; B0 = len(NAMES) + len(c.extra); eye = (P[IDX['eyeL']] + P[IDX['eyeR']]) / 2
    c.extra += [('capA', 'upper', a0 * [.6, 1, 1]), ('capB', 'head', hd + [0, .05, -.03])]; N = len(NAMES) + len(c.extra); sk = Skin(c, None, True); pad = lambda w: np.pad(w, (0, N - len(w)))
    def on(i): w = np.zeros(N); w[i] = 1; return w
    arm = lambda t: a0 + (a1 - a0) * t; near = lambda q: pad(sk.w(q[None], 24)[0]); A, B = on(B0), on(B0 + 1)
    M = [(a0 + [-.030 * g, .055, -.02], .150, (1.05, .80, 1.0), A), (a0 * [.50, 1, 1] + [0, .085, -.045], .118, (1.1, .85, 1.), A), (u + [.085 * g, -.03, -.150], .150, (1., 1.15, .62), A), (u + [-.02 * g, .05, -.135], .095, (1.1, .9, .7), A), (arm(.42) + [.02 * g, .035, -.01], .078, (.9, 1.2, .9), near(arm(.42))), (arm(.75) + [.01 * g, .03, 0], .050, (.9, 1.2, .9), near(arm(.75))),
         (eye + [.052 * g, .062, -.075], .098, (.80, .95, 1.10), B), (eye + [.075 * g, -.01, -.085], .066, (.75, 1., 1.), B), (eye + [.030 * g, .118, -.125], .070, (1., .7, 1.1), B)]
    for i, (q, R, sq, w) in enumerate(M):
        for skin in (1, 0):   # first what is left of the skin, torn open round it, then the thing itself
            n, m = (28, 15) if skin else (42, 23); prof = [(np.sin(b) * R, -np.cos(b) * R, .03 + .40 * k / m) for k, b in enumerate(np.linspace(.02, 3.12, m))]; K = dict(kind=RUBBER, tex='own_heart', detail=D_PORES, dscale=7.) if skin else dict(kind=RUBBER, tex='own_fungus', detail=D_PORES, dscale=6.); p = turn_of(c, 'split' if skin else 'mass', prof, np.zeros(3), mh.turn(np.array([0, 1., 0]), unit(np.array([.5 * g, 1., -.3]) + r.randn(3) * .3)), n, (2., 1.), 0, **K); p.V = lumpy(p.V, np.zeros(3), seed + i * 7 + skin, .22 if skin else .17) * sq * (.90 if skin else 1.) + q; facing(p, q); p.W = np.repeat(w[None], len(p.V), 0)
            if skin: p.col = np.array([.50, .30, .27]) * (.75 + .5 * r.rand(len(p.V)))[:, None]; continue
            t = p.V @ [23, 17, -19] + i; f = np.sin(t) + .7 * np.sin(p.V @ [-41, 38, 29]) + .4 * np.sin(p.V @ [90, -70, 80]); cream, brown, bruise = np.array([1.35, 1.50, 1.75]), np.array([.80, .78, .80]), np.array([.55, .42, .62]); k1, k2 = np.clip(f * .8 + .35, 0, 1)[:, None], np.clip(-f - .75, 0, 1)[:, None]; p.col = (brown + (cream - brown) * k1) * (1 - k2) + bruise * k2; p.col *= (.86 + .28 * r.rand(len(p.V)))[:, None]
    for i in range(24):   # shelves that broke out of it, in no order
        q, R, sq, w = M[[0, 0, 1, 2, 2, 6, 6, 8, 4, 0, 2, 3][i % 12]]; d = unit([r.uniform(.1, 1) * g, 0, r.uniform(-1., .35)]) if i % 12 not in (3, 4, 10, 11) else unit([r.uniform(-.4, .8) * g, 0, -1]); k = r.uniform(-.45, .55); o = q + (d * np.sqrt(1 - k * k) * .86 + np.array([0, k, 0])) * R * sq; bracket(c, o, d, R * r.uniform(.38, .74), w, seed + 50 + i, np.array([1.05, 1.08, 1.12]) * r.uniform(.72, 1.05), tilt=r.uniform(-.2, .5))
    j = P[IDX['jaw']]; q = np.array([.012 * g, j[1] - .098, j[2] + .022]); a = turn_of(c, 'sac', [(np.sin(b) * .060 * (1 + .12 * np.sin(b * 2)), -np.cos(b) * .074, b / 3.1416) for b in np.linspace(0, 3.1416, 18)], q, np.eye(3), 28, (1., 1.), .05, seed, kind=EYE, tex='own_heart', detail=D_PORES, dscale=6., col=(.74, .70, .46)); a.V = lumpy(a.V, q, seed + 3, .10); a.W = np.zeros((len(a.V), N)); a.W[:, IDX['jaw']] = .55; a.W[:, IDX['neck']] = .45; facing(a, q); c.extra.append(('glow', 'neck', q))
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
